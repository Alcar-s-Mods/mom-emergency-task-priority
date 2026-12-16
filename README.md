# Emergency Task Priority for Mind Over Magic

**Adds Emergency (!!) to Task Priority: mark any task as an emergency so your mages drop everything to do it, without waking anyone who is asleep.**

Download: [GitHub Releases](../../releases) · [Nexus Mods](https://www.nexusmods.com/mindovermagic/mods/11)

> **Works with [Mod Menu](https://github.com/Alcar-s-Mods/mom-mod-menu):** change these settings in game, in the Mods tab of the Settings window.

## What it does

This mod is about **Task Priority**, the X to 5 bar on a selected task and the **Task Pri** tool, not the job type priorities in a mage's priorities menu. In the normal game only monster hunts can have the Emergency Task Priority, and an emergency wakes up every sleeping mage. There's no way to say "build this wall first" without also pulling half the school out of bed.

With Emergency Task Priority:

- **Any task can be an emergency.** Select a task (a wall to build, a chest to haul to, a crop to harvest) and pick **!!** on its priority bar, or paint several tasks at once with the **Task Pri** tool, which now has a **!!** slot.
- **Mages do emergencies first.** Every mage who is allowed to do that kind of work picks an emergency task before anything else.
- **Nobody is woken up.** Sleeping mages stay asleep. Mages still go to bed when their scheduled Sleep hours start, and a mage who is exhausted can still go to sleep.
- **Direct orders still work as before.** Orders you give a mage directly, the right-click Emergency order, job types you set to Emergency in a mage's priorities, and monster hunts keep the game's own rules and still get mages up.
- **A list in the sidebar.** The emergency tasks are listed on the left of the screen, grouped by task type. Each group opens and closes. It also tells you when a task can't be started yet: a wall **waiting for support** (the block under it isn't built yet), a wall that is **not supported** at all, or a task no mage can reach.
- **Emergencies end by themselves.** When an emergency task is finished, it goes back to the normal priority (3), so the finished wall's later repairs don't become emergencies too.

## How to use it

- **Make one task an emergency:** select it and click **!!** on its priority bar (to the right of 5).
- **Make several tasks emergencies:** open the **Task Pri** tool, choose **!!** and paint over the tasks. While the tool is open, emergency tasks show a red **!!**.
- **Go to an emergency task:** click it in the sidebar list. The camera moves there and selects it.
- **Take a task off emergency:** right-click it in the sidebar list (it goes to priority 5), or select it and pick another priority.
- **Open or close the list:** click the "Emergency tasks" title, or a task type's name.

<p>
  <img src="docs/images/task-pri-tool.png" alt="The Task Pri tool with its new !! slot" height="260">
  <img src="docs/images/task-pri-overlay.png" alt="Walls marked !! in red while the Task Pri tool is open" height="260">
  <img src="docs/images/sidebar-list.png" alt="The Emergency tasks list in the sidebar, grouped by task type" height="260">
</p>

![A selected wall with !! on its priority bar, being built](docs/images/selected-task-bar.png)

### When the game updates

Game updates can change how mages choose their work, so **Emergency Task Priority switches itself off on any game version it hasn't been tested on**. You'll see a short notice at the top of the screen saying so. The game then plays normally, just without the mod, until an updated version is released.

### Your saves

Nothing new is added to your save. The game already saves each task's priority, including **!!**. If you remove the mod, tasks still marked **!!** follow the game's own emergency rules, which wake sleeping mages. To avoid that, tick **Clear all emergencies now** (see Settings) with your save loaded before you remove the mod.

## How to install

**You need:**
- **Mind Over Magic** on Steam, version **v1.0.546** (shown in the game's log as `v1.0.546-1462-fnf-steam`).
- **BepInEx 5**, the free mod loader most Unity game mods use. Version 5.4.23.6 has been tested.

**Steps:**
<!-- shared:install-bepinex -->
1. **Find your game folder.** In Steam, right-click Mind Over Magic → *Manage* → *Browse local files*. The folder that opens is your game folder.
2. **Install BepInEx 5** (skip this if you already have it). Go to the [BepInEx releases page](https://github.com/BepInEx/BepInEx/releases), find the latest **5.4.x** release (not 6), and download the file ending in **win_x64.zip**. Unzip everything into your game folder, so that `winhttp.dll` and a `BepInEx` folder sit next to `mindovermagic.exe`.
3. **Start the game once**, wait for the main menu, then quit. This lets BepInEx set itself up.
<!-- /shared:install-bepinex -->

4. **Install Emergency Task Priority.** Download `EmergencyTaskPriority-<version>.zip` from the [Releases](../../releases) page and unzip it into your game folder. It puts the mod at `BepInEx\plugins\EmergencyTaskPriority\EmergencyTaskPriority.dll`.
5. **Play!** The mod is on as soon as you start the game.

**To uninstall:** first load your save and tick **Clear all emergencies now**, then quit and delete the folder `<game folder>\BepInEx\plugins\EmergencyTaskPriority`. If you won't use the mod again, you can also delete `com.alcar.mom.emergencytaskpriority.cfg` from `<game folder>\BepInEx\config`. To remove BepInEx as well, delete `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`, `changelog.txt` and the `BepInEx` folder from the game folder.

## Settings

Everything works out of the box. These are the settings and what they do (all are on unless noted):

**General**
- **Enable Emergency Task Priority**: turn off to disable the whole mod. The **!!** button then only appears on monster hunts again, and tasks already marked **!!** follow the game's own emergency rules, which wake sleeping mages.
- **Clear all emergencies now** (a button): tick it with a save loaded to set every task you marked **!!** back to priority 5. Monster hunts are left alone. It unticks itself when it's done.
- **End the emergency when the task is done**: a finished emergency task goes back to priority 3.

**Rest**
- **Emergencies wait out Sleep hours**: emergency tasks don't keep mages up during their scheduled Sleep hours. Mages go to bed as usual, and one already on an emergency task stops when Sleep starts. A sleeping mage is never woken for an emergency task, whatever this is set to.
- **Exhausted mages may sleep**: a mage whose rest is critically low goes to sleep even if emergency tasks are waiting.

**Sidebar**
- **Show emergency tasks in the sidebar**: shows the list of emergency tasks on the left of the screen.

**Advanced** (hidden unless you show advanced settings)
- **Run on untested game versions** (off): after a game update, Emergency Task Priority switches itself off until it has been updated. Turn on to run it anyway, at your own risk. Takes effect after a restart.

**How to change them:**
- **With [Mod Menu](https://github.com/Alcar-s-Mods/mom-mod-menu) installed** (recommended): open the game's Settings window (from the main menu or the pause menu) and go to the Mods tab. Emergency Task Priority is listed there with these same names, and changes apply right away.
- **Without it:** close the game and open `<game folder>\BepInEx\config\com.alcar.mom.emergencytaskpriority.cfg` in Notepad (it appears after you've started the game once with the mod). Set a setting to `true` for on or `false` for off, save the file and start the game.

## FAQ

**Will it break my save?**
No. The mod adds nothing to your save; the game saves the **!!** priority itself. See "Your saves" above for removing the mod.

**Why isn't anyone building my emergency wall?**
Look at the sidebar list. A wall **waiting for support** can't be built until the block under it is built; a wall that is **not supported** has nothing under it at all. Mages may still bring the materials first. A task marked **unreachable** has no path a mage can walk.

**Why did a mage go to bed instead of finishing the emergency?**
Emergencies wait out scheduled Sleep hours, and exhausted mages may sleep. Turn off **Emergencies wait out Sleep hours** or **Exhausted mages may sleep** if you'd rather keep them working. Sleeping mages are never woken for an emergency task.

**Does it work with Schedule Fix?**
Yes. Schedule Fix keeps mages home during their Sleep, Eating and Recreation hours but lets emergencies through; Emergency Task Priority then keeps your **!!** tasks from waking sleeping mages.

<!-- shared:reporting-a-bug -->
## Reporting a bug

Found a problem? Please let me know, either on the [Issues](../../issues) page here on GitHub or in the Bugs tab of the mod's Nexus Mods page. Include:

- your game version and your Emergency Task Priority version,
- what happened, and what you expected to happen,
- the file `<game folder>\BepInEx\LogOutput.log` from the session where it happened (drag it into the issue or attach it to your post).
<!-- /shared:reporting-a-bug -->

## Notes for modders

The source is in [`src/EmergencyTaskPriority`](src/EmergencyTaskPriority). It's a BepInEx 5 plugin using Harmony; patches live under `Patches/`. To build it you need the .NET SDK and the game with BepInEx installed:

```
dotnet build src/EmergencyTaskPriority -c Release -p:GameDir="<path to your game folder>"
```

- **Plugin GUID:** `com.alcar.mom.emergencytaskpriority`. The config file is `BepInEx\config\com.alcar.mom.emergencytaskpriority.cfg`; its section and key names are stable.
- **The emergency level** is the game's own `PriorityComponent.EmergencyPriority` (6). The mod only lets the player choose it on any task and changes who takes those tasks; nothing new is stored.
- **Who takes an emergency task:** a postfix on `BaseErrandComponent.BaseIsAvailable` makes a "!!" task unavailable to a resting mage, and a transpiler on the errand ranking (`ErrandUtils.EnumerateSortedErrands_Internal`) keeps it from outranking sleep for that mage. Player orders, `BaseErrandComponent.Emergency`, job-type Emergency and monster hunts are left alone.
- **The sidebar list** sits above the game's alerts in `HUDPanel_Feed`. It only updates when a task's priority changes to or from "!!", or at most every 2 seconds while the game runs, never while it is paused.
- **Settings menus:** each setting has a `.cfg` text and a menu tooltip (`ConfigurationManagerAttributes.Description`), following the BepInEx ConfigurationManager convention. Mod Menu and ConfigurationManager both read these.

<!-- shared:ai-disclosure -->
## AI disclosure

I have coding experience, and I use AI (Anthropic's Claude) extensively when creating my mods. All of the code is ultimately reviewed by me and tested extensively in game before I release it to the public.

— Alcar
<!-- /shared:ai-disclosure -->

<!-- shared:other-mods -->
## Other mods by Alcar

All of my Mind Over Magic mods work together and are designed to be changed in game through Mod Menu.

- **[Storage Manager](https://github.com/Alcar-s-Mods/mom-storage-manager)** ([Nexus Mods](https://www.nexusmods.com/mindovermagic/mods/10)): name your chests, see which are full or overallocated, and manage every chest and item from one Storage window.
- **[Schedule Fix](https://github.com/Alcar-s-Mods/mom-schedule-fix)** ([Nexus Mods](https://www.nexusmods.com/mindovermagic/mods/9)): mages stay close to home during their Sleep, Eating and Recreation blocks instead of running off to do chores.
- **[Mod Menu](https://github.com/Alcar-s-Mods/mom-mod-menu)** ([Nexus Mods](https://www.nexusmods.com/mindovermagic/mods/8)): change any mod's settings in game, from a new Mods tab in the game's Settings window.
<!-- /shared:other-mods -->

<!-- shared:credits-license -->
## Credits and license

Made by **Alcar**. Emergency Task Priority is released under the MIT license; see [LICENSE](LICENSE).

This is an unofficial fan mod. It is not made, endorsed or supported by Sparkypants or Klei, and is not affiliated with them. Mind Over Magic belongs to its owners. This repository contains no game files.
<!-- /shared:credits-license -->
