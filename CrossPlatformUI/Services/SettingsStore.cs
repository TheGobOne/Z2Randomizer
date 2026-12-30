using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using System.Text.Json.Serialization.Metadata;
using static CrossPlatformUI.Services.IFileSystemService.RandomizerPath;

namespace CrossPlatformUI.Services;

public sealed class SettingsStore(IFileSystemService files, string filename)
{
    public string? Warning { get; private set; }
    public bool CanSave { get; private set; }

    public T? Load<T>(JsonTypeInfo<T> typeInfo) where T : class
    {
        Warning = null;
        string json;
        try
        {
            json = files.OpenFileSync(Settings, filename);
        }
        catch (FileNotFoundException)
        {
            CanSave = true;
            return null;
        }
        catch (Exception)
        {
            DisableSaving();
            return null;
        }

        try
        {
            var settings = JsonSerializer.Deserialize(json, typeInfo)
                ?? throw new JsonException("Expected a settings object.");
            CanSave = true;
            return settings;
        }
        catch (Exception)
        {
            try
            {
                var backup = files.BackUpSettings(filename);
                Warning = $"Could not load your settings. Using defaults.\nYour original settings were saved in {backup}.";
                CanSave = true;
            }
            catch (Exception)
            {
                DisableSaving();
            }
            return null;
        }
    }

    private void DisableSaving()
    {
        CanSave = false;
        Warning = $"Could not load or back up {filename}.";
    }

    public async Task DiscardDamagedSettingsAsync()
    {
        if (CanSave || Warning == null)
        {
            throw new InvalidOperationException("There are no damaged settings to discard.");
        }

        // An empty object loads the defaults and fits even when storage is nearly full.
        await files.SaveFile(Settings, filename, "{}");
        CanSave = true;
        Warning = null;
    }

    public Task SaveAsync(string json) =>
        CanSave ? files.SaveFile(Settings, filename, json) : Task.CompletedTask;
}
