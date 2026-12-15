# PitoRealm currency, works and progress

## Do three independent wallets make for a choice worth keeping?

### Takeaway

A session pays exactly one coin of the chosen landmark, with each coin type having its own home category. Keeping the suggested exchange rate of 1 gold → 3 silver and 1 silver → 2 copper to convert down is useful in times of shortage, while rare buildings create reasons to keep the same coin.

### Cited Findings

- Pixeldoro features a focused session complete with coin generation, which players then spend on furniture, decorations, and rooms. The coin receipt screen and the store are the two visible steps on the introduction page. [Pixeldoro](https://pixeldoro.io/)
- Each type of house in *Cities: Skylines II* accommodates different densities. Houses change appearance according to levels and iconic buildings have special unlocking conditions. *Anno 1800* maintains the demand for labor at the lower levels in parallel with the higher levels. [Paradox about subdivisions and iconic buildings](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/zones-signature-buildings) · [Ubisoft about residential floors](https://news.ubisoft.com/en-us/article/6z7wAll2mXTdQtp79h2B2x/anno-1800-console-edition-4-tips-for-getting-started)
- Warframe uses the Steel Essence collected from The Steel Path activity for the Steel Path Honors category, which includes its own drawings and accessories. This is the reference for currency for a defined set of rewards. [Digital Extremes about Steel Path Honors](https://www.warframe.com/en/patch-notes/switch/28-2-0)
- Machinations distinguish between sources, destinations, and transformations. The Play model runs multiple steps to check for accumulation or shortfall. [Machinations about economic modeling](https://machinations.io/selected-models/game-economy) · [Machinations converter document](https://machinations.io/docs/converters-traders)

### Inferences

The numbers below are the recommended configuration for the initial build. Symbol C is copper, S is silver, G is gold.

| Pre-selected session | Money at the end of the full duration | Minutes of progress |
|---|---|---|
| 30 minutes | 1 C | 30 |
| 60 minutes | 1 S | 60 |
| 180 minutes | 1 G | 180 |
| Cancel before deadline | 0 | 0 |

- Initial three balances are 0. A single commit session is running, the payout milestone is constant. When a session is complete, receive money and record progress minutes exactly once, including restarting the app after recording. 3 × 60 minutes is 3 S, 6 × 30 minutes is 6 C. Both are actually 1 G different in category. Gains, NPC taxes, hazard kills, building sales, streaks, level points, and achievements can all only provide scenes/credits. The only source of new coin issuance is the completion of a valid session. The broken city still opens normally.
- The only two wallet operations other than paying rewards and spending money are **G → S ×3** and **S → C ×2**. The wallet previews before/after and confirms each spell. 10 S can be converted to 20 C and 10 G can be converted all the way down to 30 S or 60 C in two steps. Buying and selling only accepts the correct type of coin listed. If the correct type is missing, go to conversion or cost preview, keeping confirmation separate. The money in the wallet was not taken by the attack.
- Standardize the opportunity price to check the calculation with internal units 1 C = 30 minutes, 1 S = 60 minutes, 1 G = 180 minutes. Changing down keeps the minimum opportunity price but gives up the opportunity to buy rare items. Do not show this structure as a fourth wallet or reverse regression line. 10 C, 10 S, 10 G directly require 5, 10, 30 minimum valid hours of study, before other credits and if each milestone is selected correctly.
- Preview land, capacity, price and operating budget. After confirmation, create the project at the same time as deducting money. New construction, repositioning and upgrading check adjacent lots, capacity limits, duplicate buildings, ownership limits and unlock levels.
- Wallets use integers, store immutable issuance/exchange/payment history with balance or rebuild balance from history. The idempotency lock of the reward according to `session_id`, of the operation according to `action_id`, and the subtraction/object creation/write move to a successful state in the same transaction. Callback returns recorded results. Only increase the balance when a new bonus record is recorded. [Transaction SQLite](https://www.sqlite.org/lang_transaction.html) · [Conflicting constraints SQLite](https://www.sqlite.org/lang_upsert.html)

### Gaps

- There is no comparison that establishes the optimal price or level for PitoRealm learners. The examples above confirm the mechanics used in other products, while the price and difficulty of each milestone need players to test.

## What can each milestone buy?

### Takeaway

1 C, 1 S and 1 G have bought real houses, while 10 S and 10 G have their own landmark projects or many affordable items. A street with corrugated iron houses next to high-rise buildings is a choice in terms of area, load and style.

### Cited Findings

- *Lowtown* has a depiction of pixelated scenes from tents to high-rise buildings right on the Windows taskbar. The official Steam page has a demo download section and says full release is scheduled for February 11, 2027 at the time of searching. Used as a reference for shape contrast and placement outside of work windows. [Lowtown's Steam](https://store.steampowered.com/app/5425240/Lowtown/)
- The *Cities: Skylines II* document describes a one-copy limit for iconic structures and allows for reconstruction after demolition. The *Anno 1800* document describes a preview of locations, grids, and structures, with no costs incurred while in preview state. [Paradox about blueprint mode](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/zones-signature-buildings) · [Ubisoft about blueprint mode](https://news.ubisoft.com/en-us/article/6z7wAll2mXTdQtp79h2B2x/anno-1800-console-edition-4-tips-for-getting-started)

### Inferences

**Land and load.** There are 4 zones included in the design K1–K4. Each area has a maximum of 8 horizontal plots, two separate service positions for the police and military, and one position for electricity and water upgrades. Initially K1 has 2 cells. After every 30 minutes of studying, open an additional box up to 8 in each area that has enough open landmarks, cumulatively calculated from the landmarks of that area. The road surface with enough landmarks in the next areas appears as a blurred road/lot before opening, so all the current areas still have progress marks. K1 is available, K2 is available after 360 minutes with an opening fee of 3 C, K3 after 900 minutes costs 6 C + 1 S, K4 after 1800 minutes costs 10 C + 2 S. K2–K4 pay an additional 1 C reserve package at the beginning of the transaction to open the area, only starting to drain when the area has an operational project. K1 receives the first reserve every 72 hours when the first house is occupied. The lot opening duration gate is different from money trading, so the total learning time does not decrease after any loss.

- Capacity per zone 4 basic. On-site lifting 3 S increases to 6. Further lifting +5 S increases to 8, total 8 S. New construction checks total design load after installation with installed and intact area capacity. Buildings that are out of service still maintain lots to avoid building over rubble. The two service locations take up 0 building slots and 0 loading points, however the defense post can be less effective when the area lacks services according to defense rules. If the expansion station fails, the operating limit returns to 4. Interrupt each running project from newest to oldest until it is at capacity. Restore the purchased load level when the station is repaired, without incurring a second station purchase price.
- The box below is calculated horizontally. Physical limits apply generally. “1/area” and “1/city” is the limit on the number of copies still owned even if damaged. The household is the capacity to simulate and make the city lively, without generating coins. Record the original price model of the house so that the next revision does not depend on the new price configuration.

| ID | Construction | Price | Oh | Download | Ho | Open at full minute | Private limits |
|---|---|---:|---:|---:|---:|---:|---|
| `home_tin_shack` | One-room corrugated iron roof tent | 1 C | 1 | 1 | 1 | 30 | According to cell and load |
| `home_plank_hut` | Patchwork hut | 1 C | 1 | 1 | 1 | 30 | According to cell and load |
| `home_extended_wood` | Expanded wooden house | 2 C | 1 | 1 | 2 | 60 | According to cell and load |
| `home_alley_clump` | Cluster of low-roofed alley houses | 3 C | 2 | 2 | 4 | 90 | According to cell and load |
| `street_tree` | Trees and chairs along the road | 1 C | 1 | 0 | 0 | 30 | According to the umbrella, decorate |
| `street_lamps` | Low street light cluster | 2 C | 1 | 0 | 0 | 60 | According to the umbrella, decoration; Depends on lighting zones |
| `market_rooftops` | Mai Ton Market | 10 C | 2 | 1 | 0 | 300 | 1/zone; add living scenes; need the area to have a house |
| `home_brick` | Old brick house with 2–3 floors | 1 S | 1 | 2 | 3 | 60 | According to cell and load |
| `home_old_midrise` | Old 4-storey apartment building | 2 S | 2 | 2 | 5 | 120 | According to cell and load |
| `home_rowhouses` | The row of townhouses has a common yard | 3 S | 2 | 2 | 6 | 180 | According to cell and load |
| `utility_substation` | 6-point capacity lifting station | 3 S | 0 | 0 | 0 | 180 | Occupying the utility lift position in 1/area, basic replacement |
| `utility_grid_upgrade` | Raise the station to 8 points | 5S extra | 0 | 0 | 0 | 360 | On-site replacement at station 6; total fee 8 S |
| `civic_central_station` | Central Station | 10 S | 3 | 2 | 0 | 600 | 1/city; the train arrives/departs according to the scene, a civil landmark with its own shape; No extra coins or defense ability |
| `tower_residential` | Glass residential buildings | 1 G | 2 | 3 | 10 | 180 | According to cell and load |
| `tower_garden` | Garden building | 2 G | 2 | 3 | 11 | 360 | 1/district |
| `tower_clock` | Clock Tower | 3 G | 2 | 3 | 12 | 540 | 1/city |
| `tower_twin` | Twin Towers | 5 G | 3 | 4 | 16 | 900 | 1/city |
| `tower_crown` | Crown Tower | 7 G | 3 | 4 | 18 | 1,260 | 1/city |
| `landmark_dawn` | Dawn Tower | 10 G | 4 | 4 | 0 | 1,800 | 1/city; landmark is only decorative, the roof light lights up at the end of the session; Can be placed in any open area with 4 squares and 4 empty capacities |

**Services and consumables.** Defense, damage, and recovery effectiveness values are taken from the agreed defense notes. Category link pricing and limits are as follows.

| ID | Section | Price | Location or limit |
|---|---|---:|---|
| `utility_pack` | An electricity and water package adds 72 hours | 1 C | Maximum inventory of 144 hours/area, can be purchased when ≤ 72 hours remain |
| `defense_supply` | 1 package of defense supplies | 1 C | Stores up to 3/area, used when military events are appropriate |
| `police_post` | Police station | 1 S | 1 police position/zone, K2 or higher |
| `police_hq` | Raise the police headquarters | 3S extra | Immediately raise the station position, K2 or higher |
| `guard_outpost` | Military pin | 1 S | 1 army position/zone, K2 or higher |
| `guard_barracks` | Raise the barracks | 2 S extra | Immediately raise the defense post position, K2 or higher |
| `guard_command` | Raise command post if included in the first version | 5S extra | Immediately raise the barracks, K3 or higher |
| `move_structure` | Relocation of permitted works to new plots | 1 C | Check capacity and position; damage associated with the project |

- **10 C** to buy Corrugated Roof Market, or 1 C corrugated iron tent + 2 C wooden house + 3 C alley house cluster + three utility packages of 3 C + one defense package of 1 C. Utility packages in the basket are gradually purchased budget, subject to reserve limits at each time. Material packages are only effective when there is a suitable defense zone.
- **10 S** buys Central Station, or 2 S apartment building + 1 S brick house + 1 S police station + 1 S military post + 2 S barracks lift + 3 S capacity lift station. For example, the second basket assumes a valid K2 or higher, with cells, service locations, and loads. Fees for opening the area and electricity and water are calculated separately. With 10 C, we can only build lower and feed the opened area. With 10 S can choose to spend on urban depth and defense, or a visible civilian symbol.
- **10 G** buys Dawn Tower, or Twin Tower 5 G + Clock Tower 3 G + garden building 2 G, distributed across three 4-load zones or across two zones when the zone containing two of them has increased capacity and has enough load. The 10 G tower has a high body that stands out on the low range and a bright spot at the end of the session, still favoring the honor and skyline. This milestone does not condition electricity, water, defense or recovery. Players can build small buildings at 1 G right in K1, or mix low houses with towers at 2/3/5/7 G levels. If there are exactly 4 consecutive cells and 4 loads left, Binh Minh Tower does not ask for a fee other than 10 G; If the first area is full, choose a lot in another area or move house.
- To keep the price correct even if the city falls, each purchased object retains the right to rebuild at `building_id` and the original price. The ruins still occupy the square. If demolished, receive 0 coins. The right to rebuild the gold model is still tied to the number of copies purchased, restored according to the level of the damaged module with C/S. A golden coin marks an object or ruin location rather than multiplying into multiple buildings each time a square is cleared. When removing a gold plate to rebuild in another location, only activate the same permission after confirming the rebuild cost and valid placement.

### Gaps

- Price and size are trial V1 parameters. Testing with a small screen and running for many days confirms that 10 G is an attractive milestone, and 10 S is attractive enough when compared to a basket of many projects.

## Which school schedule can feed the city and how much pressure does the stockpile create?

### Takeaway

A stable area costs about 2.33 C/week in the long term. The 144-hour reserve limit requires a visit to the city, while the schedule of 3 30-minute sessions per week can still buy investors and accumulate if maintaining an area.

### Cited Findings

- *Cities: Skylines II* developers calculate expansion costs right on the UI so players can consider the possibility of maintaining the newly opened area. Starting plots are exempt from that land fee. [Paradox of land maintenance costs](https://www.paradoxinteractive.com/games/cities-skylines-ii/news/tile-upkeep-explained)
- Remember last time modeled a 14-day block and found the 48h threshold caused 3×30/week learners to lose 7 days of utility, while an initial donation and 72h plan allowed gradual accumulation. [Previous report](<../../reports/Kinh tế thành phố PitoRealm.md>)

### Inferences

- Each zone is running its own reserves in real time. 72h package connects to balance when ≤72h remaining, maximum 144h, refuse to buy over capacity instead of losing part of the package. Manual loading button uses C even though there are many S/G left. Players can enable auto-reload immediately after **each successful payout session**. When turned on, the app considers zones that are operating and have reserves of ≤72 hours, loading exactly one total package for the zone with the fewest hours, if wallet C is enough. This payout and session code are unique, use the option that the player has agreed to, prioritize the zone with the fewest hours then the zone ID; does not run in an absent background task and does not redeem itself. Unlike increased load, the operating fee for each zone is fixed at 1 C/72h in all three load levels 4/6/8. With 60 C converted from 10 G, the total number of packages that can be purchased is equivalent to 180 days for one area, but you can only pay 6 days in advance, and the app does not deduct each package when the player is absent. Players can use their savings by going back to manually top up. In the long run, if they want to buy more or cover costs, they still need to complete the sessions.
- **28-day model** calculated each day using JavaScript. All cases are booked on D1, and the first day is covered on days 1–3. Players manually top up when depleted on D4, 7, 10, 13, 16, 19, 22, 25, 28. Income on the same day comes before the top up deadline, only K1 area is active, no defense, buying more houses, exchanging gold or anything else. People learning silver exchange one silver coin when they don't have enough money in reserve and keep the remaining silver. Repeat the same thing every week.

| Weekly calendar | First house | D7 | D14 | D28 |
|---|---|---|---|---|
| D1/3/5 30 minutes each day | tent 1 C | 0 C | 1 C | 2 C |
| D1–5 30 minutes each day | tent 1 C | 2 C | 5 C | 10 C |
| D1/3/5 each day 60 minutes | brick house 1 S | 1 S | 3 S | 6 S + 1 C |
| 30p in D1/3/5 and 60p in D2 | tent 1 C | 1 S | 2 S + 1 C | 4 S + 2 C |
| 30p in D1/2/4/6 and 180p in D1 | tent 1 C | 1 G + 1 C | 2 G + 3 C | 4 G + 6 C |

- Each term is 28 days long using nine paid packages and one introductory package. Defense supplies can be spent additionally, according to the number of preparation events. The two areas cost 4.67 C/week on average for electricity and water. With an example budget of 1 C/week of additional supplies, about 5.67 C/week is needed in the long term, so a 5 × 30/week schedule requires increasing the number of sessions, changing S, or delaying the opening of two wards. The initial cost of opening K2 is 4 C including the first package. Players can reach the 360 ​​minute mark but not open it, still maintain a zone and choose to increase capacity or enrich the street shape. The available landmark does not trigger a hazard if the area has not been opened under defense rules.
- The minimum 10G mark is ten 180p sessions. One long session/week reaches 10 G at week 10 if kept all the way. The 3 × 60p/week learner scored 12 S in 28 days but only kept 6 S + 1 C behind the initial house and maintained a zone. This is why there is a 1–3 S step rather than having all the silverware wait until 10 S. With 5 × 30p per week, the remaining 10 C after D28 is enough to buy the market, but the buy screen needs to show the district only has two days of reserve left at the D28 end of the model.

### Gaps

- The 28-day model audits expenditure sources according to the stated rhythm. Damage, station failure, delayed school schedule, defense phase, additional purchases and recovery costs are included in separate scenarios under the defense section. It is recommended to realistically test the milestone of losing service after 6 days of no visit, the conditions for opening K2 area, and see if short-term users stay interested when the balance reaches 0 like D7.
