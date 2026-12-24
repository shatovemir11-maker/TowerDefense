using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public int gold = 100;
    public int lives = 10;
    public int wave = 0;

    public bool isGameOver = false;
    public bool isVictory = false;
    public int aliveEnemies = 0;

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        gold = 100 + (GameProgress.Level - 1) * 20;
    }

    public bool IsEnded => isGameOver || isVictory;

    public void RegisterEnemy()
    {
        aliveEnemies++;
    }

    public void EnemyKilled(int reward)
    {
        aliveEnemies = Mathf.Max(0, aliveEnemies - 1);
        if (IsEnded) return;
        gold += reward;
    }

    public void EnemyReachedEnd()
    {
        aliveEnemies = Mathf.Max(0, aliveEnemies - 1);
        if (IsEnded) return;

        lives--;
        if (lives <= 0)
        {
            lives = 0;
            isGameOver = true;
            Time.timeScale = 0f;
            Debug.Log("GAME OVER!");
        }
    }

    public void TriggerVictory()
    {
        if (IsEnded) return;
        isVictory = true;
        Time.timeScale = 0f;
        Debug.Log("ПОБЕДА!");
    }

    public bool SpendGold(int amount)
    {
        if (IsEnded || gold < amount) return false;
        gold -= amount;
        return true;
    }

    private void OnGUI()
    {
        if (IsEnded)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUIStyle big = new GUIStyle(GUI.skin.label)
            {
                fontSize = 48,
                alignment = TextAnchor.MiddleCenter
            };

            string text = isVictory ? "ПОБЕДА!" : "GAME OVER";
            GUI.Label(new Rect(0, Screen.height / 2 - 140, Screen.width, 70), text, big);

            GUIStyle sub = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                alignment = TextAnchor.MiddleCenter
            };
            GUI.Label(new Rect(0, Screen.height / 2 - 70, Screen.width, 30),
                $"Уровень: {GameProgress.Level}    Золото: {gold}    Волна: {wave}", sub);

            GUIStyle btn = new GUIStyle(GUI.skin.button) { fontSize = 22 };

            if (isVictory)
            {
                if (GUI.Button(new Rect(Screen.width / 2 - 130, Screen.height / 2 - 10, 260, 55),
                    "Следующий уровень", btn))
                {
                    GameProgress.Level++;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                }
            }
            else
            {
                if (GUI.Button(new Rect(Screen.width / 2 - 130, Screen.height / 2 - 20, 260, 55),
                    "Рестарт уровня", btn))
                {
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                }

                if (GUI.Button(new Rect(Screen.width / 2 - 130, Screen.height / 2 + 45, 260, 45),
                    "Начать с 1 уровня", btn))
                {
                    GameProgress.Level = 1;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                }
            }
            return;
        }

        GUIStyle label = new GUIStyle(GUI.skin.label) { fontSize = 22 };
        GUI.Label(new Rect(15, 15, 300, 30), $"Золото: {gold}", label);
        GUI.Label(new Rect(15, 45, 300, 30), $"Жизни: {lives}", label);
        GUI.Label(new Rect(15, 75, 300, 30), $"Волна: {wave}", label);
        GUI.Label(new Rect(15, 105, 300, 30), $"Уровень: {GameProgress.Level}", label);
    }
}