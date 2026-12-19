# SaS2IndicatorsColorChanger

Makes the player indicator and salt drop in Salt and Sacrifice configurable, configurable in-game using [Mod Options](https://www.nexusmods.com/saltandsacrifice/mods/40)

## For other mods

Reference the DLL, add `[BepInDependency("amione.SaS2IndicatorsColorChanger")]` and read the colors:

    var main = SaS2IndicatorsColorChanger.Plugin.MainPlayerMarkerColor;
    var coop = SaS2IndicatorsColorChanger.Plugin.CoopPlayerMarkerColor;
    SaS2IndicatorsColorChanger.Plugin.ColorsChanged += OnColorsChanged;

`ColorsChanged` can run on a background thread when the config file was edited.

Made with https://github.com/xamionex/SaltAndSacrificeBepInExTemplate
