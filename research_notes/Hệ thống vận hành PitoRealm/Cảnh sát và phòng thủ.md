# PitoRealm police, military and events

## What role do the police, military and corrections play?

### Conclusion

The police and police are a civilian force in the system, handling incidents within the neighborhood. The army is a defense force against fictional external threats. The repair team is a building restoration command paid directly by the player and can be used even when the city loses service.

### Source detected

- Cities: Skylines II's dev diary describes the local police station cover layer and other patrol layer, which can limit official vehicles to assigned zones. The same system places firefighting in a separate service, demonstrating the benefits of a simple role list and easy-to-read scope. [Paradox, City Services](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/city-services-districts-policies) · [Paradox, Traffic AI](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/traffic-ai)
- Desktopia places a pixel village under the screen and recruits and upgrades soldiers to protect the village. Dangerous waves increase as the village grows, and buildings can be damaged by incidents or enemies. This is a close comparison because it's the same desktop context. [Desktopia](https://store.steampowered.com/app/2018130/Desktopia_A_Desktop_Village_Simulator/)'s Steam page
- Kingdom Two Crowns takes the form of defense by recruiting people and building fortifications on a horizontal strip of pixels. The Conquest Devlog describes performance drops while away, including collapsing walls and unit loss. Well-built defenses leave plenty of room to continue, fitting the idea of ​​returning to restore the city. [Kingdom Two Crowns](https://kingdomthegame.com/kingdom-two-crowns/) · [Devlog Conquest Update](https://store.steampowered.com/news/posts/?appids=701160&enddate=1634310001&feed=steam_community_announcements)

### Proposed design

When area 2 has active population, open the city protection list. Zone 1 was not included in the attack target list in the trial, but was still out of service and damaged due to lack of maintenance. Each zone from number 2 onwards has one civilian support cell and one military support cell. These two cells are separate from the area and housing load. A structure only protects its area. The images of vehicles and units on the street are effects of the state, not simulating each person's path to calculate results.

| Recommended code | Construction | Price | Right shoulder point when intact and with service | Function |
|---|---|---:|---:|---|
| police_post | Neighborhood police station | 1 silver | 2 civilian | Patrol and handle situations in the area |
| police_hq | Central police station | Add 3 silvers behind the station, total 4 silvers | 4 civil | On-site replacement, can handle serious civil situations |
| guard_outpost | Military pin | 1 silver | 1 outer defense | On duty, can be used for defense reserves |
| guard_barracks | Barracks area | Add 2 silvers after the pin, total 3 silvers | 3 outer defenses | Replace in place, resolve the alarm beyond the low level with a base point |
| defense_supply | Defense supply package | 1 copper | +2 in an outside defense breakdown | Put it in the area's private storage, capacity 3, maximum use one package per incident |

The station/post has a basic team installed. The cost of maintaining the platform is still 1 copper/72 hours of the area, there is no separate salary line for each unit in the trial version. External defense costs are incurred if the system needs to use purchased supply packs. Civilian incidents use invested patrol capabilities, not military forces. Supplies are in the warehouse, do not exchange silver/gold to buy them yourself. If the purchase order exceeds the capacity or balance, it will be completely rejected. Do not add station points in other areas or mistakenly add military troops to civil incidents. Purchases of posts, bolts, upgrades and supplies take effect immediately after a confirmed transaction outside the session, or after the session ends. The final version may have a higher level center, but the high level price needs to synchronize the total portfolio, not opening a separate defense 10 silver mark here.

### Space

Comparative games demonstrate that the service, defense, and decline model has precedent. The prices, points and developments above are suggested parameters for PitoRealm, not data balanced through playtesting.

## When does a random event occur and what are the results?

### Conclusion

Qualifying time, incident type, and destination zone can be randomly generated, then saved as an alert 24 hours in advance. Resource deductions and damage from a calculation can be viewed before the problem occurs, helping players decide how to prepare between sessions.

### Source detected

- Against the Storm increases Hostility as it expands and uses the Hostility layer to enable or disable Forest Mysteries. Created effects are introduced and appear in the HUD. The interface update clearly separates seasonal and Hostility activation conditions in the tooltip. PitoRealm can inherit the principle of reporting conditions and risk levels, while about 24 hours is the new proposal. [Eremite Games, Hostility and Forest Mysteries](https://eremitegames.com/recipes-cookbook-update/) · [Eremite Games, how to show activation conditions](https://eremitegames.com/stormbird-update/)

### Proposed design

There is a maximum of one warning pending for the entire city. The target area must have a serial number of 2, be active, have at least one ruined house, and have a valid target in the area.

| Code in sampling order | Name on HUD | Processing group | T risk score | Weight | Open when | Maximum number of targets, range |
|---|---|---|---:|---:|---|---|
| LOCAL_VANDAL | Vandalizing the neighborhood | Police | 2 | 35 | Zone 2 is eligible | 1 house of all levels |
| OUTER_PROBE | Swarm of lost robots | Army | 3 | 35 | Zone 2 is eligible | 2 houses of all levels |
| LOCAL_BREAK | A raid on a residential area | Police | 4 | 15 | There are at least 3 active zones and valid targets | 1 house of all levels |
| OUTER_WAVE | Group of wild robots | Army | 5 | 15 | There are at least 3 active zones and valid targets | 2 goals, houses of all levels or existing electricity/water stations |

The situations are all in the form of effects and calculations of the fantasy city. When zone 2 first starts operating, the first alarm marker is that time +48 hours + an integer hour from 0 to 48. After an alarm closes, the next alarm marker is the scheduled settlement time +120 hours + jitter 0–48 hours. When an alarm is issued, set the incident time = time of alarm +24 hours. The two incidents are at least 6 days apart, usually about 7 days if the player accesses the app regularly. Delay alerts if the conditions are not met or the user has not re-engaged with PitoRealm. In-app transactions such as opening a panel, starting or completing a session can all be checkpoints. Existing alerts still arrive on schedule even when the app is closed.

Extract function for trial `draw(label) = UInt32BE(SHA256(UTF8(citySeed + "|" + eventSeq + "|" + label))[0..3])`. `citySeed` stores the city constant and `eventSeq` starts at 1. Use `delay` with modulo 49 to extract jitter, `kind` modulo the weighted sum of qualified types to select the type. After eliminating invalid zones, keep the row order of the table. Use `district` modulo the number of candidates sorted by ID to select the area with objects for the selected type. Select a non-duplicate target list from ID-sorted projects, using `target:0`, `target:1`, modulo the remaining list after each selection. Save type, threat strength, area, target order, reported time, arrival time and data for control. When the app closes past a certain point, keep the unused sequence number to warn you first after returning to keep the same jitter withdrawal. When there are no valid saved targets at the settlement time, record the result of canceling the incident and keeping the materials intact, then switch to waiting for the next warning.

With test seed `pito-demo`, event 1 has `draw(delay)=4107584958`, jitter 22 hours. `draw(kind)=2164855573`, remainder 13 when divided by 70, give LOCAL_VANDAL if only two zones are enough. If the player interacts at the right time, the warning appears after 70 hours from the moment area 2 opens, ending after 94 hours. The second time has a jitter of 29 hours and the balance selects type 46, giving OUTER_PROBE if there are still two zones. The earliest transmission of the second time is hour 243 and the earliest settlement is hour 267. The above values ​​were calculated from SHA-256 using Node to use as test data.

Basic point `P` gets the right force, right zone. If the station/post is damaged **or** the area lacks at least one essential service, deduct 1 point from all, floor 0 and do not accumulate two sources. Ruins have 0 points and cannot activate supply packages. For military forces that are still qualified to operate, have warehouses with correct packages and incidents, try the results in advance at `P+2`. Only spend one bale purchased if the number of affected targets decreases. The warning level in the UI is calculated using the same formula as when viewing, and the result is finalized according to the on-time status of the incident.

```text
gap = max(0, T - protection)
hits = min(event.maxTargets, eligibleStoredTargets.length, ceil(gap / 2))
```

Apply exactly one damage step to each target at the top of the list among `hits`. The incident did not spread to other areas. The intact structure turned into damage. Damaged buildings can become ruins. Filter ruins and demolished structures from the list at the time of finalization. If you run out of objects, the result is 0. Condition and record effects in the same transaction with a unique key by eventId. Results that occurred during the session show a static state marker; Detailed reports queued up after the session.

| Contrasting example of the same type: Swarm of stray robots, T=3 | Score in the correct group | Results with 2 valid houses |
|---|---:|---|
| Install the Central Police Station at civilian point 4, without military forces | 0 | The two houses each have one level of damage |
| The army pin is intact, missing parts | 1 | One house is one step down |
| Same lock, one package left and full electricity and water | 3 | Use 1 package, both houses are intact |
| The barracks are intact | 3 | Both houses are intact, keep the package if any |
| Damaged post, one supply pack | 0 → 2 | One house takes one level of damage; use the pack because it saves one house compared with the original two |

What needs to be looked at in the balance sheet is the ongoing fee per zone, not the one-time station purchase price. Two average districts `2 × 7/3 = 4.67 copper/week` for electricity and water when maintained for a full day. Storing one bale per week brings a conservative budget to about 5.67 copper/week. 6 30 minute sessions/week generate 6 coins and a surplus of about 0.33 coins/week in that full scenario. A schedule of 5 30-minute sessions and one 60-minute session can be maintained with one silver exchange down to two coins, but must include an additional silver accumulation rate to buy posts/pins. The 72 hours of free reserves belong to the first zone and can only be activated once, the second zone requires a pre-announced budget. Withdrawal of civil warning and external defense in zone 2 is 50/50 according to the table. With a reserve lock, the average lawsuit fee is about 0.5 copper/week if the interaction is equal, all batches must use the package, and damage is not included. For fully serviced barracks, the OUTER_PROBE type will be blocked with base points. This is an option to periodically save money by investing in silver, while the OUTER_WAVE type at a later stage requires additional bales.

According to the proposed list, opening area 2 costs 3 copper for survey and 1 copper for the first electricity and water package, not including housing. From the time the area has an operational house, the first batch will be available within 72 hours at the earliest, overlapping with the reserve deadline if the package is started at the same time. The confirmation panel should show that the package will run out and area 2 can be attacked. The budget to prepare two groups is **6 coins + 2 coins, not including the house and operation of area 1** including 4 coins to open the area, 1 coin to charge the meter and 1 coin to bale, along with 1 coin to post and 1 coin to close. It is possible to open in advance with a minimal budget, accepting the possibility of damage while continuing to earn. Adequate preparation can prevent both first-level warning incidents, provided electricity and water are recharged on time. With a schedule of 5 30-minute sessions and one 60-minute session, converting silver yields 7 copper/week if needed, enough to spend 5.67 copper, but the buying/fixing rhythm requires holding silver during the weeks of gathering capital.

### Space

Probability, difficulty and budget are the test model. It is necessary to verify that the warning time is enough for learners following a schedule of several sessions/week to prepare, and see how a schedule of missing a few days affects the ability to recover. In case few users need to compare 24-hour to 48-hour alert levels in testing, keep 24 hours as the default value of this specification.

## Loss of service, damage and return after absence

### Conclusion

Accidents and lack of maintenance both cause homes to deteriorate right on the pixel strip, while the minutes and ownership of the opened model are saved for a long time. Players can learn to earn coins even when the whole area is in ruins.

### Source detected

- Cities: Skylines II depicts buildings deteriorating and abandoned due to lack of maintenance. The Kingdom Two Crowns devlog depicts tangible decline from when the player is elsewhere and intentionally preserves a portion of the results in order to continue. [Paradox, Zones & Signature Buildings](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/zones-signature-buildings) · [Kingdom Two Crowns, Conquest Update](https://store.steampowered.com/news/posts/?appids=701160&enddate=1634310001&feed=steam_community_announcements)

### Proposed design

Save separate physical state from service state: `intact`, `damaged`, `ruined`. Areas with power/water outages change lighting and signs immediately. From the time the first essential service is continuously lost, 48 hours reduce the intact structures affected to the level of damage, and 168 hours reduce the abandoned part to ruins. Each milestone creates an effect at a minimum level, so updating iteratively at the same time only gives one result. Repairing service sources during power outages is permitted. Recharge the electricity and water package to brighten the project when the sources have been restored. Place a home repair order when the area has both services. If the entire citadel is in ruins, new recurring costs will stop being incurred. To reactivate the zone, repair the station if it is broken, recharge an electricity and water package and repair or build at least one inhabited house. This recovery can be prepared when the area is temporarily suspended and applied when conditions are sufficient. The load level and location set can be for ruins to restore in place, in sync with the catalog core.

| Category | Slightly damaged → intact | Ruins → intact |
|---|---:|---:|
| House bought with copper | 1 copper | 2 coins |
| Houses are purchased with silver, stations and defense points | 1 copper | 1 silver |
| Buildings/constructions buy gold | 1 copper | 1 silver + 2 bronze |

Modify the transaction status and subtract the correct number of coins. Orders to correct insufficient funds are rejected and all balances remain intact. Keep the right to sample the gold, do not collect the gold when restored. Keeps accumulated study minutes, routes, opened landmarks, accident history and new session rights. Damage does not directly deduct coins from the wallet. Isolate visual effects in play: lights out indicate lack of service, cracked roof/truss indicates damaged house, brick floor as ruins, a static icon records a warning. The learning loop side only updates a brief static image, the admin screen shows details filtered by area after the user opens it.

After absence, apply saved service milestones and alarms in UTC real-time order; If the time overlaps, update the service/integrity first and then consider protection. Calculate at most one alerted attack incident, record a result, and do not redraw unreported attacks. If eligible to issue a new alert as soon as the user opens the panel, the entire 24-hour preview window starts from the new occurrence. The depopulated area only has decay/recovery information and no new warnings are received. Reactivating the zone does not reissue the starter pack and does not delete the incident number.

It is necessary to check the following cases: at exactly 24 hours, editing after the calculation time will not change the result; run twice with same eventId except one event; Force exit when warning appears, reopen timer will not change; Exchanging money at the same time as buying and selling each valid order has no negative wallet; Fire/loss of power before the final warning causes points to drop; show a warning when a session is running without requiring a click; Absence of seven days only results in a reported attack; All houses of all levels can be returned with clearly stated materials.

### Space

Recovery costs and the 48/168 hour threshold need to be compared to actual shifts. For items that cost 10 gold, retaining the right to rebuild is a rare achievement. You can measure the number of short sessions to recover from nothing and the visibility of damage after viewing a demo at the correct taskbar size.
