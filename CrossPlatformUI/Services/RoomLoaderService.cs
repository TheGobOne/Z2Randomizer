using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Sidescroll.Room;

namespace CrossPlatformUI.Services;

public sealed record CustomRoomSnapshot(RoomPoolSpec Spec, CustomRoomLoadResult Result);

public class RoomLoaderService
{
    private readonly IFileSystemService fileService;
    private readonly Lazy<Task<string>> loadPalaceRoomsJsonTask;

    public RoomLoaderService(IFileSystemService fileService)
    {
        this.fileService = fileService;
        loadPalaceRoomsJsonTask = new(() =>
            fileService.OpenFile(IFileSystemService.RandomizerPath.Palaces, "PalaceRooms.json"));
    }

    public async Task<PalaceRooms> GetPalaceRooms(VanillaRoomData vanillaRoomData) =>
        new(await loadPalaceRoomsJsonTask.Value, doValidation: false, vanillaRoomData);

    /// <summary>The pool files in the RoomPools folder, sorted by name.</summary>
    public async Task<IReadOnlyList<string>> ListRoomPools()
    {
        try
        {
            return (await fileService.ListLocalFiles(IFileSystemService.RandomizerPath.RoomPool))
                .Select(file => Path.GetFileName(file))
                .Where(name => name.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase) ||
                               name.EndsWith(".yml", StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            NLog.LogManager.GetCurrentClassLogger().Warn(exception, "Unable to list the room pool files.");
            return [];
        }
    }

    public async Task<RoomPoolSpec?> GetRoomPoolSpec(string poolFile)
    {
        try
        {
            var yaml = await fileService.OpenFile(IFileSystemService.RandomizerPath.RoomPool, poolFile);
            return string.IsNullOrWhiteSpace(yaml) ? null : RoomPoolSpecDeserializer.FromString(yaml);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException) { return null; }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new UserFacingException("Custom Room Pool Issue", $"Unable to read {poolFile}. {exception.Message}");
        }
    }

    public async Task<CustomRoomSnapshot> LoadCustomRooms(VanillaRoomData vanillaRoomData, string poolFile, CancellationToken cancellationToken)
    {
        // Only names from the folder listing are read, so a saved setting cannot point outside the folder.
        if (!(await ListRoomPools()).Contains(poolFile, StringComparer.OrdinalIgnoreCase))
        {
            throw new UserFacingException("Custom Room Pool Issue", $"{poolFile} is not in the {CustomRoomLoader.SpecFolder} folder.");
        }
        var spec = await GetRoomPoolSpec(poolFile) ?? throw new UserFacingException("Custom Room Pool Issue", $"{poolFile} is missing or empty.");
        var path = IFileSystemService.RandomizerPath.Rooms;
        var result = await CustomRoomLoader.LoadAsync(await GetPalaceRooms(vanillaRoomData), spec, "Rooms",
            () => fileService.ListLocalFiles(path), filename => fileService.OpenFile(path, filename), cancellationToken, vanillaRoomData, poolFile);
        return new(spec, result);
    }
}
