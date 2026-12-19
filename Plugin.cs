using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Timers;
using BepInEx;
using BepInEx.NET.Common;
using BepInEx.Configuration;
using Common;
using HarmonyLib;

namespace SaS2IndicatorsColorChanger;

[BepInPlugin(PluginInfo.PluginGuid, PluginInfo.PluginName, PluginInfo.PluginVersion)]
// ReSharper disable once StringLiteralTypo
[BepInDependency("amione.SaS2ModOptions", BepInDependency.DependencyFlags.SoftDependency)]
// ReSharper disable once ClassNeverInstantiated.Global
public class Plugin : BasePlugin
{
    // Marker colors, also readable from other mods
    public static Color MainPlayerMarkerColor { get; private set; } = new(1f, 0.5f, 0.4f, 1f); // default orange
    public static Color CoopPlayerMarkerColor { get; private set; } = new(0.4f, 0.5f, 1f, 1f); // default blue

    /// <summary>
    ///     Raised after a marker color changed. It can run on a background thread when the config file was edited.
    /// </summary>
    public static event Action ColorsChanged;

    private ConfigEntry<string> _mainPlayerColorConfig;
    private ConfigEntry<string> _coopPlayerColorConfig;

    private FileSystemWatcher _configWatcher;
    private Timer _debounceTimer;

    // ReSharper disable once MemberCanBePrivate.Global
    public static Plugin Instance;

    [MethodImpl(MethodImplOptions.NoOptimization | MethodImplOptions.NoInlining)]
    public override void Load()
    {
        Instance = this;

        // Main player marker color config
        _mainPlayerColorConfig = Config.Bind(
            "Colors",
            "Main Player Color",
            "255,128,102,1",
            "Color for the main player marker (R,G,B in 0-255, A in 0-1)."
        );

        // Coop player marker color config
        _coopPlayerColorConfig = Config.Bind(
            "Colors",
            "Cooperator Color",
            "102,128,255,1",
            "Color for the coop player marker (R,G,B in 0-255, A in 0-1)."
        );

        // Initial parse
        UpdateColorsFromConfig();

        var modOptionsType = Type.GetType("SaS2ModOptions.SaS2ModOptions, amione.SaS2ModOptions");
        if (modOptionsType != null)
        {
            TryRegisterModOptions();
            Instance.Log.LogInfo("Successfully registered configs with SaS2ModOptions.");
        }
        else
        {
            Instance.Log.LogInfo("Mod Options not installed; config file only.");
        }

        // Setup file watcher to detect external changes to the config file
        var configFilePath = Config.ConfigFilePath;
        var configDirectory = Path.GetDirectoryName(configFilePath);
        var configFileName = Path.GetFileName(configFilePath);

        if (!string.IsNullOrEmpty(configDirectory))
        {
            _configWatcher = new FileSystemWatcher(configDirectory, configFileName)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
                EnableRaisingEvents = true
            };
            _configWatcher.Changed += OnConfigFileChanged;

            // Debounce timer to avoid multiple rapid events
            _debounceTimer = new Timer(1000) { AutoReset = false };
            _debounceTimer.Elapsed += (_, _) =>
            {
                // Reload the config file and update colors
                Config.Reload();
                UpdateColorsFromConfig();
            };
        }
        else
        {
            Log.LogWarning("Could not determine config file directory; file watching disabled.");
        }

        var harmony = new Harmony(PluginInfo.PluginGuid);
        harmony.PatchAll();

        Log.LogInfo($"{PluginInfo.PluginName} v{PluginInfo.PluginVersion} loaded.");
    }

    private void OnConfigFileChanged(object sender, FileSystemEventArgs e)
    {
        // Restart the debounce timer
        _debounceTimer?.Stop();
        _debounceTimer?.Start();
    }

    private void UpdateColorsFromConfig()
    {
        var oldMain = MainPlayerMarkerColor;
        var oldCoop = CoopPlayerMarkerColor;

        // Parse main player color (RGB 0-255, A 0-1)
        var mainParts = _mainPlayerColorConfig.Value.Split(',');
        if (mainParts.Length == 4 &&
            float.TryParse(mainParts[0], out var rMain) &&
            float.TryParse(mainParts[1], out var gMain) &&
            float.TryParse(mainParts[2], out var bMain) &&
            float.TryParse(mainParts[3], out var aMain))
        {
            // Convert RGB from 0-255 to 0-1
            MainPlayerMarkerColor = new Color(rMain / 255f, gMain / 255f, bMain / 255f, aMain);
            Log.LogInfo($"MainPlayerMarkerColor updated to: R={rMain} G={gMain} B={bMain} A={aMain}");
        }
        else
        {
            Log.LogWarning(
                $"Failed to parse MainPlayerMarkerColor config value '{_mainPlayerColorConfig.Value}'. Keeping previous color.");
        }

        // Parse coop player color
        var coopParts = _coopPlayerColorConfig.Value.Split(',');
        if (coopParts.Length == 4 &&
            float.TryParse(coopParts[0], out var rCoop) &&
            float.TryParse(coopParts[1], out var gCoop) &&
            float.TryParse(coopParts[2], out var bCoop) &&
            float.TryParse(coopParts[3], out var aCoop))
        {
            CoopPlayerMarkerColor = new Color(rCoop / 255f, gCoop / 255f, bCoop / 255f, aCoop);
            Log.LogInfo($"CoopPlayerMarkerColor updated to: R={rCoop} G={gCoop} B={bCoop} A={aCoop}");
        }
        else
        {
            Log.LogWarning(
                $"Failed to parse CoopPlayerMarkerColor config value '{_coopPlayerColorConfig.Value}'. Keeping previous color.");
        }

        if (!oldMain.Equals(MainPlayerMarkerColor) || !oldCoop.Equals(CoopPlayerMarkerColor))
            ColorsChanged?.Invoke();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void TryRegisterModOptions()
    {
        // ReSharper disable RedundantAssignment
        var order = 0;
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(_mainPlayerColorConfig, "Indicators", "Main Player (RGBA String)",
            order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(_coopPlayerColorConfig, "Indicators", "Cooperator (RGBA String)",
            order += 1);
        // ReSharper restore RedundantAssignment
    }

    public override bool Unload()
    {
        // Clean up file watcher and timer
        _configWatcher?.Dispose();
        _debounceTimer?.Dispose();
        return base.Unload();
    }
}