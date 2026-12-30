
using CrossPlatformUI.Services;

namespace Desktop.Common;

public class DesktopFileService : IFileSystemService
{
    private string SpriteBasePath { get; init; }
    private string RoomsBasePath { get; init; }
    private string SettingsBasePath { get; init; }
    private string PalacesBasePath { get; init; }
    private string OSBasePath { get; init; }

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
            SettingsBasePath = Path.Combine(OSBasePath, "Z2Randomizer");
        }
        SpriteBasePath = Path.Combine(baseDirectory, "Sprites");
        RoomsBasePath = Path.Combine(baseDirectory, "Rooms");
        PalacesBasePath = baseDirectory;
        EnsureFolder(SpriteBasePath);
        EnsureFolder(SettingsBasePath);
        EnsureFolder(PalacesBasePath);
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
        var userPath = Path.Combine(SettingsBasePath, filename);
        return Path.Exists(userPath) ? userPath : Path.Combine(PalacesBasePath, filename);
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
