using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using CrossPlatformUI;
using Desktop.Common;
using McMaster.Extensions.CommandLineUtils;
using NLog;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Sidescroll.Room;

namespace Z2Randomizer.CommandLine;

public class Program
{
    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(Program))]
    public static int Main(string[] args)
        => CommandLineApplication.Execute<Program>(args);

    [Option(ShortName = "f", Description = "Flag string")]
    public string? Flags { get; set; }

    [Option(ShortName = "r", Description = "Path to the base ROM file")]
    public string? Rom { get; }

    [Option(ShortName = "c", Description = "Path to a file containing the JSON for a RandomizerConfiguration. See the included examples.")]
    public string? Configuration { get; init; }

    [Option(ShortName = "o", Description = "Path to the folder to save the ROM")]
    public string? OutputPath { get; }

    [Option(ShortName = "s", Description = "[Optional] Seed used to generate the shuffled ROM")]
    public int? Seed { get; set; }

    [Option(ShortName = "po", Description = "[Optional] Specifies a player options file to use for misc settings")]
    public string? PlayerOptions { get; }

    private RandomizerConfiguration? configuration;
    private byte[]? vanillaRomData;
    private static readonly Logger logger = LogManager.GetCurrentClassLogger();

    public RandomizerConfiguration LoadConfiguration()
    {
        if (Configuration == null)
        {
            return new RandomizerConfiguration(Flags!);
        }

        var json = File.ReadAllText(Configuration);
        var config = JsonSerializer.Deserialize(json, SerializationContext.ConfigurationReadTypeInfo)
            ?? throw new JsonException("Expected a configuration object.");

        // Reset disabled options to their flag defaults without losing non-flag settings.
        Flags = config.SerializeFlags();
        config.DeserializeFlags(Flags);
        return config;
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(Program))]
    public int OnExecute()
    {
        SetNlogLogLevel(LogLevel.Info);

        if (Configuration != null && Flags != null)
        {
            logger.Error("Cannot use -f and -c together. Supply either a flag string (-f) or a JSON configuration file (-c).");
            return -1;
        }
        if (Configuration == null && string.IsNullOrEmpty(Flags))
        {
            logger.Error("Supply either a flag string (-f) or a JSON configuration file (-c).");
            return -1;
        }
        if (Configuration != null && !File.Exists(Configuration))
        {
            logger.Error($"The specified Configuration file does not exist: {Configuration}");
            return -4;
        }

        try
        {
            configuration = LoadConfiguration();
        }
        catch (JsonException exception)
        {
            logger.Error($"Could not read configuration file {Configuration}: {exception.Message}");
            return -4;
        }
        catch (Exception exception) when (Configuration == null)
        {
            logger.Error($"The flag string does not work with this version: {exception.Message}");
            return -1;
        }

        if (!Seed.HasValue)
        {
            var r = new System.Random();
            Seed = r.Next(1000000000);
        }
        configuration.Seed = Seed.Value.ToString();

        if (string.IsNullOrEmpty(Rom))
        {
            logger.Error("The ROM path is required");
            return -2;
        }

        if (!File.Exists(Rom))
        {
            logger.Error($"The specified ROM file does not exist: {Rom}");
            return -3;
        }

        vanillaRomData = File.ReadAllBytes(Rom);

        try
        {
            var playerOptionsService = new PlayerOptionsService();
            var playerOptions = playerOptionsService.LoadFromFile(this.PlayerOptions);
            if (playerOptions == null)
            {
                throw new Exception("Could not load player options");
            }

            playerOptionsService.ApplyOptionsToConfiguration(playerOptions, configuration);
        }
        catch (Exception exception)
        {
            logger.Fatal(exception);
            return -4;
        }

        logger.Info($"Flags: {Flags}");
        logger.Info($"Rom: {Rom}");
        logger.Info($"Seed: {Seed}");

        try { Randomize().GetAwaiter().GetResult(); }
        catch (UserFacingException exception)
        {
            logger.Error(exception.Message);
            return 1;
        }

        return 0;
    }

    public async Task Randomize()
    {
        // Exception? generationException = null;
        // var worker = new BackgroundWorker();
        // worker.DoWork += new DoWorkEventHandler(RandomizationWorker!);
        // worker.ProgressChanged += new ProgressChangedEventHandler(BackgroundWorker1_ProgressChanged!);
        // worker.WorkerReportsProgress = true;
        // worker.WorkerSupportsCancellation = true;
        // worker.RunWorkerCompleted += (completed_sender, completed_event) =>
        // {
        //     generationException = completed_event.Error;
        // };
        // worker.RunWorkerAsync();
        var cts = new CancellationTokenSource();
        Hyrule.NewAssemblerFn createAsm = (opts, debug) => new DesktopJsEngine(opts, debug);
        var vanillaRoomData = new VanillaRoomData(vanillaRomData!);
        bool useLegacyCustomRooms = configuration!.UseCustomRooms;
        var roomFilename = useLegacyCustomRooms ? "CustomRooms.json" : "PalaceRooms.json";
        var palaceRooms = new PalaceRooms(RandomizerCore.Util.ReadAllTextFromFile(roomFilename), useLegacyCustomRooms, vanillaRoomData);
        RoomPoolSpec? roomPoolSpec = null;
        if (configuration.RoomPoolOption == RoomPoolOption.CUSTOM)
        {
            // Only the file name is used, so the setting cannot point outside the RoomPools folder.
            var specName = Path.GetFileName(configuration.CustomRoomPoolFile);
            var specFile = Path.Combine(CustomRoomLoader.SpecFolder, specName);
            if (!RandomizerCore.Util.FileExists(specFile)) { throw new UserFacingException("Custom Room Pool Issue", $"{specFile} is missing."); }
            roomPoolSpec = RoomPoolSpecDeserializer.FromString(RandomizerCore.Util.ReadAllTextFromFile(specFile))
                ?? throw new UserFacingException("Custom Room Pool Issue", $"{specFile} is empty.");
            var folder = Path.Combine(AppContext.BaseDirectory, "Rooms");
            logger.Info($"Custom rooms folder: {folder}");
            var custom = await CustomRoomLoader.LoadAsync(palaceRooms, roomPoolSpec, folder,
                () => Task.FromResult(Directory.EnumerateFiles(folder)), filename => File.ReadAllTextAsync(filename, cts.Token), cts.Token, vanillaRoomData, specName);
            foreach (var warning in custom.Diagnostics.Where(diagnostic => diagnostic.Severity == RoomDiagnosticSeverity.Warning))
            {
                logger.Warn(warning.ToString());
                if (warning.SuppressionLine is { } line) { logger.Info($"Suppress this warning with {line}"); }
                if (warning.AllRoomWarningsSuppressionLine is { } all) { logger.Info($"Suppress all warnings for this room with {all}"); }
            }
            palaceRooms = custom.RequireRooms();
        }

        var randomizer = new Hyrule(createAsm, palaceRooms, roomPoolSpec);
        var rom = await randomizer.Randomize(vanillaRomData!, configuration, UpdateProgress, cts.Token);

        if (rom.success)
        {
            var outpath = OutputPath ?? Path.GetDirectoryName(Path.GetFullPath(Rom!))!;
            string newFileName = Path.Combine(outpath, $"Z2_{Seed}_{Flags}.nes");
            await File.WriteAllBytesAsync(newFileName, rom.romdata!);
            logger.Info($"File {newFileName} has been created!");
            if (rom.notice != null) { logger.Warn(rom.notice); }
            if (rom.debuginfo != null)
            {
                var mlbfile = Path.Combine(outpath, $"Z2_{Seed}_{Flags}.mlb");
                await File.WriteAllTextAsync(mlbfile, rom.debuginfo);
                logger.Info($"File {mlbfile} has been created!");
            }
        }
        else
        {
            throw new UserFacingException("Seed Generation Failed", $"An exception occurred generating the rom.\n{rom.messages}");
        }
    }

    private async Task UpdateProgress(string str)
    {
        await Task.Run(() => logger.Info(str));
    }

    private static void SetNlogLogLevel(LogLevel level)
    {
        // Uncomment these to enable NLog logging. NLog exceptions are swallowed by default.
        ////NLog.Common.InternalLogger.LogFile = @"C:\Temp\nlog.debug.log";
        ////NLog.Common.InternalLogger.LogLevel = LogLevel.Debug;

        if (level == LogLevel.Off)
        {
            LogManager.SuspendLogging();
        }
        else
        {
            if (!LogManager.IsLoggingEnabled())
            {
                LogManager.SuspendLogging();
            }

            foreach (var rule in LogManager.Configuration!.LoggingRules)
            {
                // Iterate over all levels up to and including the target, (re)enabling them.
                for (int i = level.Ordinal; i <= 5; i++)
                {
                    rule.EnableLoggingForLevel(LogLevel.FromOrdinal(i));
                }
            }
        }

        LogManager.ReconfigExistingLoggers();
    }
}
