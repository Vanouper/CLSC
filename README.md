# CLSC - Curl-Line-Skip Challenge Mod for ADOFAI
A New Game+ for ADOFAI that requires four keys... and in a strict order!


## Disclaimers

* **Unofficial Modification:** CLSC is an unofficial third-party mod and is not affiliated with, endorsed, or warranted by 7th Beat Games. 7th Beat Games is not responsible for any issues encountered while using this mod.
* **Updates:** Using mods and mod loaders (such as Unity Mod Manager) may cause crashes or impact the game's stability. **If *A Dance of Fire and Ice* receives an official update, please uninstall/delete Unity Mod Manager** until your mods are confirmed compatible.
* **PC Only:** This mod is designed strictly for the PC version of ADOFAI via Unity Mod Manager and does not support mobile platforms.
* **Log Flagging:** When active, this mod logs a `"This game is modded"` notice to `player.log` to distinguish modded sessions from vanilla gameplay.

## What Is CLSC?

* **CLSC** is a **New Game+ challenge mode** for *A Dance of Fire and Ice* that modifies how **charts** (or worlds/levels) are won. CLSC challenges **hand coordination and finger independence** by restricting inputs to the **`D`, `F`, `J`, and `K`** keys, and requires cycling through each key once from a list of six different orders on each beat... rewarding clean 0%-100% clears with custom **Green Lanterns and Crystals!**
* In standard ADOFAI, you can hit each tile with one finger, two fingers, 16-key raking, or whichever keys feel easiest. **CLSC** removes this freedom and enforces ordered four-key play:

* **DFJK Layout:** During active play, every other key and mouse button is ignored (`Esc` still pauses freely, and menus are untouched).
* **Freedom For Any Listed Pattern:** Mathematically, there are `4! = 24` permutations of 4 keys, which collapse into **6 distinct cycles.** CLSC includes all 6 natively, meaning you never need to rebind or shuffle `DFJK`, and you can strategize which pattern best fits a level:
1. **Curl:** `D → F → K → J`
2. **Line:** `D → F → J → K`
3. **Anti-Line:** `D → K → J → F`
4. **Anti-Curl:** `D → J → K → F`
5. **Skip:** `D → J → F → K`
6. **Anti-Skip:** `D → K → F → J`
* When CLSC is active (outside of the CLSC Practice Mode), checkpoints are disabled, and a single out-of-order key press makes the planets go boom, with custom death feedback telling you which key was expected vs. pressed.

## Settings + Green Lanterns
### Green Lanterns & Crystals (New Game+ Progression)
Beating any Official World, Bonus Island, or Workshop level from **0% to 100%** with CLSC enabled (and Practice Mode disabled) awards a **Green Lantern** (or **Green Crystal** on bonus islands):
* Lights up across **Official World Portals**, **Bonus Island Crystals**, **Results Endscreens**, **Pause Menu Chains**, and **Workshop Level Browser**.
* Independent of the Blue, Yellow, and Red lanterns
### Mod Menu (`Ctrl + F10`) & Quick Keys
*(Note: All gameplay settings and quick keys are **locked once you enter a level** to prevent mid-run switching. Exit the level to change settings.)*
* **`F7`** - Toggle **CLSC Enabled** ON/OFF
* **`F8`** - Toggle **Practice Mode** ON/OFF (prevents deaths on wrong key presses, re-enables checkpoints, and lets you press **`Q`** at any time to reset the cycle step back to `D` without registering as a hit; clears in Practice Mode do not award Green Lanterns)
* **`F9`** - Cycle through the **6 Finger Patterns**
* **Revoke Green Lantern** - Resets the Green Lantern/Crystal for the current world or custom level
* **Wipe All CLSC Progress** — Permanently erases all saved CLSC progress. Requires entering a **randomized 4-digit PIN** to prevent accidental wipes.

## Why This Exists
### The Story Behind CLSC
CLSC originally started as an **AutoHotkey `.ahk` script** built to help me practice four-key rolling without sneaking in two-key. Over time, the script evolved into a C# Harmony mod integrated via the Unity Mod Manager, turning a personal practice script into a full New Game+ mod.
### When & Why Should You Play It?
* **You've already beaten the main worlds / Speed Trials** and want a fresh reason to replay easier levels.
* **You want to train 4-key rolling** and evolve from using two keys.
* **You love collectibles** and love being able to earn more in the main game.

## Installation (when I release it)

1. Install [Unity Mod Manager (UMM)](https://www.nexusmods.com/site/mods/21) and attach it to *A Dance of Fire and Ice.*
2. Download the latest `CLSC.zip` from the **[Releases](../../releases)** page.
3. Drop `CLSC.zip` into UMM's **Mods** tab (or extract the `CLSC` folder into `ADOFAI/Mods/CLSC/`).
4. Launch the game (if the mod menu doesn't automatically open, press `Ctrl + F10`.

## Compatibility & Fair Play
* **No DLC Required:** Works with or without the *Neo Cosmos* DLC installed and includes no extra game assets.
* **Mod Compatibility:** Uses Harmony patching and restores the full vanilla game when disabled.
* **Anti-Cheese:** Locks any non-`DFJK` inputs during play and disables mid-level setting changes.
