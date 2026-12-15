# PitoRealm system design

> Historical V1 design proposal. Prices and rules in this document are not the current game rules; see the [README](../README.md) for the current version.

**10 silver buys Central Station, 10 gold buys Dawn Tower.** People who only study for a short session can still build a copper neighborhood, starting with a corrugated iron roof tent or plank hut costing **1 copper**. The interface is a strip of pixelated city next to the taskbar. Roads and land open according to study time, street shapes change according to purchased buildings, and lights, water and roofs show the status of each area. The new area increases operating costs and opens up risks. The police handle incidents in the street, the army handles attacks from outside. Here is the V1 specification for programming and playtesting. Price, capacity and difficulty are recommended parameters for PitoRealm.

## Study sessions earn coins and unlock land

| Selected duration | Reward on completion | City progress |
|---|---:|---:|
| 30 minutes | 1 C (copper) | +30 minutes |
| 60 minutes | 1 S (silver) | +60 minutes |
| 180 minutes | 1 G (gold) | +180 minutes |
| Cancel or interrupt before completion | 0 | 0 |

Starting wallet **0 C, 0 S, 0 G**. The source of coin issuance is the completion of the selected session. Spending, redeeming coins, and damaged cities all keep the total minutes logged. Populations, structures, events and achievements create scenery or recognition. The price the store charges is the correct unit listed. Each exchange order is confirmed by the user with a positive integer amount. **1 G exchange 3 S**, **1 S exchange 2 C**. Fixed conversion direction from gold to silver to copper. The purchase table shows missing items and may result in a separate exchange confirmation screen. Dismantling does not return coins. [Pixeldoro Session Rewards Reference](https://pixeldoro.io/) · [Warframe Specialized Currency Catalog Reference](https://www.warframe.com/en/patch-notes/switch/28-2-0)

Only one session is running at a time. Alt+Tab, hide the strip, read the paper, and lock the screen while Windows is awake all keep the session. The machine sleeps or hibernates to stop accumulating duration and resumes when awake if the process is alive. The close table button just hides the table. Exiting completely, shutting down or crashing before the transaction is completed will turn into an interrupted session the next time you open it. If the transaction is saved, the history and funds are available even if the notification is missed. When you click cancel, measure the actual time. Missing one second, cancel. Enough is enough and it's done. Rewards log automatically and can be viewed in history. [Microsoft wake timer](https://learn.microsoft.com/windows/win32/api/realtimeapiset/nf-realtimeapiset-queryunbiasedinterrupttime)

| District | Total minutes to unlock | Opening fee | First electricity and water package |
|---|---:|---:|---:|
| K1 | 0 | 0 | One free 72-hour pack when building the first inhabited house |
| K2 | 360 | 3 C | +1 C same transaction to open area |
| K3 | 900 | 6 C + 1 S | +1 C same transaction to open area |
| K4 | 1,800 | 10 C + 2 S | +1 C same transaction to open area |

Districts open in order. Once its threshold is met, a district has **min(8, 2 + floor((completed minutes − district threshold)/30))** building plots. Roads and plots unlocked by time in an unpurchased district appear faded. Each district has separate positions for a utility upgrade, a police station, and a military post; police and military start at K2. Buildings require adjacent plots and enough load capacity. Each district supports **4 load**, upgradable to 6 and then 8. Placed ruins count toward load and uniqueness limits. If the capacity station is damaged, operating capacity drops to 4 and positive-load buildings disconnect newest first, breaking ties by highest ID, until load fits. Repairing the station restores purchased capacity. [Cities: Skylines II zoning and signature buildings](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/zones-signature-buildings)

## Price list from plank hut to Dawn Tower

Milestones are calculated according to accumulated study minutes. Cell is the number of horizontally adjacent positions. House is the capacity, serving the animation of life. Upgrade work to replace old items on site. The default limits are soil and load, and individual limits are listed in the table. The structure can be dismantled to free up slots and loads, or moved in the same area as **1 C**, keeping the damage level and ID intact. Each gold purchase grants a separate sample entitlement with a unique ID. Buildings in progress or ruins retain that right. Demolition of the structure releases rights for reuse. After dismantling and rebuilding using the restoration fee in the table below, the installation conditions must be met and the rights ID must remain intact. Each right is attached to a maximum of one existing structure, including damaged foundations. Regional or city restrictions additionally apply.

| ID | Building | Price | Plots / load / households | Minutes | Limits or uses |
|---|---|---:|---:|---:|---|
| home_tin_shack | Tin roof tent | 1 C | 1 / 1 / 1 | 30 | One window, low roof |
| home_plank_hut | Plank hut | 1 C | 1 / 1 / 1 | 30 | Patchwork walls |
| home_extended_wood | Expanded wooden house | 2 C | 1 / 1 / 2 | 60 | There is a porch and two doors |
| home_alley_clump | Cluster of alley houses | 3 C | 2 / 2 / 4 | 90 | Two low roofs |
| street_tree | Trees and chairs | 1 C | 1 / 0 / 0 | 30 | Decoration |
| street_lamps | Street lights | 2 C | 1 / 0 / 0 | 60 | Lights up when there is electricity |
| market_rooftops | Mai Ton Market | 10 C | 2 / 1 / 0 | 300 | 1/area, located in an already populated area |
| home_brick | Old brick house | 1 S | 1 / 2 / 3 | 60 | Two to three story house |
| home_old_midrise | Old apartment building | 2 S | 2 / 2 / 5 | 120 | Four floors |
| home_rowhouses | Row of townhouses | 3 S | 2 / 2 / 6 | 180 | There is a common yard |
| utility_substation | Capacity lifting station | 3 S | 0 / 0 / 0 | 180 | 1 private location/zone, load 4 → 6 |
| utility_grid_upgrade | Raise the electricity and water grid | +5 S | 0 / 0 / 0 | 360 | Need station 6, load 6 → 8, total 8 S |
| civic_central_station | Central Station | 10 S | 3 / 2 / 0 | 600 | 1 city, more ships passing through |
| tower_residential | Residential buildings | 1 G | 2 / 3 / 10 | 180 | First tall glass block |
| tower_garden | Garden building | 2 G | 2 / 3 / 11 | 360 | 1/district |
| tower_clock | Clock Tower | 3 G | 2 / 3 / 12 | 540 | 1 city |
| tower_twin | Twin Towers | 5 G | 3 / 4 / 16 | 900 | 1 city |
| tower_crown | Crown Tower | 7 G | 3 / 4 / 18 | 1,260 | 1 city |
| landmark_dawn | Dawn Tower | 10 G | 4 / 4 / 0 | 1,800 | 1 city, light the rooflight when the session is complete and there is electricity |

Basket **10 C** buys Roof Market or a tent, a wooden house, a cluster of alley houses, three electricity and water packages to buy gradually and a defense package. Basket **10 S** buys Central Station or 2 S apartment, 1 S brick house, 1 S police station, 1 S military post, 2 S barracks lift and 3 S capacity lift station. The second basket requires an opened K2. The station uses two loads so it can be placed next to the tent at basic load. Basket **10 G** buys Dawn Tower or 5 G Twin Towers, 3 G Clock and 2 G garden building. These three items are ordered across three zones, in which the Twin Towers storage area has a loading house of 1 and a capacity of at least 6. The Dawn Tower requires four continuous slots and four empty loads. A valid location is an area with a tent, increased capacity to 6 by 3 S, using a total of five cells and five loads. **10 G is the base price**, minimum time to earn is **ten 180 minute sessions, or 30 hours of study** before other expenses. [Low house and high house in the same city by Anno 1800](https://news.ubisoft.com/en-us/article/6z7wAll2mXTdQtp79h2B2x/anno-1800-console-edition-4-tips-for-getting-started)

## Operations, alerts and recovery capabilities

**1 C buys an additional 72 hours of electricity and water for a zone.** Maximum reserve is 144 hours, so only connect an additional package when there is a maximum of 72 hours left. Put the first packets K2–K4 in standby state and start counting after the first house arrives. Each zone has two fixed power stations, initialized intact when opening the zone and separated from the capacity lift station. Use IDs of the form K2/basic_power and K2/basic_water, load 0, cell 0. The power station is damaged or stops the corresponding service and imposes a price to repair the infrastructure. A damaged lift station only reduces capacity. The area is considered active until all housing is lost, even during periods of lack of services. Reserve benchmarks are calculated in UTC even when the app is closed. When a source station fails, the packet limit still passes. When the package runs out, both services stop. Electricity and water warnings appear with 24 hours remaining. The default autoload option is off. When enabled, immediately after the session reward transaction, the app can use up to 1 C total for the active zone, two good sources, for a maximum of 24 hours. Select the closest term then the smallest zone ID. Self-recharge from existing coins after bonus payout, applied only when recording a successful session.

| ID | Service in the right area | Price | Point or capacity |
|---|---|---:|---|
| police_post | Police station | 1 S | 2 civil points |
| police_hq | Raise the police headquarters | +3 S | 4 civil points, change station |
| guard_outpost | Military post | 1 S | 1 point of external defense |
| guard_barracks | Raise the barracks | +2 S | 3 points outside defense, change pins |
| defense_supply | Supply package | 1 C | +2 points in a suitable incident, maximum 3 supply packs/district |

Each post or post includes basic forces. Two support positions use 0 loads and 0 houses, operating fees are included in the zone package. Patrol cars and soldiers are status animations. The police, the police force in the game, handles matters in the area. The military uses private points to protect against robots from outside. The scoring range is the area where the post or checkpoint is located. [Police function in Cities: Skylines II](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/city-services-districts-policies) · [Force and decline in Kingdom Two Crowns](https://store.steampowered.com/news/posts/?appids=701160&enddate=1634310001&feed=steam_community_announcements)

| Code | Incident | Threat point | Weight | Conditions | Maximum target |
|---|---|---:|---:|---|---|
| LOCAL_VANDAL | Vandalizing the neighborhood | 2 | 35 | K2 is up and running | 1 house |
| OUTER_PROBE | Swarm of lost robots | 3 | 35 | K2 is up and running | 2 houses |
| LOCAL_BREAK | Disturbing residential areas | 4 | 15 | There are at least 3 activity zones | 1 house |
| OUTER_WAVE | Group of wild robots | 5 | 15 | There are at least 3 activity zones | 2 houses or electricity/water stations |

Choose an active area from K2 onwards, with houses that have not yet become ruins and have valid targets. K1 only suffers operational decline. There is a maximum of **one pending alert**. The first reportable milestone is when K2 first becomes active +48 hours, plus a random integer 0–48 hours. After the previous round, the next milestone is the scheduled settlement time +120 hours, plus 0–48 random hours. The app publishes after that milestone at a valid interaction, including opening a panel, starting or completing a session. Each alert lasts **24 hours**, showing location, type, threat level and estimated outcome according to current equipment. Published alerts are still due on schedule when the app closes. Reopen processing of the announced batch if it is due. Unpublished warnings last a full 24 hours from the time the app actually appears. [How Against the Storm displays hazard trigger conditions](https://eremitegames.com/stormbird-update/)

The draw uses the first four SHA-256 bytes of the UTF-8 string **citySeed|eventSeq|label**, read as a big endian unsigned 32-bit integer. Take the remainder according to 49 with the delay label, according to the total weight remaining eligible with kind, according to the number of districts the candidate has assigned ID to the district. Browse categories by table order. Select non-duplicating targets by ID with target:0, target:1 on the remaining list. Save alerts, goals in order and sequence with transactions. Critical only processes saved goals that are still valid. If the area is asleep or out of targets, skip and keep the supplies. Seed tried **pito-demo** in 2 zones for 22 hour jitter, the first problem was LOCAL_VANDAL. If the interaction meets the conditions at the right time, report at hour 70 and finalize at hour 94 from the time K2 goes into operation.

At finalizing time, get the correct points from the police or military in that area. A station or checkpoint that is damaged or an area that is lacking services will be reduced by one point, the floor is 0, applied once. The reduction still applies if service is lost only after the warning has been posted. Ruins give 0 points. For armies with usable pins and supply packs, compare the results before and after adding 2 points. Spend a maximum of one bale if the number of damaged targets is reduced. The formula is **damaged targets = min(target limit of type, number of valid targets saved, ceil(max(0, threat − defense)/2))**. Each goal counts one level. Whole becomes damaged, damaged becomes ruins. For example, the Lost Robot Swarm threatens 3 and has two valid houses. There is a police headquarters, but without a gate, both houses are damaged. If you lock in 1 point, a house will be damaged. Pin and a supply pack for 3 points, block all. 3-point barracks self-block and retain supply packs. While studying, the strip only changes to a static state, the report appears when the user opens the board.

| Status | Conditions and effects |
|---|---|
| Loss of service | The light goes out or the water symbol appears, starting a cycle of lack of service |
| Missing continuously for 48 hours | Houses and civil and commercial buildings on the plot are still intact and damaged, with cracked roofs appearing on the strip |
| Missing continuously for 168 hours | Houses and civil and commercial buildings on the ruins plot. The area lost all its housing and moved to sleep, stopping wasting money. Issue a new alert to the zone after reactivation |
| Recovery | Fix power/water supply while service is out, refill a pack if needed, repair or build an inhabited house once service returns |

The two thresholds use the same service loss threshold and each threshold is recorded once. The stage of decay over time preserves the physicality of the two power stations, the lift station, the defense point and the decorations. The OUTER_WAVE problem can still damage two power stations. When both power and water return, the cycle ends. If an incident or dismantling causes the area to lose all housing, move to sleep immediately. In the sleeping area, the recovery package runs for up to 72 hours for the player to rebuild the first house, then the area becomes active if there are people or returns to sleep when exhausted. K1 free package is still charged once. Roads, school minutes and golden rights are saved, even if the whole street falls. The session start screen is always open. [Decline and abandoned buildings in Cities: Skylines II](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/zones-signature-buildings)

| Type of construction | Damaged → intact | Ruins → intact |
|---|---:|---:|
| The project pays copper | 1 C | 2 C |
| Construction works, infrastructure and defense points | 1 C | 1 S |
| The gold payment project has sample rights | 1 C | 1 S + 2 C |

## Check your budget before opening more zones

The model calculates 28 days with one area and one house, free package covers days 1–3, nine paid packages on days 4, 7, 10, 13, 16, 19, 22, 25, 28. Same-day income arrives before due date. The items in the table include investors, operating money, and exchanging silver for copper when there is a shortage. Row one zone excludes additional construction, incidents and repairs.

| Schedule repeats every week | Buy your first home | Residual day 7 | Residual day 14 | Residual day 28 |
|---|---|---:|---:|---:|
| Days 1, 3, 5 study for 30 minutes | Tent 1 C | 0 C | 1 C | 2 C |
| Days 1–5 study for 30 minutes | Tent 1 C | 2 C | 5 C | 10 C |
| Days 1, 3, 5 study for 60 minutes | Brick house 1 S | 1 S | 3 S | 6 S + 1 C |
| Days 1, 3, 5 study for 30 minutes and day 2 study for 60 minutes | Tent 1 C | 1 S | 2 S + 1 C | 4 S + 2 C |
| Days 1, 2, 4, 6 study for 30 minutes and day 1 study for 180 minutes | Tent 1 C | 1 G + 1 C | 2 G + 3 C | 4 G + 6 C |

One area uses an average of **2.33 C/week**. K2 requires **4 C** to open and has the first pack. Preparing two sets of defenses costs **6 C + 2 S**, including opening the area, charging, one package and two posts, not including K2 house and K1 cost. The first phase will be as soon as 72 hours after K2 goes into operation. When raising two areas, the average electricity and water bill is **4.67 C/week**. Provisioning one supply pack/week brings the budget to **5.67 C/week**, before repairs. Five short sessions earn 5 C so need to collect funds, increase study pace or exchange money when opening more. Barracks reduce supply costs for light attacks. People who want to accumulate gold can maintain one zone and leave the rest waiting to open. [Precedent for showing expansion costs in Cities: Skylines II](https://www.paradoxinteractive.com/games/cities-skylines-ii/news/tile-upkeep-explained)

## Windows version structure and running criteria

The implementation is **WPF/C# and local SQLite**. The default horizontal strip is 960 × 80 DIP, limited to 75% of the working area width, anchored 4 DIP from the bottom of the working area of ​​the screen. Use the closest pixel scaling. Low houses are about 16 DIP, silver houses are about 26 DIP, tall buildings are 54–70 DIP so they can be read at a glance. The scene window lets the mouse through and keeps focus on the currently open user application. A button and tray menu opens the panel available with Tab and keyboard. Timer runs when the strip is hidden. Roads, roofs, lighting, service icons, and ruins effects reflect saved states. [Windows layered window feature](https://learn.microsoft.com/windows/win32/winmsg/window-features#layered-windows)

| Table | Minimum field and key |
|---|---|
| profile, wallet | profile_id, rules_version, completed_focus_ms, simulated_until_utc, starter_grant_used, seed, event_seq, next_notice_at, auto_topup. Three integer remainders ≥ 0 |
| focus_session, operation | preset, elapsed_awake_ms, state, historical UTC time, runner_id. One run per profile. Unique operation_id, source_ref, three delta numbers, effective_at and result |
| district, building, occupancy | Zone, status, package limit, load limit, error source, outage_cycle_id and milestone, warehouse. Construction, type and original price, damage level, construction time. Unique by zone, location type, and cell index |
| blueprint_unlock, city_event | Sample permissions have a unique ID according to the purchase transaction. unique building.entitlement_id in the currently placed building set. The issue keeps ID, sequence, rules_version, threat, zone, saved target list, alert time, next time, status and results. Just a warning pending |

Each operation passes through a sequencer and a transaction. Session bonus has key focus:id, autoload has key autopack:session_id, crash accounting has key event:id:resolve, decay threshold is recorded by outage_cycle_id and threshold. Same key returns old results. Check your wallet, inventory, location and capacity before committing money or assets. When opening the app, handle overdue milestones according to time to max (simulated time, current UTC). At the same time, record the reward and auto-recharge if valid, update the utility and decline, finalize the warning, update the utility again, and then process the manual command. Term, time simulated and log saved with changes. UI reads snapshot after commit. Use the catalog version so the price changes while retaining the old ownership. [SQLite about transaction](https://www.sqlite.org/lang_transaction.html) · [SQLite about conditional UNIQUE index](https://sqlite.org/partialindex.html)

| Deployment order | Acceptance conditions |
|---|---|
| 1. Timer, wallet, strip | Canceling at 29:59 gets 0, canceling at 30:00 gets 1 C. Sleeping in the middle of a session keeps the progress learned. Crash after commit and reopen costs exactly one copper coin. Cross-click scene on two screens and DPI levels |
| 2. List, land, amenities | The first copper coin to buy a tent. Two buy orders in the same box indicate one success. Exchange 1 G then 1 S for 2 S + 2 C. Deposit beyond 144 hours and keep the wallet intact. House 10 G is valid in the capacity increase area |
| 3. New area, defense | Regenerate seed pito-demo. Turn off the app when there is a warning and then reopen it for a result. Teaming with the wrong group does not change the protection level. Sue target when reducing damage. Lack of electricity weakens the force |
| 4. Recover, try it out | The 48h and 168h marks only run once. From an empty wallet and a collapsed house, you can still learn, repair stations, refill water and build houses. Test 28 days with a fake watch and then try with a real schedule |

You should measure the number of sessions it takes to get an investor, operating expenses per total coin earned, and the percentage of players prepared before the warning expires. If the newcomer touches the first house but is often stuck with money before opening area 2, the expansion budget or warning rhythm are two parameters that need to be retested. The 28-day model and breakdown calculations are arithmetic tests. Difficulty, excitement, and actual Windows experience require playtesting.
