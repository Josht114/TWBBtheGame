# TWBB the Game

A basic 3D arena game made with Unity. Collect all 10 coins before the red chasers catch you.

## Play

1. Open the project folder in Unity Hub with Unity **6000.4.3f1**.
2. Open `Assets/Scenes/Main.unity` and press Play.

| Key | Action |
| --- | --- |
| WASD / arrow keys | Move |
| R | Restart |
| Esc | Quit (built game only) |

## Code

Scripts are in `Assets/Scripts`:

- `GameManager`: score, win/lose state, HUD
- `PlayerController`: movement
- `Enemy`: chases the player
- `Coin`: pickups
- `CameraFollow`: follow camera

Speeds are adjustable in the Inspector.
