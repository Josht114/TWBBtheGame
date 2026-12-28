# TWBB the Game

A story-driven oil-empire game made with Unity **6000.4.3f1**. In early development: the foundation (milestone 0) is in place, and there is no gameplay yet. See `GAME_PLAN.md` for the design.

## Setup

1. Install Git LFS once with `git lfs install`, before cloning. Git must also be on your PATH, because Unity downloads the Ink package with it.
2. Open the project folder in Unity Hub. The first import takes a few minutes.
3. Open `Assets/_Project/Scenes/Boot.unity` and press Play.

## Layout

| Folder | Contents |
| --- | --- |
| `Assets/_Project/Scripts` | One folder and assembly per module |
| `Assets/_Project/Data` | Chapters, controls, and all character and place names |
| `Assets/_Project/Tests` | EditMode (logic, content) and PlayMode (chapter flow) |
| `Assets/Sandbox` | The original coin prototype, to be deleted after milestone 1 |

`Simulation` and `Negotiation` are plain C# and cannot reference UnityEngine.

## Tests

In Unity: **Window > General > Test Runner**, then run EditMode and PlayMode.

## Adding a chapter

1. Create the scene and add it to the build's scene list.
2. Create a chapter asset (**Create > Oil > Chapter**) and add it to `Data/ChapterCatalog`.

Never change a chapter's id after release, because saves refer to it.
