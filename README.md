# AniWiki Exact

See the exact evolution requirements on the arrows in **LumenTale: Memories of Trey**. The mod reads the game's data and leaves hidden portraits and locked information alone.

**[Download v0.2.0 beta](https://github.com/JamGoLtroN/AniWiki-Exact/releases/download/v0.2.0/AniWikiExact_v0.2.0.zip)** · [Release notes](https://github.com/JamGoLtroN/AniWiki-Exact/releases/tag/v0.2.0) · Windows x64 · BepInEx 6 IL2CPP · English

![Lampecko goes from “Through Item” to “Level 25 + Lampalite”. Almyuna goes from “By Level +” to “Level 28 + Night”. Both evolved forms remain hidden.](images/before-after.gif)

The top row shows the original hint, photographed in-game. The bottom row shows the same arrow with AniWiki Exact. **Still comparisons** · [Lampecko](images/compare-lampecko.png) · [Almyuna](images/compare-almyuna.png)

## Install

1. Close the game. Use **BepInEx 6 for Unity IL2CPP, Windows x64**. If you have just installed BepInEx, start the game once, wait for the main menu and close it.
2. Download **AniWikiExact_v0.2.0.zip** from [Releases](../../releases). The automatic source code downloads do not contain the plugin.
3. Merge the archive's `BepInEx` folder into the folder containing `LumenTale Memories of Trey.exe`. Check that you have one copy of `BepInEx/plugins/AniWikiExact/AniWikiExact.dll`.
4. Play in English. Open a known Animon's description in AniWiki and scroll to **Evolution Chart**.

No hotkey or separate mod manager is required. To uninstall, close the game and remove only `AniWikiExact.dll`. Your saves need no conversion.

## In-game screenshots

[![Owaxle's chart shows a separate condition for each step](images/owaxle.png)](images/owaxle.png) | [![Puffella needs 20 uses of the Felicis Trait](images/puffella.png)](images/puffella.png) | [![Rushog can evolve at level 36 in either of two locations](images/rushog.png)](images/rushog.png)
:--- | :--- | :---
**Owaxle** · Level 20, then level 30 + Candleshroom | **Puffella** · 20 uses of the Felicis Trait | **Rushog (Felicis)** · Level 36 in Suvius Peak or Area 12

Full charts for [Lampecko](images/lampecko.png) and [Almyuna](images/almyuna.png) are also available.

Where supported, extra details such as an item count or progress appear only when exactly one active party member matches the form before that arrow. Reopen the entry after changing your party. The plugin never searches Anispace or shows a “Your Level” line.

## Beta coverage

On game build **1.0.0.4.1312**, 55 of 68 forms with evolution data used only rule types recognized by this beta. This counts rule types, not individually verified charts. Closed entries, incomplete data, unknown alternatives and unsupported captions retain the original text. Evolution mechanics, unlocks and save files are unchanged.

- The custom methods for Toypette, Kinedge, Minube, Pinchop, Quidvil and Chagma still show the game's original hints.
- Chompuff's catch condition and Cimitrick's defeat and fusion conditions have only been tested in a simulated interface.
- Other languages and other game builds are unverified. This version matches English labels.

Tested with BepInEx 6.0.0-be.794 for IL2CPP. The plugin does not include BepInEx, game assemblies or a screenshot utility. Optional diagnostics run with a separate testing helper.

## Build and test

Use the .NET 6 SDK. Set `LUMENTALE_DIR` to your own initialized game folder containing `BepInEx/core` and `BepInEx/interop`. From the repository root in PowerShell, run

```powershell
$env:LUMENTALE_DIR = 'D:\SteamLibrary\steamapps\common\LumenTale Memories of Trey'
dotnet build src/AniWikiExact.csproj -c Release
dotnet run --project tests/Offline.csproj -c Release
```

The plugin is written to `src/bin/Release/AniWikiExact.dll`. The offline suite uses a simulated game UI with Harmony patches. No game files are distributed here.

## Reporting an issue

Include the game and plugin versions, language, Animon, form and a cropped image of the arrow. Mention if it happens after a party change. Please omit saves, account information and full log files.

An independent fan mod by JamGoLtroN. Generative AI helped create the code, documentation and comparison layout. All game views come from in-game tests.
