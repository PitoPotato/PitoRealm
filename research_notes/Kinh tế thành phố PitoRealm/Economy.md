# Monetary economics and housing

## What should each type of coin build?

### Takeaway

Both copper, silver and gold pay for **actually inhabited housing**, from corrugated iron shacks to apartments and skyscrapers. Proposal to keep three independent balances and use low-cost houses for residential areas with low capacity, silver houses for denser areas, gold houses for skyline creation projects.

### Cited Findings

- Ubisoft instructs *Anno 1800* to retain farmers despite opening laborers and craftsmen because each level has its own job. In *The High Life*, buildings go up with extensions, increasing population and generating more demand. This is a precedent for low and high areas having the same function. [Ubisoft about residential groups](https://news.ubisoft.com/en-ca/article/6z7wAll2mXTdQtp79h2B2x/anno-1800-console-edition-4-tips-for-getting-started) · [Anno Union about buildings](https://www.anno-union.com/devblog-skyscrapers/)
- *Cities: Skylines II* has private houses, townhouses, apartments, mixed-use houses with ground floor shops and low-rent houses. Building levels vary in appearance and cost, along with iconic buildings with unique opening conditions. [Paradox on subdivisions and symbolic works](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/zones-signature-buildings)
- Digital Extremes describes Ducats as its own currency for Baro Ki'Teer's catalog, which includes specialized map versions. This mechanism illustrates tying a group of items to a currency. It does not provide proof of PitoRealm's rates or learning mechanism. [Warframe about Ducats and Void Trader](https://www.warframe.com/en/news/meet-the-void-trader-baro-kiteer)
- Machinations models generation, reserve balance, consumption, and conversion as different components. This way of distinguishing flows can be applied to three balances, the source is the completed session, and the expenditures are construction, operation, and repair. [Document Machinations](https://machinations.io/docs/framework-basics)

### Inferences

- The rule remains the user's preference: choose 30, 60, or 180 minutes before the start of the session. Completion will receive exactly 1 copper, 1 silver or 1 gold respectively; Cancellation sessions receive 0. Each option is a separate session: 6 sessions of 30 for 6 coins, 3 sessions of 60 for 3 silver and 1 session of 180 for 1 gold. You can choose a long session from the beginning, even when the city is out of power. Conditions for placing buildings and conditions for receiving gold are two independent decisions. It is possible to receive multiple private sessions in one day if each milestone is met.
- Suggested test exchange rates **1 gold → 3 silver and 1 silver → 2 copper**, due to the conversion down to the correct durations (180 minutes, 3 × 60, 6 × 30). Long sessions carry the option to keep rare coins or downgrade, along with the risk of losing all rewards if canceled. Show balance and redemption results before confirmation. Premium wallets do not transfer automatically to pay daily expenses; Only exchange when the player takes the initiative, and will not refund the higher face value when destroying the house.

| Price for testing | Housing can be purchased | Additional uses |
|---|---|---|
| 1 copper | One-story corrugated iron tent or wooden hut, 1 household | Electricity and water package, minor damage repair, simple roof decoration |
| 2 coins | Expanded wooden house, 2 households | Street lights, fences or small guard posts share the same price group |
| 1 silver | Old brick house with two to three floors, 3 households | The water and electricity station and the patrol are two separate purchases |
| 2 silver | Old four-story apartment building, 5 households | The market with houses above is a variation for later expansion |
| 1 gold | First residential building, 10 households | Buildings can be built immediately on suitable lots in the first area, on roads that are already open and have expected capacity |

- Each level has a different look in the pixel range: a lopsided corrugated iron roof and a streak of light, a brick house with cascading windows, a building that rises up and can be seen from the corner of the eye. The house chooses its own location; The traces of each session are still visible in the city in the form of an open road/plot according to the total minutes completed. To the point of spending all on electricity and water, the site still sees progress, surpassing the stage where all short-term income is spent on maintenance. This land cannot be converted into coins.
- Keep your home useful for the future by keeping it small, low-load, and easy to repair. Sample plan uses load 1 for tents/wooden houses, 2 for brick houses/small apartments, 3 for high-rise buildings. The starting area can test a maximum of 4 loads to accommodate a tent and a building, or a cluster of tents and a medium house. The budget scenarios below are all within the capacity of the first zone.

### Gaps

- The above prices, number of households, loads and exchange rates are design hypotheses. Sources for the reconciliation mechanism, have not provided PitoRealm user behavior data or are willing to extend sessions for gold.
- There is no evidence to determine how often gold is traded or to set a more reasonable exchange rate. Observe the number of times users exchange money themselves, the number of times they exchange gold to save the area, and the number of houses built according to each learning rhythm in the test.

## How much maintenance does it take to study for a short time and still be able to build a house?

### Takeaway

It is proposed to start with an area that has 72 hours of reserve available from the time of purchasing the first home, then 1 copper recharges 72 hours of electricity and water for that area. A 14-day simulation experiment shows that people who study 30 minutes five days/week can still buy a house and have leftovers, while people who study three days/week can raise and accumulate slowly.

### Cited Findings

- Paradox said that the original map of *Cities: Skylines II* is exempt from a map fee and expansion fee that increases with size to create choices about whether there is enough capacity to support the additional land. This is the reference basis for separating the familiarization phase and difficulty when opening additional areas; That map fee is different from PitoRealm's electricity and water fee. [Paradox about Tile Upkeep](https://www.paradoxinteractive.com/games/cities-skylines-ii/news/tile-upkeep-explained)
- *Cities: Skylines II* describes lack of water/electricity causing reduced activity, residents may leave the city; Economy 2.0 logs indicate that the building will gradually deteriorate if maintenance is not paid in full and may collapse. The developer also raised the possibility of temporarily closing the project to reduce costs. [Electricity and water](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/electricity-water) · [Maintenance and construction status](https://www.paradoxinteractive.com/games/cities-skylines-ii/news/dev-diary-economy-part-two)
- Ubisoft Mainz noted that they tried many levels of building maintenance costs, then added cost options. This reinforces the practice of keeping a deliberate testing cadence for 48 and 72 hours instead of borrowing rates from another game. [Anno Union on balancing buildings](https://www.anno-union.com/devblog-skyscrapers/)

### Inferences

- **Assumed simulation, tested with JavaScript in steps of one day.** Player builds first coin house on day 1, after first session. Pre-supplied packages run on days 1–3, collected with new coins on days 4 and 7, then 10 and 13. Allows proactive top-up early or self-loading with available coins, in simulation of the day's session calculated before the same-day payment milestone. All scenarios are kept in zone 1 capacity and have not activated advanced defenses. The following balance only excludes the mentioned projects and electricity and water packages. Model refers to days to check prices. Products should be calculated according to timestamp, avoiding time zone changes that cause reserve deviation.

| Learning rhythm | Transaction book week 1 | Weekend balance 1 | Leftover at the end of week 2 if rescheduled |
|---|---|---:|---:|
| 5 × 30 minutes days 1–5 | Get 5 coins. Day 1 of setting up a tent costs 1 copper. Days 4 and 7 deposit a total of 2 coins | 2 copper, enough to buy a wooden house or two tents if you don't want to keep a spare | 5 copper |
| 3 × 30 minutes days 1, 3, 5 | Set up tent on day 1. Coins on day 3 are for day 4. Coins on day 5 are for day 7 | 0 copper, the street is still bright | 1 copper |
| 3 × 60 minutes days 1, 3, 5 | Day 1: Use 1 silver to buy your first brick house. Day 4 proactively exchange 1 silver for 2 copper and pay for 2 installments | 1 silver | 3 silver |
| 4 × 30 minutes + 1 × 180 minutes | Day 1, spend 30 minutes setting up a tent, then complete the gold session and buy a building for 1 gold. Study for 30 minutes on days 2, 4, 6. Reload on days 4, 7 | There are tents and buildings, with 1 coin left over | No need to repeat gold sessions to raise buildings. With 4 additional 30-minute sessions, at the end of week 2 there will be 3 copper, if the area is still at capacity and there are no other expenses. |

- **Day 7 notes.** Day 1, 30 minutes of class to buy a tent. Day 2: Study for 30 minutes and keep 1 coin. Day 3: Study for 180 minutes and keep 1 gold. Day 4 use only copper to deposit. On day 7, the reserve is 0, the player has 1 gold but 0 copper, so the area is dark if he keeps the gold. You can complete a 30-minute session to restore, or proactively exchange 1 gold for 3 silver, exchange 1 silver for 2 coins, then spend 1 coin and keep 2 silver + 1 coin. Use the socket/light icon with remaining hours to select information.
- **Compared to 48 hours.** With a short three-session schedule, if you start with 48 free hours and each 48-hour recharge, the fee falls on days 3, 5, 7. Coins on day 1 buy a tent, coins on days 3 and 5 are enough for two recharges, the street loses power on day 7. After the first cushion, 7/2 = 3.5 coins per week is 3 coins higher than income before defense. If electricity and water each have a separate 48-hour bill at the same price, the two types alone cost an average of 7 copper/week. Using a package that includes electricity and water, gives a different picture in the situation of station failure, allowing the difficulty to increase when buying more zones or choosing projects that consume capacity rather than starting with two types of debt.
- With a 72-hour rhythm, after the pre-supply period, each area costs 7/3 copper/week on average. The two areas spend about 4.67 copper/week just to keep the lights on. A defense round with an additional 1 copper is estimated for a total of about 5.67 copper for the two zones. Five short sessions per week only bring in 5 coins, so only open area two after the player has seen the estimated cost, with the option to keep a small area. Try defending after opening area 2, check the conditions to maintain that with defense from 1 silver and supplies 1 copper each round. It is possible for copper fences/civil defense posts to block a light wave outside the basic area. Materials are only deducted when the event is resolved, with advance notice and self-processing to maintain the learning rhythm.
- Order of degradation test: when the reserve is exhausted, turn off the light immediately; After 48 hours of lack of service, the house is vacant/damaged; After 7 days of continuous service outage, an area that had not yet been saved turned into rubble. Final timeline and defense design. Load the package to restore original home operation; slight correction added 1 copper; Repair a basic pile of rubble for 1–2 coins depending on level; The building model has been kept as drawings/textures and rebuilt with copper/silver materials after having the infrastructure. Going back to school pays the cent even if nothing has been fixed, so there is always a way to recover and not accumulate debt when the electricity is gone.

### Gaps

- The test only checks the accounting and sequence according to day ticks in the first zone; Haven't run the detailed capacity, failure probability, failure rate, session dropouts or random class schedule. The numbers on the damage mechanism and salvage costs need to be tested.
- It is necessary to check the percentage of buyers who get their first settlement after one session, the number of people who only have enough to pay the fee after two weeks, the number of days without power, the frequency of gold exchange due to lack of reserves, and the return rate after a power outage or ruin. These are testing criteria, not real user results.
