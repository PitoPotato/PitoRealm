# PitoRealm

<img src="docs/images/logo.png" width="112" alt="PitoRealm logo: a yellow pixel flame on a dark blue background">

PitoRealm is a desktop app that combines studying with building a pixel city. Record study time to earn coins, then use them to buy land, construct buildings, and grow a city along the desktop near the taskbar.

Get the current stable build from [GitHub Releases](https://github.com/PitoPotato/PitoRealm/releases/latest). For the first multiplatform builds, see the [1.8.0 preview](https://github.com/PitoPotato/PitoRealm/releases/tag/v1.8.0-preview.1).

## Highlights

- **A living home page:** start a focus session, see today’s progress and streak, and jump to city issues or your next era goal.
- **Study your way:** use a countdown or stopwatch, assign and switch subjects during a session, configure breaks, and review your history and progress.
- **A city that grows with you:** spend copper, silver, and gold on land, buildings, residents, vehicles, and supplies across seven eras.
- **At a glance:** see animated residents and buildings on the desktop strip, with visual cues for incidents, low food, and power outages.
- **Everyday tools:** use the Mini Timer, optional global shortcuts, daily backups, and configurable startup and focus guard settings.

## Install

1. On Windows, download the ZIP for your processor from [GitHub Releases](https://github.com/PitoPotato/PitoRealm/releases/latest).
2. Extract the entire ZIP to a permanent folder and open `PitoRealm.Desktop.exe`. The Windows packages include the .NET Runtime.
3. Click **MINI** on the street strip to open the compact timer. The PitoRealm system tray icon’s context menu also offers **Mini study timer** and **Open study dashboard**.

To open Mini Timer as soon as the application starts, run `PitoRealm.Desktop.exe --mini-timer`. To start PitoRealm when you sign in, enable **Settings → Daily use → Start with Windows**. Alternatively, create a shortcut to the EXE in `shell:startup` and add `--background` to its **Target**.

The default database is `%LOCALAPPDATA%\PitoRealm\city.db`. Before updating, exit PitoRealm from the system tray and back up your save. Version 1.6.0 uses city data v7. On first launch, it calculates fuel and electricity consumption under the old rules up to the update, then preserves the remaining value in packs. Food consumption starts at the update; cities with residents receive one free pack. Public vehicles remain under the old system, and the personal garage starts empty. To return to an older release, restore a backup made before opening the save with the new version. Use **Switch city** to try a demo with a separate save.

### Desktop downloads

Choose the archive for your system from [GitHub Releases](https://github.com/PitoPotato/PitoRealm/releases). The table covers the multiplatform packages. Each download includes the .NET runtime.

| System | Archive suffix | Launch |
| --- | --- | --- |
| Windows 10/11, Intel or AMD 64-bit | `win-x64.zip` | Extract and run `PitoRealm.Desktop.exe` |
| Windows 11, ARM64 | `win-arm64.zip` | Extract and run `PitoRealm.Desktop.exe` |
| macOS 14+, Apple Silicon | `osx-arm64.zip` | Extract and move `PitoRealm.app` to Applications |
| macOS 14+, Intel | `osx-x64.zip` | Extract and move `PitoRealm.app` to Applications |
| Linux, Intel or AMD 64-bit | `linux-x64.tar.gz` | Extract and run `./PitoRealm` inside the extracted folder |
| Linux, ARM64 | `linux-arm64.tar.gz` | Extract and run `./PitoRealm` inside the extracted folder |

Stable macOS packages are signed with Developer ID and carry a stapled Apple notarization ticket. The earlier 1.8.0 preview uses an ad hoc signature. Use `SHA256SUMS.txt` on the release page to check your download. Linux packages are tested on Ubuntu 24.04 and require a glibc-based system, X11 or XWayland, and [desktop graphics libraries](https://docs.avaloniaui.net/docs/supported-platforms#desktop-linux).

The macOS and Linux apps include the animated street in the app window, city management, countdown and stopwatch, breaks, Mini Timer, planning, history, progress and manual backups. The Windows app also has the wallpaper layer, Focus Guard, idle detection, global shortcuts, startup integration, native break alerts and automatic backups.

To move a city between systems, finish the active session, export a backup or close the old app before copying its database, then open the copy with `--db <path>`. Use **Settings → City save** on macOS or Linux to locate the current save or export a backup. From a terminal, use `--demo` or `--demo-large` to try a separate demo city.

## Street rhythm

Residents can greet each other, chat with icons in white speech bubbles, share apples, or walk together. When alone, they may daydream or hum. These interactions pause during city incidents.

Each era has its own animations on intact, operating buildings, from smoke, flags, and waterwheels to elevators and flying craft. The street strip respects the Windows animation setting. These visual effects do not consume game resources.

## Screenshots

The 1.7.0 Windows interface, shown with a separate demonstration city.

**Home** brings together a live city view, timer presets, streak, and alerts.

![Home page showing a city panorama, focus timer, and city alerts](docs/images/home.jpg)

**Study** contains the timer, planning, progress, and history pages.

![Study timer with duration presets and break settings](docs/images/study-dashboard.jpg)

**City** lets you manage plots, buildings, residents, services, and eras.

![City management screen showing Modern-era buildings and plots](docs/images/city-panel.jpg)

## Run the core

The simulation core uses SQLite and has a JSON bridge. `WorldRules.cs` contains the current era, buildings, charges, and events. `Rules.cs` and [legacy system specification](<reports/Hệ thống vận hành PitoRealm.md>) describe four-zone mode to support legacy saves and applications.

Requires .NET 10 SDK. With the SDK on the PATH, run the following commands from the root directory.

```powershell
dotnet build PitoRealm.slnx
dotnet run --project tests/PitoRealm.Scenarios
dotnet run --project tests/PitoRealm.Desktop.Scenarios
dotnet run --project tests/PitoRealm.E2E
dotnet run --project src/PitoRealm.Host -- catalog
dotnet run --project src/PitoRealm.Host -- snapshot
```

### Test

- `tests/PitoRealm.Scenarios` tests the simulation core, currency, study features, and incidents.
- `tests/PitoRealm.Desktop.Scenarios` builds WPF panels and the street strip in memory, then compares the `--preview` image pixel by pixel with `tests/PitoRealm.Desktop.Scenarios/Baselines/preview-sheet.png`. After intentional art changes, rerun with `-- --update-baselines` and commit the baseline. On mismatch, the test writes `preview-actual.png` and `preview-diff.png` to the directory passed as the first argument; differing pixels are pink.
- `tests/PitoRealm.E2E` opens the real `PitoRealm.Desktop.exe --test` and uses UI Automation (FlaUI) to reopen the panel, start and end a drill, save a study session, and verify it in the save. It uses a temporary `PITOREALM_HOME`, so it can run alongside the player’s city without changing it. On failure, screenshots are saved to the supplied directory.
- Set `PITOREALM_HOME` to move all default save files, including demos, to another directory.
- GitHub Actions (`.github/workflows/ci.yml`) builds and runs all three suites on `windows-latest` for pull requests and pushes to `main`. Screenshots and image diffs are uploaded as artifacts on failure.

On a development machine using PitoRealm’s local SDK, replace `dotnet` with `& (Join-Path $env:LOCALAPPDATA 'PitoRealm/dotnet/dotnet.exe')`. Use `--db <path>` for a different save; the default is `%LOCALAPPDATA%\PitoRealm\city.db`. Use `--seed pito-demo` to set the seed for a new city. Only one process can own a save at a time; close the old process before opening that save elsewhere.

The portable desktop can be launched from its own project on macOS or Linux.

```sh
dotnet run --project src/PitoRealm.Portable
dotnet run --project src/PitoRealm.Portable -- --demo
```

The Desktop packages workflow builds, archives and smoke-tests each architecture on a native runner. To package locally on the target architecture, use PowerShell 7 and run `./tools/release/Package-Desktop.ps1 -Runtime <rid> -OutputDirectory artifacts`. Use the runtime identifier from the archive table without its extension.

### Prepare a stable release

Run the **Desktop packages** workflow on `main` with `notarize_macos` enabled. The `macos-release` GitHub environment uses five secrets.

| Environment secret | Value |
| --- | --- |
| `MACOS_CERTIFICATE_BASE64` | Base64 of the Developer ID Application `.p12` containing its private key |
| `MACOS_CERTIFICATE_PASSWORD` | Password used to export that `.p12` |
| `MACOS_NOTARY_KEY` | Text of the App Store Connect **Team** API key `.p8` |
| `MACOS_NOTARY_KEY_ID` | App Store Connect Key ID |
| `MACOS_NOTARY_ISSUER_ID` | App Store Connect Issuer ID |

The signing jobs notarize and staple each architecture, then run Gatekeeper and launch the extracted app. Publish the six archives and `SHA256SUMS.txt` from the successful `PitoRealm-stable-release` artifact. Create the release tag at the commit that produced that artifact.

## Windows desktop application

`src/PitoRealm.Desktop` is a WPF application for Windows 10 and 11. The interface is in English. Click **City**, **Study**, or a plot on the strip to open the PitoRealm window. Use the sidebar to switch between **Home**, **City**, and **Study**. Press **Esc** or **×** to hide the window. The **SET** button on the strip and **Settings** in the system tray open display and timer settings. Display preferences are saved in `desktop.json` beside the save.

```powershell
dotnet run --project src/PitoRealm.Desktop
dotnet run --project src/PitoRealm.Desktop -- --demo
dotnet run --project src/PitoRealm.Desktop -- --demo-large
dotnet run --project src/PitoRealm.Desktop -- --test
dotnet run --project src/PitoRealm.Desktop -- --db 'C:\path\thu.db' --seed pito-demo --background
dotnet run --project src/PitoRealm.Desktop -- --preview 'C:\path\preview.png'
```

| Parameter | Effects |
|---|---|
| `--db <path>` | Save file; defaults to the core’s path |
| `--demo` | Opening the Primitive village has enough buildings to try to get to Stone Age. Saved at `%LOCALAPPDATA%\PitoRealm\demo-eras\city.db` |
| `--demo-large` | Open a Modern city with buildings from previous eras and qualify to try the Future. Saved at `%LOCALAPPDATA%\PitoRealm\demo-large-eras\city.db` |
| `--test` | Open Test city with event call and rewind buttons. Saved at `%LOCALAPPDATA%\PitoRealm\test-eras\city.db` |
| `--seed <value>` | Seed for a new city |
| `--background` | Starts with strip and tray icon. Select a land plot directly or press **City** to open the table |
| `--mini-timer` | Open Mini Timer on startup |
| `--preview <image.png>` | Export all buildings in their various states, era backgrounds, and sample street strips on light and dark backgrounds, then exit without touching the save |

Use **Switch city** in the system tray icon's right-click menu to switch between cities. Each city records progress in its own save file.

In the demo’s **Incidents** section, choose a raid or riot level and click **Run drill**. A drill runs on an in-memory copy with a 6-second warning. Each 10 minutes of a real incident takes one second, producing the same outcome. A heavy raid drill lasts 96 seconds. Click **End drill** to return to the saved city.

In the **Test** city, use **Incidents** to trigger armed robberies, sieges, runaway steam cars, drones, flying saucers, or power-outage riots. Skip the warning, advance to the outcome, or end the drill to revert it. Fast-forward controls affect only the drill copy.

When running the built exe using the local SDK instead of via `dotnet run`, set `$env:DOTNET_ROOT = Join-Path $env:LOCALAPPDATA 'PitoRealm/dotnet'` first. If this variable is missing, the exe reports a runtime not found error.

Street display

- The strip runs along the taskbar across the selected display. Buildings share one row of land plots, purchased from left to right.
- The strip sits in Explorer’s desktop layer above the wallpaper and below icons, desktop widgets, and application windows. It is visible where the desktop is exposed.
- Click a plot on the strip to open it in **City**. An empty plot opens the building catalog. Select a design to preview the building, price, and footprint on the strip. Select an occupied plot to inspect damage, repair, move, or upgrade it. The plot buttons support mouse and keyboard. Upgrades use an unlocked, newer-era design of the same type, cost the new design’s price, and retain existing damage.
- Open **Residents** to choose and recruit residents with copper coins. Each era unlocks two types costing 1 or 2 copper. Recruited residents retain their era’s clothing. Every standing building adds at least one resident slot; housing adds slots according to its type. **POP** shows population/capacity. If capacity falls after demolition or collapse, existing residents remain, but recruitment requires available space.
- The right side of the strip shows copper, silver, and gold balances. Click the coins to open **Wallet**, **City** to open or hide the city panel, and **Study** to open the study panel.
- The PitoRealm window can be moved and resized. Select **City** or **Study** in the sidebar to switch to the section you are viewing.
- In **Settings**, choose **Display 1**, **Display 2**, or another connected display. If the selected display disconnects, the city appears on the primary display.
- **Home** shows the animated street, quick-start timer presets, today’s study progress, streak, subject breakdown, city alerts, and advancement goal. Its action buttons open the relevant City page.
- Click **Start study** to open the **Timer** tab. Select a **Subject** and **Task / goal** to associate with the session, choose just a subject, or study without either. Clicking **Study** on a task selects both. The timer offers 30-, 60-, and 180-minute presets, a custom duration from 1 to 720 minutes, a stopwatch, and **Focus guard**.
- Open the small clock using **MINI** on the strip, **Mini** in Study, or **Mini study timer** in the system tray. Its controls fold away until hovered, and the subject can be changed from Mini. Break notifications appear during the last 5 minutes and update by the minute. **⋯** opens timer options, and **↗** opens the Study timer. Drag the flame or clock face to move it.
- In **Settings → Study timer**, by default, every 45 minutes of studying, take a 15-minute break. With **Automatic breaks**, the **Skip break** button skips the current break and continues learning. With **Accumulate break time**, use **Take break** when there is a break and **Resume study** to keep the unused portion. Turn on **Wait for me to resume when a break ends** to let the timer wait for you to continue studying after the break ends. Accumulated rest minutes are only used during the running session. When a session ends, the unused portion is lost, and a new session begins with 0 minutes of rest. Time off stops the learning counter and is not rewarded.
- **Pause when I’m away for 5 minutes** is enabled by default above Focus guard on the **Timer** tab. After five minutes without keyboard or mouse input, the session pauses retroactively from when you left; it resumes when you use the keyboard or mouse. Turn it off when studying from paper books.
- Use **Save & end** in Mini or Study to save the time studied and receive coins for completed milestones, even before a countdown ends. **Discard session** cancels it. Sessions under one minute are not saved and earn no coins. **Timer** and **History** summarize study time, used and remaining break time, and timer rewards.
- In **Plan**, create subjects and tasks. Add a target duration and deadline to see the minutes needed today and the projected daily minutes from tomorrow. Studying beyond today’s plan reduces the time to distribute over the remaining days.
- In **Progress**, choose **Today**, **Last 7 days**, or **This week** for totals and subject shares. Click a subject or day to open its sessions in **History**. **Study calendar** shows daily study time over the last 12 months; hover for duration or click for that day’s history. The weekly goal runs Monday through Sunday and defaults to 150 minutes.
- **History** shows completed timer sessions and manual entries. You can reassign subjects and tasks and add notes to old sessions in the main city. A streak day requires 60 minutes from timer sessions in that local day. Manual entries appear in history and statistics but do not count toward streaks or earn coins. Opening an old save with this version removes manual entries from streak calculations without removing coins already earned. Rewards are added once at streak milestones of 1, 2, 3, 5, 7, 10, 14, 21, 30, 45, 60, and 90 days. Beyond 90 days, each additional 7 consecutive days earns 1 silver and each additional 30 earns 1 gold. When rebuilding a broken streak, each previously reached milestone pays 50% of its value, rounded down with a minimum of 1 copper, at most once per milestone per 30 days. Reaching the weekly goal with timer minutes earns one streak-freeze card, up to one per week and two held at once. Each card covers one missed day after it was earned: the streak is preserved but the missed day is not counted. If missed days exceed available cards, the streak breaks and the cards are retained. The MINI medal shows the current streak; its color and border reflect the highest milestone reached, with a thicker border from 14 days.
- The flame changes color as soon as today’s saved study time plus the running session reaches a threshold. It resets at local midnight. At 0, 30, 60, 180, 270, and 360 minutes, the colors are yellow, red, purple, blue, green, and white respectively.
- In Mini and Study, the flame glances, squints, and smirks. The six 32×32 sprites come from [Pixel Art Fire Asset Pack 2 by Devkidd](https://devkidd.itch.io/pixel-fire-asset-pack-2); PitoRealm widens the blue and white flames. During breaks, the flame rests on a cloud pillow and breathes softly as Zs float upward.
- Countdown and stopwatch sessions award completed blocks from largest to smallest: 1 gold per 180 minutes, 1 silver per 60 minutes, and 1 copper per 30 minutes. Remaining time under 30 minutes earns no coins; **Save & end** can save a countdown early. **Focus guard** pauses study time when a watched process or browser is in the foreground. Add allowed window-title words to keep counting on selected study pages or other matching windows.
- In **Wallet → Coin exchange**, exchange only downward: **1 gold → 4 silver** and **1 silver → 3 copper**. Building, upgrading, and advancing eras require the exact listed denominations. The panel previews the coins received and resulting balance; **Use maximum** fills in the maximum exchange amount.
- Only one city is displayed at a time. Opening the same save again brings up the running instance’s panel. Use **Switch city** in the system tray to choose a city. Closing the panel only hides it; the timer and city continue running.

### Daily use

Open **Settings → Daily use** from the tray or the strip’s **SET** button to manage Windows startup, global study shortcuts, and backups. The shortcuts are enabled by default for the main city; a shortcut already claimed by another app is reported in Settings.

| Shortcut | Action |
| --- | --- |
| `Ctrl+Alt+Shift+S` | Start a stopwatch session |
| `Ctrl+Alt+Shift+B` | Take a break or resume, when available |
| `Ctrl+Alt+Shift+E` | Save and end the current session |

Daily backups are enabled by default and retain the seven most recent daily copies in `backups\daily` beside the save. Use **Back up now** or **Open backups folder** in Settings. To restore a backup, exit PitoRealm and copy the chosen database over `city.db`. Windows notifications can open the relevant page and, when appropriate, offer actions such as resuming study.

## Maps and eras

Each era has a landscape that spans the width of the screen. The classic street has its own platform with a clock tower. The plot view shows a portion of the landscape from the same era.

Every plot must be purchased. The first eight plots cost 1 copper each, increasing by 1 copper after each group of eight. Wide buildings occupy adjacent plots. Buildings from earlier eras remain usable after advancement.

New cities start with 0 inhabitants. The old save keeps the previous version's population count that was displayed when updating. Recruitment prices use coins available in copper wallets.

People walk, stop, run and meet each other on the street. During the incident, animals rushed at the target, besiegers used vehicles to break down the gate, bandits entered from the street and flying saucers attacked from above. Modern police station sent a car to the scene and let two policemen get out of the car. The command uses helicopters and hangars to operate drones.

### Personal vehicles

Open **City → Residents → Vehicles** to buy a vehicle, preview it, change its color, and choose a driver. From Primitive to Future, each era unlocks one model, priced at 1, 2, 2, 3, 4, 6, and 8 copper respectively. Each model is purchased once and kept across eras for display or collection. Trips are free.

Pin up to four vehicles and drag them or use the up/down buttons to set their order. Choose rotating drivers, parked only, or a designated resident. When a driver is transferred, the old vehicle returns to parked mode. Storing a vehicle preserves its color and driver; if the driver is lost, the vehicle remains in the collection. Some vehicles may temporarily hide on narrow streets or during incidents. The 1-copper repair fee applies only to public vehicles.

### Food

Open **City → Services → Food** to view forecasts, buy food, and select buildings. Each era unlocks one production facility and one warehouse type, and you may build multiple of each. Upgrading costs the target building’s price. Consumption depends on each resident’s era of origin, including residents outside the visible area.

| Era | Rations/person/hour | Production/hour | Facility price (copper) | Warehouse capacity | Warehouse price (copper) | Rations/pack |
|---|---:|---:|---:|---:|---:|---:|
| Primitive | 1.0 | 6 | 2 | 864 | 1 | 288 |
| Stone Age | 1.2 | 12 | 3 | 1,728 | 2 | 576 |
| Bronze Age | 1.4 | 24 | 4 | 3,456 | 2 | 1,152 |
| Medieval | 1.6 | 48 | 5 | 6,912 | 3 | 2,304 |
| Industrial | 1.8 | 96 | 6 | 13,824 | 4 | 4,608 |
| Modern | 2.0 | 192 | 8 | 27,648 | 5 | 9,216 |
| Future | 2.2 | 384 | 10 | 55,296 | 6 | 18,432 |

- The market sells 1–4 packs per purchase for 1 copper each. Besides warehouses, the city has room for one directly purchased pack. Only warehouses store surplus production. A damaged warehouse retains food above its reduced capacity; consume enough food before demolition if the stock would exceed the new limit.
- An empty city does not produce food. The first recruitment receives up to one free pack, limited by available space. Every recruitment requires at least one hour of food for the resulting population.
- **Production and consumption continue in real time**, even when the app or computer is off. Once food runs out and production is insufficient, the hunger rescue timer runs while the app is open, including in the tray. It pauses when the app exits or the computer locks, sleeps, or hibernates. For example, 2 hours remaining at exit will still be 2 hours on return.
- **Every 5 hours of hunger while the app is running**, the city loses 10% of its current residents, rounded up. Demand is recalculated immediately and another period starts only if there is still a deficit. Enough food to cover one hour of the deficit, or sufficient production, resets the timer. A smaller amount pauses it only while food remains.
- Tray notifications appear at approximately 24 and 6 hours of food remaining, when hunger begins, and with 1 hour or 15 minutes left to rescue residents. Other incidents follow their own schedules.

### Era advancement

Open **Eras** to see the remaining requirements. Timer study hours accumulate across eras. Residents need sufficient housing, and only intact buildings and shelter spaces count. Self-sufficiency is based on fuel or electricity actually used locally. Reserves must cover **72 hours** of any deficit; fully self-sufficient cities meet the reserve requirement automatically.

| Current era | Plots required / maximum | Study hours | Population | Shelter | Self-sufficiency | Required buildings | Advancement cost (gold / silver / copper) |
|---|---:|---:|---:|---:|---:|---|---|
| Primitive | 4 / 8 | 6 | 2 | 0 | 60% | Leather tents, communal fires, wooden watchtowers | 0 / 0 / 3 |
| Stone Age | 9 / 14 | 24 | 6 | 4 | 70% | 2 stone houses, stoneworking workshop, mammoth yard | 0 / 4 / 5 |
| Bronze Age | 15 / 21 | 60 | 12 | 8 | 75% | 2 mud-brick houses, bronze foundry, bronze gate | 1 / 7 / 6 |
| Medieval | 22 / 30 | 120 | 20 | 12 | 80% | 2 wooden frame houses, water mill, ramparts | 2 / 12 / 6 |
| Industrial | 32 / 42 | 230 | 32 | 24 | 85% | 2 worker housing rows, coal power plant, infantry barracks, shelter | 2 / 22 / 12 |
| Modern | 44 / 58 | 366 | 52 | 40 | 90% | 2 residential buildings, oil and gas power plant, command post, evacuation station | 5 / 30 / 15 |
| Future | maximum 72 | — | — | — | — | Last era | — |

From a new city, required buildings cost 12 gold and advancement fees cost another 10 gold. Keeping 22 of the 25 gold from 90-day streak milestones covers the mandatory gold if nothing is rebuilt. Recurring rewards after day 90 add 5 gold and 22 silver over 245 consecutive study days. **Wallet** shows how much gold to reserve. Every 180-minute study session earns another gold. At 2 hours a day, reaching 366 hours takes at least 183 days; actual progress also depends on construction and spending.

### Events and services

A new city receives its first periodic warning after it has had residents for 7 days. After each periodic incident, at least 14 real days and 28 additional study hours must pass before the next warning. Riots caused by service outages follow a separate schedule.

| Incident | Warning | Start to first possible damage | Minimum interval between damage to the same building | Maximum duration |
|---|---:|---:|---:|---:|
| Light raid | 6 hours | 1 hour | 1 hour | 6 hours |
| Medium raid | 12 hours | 1 hour | 1 hour | 10 hours |
| Heavy raid | 24 hours | 1 hour | 1 hour | 16 hours |
| Riot | 45 minutes | 30 minutes | 40 minutes | 8 hours |

All times in the table are real time. Light, medium, and heavy raids can damage at most 2, 4, and 8 buildings respectively. Players can still study, build, repair, buy energy, and purchase supplies during an incident. New posts and supplies take effect on the next simulation turn, which occurs every 10 minutes. Buildings pass through five states: **Intact → Damaged → Severely damaged → Near collapse → Ruins**. One repair restores a building fully; the four damage states cost 1, 1, 2, and 3 copper respectively. A continuously attacked building can collapse as early as 4 hours after a raid begins. Lit windows cast a glow while power is available.

Each military post or police station sends a unit.
- Each unit has 4 + defense points health and 1 + defense points / 2 attack power. For example, the Future hangar’s drone has 12 health and 5 attack power.
- The supply package adds attack power as stated on the package, plus 2 health per point.
- When a unit falls, a standing post dispatches a replacement after 1 hour.
- Bronze gate soldiers can leave their positions to attack.
- Primitive and Stone Age encounter 2, 3, and 5 enemies instead of 3, 5, and 8.
- Each light, medium, and heavy raid kills a maximum of 1, 2, and 4 residents.
- The shelter accepts the number of spaces listed on the board.

With these values, one same-era post can stop a light raid, and two can stop a medium raid. From the Stone Age onward, three posts and one supply pack can stop a heavy raid.

Residents run into houses or shelters during raids. After 45 minutes without fuel or electricity, the city warns of a riot. At 90 minutes, some residents on the street approach houses. The first damage can occur after 2 hours of interruption, and a house can collapse as early as 4 hours. Restoring the service stops or prevents the riot. Military and police units of all eras respond at full strength even without power and attack only residents who have started damaging buildings. When an ongoing incident is loaded from an older version, its warning period is renewed while existing damage is preserved.

Before the Industrial era, 3 copper buys a fuel pack containing 720, 1,440, 2,880, or 3,600 units, depending on the era. Intact production capacity is 12, 44, 90, and 136 units/hour respectively. Primitive and Stone Age cities use firewood, Bronze Age cities use charcoal, and Medieval cities use lamp oil. The city has one fuel production site that can be upgraded from a firewood collection yard to a woodcutting camp, charcoal kiln, and lamp-oil press. Local production meets some or all demand; reserves cover the remainder.

From the Industrial era onward, 3 copper buys 2,880 electricity units (EU) for storage with a capacity of 11,520 EU. Intact coal, oil-and-gas, and nuclear power plants generate 96, 160, and 264 EU/hour respectively. Local electricity can cover the first 40 EU/hour and up to 90% of demand above that. Surplus generation is not stored.

All buildings use the current era’s resource. On changing resources, remaining reserves preserve their value in packs. Buildings from older eras use 20% less per era of difference, down to a minimum of 40% before rounding. **Services** shows reserves, demand, local production, hourly draw from storage, and time remaining. Saves with time-based reserves are converted using the draw rate at migration.

When opening a four-district save, the game backs up the original with the `.classic` extension, then imports buildings, wallet, history, and blueprint entitlements into the shared map. Plots under imported buildings become owned. Empty saves start in Primitive; developed cities are imported into Industrial or Modern according to their buildings. The two older demos remain in `demo` and `demo-large`.

## Interface integration

On the shared map, read `world` in the snapshot for era, plots, population by type, advancement requirements, and the state of each incident unit. Use `buyLand` with a zero-based `plot`, `advanceEra` to advance, and `purchaseBuilding` with `districtId: 1`. Use `recruitResidents` with `quantity` and a `residentKindId` from `unified.residentKinds`; omitting the kind recruits the current era’s common type. Use `upgradeBuilding` with `buildingId` and `catalogId` to upgrade in place, or `repairVehicle` to restore a public vehicle. `buyUtilityPack` purchases the current era’s resource. Read `world.fuelReserve` or `world.powerGrid` for reserves and usage, and call `catalog` for `unified.eras`, `unified.catalog`, `unified.events`, `unified.fuel`, and `unified.powerGrid`.

Read `world.food`, `world.garage`, and `world.advancement` together with `unified.food`, `unified.vehicleModels`, and `unified.advancement`. Use `buyFoodPack` with `quantity` and the current era as `expectedEra`. Use `purchaseVehicle` with `modelId`, `setVehicleDisplay` with pinned `modelIds` in order, and `configureVehicle` with `modelId`, `paletteId`, `mode`, `preferredResidentId`, and `transferFrom` when transferring a driver. The JSON host does not count hunger rescue time. The district-specific items below apply to classic mode.

### C# or WPF application

Add project reference to `src/PitoRealm.Core/PitoRealm.Core.csproj`. Create a `PitoRealmEngine` according to the application lifecycle. Keep the engine running when the user hides the strip or closes the panel. Connect `RunBackgroundAsync` to the application's cancellation token. When exiting, cancel the loop, wait for the task, then release the engine.

```csharp
using PitoRealm.Core;

using var engine = new PitoRealmEngine(EngineOptions.ForLocalUser());
using var shutdown = new CancellationTokenSource();
Task background = engine.RunBackgroundAsync(shutdown.Token);
try
{
    CitySnapshot before = engine.GetSnapshot(interaction: true);
    string operationId = Guid.NewGuid().ToString("N");
    CommandResult result = engine.Execute(new StartFocus(30), operationId);
    CitySnapshot after = engine.GetSnapshot();
    // Keep result.EntityId as the session ID. Use the snapshots to update the UI.
}
finally
{
    shutdown.Cancel();
    await background;
}
```

- Call `GetSnapshot(interaction: true)` when the player opens the board. When reading status periodically, use `GetSnapshot()`. The interactive flag allows the system to declare a milestone alarm. The start or completion of a session may also publish a warning.
- Use `ActiveFocus.RemainingMilliseconds` for timer. `LastFocus` contains the closest result. History `focus_completed`, `focus_cancelled` and `focus_interrupted` contain each session, along with balance fluctuations.
- Update wallet from `Wallet`. `HistoryVersion` increases when there is a new record. `GetHistory(beforeSequence, limit)` returns the history from new to old, with `beforeSequence` excluding the transmitted sequence number itself. Use the last serial number as the next page pointer. Only convert the snapshot to UI after the command returns.
- Read `Rules.Catalog`, `Rules.Districts`, `Rules.Incidents` and `Rules.RepairPrice` to display information. `DistrictRule.OpeningPrice` of K2–K4 includes 1 copper to buy the first electricity and water package. The item has `Purchasable = false` as the available power station.
- Draw the line according to `DistrictView.Lots`. Construction boxes are numbered from **0**. Use `Lot` and `Lots` to set the building image, `Condition` for the intact, damaged or ruins version, `Operational` for the active state. `Lot = null` is a zone support position. The two source stations have IDs like `K2/basic_power` and `K2/basic_water`. `HighlightUntil` is the duration of the Dawn Tower light effect after the session.
- Use `PendingIncident` for alarm hours and target list. `Forecast` is a prediction according to current equipment. `LastIncident` with record `incident_finished` is the saved result. The post-session detail report display queue can be based on `ActiveFocus`.
- Use a new `operationId` for each operation. Resend with the same ID and content that returned the previous result. Same ID with other content returns `operation_conflict`. To retry a rejected operation after changing the condition, create a new ID.

### Other UI technologies

Run `PitoRealm.Host` as a local child process. The command `serve` reads one JSON object per line from stdin and returns one JSON object per line via stdout. Each request uses `id` as a string. Close stdin to stop the process. With packaging, run the built DLL or published exe so that stdout contains only the response.

```powershell
dotnet run --project src/PitoRealm.Host --no-build -- serve --db 'C:\path\city.db'
```

```jsonl
{"id":"catalog","method":"catalog"}
{"id":"open-panel","method":"snapshot","interaction":true}
{"id":"start","method":"command","operationId":"start-focus-93d6","command":{"type":"startFocus","minutes":30}}
{"id":"poll","method":"snapshot"}
{"id":"ledger","method":"history","limit":20}
```

The outer `ok` indicates that the JSON request is valid. For a valid command, also check `result.success` and `result.code`. An unaffordable purchase may return `ok: true`, `result.success: false`, and `result.code: "insufficient_coins"`. Startup and data errors are written to stderr. JSON state uses camelCase and string enums.

| JSON command `type` | Parameter |
|---|---|
| `startFocus`, `cancelFocus` | `minutes` is 30, 60 or 180. Cancel using `sessionId` taken from starting result or snapshot |
| `convertCoins` | `from`, `to`, `amount`. The pairs are gold → silver or silver → copper |
| `openDistrict` | `districtId` |
| `purchaseBuilding` | `catalogId`, `districtId`, `lot` if there is a construction box. Upgrades purchased via upgrade ID |
| `moveBuilding` | New `buildingId`, `lot` in the same area |
| `demolishBuilding`, `repairBuilding` | `buildingId` |
| `placeBlueprint` | `entitlementId`, `districtId`, `lot` |
| `buyUtilityPack`, `resumeDistrict` | `districtId`. The resume command uses the remaining reserve held when the area goes to sleep |
| `buySupplies` | `districtId`, `quantity` default 1 |
| `setAutoTopUp` | `enabled` |

Common errors include `focus_already_running`, `item_locked`, `district_locked`, `lot_occupied`, `lot_out_of_range`, `capacity_exceeded`, `insufficient_coins`, `reserve_limit`, `supply_limit`, `requires_intact_base` and `utilities_required`. Get a new snapshot after any operation that may overlap with the simulation datum. Counters and predictions are read data, while purchases self-check balances and positions.

## Decisions in the core version

- Save SQLite locally. The city state is in a versioned snapshot, with the change log and command receipts in two separate tables. Status changes, balances, and receipts are committed with the transaction. The map has a maximum of four zones and eight tiles per zone, which is suitable for this save method. The coin granting mechanism receives the correct duration according to the counter, based on the user's choice to start and complete learning.
- On Windows, session duration uses a wake timer. Sleep and hibernate do not add duration. Shutting down the process before completing the transaction causes the session to become interrupted when reopened. The city uses UTC and when reopening calculates expirations, declines, and published warnings in chronological order. New warnings are available 24 hours from publication.
- The district has paid a fee to keep the remaining reserve when moving to sleep. When restoring, repair the power and water supply first, then use `resumeDistrict` if there is a reserve or refill a new pack. Maximum recovery window of 72 hours. After having electricity and water, repair or build the first house to get the area working again.
- A large wave of robots can damage the power source, water source or capacity lift station. When there is a power outage, the home often needs service restored before repair. Power stations, infrastructure and defense points can be repaired when there is a power or water outage. Unloading the lift station is only valid when the construction load has returned to its basic level. Golden ownership rights are retained after dismantling and are only attached to an existing structure.
- The runs use fake clocks and real SQLite. Each case uses its own save file. There is a 28-day scenario, on-time cancellation, currency exchange, duplicate cell purchases, reserves and decline, seed warnings, army resupply, power failure and area rebuilding. Play rate and charge are configurable for playtest.
