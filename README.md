# SkillsTracker

Track your skill XP in Valheim's status HUD. Open the **Skills** window in the inventory and check a skill to pin its icon and progress to the HUD. Uncheck it to remove it. Pins are saved with the character.

Use the four buttons at the top of the Skills window to choose what the HUD shows.

| Button | Options |
| --- | --- |
| XP earned / XP remaining | Progress already earned or still needed to reach the selected goal |
| Percentage / Absolute XP | Percent with two decimal places or XP out of the selected goal |
| Next level / Level 100 | XP for the current level or cumulative XP toward level 100 |
| Auto off / Auto on | Briefly show unpinned skills when they gain XP |

Automatic tracking is off by default. When enabled, each XP gain displays that skill for five seconds and refreshes its timer. Pinned skills stay visible and have no timer. Display settings are saved in the BepInEx configuration.

Install via a Thunderstore mod manager, or copy `plugins/SkillsTracker.dll` into your BepInEx `plugins` directory. SkillsTracker requires BepInExPack for Valheim. Each player who wants the HUD installs the mod on their client. Dedicated servers need no installation.

## Build locally

Set `VALHEIM_DIR` to the game directory and `BEPINEX_DIR` to your BepInEx profile directory. Run `make` to build and deploy the DLL or `make package` to build, test and create an importable ZIP in `dist/`.
