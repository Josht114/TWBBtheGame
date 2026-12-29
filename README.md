# TWBB the Game

A story-driven oil-empire game made with Unity **6000.4.3f1**. The whole story, nine chapters from 1898 to 1927, can be played from New Game to the credits. It can be played with keyboard and mouse or entirely with a gamepad. Art and sound are simple but complete; nobody outside development has tested it yet. See `GAME_PLAN.md` for the design and what is left.

## Setup

1. Install Git LFS once with `git lfs install`, before cloning. Git must also be on your PATH, because Unity downloads the Ink package with it.
2. Open the project folder in Unity Hub. The first import takes a few minutes.
3. Open `Assets/_Project/Scenes/Boot.unity` and press Play.

## Controls

| | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Move, climb, choose | WASD or arrow keys | Left stick or d-pad |
| Run | Left Shift | RT |
| Pick up, use, look, continue | E, Space, Enter or click | A |
| Map cursor | Click, or I J K L | Right stick |
| Next week | N | Y |
| Promises | P | X |
| Look below ground | U | LB |
| Back | Backspace | B |
| Pause | Escape | Start |

Prompts change to match the device you last touched, with letters or PlayStation shapes. Unplugging a gamepad pauses the game.

**In story scenes:** walk to the yellow markers to pick things up and use them. Small pale markers are optional things to look at. Hold the button to keep swinging a tool. When the ground turns red something is about to fall there, so step away. If nothing is near, the button walks you to the next thing.

Settings has larger text, gentle action (nothing knocks you over), summaries of the most violent scenes, sound captions, vibration, volume, and rebinding for keys and gamepad buttons.

**On the land map:** ask the neighbours what an owner needs, make an offer, drill (one well a week), then press **Next week**. When the objective at the top is done, press **Continue the story**.

## Layout

| Folder | Contents |
| --- | --- |
| `Assets/_Project/Scripts` | One folder and assembly per module |
| `Assets/_Project/Dialogue` | The story, one Ink file per chapter |
| `Assets/_Project/Data` | Names, controls, land and balance (`OilCountry`), and every location (`Sets.txt`) |
| `Assets/_Project/Art` | Generated models and palette |
| `Assets/_Project/Tests` | EditMode (rules, content, story) and PlayMode (real scenes and input) |
| `Tools/Blender` | The scripts that make every model and interface picture |

`Simulation`, `Negotiation` and `Interaction` are plain C# and cannot reference UnityEngine.

## Changing things

- **Dialogue and staging:** edit the `.ink` files. Lines starting with `>>>` are stage directions; `StoryScreen.Perform` lists them all.
- **Locations:** edit `Sets.txt`; its first lines explain the format.
- **Names:** edit `NameTable` only. Nothing else spells them out.
- **Models:** edit `Tools/Blender/build_assets.py`, then run it. Don't edit the FBX files, because the script overwrites them. Add new models to `Data/ArtLibrary`.

```
blender --background --factory-startup --python Tools/Blender/build_assets.py
```

- **Realistic models:** the oilman is sculpted, baked and given a skeleton by two scripts, run in this order. The first saves the detailed version in a temp folder, and the second writes `oilman.fbx` and the textures in `Art/Realistic`.

```
blender --background --factory-startup --python Tools/Blender/realistic_man.py -- body
blender --background --factory-startup --python Tools/Blender/realistic_game.py
```

- **Interface pictures** (portraits, icons, button symbols, frames, menu): edit `Tools/Blender/build_ui.py`, then run it. List new ones in `UI/Art.uss`.

```
blender --background --factory-startup --python Tools/Blender/build_ui.py
```

Never change a chapter's id after release, because saves refer to it.

## Fonts

Sorts Mill Goudy (text) and Rye (titles and headings) are used under the SIL Open Font License. Their licences are in `Assets/StreamingAssets/Licences`, which is copied into every build and must stay with the fonts. Players can switch to a plain font in Settings.

## Tests

In Unity: **Window > General > Test Runner**, then run EditMode and PlayMode. EditMode plays the story 150 times with random choices, so it catches most writing and staging mistakes.

The gamepad menu tests are skipped unless the editor window is in front. To run them in a real build:

```
Unity.exe -batchmode -projectPath . -runTests -testPlatform StandaloneWindows64 -testFilter Oil.Tests.PlayMode.InputTests -testResults results.xml
```
