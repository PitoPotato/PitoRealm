# Pixel city strip and focus session

## Which desktop model is closest to PitoRealm?

### Takeaway

Lowtown shows how to make a pixelated skyline in the dock next to the taskbar. Desktopia is closer in terms of building and defense decisions, while Rusty's Retirement and My Little Life show how to reduce the need for attention while the user works.

### Cited Findings

- **Lowtown by WizardingGames.** The 2D pixel strip above the Windows taskbar evolved through seven eras, from canvas tents to wooden houses, brick houses and steel-glass buildings. People built it themselves, the window lights up at night, the game window lets you click through and dims near the cursor. The developer describes the game as a self-running simulation, with no fighting or losing. The official page has a "Download Lowtown Demo" section and the full version is scheduled for February 11, 2027. SteamDB records Free on Demand demo pack, AppID 5441710. [WizardingGames Steam page](https://store.steampowered.com/app/5425240/Lowtown/) · [SteamDB demo pack](https://steamdb.info/sub/1878028/)
- **Desktopia.** Simulation of a medieval village evolves at the bottom of the desktop, with scene resizing and always on another window option enabled. Floating panels can be moved and resized. Players recruit and upgrade soldiers, participate in combat or let NPCs take action. [Developer Desktopia](https://store.steampowered.com/app/2018130/Desktopia_A_Desktop_Village_Simulator/)'s Steam page
- **Rusty's Retirement.** The farm scene runs in a strip below the screen. There's zoom and a mode called Focus Mode that slows down production, and the robot takes care of the garden on its own between player checks. This is an example of how to regulate the level of movement, while the economic core is the production and sale of agricultural products and fuel in the game. [Mister Morris Games' Page](https://mistermorris.games/) · [Steam Page](https://store.steampowered.com/app/2666510/Rustys_Retirement/)
- **My Little Life.** The developer positions the game as a simulation of a character living at the bottom of the screen. Characters live on their own, players make important decisions, and the game is designed to avoid large popups or situations that need to be handled immediately. [9FingerGames](https://store.steampowered.com/app/2834600/My_Little_Life/) Steam page
- **Townlet.** Windows pixel village strip features a character seven pixels tall, starting from a bonfire and expanding into a ramparted town. The public documentation says it appears on the desktop and fades out when the window is opened full screen. This is a very small image example that still shows the inhabitants, scale and landmarks. [Developer Steam page Townlet](https://store.steampowered.com/app/5465230/Townlet/)

### Inferences

- Propose a horizontal road base. Use **roof shapes, heights and materials** to delineate your home even when all the windows are off. The copper house has a corrugated iron roof, patchwork wooden walls, and a four-level house. Silver includes 2-3 story brick houses, row houses, and low-rise apartments. Gold creates a clear highlight with the glass building. Construction level and operational status require two different sets of signs.
- Suggested prioritizing a corner or a short segment found next to the taskbar when using another app. When studying, the click strip outside the timer button or the point to open the control panel is specified. Construction, inventory and defense boards open when the player actively clicks, prioritizing management before and after the session. The scene being learned only holds Pito, a timer, some slow motion, infrastructure status, and a scheduled threat marker.
- On Windows, it is necessary to distinguish floating overlays from AppBars that reserve space on the desktop. With the goal of less interference, try overlay anchoring to the desktop workspace first. Microsoft documentation describes the AppBar as taking a portion of the desktop area for itself and points to GetMonitorInfo to retrieve available workspaces. [Win32 Application Desktop Toolbars](https://learn.microsoft.com/en-us/windows/desktop/shell/application-desktop-toolbars) · [SHAppBarMessage](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shappbarmessage)

### Gaps

- Lowtown has not been installed and tested yet; The basis for the demo is the download section on the home page and the package metadata. There has been no real-world testing of how taskbar edge strips interact with Chrome maximization, auto-hiding taskbars, high DPI, or multiple monitors in PitoRealm's environment.

## How to make progress and deterioration visible?

### Takeaway

Separating the accumulation from the operating state is a key decision. The shape of the building shows the growth that has been built, the open road shows how many hours have been built up, and signs on site indicate which areas need treatment.

### Cited Findings

- Lowtown uses the process of changing materials and building shapes to represent stages of development. Windows turning on at night is also a life effect that can overlap with electricity signs, so if using window light to read lack of electricity, the PitoRealm design needs to make the context clear. [Steam Lowtown](https://store.steampowered.com/app/5425240/Lowtown/)
- Microsoft's game accessibility guidelines call for avoiding using color as the sole indicator. The Windows instructions also note the contrast of numbers and letters, high contrast support, and DPI. [Xbox Accessibility Guideline 102](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/102) · [Windows Inclusive Design](https://learn.microsoft.com/en-us/windows/apps/design/accessibility/designing-inclusive-software)

### Inferences

- It is recommended that each valid reward session also advance a section of **roadbed, landmark or plot of land** based on the number of minutes completed. Buy your own house with coins. Thanks to that, the session that just ended still leaves a trace when the coins are spent buying electricity and water. Suggesting the street is longer left to right, the completed areas are clustered at the beginning of the strip, the current area is the main occupied part. A total amount of time can be opened in the form of a legend to answer exactly how long it took to study, because two people studying the same amount can construct things differently.
- The proposed **lack of electricity** is indicated by a row of unlit windows with a disconnected electric spark icon. **Lack of water** is indicated by a low water tank or fountain with an empty drop icon. **Hazard** has an icon and expected time. **Abandoned** currently has door panels, **damaged** has broken roof or repair truss. The important condition must be distinguished in black and white photos. Prioritize a zone mark instead of a separate number on each unit.
- Residents can be animated by a few short animations. When learning mode is on, reduce the number of simultaneous movements and report via a static icon. At the end of the session, collect the changes into exactly one line, for example "+1 coin, open the land plot, 2 days of water left", to save time on operations.
- Verify the proposal with a photo at actual display size, open with the learning app. In one glance of about 3 seconds, the tester must correctly guess the more developed area and correctly point out one problem. Try a grayscale image for status signals, reduced size at 100% and 150% DPI, and a session start sequence when the overlay is on the learning window. These checkpoints are proposed design criteria, not test results.

### Gaps

- There is no evidence for the optimal number of tiles, pixel height, or three-second threshold for PitoRealm users. This is a hypothesis that can be tested via mockup, then tested on the Windows desktop.

## Hook a reward into the session while still keeping the pace steady?

### Takeaway

The latest applications demonstrate a design that combines a focused session with a visible change that has precedent. They do not demonstrate a losing mechanism or that the three types of coins improve learning.

### Cited Findings

- **Pixeldoro** attaches Pomodoro to coins used to buy furniture, decorate or open rooms, then rearranges in edit mode. The official page has a screen shot of receiving coins when the session ends. [Pixeldoro](https://pixeldoro.io/)
- **Focus Grove** pairs Pomodoro and to-do lists with an under-screen farm simulation. The developer page describes completing real-life tasks to unlock rewards and expand the farm, but does not describe the three-currency rule or losing buildings for skipping sessions. [Steam Focus Grove](https://store.steampowered.com/app/4030830/Focus_Grove/)
- **Pomogame** depicts the Windows build desktop as a transparent overlay always above, click through except the HUD part. The robot mines resources when a timer runs and has a web demo that simulates the desktop portion. It is a good counterpart to a floating window, whose resources grow during the session. [Itch.io page by developer](https://leuraupp.itch.io/pomogame)
- **Pavavimol et al (MindTrek 2024)** compared Focus Quest, Forest and Study Bunny, analyzed Google Play reviews and found perceptions of gamification effectiveness to be both positive and negative. Methods were case studies and self-reported responses. [Article ACM](https://doi.org/10.1145/3681716.3681717) · [Tampere University Research Portal](https://researchportal.tuni.fi/en/publications/focus-at-play-exploring-gamification-through-a-case-study-of-narr/)

### Inferences

- It is recommended to use the process **choose a landmark → focus → receive the correct coin of the landmark → short operation**. The tower and security team resolve threats automatically according to the set configuration. A slight warning that can wait until viewing after the session. When urgently needed, players must have the choice to reserve, study another session, or accept the temporary deterioration of the area. Having to maintain needs to create a reason to come back instead of forcing you to constantly look at the overlay.
- Keep a wallet with three separate balances, Bronze/Silver/Gold lettering and different image markings. Use the buying table with Housing, Infrastructure, and Defense groups. Each group or all three levels are decidedly balanced, but **each coin level must have a type of house that can be purchased** to see street results, even the cheapest coin.

### Gaps

- There is no direct research showing that forcing a 180-minute session to exchange for exclusive items to improve concentration, or what level of decay is appropriate for this goal. It can only be presented as a rule that the user chooses and evaluates through testing, the same goes for the speed of movement and the timing of the post-session alert.
