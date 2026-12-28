# TWBB the Game

A story-driven oil-empire game made with Unity **6000.4.3f1**. The whole story, nine chapters from 1898 to 1927, can be played from New Game to the credits. Art and sound are simple but complete; nobody outside development has tested it yet. See `GAME_PLAN.md` for the design and what is left.

## Setup

1. Install Git LFS once with `git lfs install`, before cloning. Git must also be on your PATH, because Unity downloads the Ink package with it.
2. Open the project folder in Unity Hub. The first import takes a few minutes.
3. Open `Assets/_Project/Scenes/Boot.unity` and press Play.

## Controls

| | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Move, choose, hands-on work | WASD or arrow keys | Left stick |
| Interact, continue, confirm | E, Space, Enter or click | A |
| Map cursor | Click, or I J K L | Right stick |
| Pause | Escape | Start |

Settings has larger text, work without timing, summaries of the most violent scenes, sound captions, volume and key rebinding.

**On the land map:** ask the neighbours what an owner needs, make an offer, drill (one well a week), then press **Next week**. When the objective at the top is done, press **Continue the story**.

## Layout

| Folder | Contents |
| --- | --- |
| `Assets/_Project/Scripts` | One folder and assembly per module |
| `Assets/_Project/Dialogue` | The story, one Ink file per chapter |
| `Assets/_Project/Data` | Names, controls, land and balance (`OilCountry`), and every location (`Sets.txt`) |
| `Assets/_Project/Art` | Generated models and palette |
| `Assets/_Project/Tests` | EditMode (rules, content, story) and PlayMode (real scenes and input) |
| `Tools/Blender` | The script that makes every model |

`Simulation`, `Negotiation` and `Interaction` are plain C# and cannot reference UnityEngine.

## Changing things

- **Dialogue and staging:** edit the `.ink` files. Lines starting with `>>>` are stage directions; `StoryScreen.Perform` lists them all.
- **Locations:** edit `Sets.txt`; its first lines explain the format.
- **Names:** edit `NameTable` only. Nothing else spells them out.
- **Models:** edit `Tools/Blender/build_assets.py`, then run it. Don't edit the FBX files, because the script overwrites them. Add new models to `Data/ArtLibrary`.

```
blender --background --factory-startup --python Tools/Blender/build_assets.py
```

Never change a chapter's id after release, because saves refer to it.

## Tests

In Unity: **Window > General > Test Runner**, then run EditMode and PlayMode. EditMode plays the story 150 times with random choices, so it catches most writing and staging mistakes.
