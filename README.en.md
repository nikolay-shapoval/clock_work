# CLOCK WORK

**[Play in your browser](https://nikolay-shapoval.github.io/clock_work/)** · [Watch a repair · 20 seconds](https://nikolay-shapoval.github.io/clock_work/repair.mp4) · [Русская инструкция](README.md) · [Verification log in Russian](Docs/TESTS.md)

Created by Nikolay Shapoval for Mandragora. [LinkedIn](https://www.linkedin.com/in/nickolay-shapoval-60a272b2/) · [Telegram](https://t.me/nickolashapoval) · [duh-jent@throughdecay.com](mailto:duh-jent@throughdecay.com)

Friday, 19 December 2003. You are at Armen’s watch bench in Gyumri. Blowing snow silhouettes the visitors outside the service window. Each shift normally includes three of the five possible customers. One might knock while you still have a screwdriver in your hand. Finish what you’re doing. They’ll wait.

![A visitor at the window](Docs/Images/visitor.png)

[Download your local play history](https://nikolay-shapoval.github.io/clock_work/?logs=1) · [Play without sharing gameplay statistics](https://nikolay-shapoval.github.io/clock_work/?stats=off)

The published game stores a random code in this browser to count repeat visits. The private playtest journal stores only a hash of that code. Turning off statistics clears the browser code. Do Not Track and Global Privacy Control also disable sharing.

## Play

A gesture unlocks sound in the browser. The pause menu has a master volume slider and an About page with developer contact links. The TV and radio have separate volume controls.

Each visitor has a different knock. Opening the hatch brings in the wind and footsteps in snow. During calibration the wall clock, TV and radio quieten so you can hear the watch on the mat. Dialogue is subtitled without voice acting.

- **Windows x64** — Launch `Builds/Windows/Clock Work.exe`. Keep its data folder and libraries with it.
- **Browser** — Run `Play WebGL.cmd` or `python3 Tools/serve_webgl.py` with Python 3.9 or newer and a WebGL 2 browser. Leave the terminal open during play. The server listens on the local machine and opens a browser tab, usually at [127.0.0.1:1927](http://127.0.0.1:1927/).
- **Phone or tablet** — Open the hosted WebGL player. For a home preview, put your computer and phone on the same trusted Wi-Fi network. Run [Play Mobile.cmd](Play%20Mobile.cmd) or `python3 Tools/serve_webgl.py --lan` on the computer and open the printed URL on your phone. To choose another adapter, pass its private IPv4 address after `--lan`. Stop with Ctrl+C. Standard Play WebGL listens on the computer only.
- **Unity** — Open the project folder in Unity 6 **6000.5.4f1**, let the initial package import finish, then press **Play**. [Workshop.unity](Assets/_Project/Scenes/Workshop.unity) is already assembled and set as the play mode start scene. Source and built players are available as separate archives.

Select **RU** or **EN** in the upper right at the bench or in any menu. Press **Esc** during a repair to access the selector. Language changes immediately, including the handwriting and instrument labels. The first launch follows the system language, defaulting to English outside Russian locales. Language, volume and sensitivity persist locally. Web builds store these per site address. The initial HTML loader uses the browser locale.

## At the service window

The calendar marks **Friday, 19 December 2003** in red. The wall clock shows your local time. Click the [ashtray by the cup](Docs/Images/bench-detail.png) to put out the cigarette, or leave it alone.

Find the red [radio](Docs/RADIO.md) behind the lamp. Click the left knob for power and scroll over it for volume. Click or scroll over the right knob to change stations. The radio plays a present-day live broadcast and stays on during repairs. Return to the bench view with empty hands to adjust it.

The [television](Docs/TELEVISION.md) has seven local programmes. It starts on Gangster Petersburg the first time, then rotates the starting channel between sessions. Use the remote or the controls on the set. You can return to the room view throughout the shift.

## Taking orders

1. After a knock, click the handle lit in yellow, or press Enter or Space. During a knock, right-click, Q or B immediately returns to the window and puts down the tool.
2. Take the offered watch with one press. Armen asks a new customer’s name, writes the entry and issues the receipt automatically. Click the silhouette to repeat the visitor’s last line.
3. Gagik pays in advance. Click his three bills once, then click the suspended watch within 3 seconds. The ring around the watch shows the time remaining. Missing it cracks the glass. Before opening the cover, lift the damaged glass with tweezers, collect a round replacement from Crystals and fit it to the dial. Armen already knows him and automatically records the advance.
4. The first job goes on the mat. If the mat is occupied, the new watch goes to its numbered box on the left. Choose a box or a notebook row to change jobs. Each set of parts, the repair progress and your inspection view are kept separately until the shift ends.
5. The required tool glows yellow. If you get stuck, a soft highlight helps you spot small parts after three seconds. When you need a spare, the camera frames the cabinet and the correct drawer lights up and slides out slightly. Click the drawer, then the highlighted recess. Take the part from the tray and click its seat. Reopen the drawer and click the vacant recess to return an unused part.
6. When the customer comes back, click the highlighted repaired watch in its box. To take payment, click the same watch again or click the bills. Gagik has already paid. Armen totals the receipts after everyone has collected their watches.

![The notebook at closing time](Docs/Images/ledger.png)

## Controls

Keyboard, mouse and gamepad share one cursor. Use any of them independently or mix them. For example, aim with the mouse, hold E to turn a screw and squeeze the right trigger before releasing E to keep turning.

| Action | Keyboard | Xbox / PlayStation |
|---|---|---|
| Move | WASD or arrows | Left stick |
| Fine aim | Hold Shift while moving | Right stick or D-pad |
| Act, hold, drag | E | A / Cross or RT / R2 |
| Cancel, put down or step back | Q or Backspace | B / Circle |
| Answer a knock | Space or Enter | X / Square |
| Zoom out and in, rotate a part or turn a knob | Minus and plus or Page Down and Page Up | LB and RB / L1 and R1 |
| Switch language | L | Y / Triangle |
| Pause | Esc | Start / Options |
| Select a menu item or change a value | Up and down, left and right | D-pad or left stick |
| Confirm in a menu | E, Enter or Space | A / Cross |

Outside a knock, Enter and Space also act like E. In a browser press a controller button after loading. Prefer HTTPS or localhost for gamepads. The browser has to expose the device. Tap the page or press a key if browser audio is locked.

### Touch

Tap an object and its destination. Hold on a screw, the winding socket or a mounting point. Slide the regulator sideways and pinch to zoom while inspecting. The top-left controls pause or step back. Swipe on empty wood or tap a side arrow in portrait to reach the edges. Rotating the phone preserves the current order. The first tap picks up the remote. Slide the left radio knob to change volume when powered on. A short tap turns it off.

### Mouse

| Input | Action |
|---|---|
| Left-click | Inspect, take a tool, pick up a part or put it in place |
| Click the mat edge | Return a held part, put down a tool, then look up at the room, one action per click |
| Hold or drag | Operate a tool or turn the pocket watch |
| Wheel | Zoom during inspection or turn a held part |
| Right-drag | Rotate a held part sideways |
| Right-click | Cancel, put a tool away or step back |
| Esc | Pause, adjust volume and sensitivity, change language, restart or return to the title |

<details>
<summary>Repair tips</summary>

- **Nina Pavlovna · 50 rubles.** Pick up the tweezers and remove the jammed spring bar. Take a replacement from the Spring bars drawer. Pick up the tweezers again to lift the bar from the tray, fit it into the loop and move the strap up to the lugs. Click the gauge as the moving mark crosses the centre.
- **Gia · 100 rubles.** Flip the digital watch. Unscrew each back screw and click the highlighted tray seat to set it down. Remove the plate, unscrew the stripped battery clamp screw and put it in the tray. Fit the short replacement from Screws and press it five times. Refit the plate, pick each screw up from the tray and click its matching hole. Turn the watch face up.
- **Seda · 200 rubles.** Lift the bezel and cracked crystal. Turn the crown to find the jam, then remove the bent hand. Install a replacement from Hands and turn the crown past six. Fit a new crystal from Crystals. Return the bezel and press four times, alternating sides.
- **Astafiy · 100 rubles.** Turn the alarm clock over. Replace the broken winder with one from the Alarm keys drawer. Use the winding key to wind the bell. Tap three times in time with the hammer, turn the clock over, then click the highlighted crown on the right to set the alarm to 6:40.
- **Gagik · 150 rubles.** Open the latch. The magnifier is optional. Hold the screwdriver on each retaining screw and transfer both to the tray. Move the bridge to the tray by hand or with tweezers. Use the tweezers to lift the damaged wheel into the tray. Take a replacement from the Wheels drawer. Hold it over the spindle to align it. Take the bridge by hand or with tweezers and hold it over both posts until it seats. Return and tighten the screws. Hold the winding key on the arbor and release in the green band. Use the screwdriver to slide the regulator towards the brighter arrow. Release when the diamond turns green. After four steady ticks, close the cover. Circular turns also work for the screws and key.

</details>

## Choosing a shift

In [Workshop](Assets/_Project/Scenes/Workshop.unity) select **Watch orders → Shift Controller**. **Orders** ranges from 3 to 5. The default shift has three visitors; select five for a longer testing session. **Profiles** holds dialogue, prices, models, spare parts and gesture settings. **Seed** defaults to 0 for a shuffled lineup and a different first caller where possible. Set these values before pressing Play to repeat a sequence.

| Orders | Seed | First arrivals |
|---|---|---|
| 5 | 427 | Remove the back screws on Gia’s watch and stay at the bench. Gagik knocks during the job |
| 3 | 101 | Finish Nina’s strap. Seda comes after the repair. Gagik drops off his watch last |
| 3 | 19 | Gagik comes first. Nina knocks during his repair |

The first knock comes after 5–8 seconds. Visits during repairs occur after 18–30 seconds of work or ten seconds of idle time. Repeated knocks are less frequent while a repair is active. Visits after a repair occur after 2–4 seconds. Collection visits follow 4.5–8 seconds after a repair is finished. Restarting starts a fresh shift with a clean page and restocked drawers.

## Rebuild

Use **Tools → Clock Work** in Unity. **Update visitor shift only** rebuilds the order prefab, reconnects it to the workshop and restores profiles from [VisitorProfiles.cs](Assets/_Project/Editor/Shift/VisitorProfiles.cs). It keeps Orders and Seed. **Update opening only** refreshes the opening prefab and reconnects it to the existing workshop. Channel edits need no generation step. **Generate Project** recreates the procedural art, prefabs, scene and references. Save any hand edits to generated assets separately before using it. **Build Windows** produces the x64 player in `Builds/Windows`. **Build WebGL** needs the matching Web Build Support module and outputs `Builds/WebGL`. The [Web build profile](Assets/_Project/Settings/The%20Last%20Minute%20-%20Web.asset) targets Workshop.

You can also run **Build WebGL.cmd** on Windows or `python3 Tools/build_webgl.py` from the project. The script builds a temporary copy of the saved files so the working editor can stay open. It locates Unity in standard install folders or in `%LOCALAPPDATA%\LastMinute600054\Editor` on this machine. Use `--unity` to select another installation or set `UNITY_EDITOR`. The Windows log is `%LOCALAPPDATA%\TheLastMinute\WebGL.log`. Use `--check` with either Python script to verify editor discovery or validate a built player over HTTP.

For hosting, serve the contents of `Builds/WebGL` over HTTP or HTTPS with `Content-Encoding: gzip` on the `.unityweb` files. Set the MIME types to `application/wasm` for `.wasm.unityweb`, `application/javascript` for `.js.unityweb` and `application/octet-stream` for `.data.unityweb`. The player includes a decompression fallback.

**Tools → Clock Work → Tests** runs scene validation, scheduling checks, repair logic tests and a five-customer Play Mode walkthrough. The [gameplay scripts](Assets/_Project/Scripts), [procedural builders](Assets/_Project/Editor), [translations](Assets/_Project/Scripts/Localization/WorkshopLanguage.cs) and [font licences](Assets/_Project/Fonts) ship with the project. The workshop models were made for this game. The seven television programmes use supplied recordings.

[RepairEffects.cs](Assets/_Project/Scripts/Watch/RepairEffects.cs) handles repair feedback for all five models. A glint follows the working tip when a tool is lifted. Reflections travel in opposite directions when parts are lifted and seated. A sliver of light traces a turning screw or barrel, and short strokes mark the point where a fastener clicks into place. The shader draws these procedurally in a clean checkout. For the hand-drawn variant, copy your Vefects 2×3 sheet `FB_2x3_RC_shrapnel_01.tga` to `Assets/_Project/Resources/Contact strokes.tga`. Import the red channel as linear data with Max Size 256, Non-Power of 2 set to None and mipmaps off. The source archive omits this optional sheet.

[WorkshopEffects.cs](Assets/_Project/Scripts/Shift/WorkshopEffects.cs) emits cabinet dust, wood fibres and a brief flurry at the window. An optional 4×4 Wallcoeur flipbook adds a curl to the dust. Place `DriftSmokeLil.png` in `Assets/_Project/Resources` and set Max Size to 256. Git and the Unity source archive omit this texture. All three effects work without it.

The [sound cue sheet](Docs/AudioSources.csv) lists the source recordings from Boom and Sonniss, excerpts and layers for each effect. Replace a [processed WAV](Assets/_Project/Audio/Opening) in place, keeping its filename and adjacent `.meta` file.
