# AniWiki Exact

**LumenTale: Memories of Trey · 0.2.0 beta · Windows x64 · English**

What does “Through Item” mean for Lampecko? Open the Evolution Chart in AniWiki and the arrow reads **Level 25 + Lampalite**. AniWiki Exact reads the requirements from the game's evolution data and puts them on the existing arrows. Hidden portraits stay hidden.

![Lampecko requires level 25 and Lampalite. Its next form is still hidden.](images/lampecko.png)

## Install

1. Close the game. Use **BepInEx 6 for Unity IL2CPP, Windows x64**. If you have just installed BepInEx, start the game once, wait for the main menu and close it.
2. Download **AniWikiExact_v0.2.0.zip** from [Releases](../../releases). The automatic source code downloads do not contain the plugin.
3. Merge the archive's `BepInEx` folder into the folder containing `LumenTale Memories of Trey.exe`. Check that you have one copy of `BepInEx/plugins/AniWikiExact/AniWikiExact.dll`.
4. Play in English. Open a known Animon's description in AniWiki and scroll to **Evolution Chart**.

No hotkey or separate mod manager is required. To uninstall, close the game and remove only `AniWikiExact.dll`. Your saves need no conversion.

## Examples seen in the game

| Chart | What the arrows show |
| --- | --- |
| [Almyuna](images/almyuna.png) | Level 28 + Night |
| [Lampecko](images/lampecko.png) | Level 25 + Lampalite |
| [Owaxle](images/owaxle.png) | Level 20 on the first arrow, Level 30 + Candleshroom on the second |
| [Puffella](images/puffella.png) | Felicis Trait 20 uses |
| [Rushog, Felicis form](images/rushog.png) | Level 36 in Suvius Peak or Area 12 |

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

An independent fan mod by JamGoLtroN. The code and documentation were created with generative AI. Screenshots are from in-game tests.
