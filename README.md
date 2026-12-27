# DebugMod for Silksong

HK-Speedrunning's primary practice tool, with fully-featured savestates, cheats, and many more features. 
Based on [Hollow Knight's DebugMod](https://github.com/TheMulhima/HollowKnight.DebugMod/), with an all-new intuitive UI & further improvements to savestates.

Press `F2` to reveal the UI, or `Ctrl+P` to open the Command Palette.

> If your game is in another language, DebugMod may localize to that language: to force a different UI language, go to `Settings > I18N` & set the Language Override settings appropriately.

For any questions or bug reports, please join the [Modding Discord](https://discord.gg/F6Y5TeFQ8j) or [Speedrunning Discord](https://discord.gg/3JtHPsBjHD).

---
- [DebugMod for Silksong](#debugmod-for-silksong)
  - [Features](#features)
  - [Installation](#installation)
    - [Manual Installation](#manual-installation)
  - [Credits](#credits)
---

## Features
This is a _non-exhaustive_ list!

- All-new modernized UI to use all the mod's features in-game, without obscuring gameplay.
- A searchable command palette, **including the option to warp to any transition in the game**.
- All functions are bindable to hotkeys via the in-game UI, as well as usable via the mouse.
    - Toggleable cursor visibility during gameplay, to allow using the mouse unpaused.
- View debug information in the overlay.
- ### Savestates:
  - Set & load complete savestates, reverting all changes to Hornet's inventory, wish & journal progress, world state & much more.
  - Automatically load savestate on death for instant retries. In the arena of a fight, the fight restarts instead.
  - Store savestates to file, and use downloaded savestate packs to practice easily.
    - Many savestate packs for common speedrun categories are available in the [Silksong Speedrunning Megathread](https://silksong-megathread.fyi/)
  - **_Warning: Loading savestates will overwrite your savefile with no undo option!_**
- ### Fights:
  - Pick a boss from a list to be taken straight to its arena with the fight ready to start, using the loadout you had before the first fight.
  - Some bosses are in the list twice, the second time in their void form from act 3.
  - The hardest arenas without a boss have a list of their own, such as the High Halls and the Coral Tower, as a whole or one chamber at a time.
  - Skip the waves of enemies that come before some bosses, or include them to play the fight as in the real game.
  - The fight restarts by itself after you win or lose it, and you can also restart it at any time.
  - With `Menu After Fights` turned on, a menu lets you restart, pick another boss or arena, or return instead, also with a controller.
  - Every start and restart begins with the state from before the first fight, so everything you change in between is gone, including your loadout.
  - However many fights you pick in a row, returning once brings back the state from before the first one.
  - Achievements can't be unlocked and kills don't count for the Hunter's Journal from the start of the first fight until you return.
  - The exits of the room stay closed during a fight. Use `Return from Fight` to leave.
  - **_Warning: Quitting, resting at a bench or dying outside of the arena before you return, as well as winning certain fights, writes the fight's state to your savefile, including the changed act & Steel Soul being turned off! To restore it, use `Return from Fight`, then save at a bench or quit through the menu. Once you have quit during a fight, it is too late for that._**
- ### Gameplay:
  - Infinite health/silk, Invincibility, noclip & others.
  - Change & freeze timescale, advance frame-by-frame.
  - Built-in hitbox visualiser, color coded by hitbox type.
  - Preview where the cocoon will spawn when the player dies.
  - Damage or kill Hornet.
  - Set & warp to the last hazard respawn.
  - Zoom the camera in & out.
  - Visual changes like hiding Hornet, the HUD, disabling the lighting around her & more.
  - Toggle Act 3 world state (takes effect on next scene load).
  - Block changes to scene data (rosary strings, breakable walls etc) & reset scene data to default.
- ### Items:
  - Give/remove player skills.
  - Set player health, silk, masks, spools, needle damage.
  - Give unlimited tools, rosaries & shell shards.
  - Refill tools & allow infinite tool uses.
  - Unlock all tools, crests, Hunter crest upgrades & crest slots.
- ### Enemies:
  - View all enemy health.
  - Delete, clone, or give any enemy 9999 HP.
  - Add HP bars above enemies.
  - Kill all enemies.

If you think DebugMod is missing a feature, or an existing feature is buggy or incomplete, feel free to make an issue or contact us in either the [Modding Discord](https://discord.gg/F6Y5TeFQ8j) (see `#debug-mod`) or [Speedrunning Discord](https://discord.gg/3JtHPsBjHD).

## Installation

DebugMod is distributed on [Thunderstore](https://thunderstore.io/c/hollow-knight-silksong/p/hk_speedrunning/DebugMod/) so any compatible installer can install it.
We recommend [Cogfly](https://ambershadow.dev/cogfly/download), where you can search for DebugMod and install it directly to a profile & launch.

Other compatible installers include [Gale](https://github.com/Kesomannen/gale/releases/latest), [r2modman](https://github.com/ebkr/r2modmanPlus/releases/latest) & [Thunderstore](https://get.thunderstore.io) (Overwolf).

### Manual Installation 

We do not recommend manually installing DebugMod; [Cogfly](https://ambershadow.dev/cogfly/download) supports all operating systems & will automatically install all required & recommended dependencies, as well as keep you up-to-date with new fixes & features.

1) Download BepInEx from here: https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/BepInExPack_Silksong/
1) Right click Silksong in Steam -> Properties -> Installed Files -> Browse...
1) Copy the contents of the BepInEx zip into this folder (overwrite files if asked)
1) Open and close the game once so BepInEx can generate its initial files
1) Download `hk_speedrunning-DebugMod-x.x.x.zip` from here: https://github.com/hk-speedrunning/Silksong.DebugMod/releases/latest
1) Open the download and copy **all** files & folders in `plugins` to `BepInEx/plugins/hk_speedrunning-DebugMod` (create this folder if it does not exist, and overwrite files if asked)

***DebugMod will not launch without also installing [Modlist](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/Modlist/),*** and we also recommend you install [I18N](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/I18N/) for translations & [ModMenu](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/ModMenu/) to configure additional settings in-game. All these mods are actively maintained by the Silksong Modding community.

> This mod should not affect saves negatively, but it is a good idea to back them up anyway. Saves are located at `%USERPROFILE%/AppData/LocalLow/Team Cherry/Hollow Knight Silksong`.

## Credits

- Initial Port, Core development & UI Overhaul - spacemonkeyy
- Maintenance, review & minor fixes - Jamie
- Command Palette & many other features - Jakob Hellermann
- Additional fixes & assets - Flib, cometcake575, Freya Holmér, Foxyrobo, enadormi
- Translation credits:
  - Chinese: DUUScarlet & yuniBiscuit

### Hollow Knight DebugMod
This project wouldn't be possible without the work of dozens of people before us. While some contributions may have been rewritten or obsoleted, HKSRC owes its practice tooling over many years to the contributions of the following:
- "Old" DebugMod - Serena, 56, The Embraced One, KDT, DemoJameson, Cerpintext
- 1.5.78 DebugMod port & maintenance - Mulhima
- Additional features - Magnetic Pizza, jhearom, pseudorandomhk, Flib, flukebull, SFGrenade
