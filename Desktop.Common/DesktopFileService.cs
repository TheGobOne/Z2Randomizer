
using CrossPlatformUI;
using CrossPlatformUI.Services;

namespace Desktop.Common;

public class DesktopFileService : IFileSystemService
{
    private string SpriteBasePath { get; init; }
    private string RoomsBasePath { get; init; }
    private string SettingsBasePath { get; init; }
    private string PalacesBasePath { get; init; }
    private string OSBasePath { get; init; }
    private string UserRoomPoolsPath => Path.Combine(SettingsBasePath, RoomPoolsFolder);
    private string BundledRoomPoolsPath => Path.Combine(PalacesBasePath, RoomPoolsFolder);
    private const string RoomPoolsFolder = "RoomPools";

    public DesktopFileService() : this(AppContext.BaseDirectory) { }

    public DesktopFileService(string baseDirectory)
    {
        if (OperatingSystem.IsWindows())
        {
            OSBasePath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        }
        else if (OperatingSystem.IsMacOS() && Environment.GetEnvironmentVariable("HOME") is not null)
        {
            OSBasePath = Path.Combine(Environment.GetEnvironmentVariable("HOME")!,
                                      "Library", "Application Support");
        }
        else if (OperatingSystem.IsLinux() && Environment.GetEnvironmentVariable("HOME") is not null)
        {
            OSBasePath = Path.Combine(Environment.GetEnvironmentVariable("HOME")!, ".local", "share");
        }
        else
        {
            throw new NotImplementedException();
        }
        var portableFile = Path.Combine(baseDirectory, "portable_mode.txt");
        if (File.Exists(portableFile))
        {
            SettingsBasePath = Path.Combine(baseDirectory, "Settings");
        }
        else
        {
            // Apart from the official Z2R folder, so the two never overwrite each other. Every Gob Stuff beta uses this one.
            SettingsBasePath = Path.Combine(OSBasePath, "Z2Randomizer-gob-stuff");
            ImportSettings(Path.Combine(OSBasePath, "Z2Randomizer"), SettingsBasePath);
        }
        if (NLog.LogManager.Configuration is { } logging) { logging.Variables["logdir"] = SettingsBasePath; }
        SpriteBasePath = Path.Combine(baseDirectory, "Sprites");
        RoomsBasePath = Path.Combine(baseDirectory, "Rooms");
        PalacesBasePath = baseDirectory;
        EnsureFolder(SpriteBasePath);
        EnsureFolder(SettingsBasePath);
        EnsureFolder(PalacesBasePath);
        EnsureFolder(UserRoomPoolsPath);

        // Older versions read a single pool file directly from the settings folder.
        var oldPool = Path.Combine(SettingsBasePath, "CustomRoomPool.yaml");
        var newPool = Path.Combine(UserRoomPoolsPath, "CustomRoomPool.yaml");
        if (File.Exists(oldPool) && !File.Exists(newPool))
        {
            // A locked file must not stop the app from starting. The next start tries again.
            try { File.Move(oldPool, newPool); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
        }
    }

    // On the first start, the app begins with a copy of the normal Z2R settings, and of the pool file that initsu's version keeps there.
    public static void ImportSettings(string officialFolder, string ownFolder)
    {
        if (Directory.Exists(ownFolder)) { return; }
        EnsureFolder(ownFolder);
        foreach (var name in new[] { App.SETTINGS_FILENAME, "CustomRoomPool.yaml" })
        {
            var file = Path.Combine(officialFolder, name);
            if (!File.Exists(file)) { continue; }
            // Without the copy, the app starts with the default settings.
            try { File.Copy(file, Path.Combine(ownFolder, name)); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
        }
    }

    private static void EnsureFolder(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            var reason = File.Exists(path)
                ? "A file already has this name. Move or rename the file, then restart the randomizer."
                : $"Check that you have permission to create folders here and that the drive is available.\n\n{ex.Message}";
            throw new IOException($"Could not create the required folder\n{path}\n\n{reason}", ex);
        }
    }

    private string FullPath(IFileSystemService.RandomizerPath path, string filename) =>
        path switch
        {
            IFileSystemService.RandomizerPath.Sprites => Path.Combine(SpriteBasePath, filename),
            IFileSystemService.RandomizerPath.Settings => Path.Combine(SettingsBasePath, filename),
            IFileSystemService.RandomizerPath.Palaces => Path.Combine(PalacesBasePath, filename),
            IFileSystemService.RandomizerPath.RoomPool => RoomPoolPath(filename),
            IFileSystemService.RandomizerPath.Rooms => Path.Combine(RoomsBasePath, filename),
            _ => throw new ArgumentOutOfRangeException(nameof(path), path, null)
        };
    private string RoomPoolPath(string filename)
    {
        var userPath = Path.Combine(UserRoomPoolsPath, filename);
        return Path.Exists(userPath) ? userPath : Path.Combine(BundledRoomPoolsPath, filename);
    }

    public Task<string> OpenFile(IFileSystemService.RandomizerPath path, string filename)
    {
        return File.ReadAllTextAsync(FullPath(path, filename));
    }
    public string OpenFileSync(IFileSystemService.RandomizerPath path, string filename)
    {
        if (path == IFileSystemService.RandomizerPath.Settings)
        {
            return File.ReadAllText(FullPath(path, filename));
        }
        throw new NotImplementedException();
    }

    public string BackUpSettings(string filename)
    {
        var original = FullPath(IFileSystemService.RandomizerPath.Settings, filename);
        var backup = original + ".bad";
        if (File.Exists(backup))
        {
            backup = $"{original}.{Guid.NewGuid():N}.bad";
        }
        File.Move(original, backup);
        return backup;
    }

    public Task<byte[]> OpenBinaryFile(IFileSystemService.RandomizerPath path, string filename)
    {
        return File.ReadAllBytesAsync(FullPath(path, filename));
    }

    public Task SaveFile(IFileSystemService.RandomizerPath path, string filename, string data)
    {
        return File.WriteAllTextAsync(FullPath(path, filename), data);
    }

    public Task<IEnumerable<string>> ListLocalFiles(IFileSystemService.RandomizerPath path)
    {
        if (path == IFileSystemService.RandomizerPath.RoomPool)
        {
            // A pool in the settings folder replaces a bundled pool with the same name.
            var pools = new[] { UserRoomPoolsPath, BundledRoomPoolsPath }
                .Where(Directory.Exists)
                .SelectMany(folder => Directory.GetFiles(folder))
                .GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First());
            return Task.FromResult(pools);
        }
        return Task.FromResult(Directory.GetFiles(FullPath(path, "")).AsEnumerable());
    }

    public Task SaveGeneratedBinaryFile(string filename, byte[] filedata, string? path = null)
    {
        var file = Path.Join(path ?? "", filename);
        return File.WriteAllBytesAsync(file, filedata);
    }

    public Task SaveSpoilerFile(string filename, string data, string? path = null)
    {
        return File.WriteAllTextAsync(Path.Combine(path ?? "", filename), data);
    }
}
