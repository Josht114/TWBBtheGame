using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Tracks score and win/lose state, and draws the HUD.</summary>
public class GameManager : MonoBehaviour
{
    public enum State { Playing, Won, Lost }

    public static GameManager Instance { get; private set; }

    public State Current { get; private set; } = State.Playing;
    public int Score { get; private set; }
    public int TotalCoins { get; private set; }

    private GUIStyle hudStyle;
    private GUIStyle titleStyle;

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        TotalCoins = FindObjectsByType<Coin>().Length;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R)) Restart();
        if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
    }

    public void CollectCoin()
    {
        if (Current != State.Playing) return;
        Score++;
        if (Score >= TotalCoins) EndGame(State.Won);
    }

    public void PlayerCaught()
    {
        if (Current == State.Playing) EndGame(State.Lost);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void EndGame(State result)
    {
        Current = result;
        Time.timeScale = 0f;
    }

    private void OnGUI()
    {
        if (hudStyle == null)
        {
            hudStyle = new GUIStyle(GUI.skin.label) { fontSize = 26 };
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter
            };
        }

        // Lay out against a 720px-high screen so the HUD scales with resolution.
        float scale = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;

        GUI.Label(new Rect(20, 15, 500, 40), $"Coins: {Score} / {TotalCoins}", hudStyle);
        GUI.Label(new Rect(20, 670, 700, 40), "WASD / Arrows: move    R: restart", hudStyle);

        if (Current != State.Playing)
        {
            string text = Current == State.Won ? "YOU WIN!" : "CAUGHT!";
            GUI.Label(new Rect(0, 260, width, 160), text + "\nPress R to play again", titleStyle);
        }
    }
}
