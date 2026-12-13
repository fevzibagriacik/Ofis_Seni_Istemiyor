# Ofis Seni İstemiyor ("The Office Doesn't Want You")

CSE 4213 Game Programming · Final Project · **2D track**
Unity **6.3 LTS (6000.3.30f1)** · Universal Render Pipeline 2D · new Input System

A top-down 2D stealth game in a chibi art style. It is Friday, 17:45, and Deniz the intern needs one last signature to finish the internship.
The office does not let interns leave: people who stay end up "on the permanent staff", as asset-tagged office chairs.
Sneak past the Micromanager and HR, distract them with office noise, and get out before your suspicion bar fills up.
Every mechanic happens in real time inside the scene. There are no pop-up mini-games.

- **Kat 1 (open office):** take the signature form from the glass manager's room and reach the elevator.
- **Kat 2 (management floor):** press the wall button to open the security door for 12 seconds, take the General Manager's stamp and escape through the emergency exit.

**Lose:** the suspicion bar fills up. It rises while someone is chasing you, and each catch adds +40 and sends you back to the start of the floor.

## How to run

- **Build:** `Build/Windows/OfisSeniIstemiyor.exe` (Windows 64-bit). The build is submitted separately; the `Build` folder is git-ignored.
- **Editor:** open the project in Unity 6000.3.30f1, then open `Assets/Scenes/MainMenu.unity` and press Play.
  Build order: `MainMenu`, `DemoFloor` (Kat 1), `Kat2`.

## Controls

The same list is in the game: **Kontroller** in the main menu and in the pause menu.

| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Walk | WASD / arrow keys | Left stick |
| Use (desk, microwave, copier, coffee machine, wall button) | E | Y (north) |
| Throw an excuse note | Q / left click | X (west) |
| Caffeine Dash | Left Shift | Left stick press |
| Pause | Esc | Start |
| Menus | Arrows / WASD, Enter | Left stick, A |

## Mechanics

| Mechanic | What it does |
|---|---|
| **Meşgul Taklidi** (fake being busy) | Sit at a free desk (E) and the screen switches to a chart. The Micromanager walks past; HR is not fooled. Any movement key ends it. |
| **Mikrodalga "DİNG!"** | Start the microwave. A moment later it rings, and every NPC in hearing range walks over to check. |
| **Fotokopi Yemi** (copier bait) | The copier jams loudly and works as a second noise lure. |
| **Mazeret Fırlatma** (excuse throwing) | A thrown excuse note stops the Micromanager (he takes notes) and makes HR back off. A note that misses makes a noise where it lands. |
| **Kafein Dash** | Coffee cups and the coffee machine give caffeine charges. Shift spends one for a short burst of speed. |
| **Security door** (Kat 2) | The wall button opens the door for 12 s and beeps, which can bring a guard over. From inside the room the door always opens. |

## Rubric mapping (2D track)

| Criterion | Pts | Where it is in the game | Main files |
|---|---|---|---|
| **NPC and enemy AI** | 25 | Two NPC types, **Micromanager** and **HR**; Kat 2 has two Micromanagers and HR. Each has a 5-state FSM (Patrol, Investigate, Chase, Distracted, Retreat). Sight = range + view cone + **Raycast2D** line of sight: walls and cover (cabinets, plants) block it, glass does not. Hearing goes through a noise bus. **A\*** pathfinding on a grid built from the Tilemaps and props (8 directions, no corner cutting). The two types differ: Micromanager is slow, persistent and hears far, and is fooled by the busy fake; HR is fast, has a narrow cone and short chases, and is not fooled. All values are in ScriptableObjects. Speech bubbles and ?/! icons show the state. | `Scripts/AI/NpcBrain.cs`, `Scripts/AI/States/*`, `Scripts/AI/NpcPerception.cs`, `Scripts/AI/Pathfinding/AStarPathfinder.cs`, `Scripts/AI/Pathfinding/NavGrid.cs`, `Scripts/AI/NoiseBus.cs`, `Settings/Gameplay/NpcConfig_*.asset` |
| **Player control and game feel** | 15 | Input System actions asset with keyboard and gamepad. Acceleration and deceleration (no instant start or stop), Caffeine Dash with dust particles, camera follow with smoothing, camera shake and a flinch animation when caught. Controls are explained in game (Kontroller panel). | `Scripts/Player/*`, `Scripts/CameraRig/*`, `Settings/InputSystem_Actions.inputactions`, `Settings/Gameplay/PlayerMovementConfig.asset` |
| **Core loop and game state** | 10 | Clear goal with win and lose conditions; main menu, pause, game over, restart, "Devam" to the next floor, back to the menu. A central `GameStateManager` controls the Playing / Paused / Won / Lost transitions. | `Scripts/Core/GameStateManager.cs`, `Scripts/Core/SuspicionMeter.cs`, `Scripts/UI/EndScreen.cs`, `Scripts/UI/PauseMenu.cs` |
| **Level design** | 10 | Two floors built with Tilemaps (floor, decor, walls with auto-tiling, glass). Kat 2 is harder: three NPCs, a timed security door and a longer route. The layout guides the player: the form can be seen behind the glass wall, and the exit turns green when it is open. | `Scenes/DemoFloor.unity`, `Scenes/Kat2.unity`, `Level/*.txt` |
| **2D physics and interaction** | 8 | Rigidbody2D movement and Tilemap colliders. Trigger pickups and exits. Collision layers: Walls, Glass, Cover, Props, Triggers, Player, NPC. Interactive objects: pickups, desks, microwave, copier, coffee machine, security button and door, elevator, emergency exit. Thrown notes use a circle cast, so they do not tunnel through walls. | `Scripts/Gameplay/*` |
| **UI and HUD** | 8 | HUD for caffeine, excuse count, form and suspicion. It updates through C# events, not every frame. Main menu, pause and end screen work with mouse, keyboard and gamepad (focus handling). | `Scripts/UI/*` |
| **Visuals and animation** | 7 | Cut-out chibi characters rigged by body part. One Animator Controller with Idle, Run and Hit and their transitions. Particles for dash, pickups and noise waves. One consistent chibi art style. | `Animation/Character.controller`, `Scripts/Characters/*`, `Scripts/Feedback/GameplayVfx.cs` |
| **Audio** | 5 | Calm office music that crossfades to tense music during a chase, plus sound effects for every main action. Music and SFX volume in the main menu and the pause menu, saved between sessions. | `Scripts/Audio/*` |
| **Code architecture** | 7 | 61 small single-purpose scripts; the longest is about 95 lines, and there is no god class. Data is in ScriptableObjects. Systems talk through events (`GameEvents`, component events) and interfaces (`IInteractable`, `INpcState`). | `Assets/Scripts` |
| **Build, stability and performance** | 5 | Windows standalone build with 0 build errors. Automated PlayMode tests, including a bot that plays the whole game with simulated key presses. | `Editor/Tools/BuildScript.cs`, `Tests/PlayMode/*` |

## Project layout

- `Assets/Scripts`: runtime code (AI, Player, Gameplay, Core, UI, Audio, CameraRig, Characters, Feedback).
- `Assets/Settings/Gameplay`: ScriptableObject configs you can tune in the Inspector: NPCs, player, suspicion, devices and speech lines.
- `Assets/Scenes`: `MainMenu`, `DemoFloor` (Kat 1), `Kat2`.
- `Assets/Editor`: author-time tools only; none of this code runs in the game.
  - A level import tool turns the ASCII floor plans in `Assets/Level/*.txt` into real Tilemaps in the scenes.
  - An art import step sets up sprites, tiles and prefabs.
  - A Windows build script.
  - After an import, the levels are normal scenes that can be edited with the Tile Palette.
- `Assets/Tests/PlayMode`: 42 PlayMode tests covering movement, NPC sight, hearing and pathfinding, the mechanics, both floors, and a full playthrough from the menu to the ending. `DemoVideo` (explicit, run by name) records the raw gameplay footage with the same bot.
- `Tools/Audio/sesler.py`: the script that synthesizes all of the game's music and sound effects.
- `Tools/Video/make_video.py`: turns a `DemoVideo` recording into an MP4, rebuilding the sound track from the game's own WAV files.

## Credits

- **Character, prop, tile, HUD and VFX art, logo, floor plans, story and dialogue lines:** made for this project with Antigravity (Google, Gemini 4 Neon). The art was drawn procedurally with a Python/Pillow pipeline.
- **Main menu background illustration:** generated for this project with Nano Banana (Google) through Antigravity.
- **Fonts:** Baloo 2 and Nunito, both under the SIL Open Font License 1.1. The license text is in `Assets/Art/fonts/OFL.txt`.
- **Music and sound effects:** original. They are synthesized from code by `Tools/Audio/sesler.py` (Python and NumPy); no sample libraries are used.
- **Code:** written for this project with Claude (Anthropic) as an AI coding assistant.
- **Gameplay video:** raw footage recorded in the game by the `DemoVideo` bot; cut, title cards and captions made with Antigravity using FFmpeg. No outside music or sound.
- **Unity packages:** Universal RP, Input System, 2D Animation, 2D Tilemap and Tilemap Extras, uGUI, and the Unity Test Framework.
- No Asset Store templates or kits are used.
