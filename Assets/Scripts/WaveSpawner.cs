using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Wave
{
    public List<EnemyData> enemies = new List<EnemyData>();
    public float spawnInterval = 0.8f;
}

public class WaveSpawner : MonoBehaviour
{
    [SerializeField] private Waypoint waypoint;
    [SerializeField] private Enemy enemyPrefab;
    [SerializeField] private EnemyData[] allEnemies;
    [SerializeField] private BaseMarkers baseMarkers;
    [SerializeField] private RoadBuilder roadBuilder;
    [SerializeField] private float timeBetweenWaves = 5f;
    [SerializeField] private int baseWaveCount = 4;

    private readonly List<Wave> _waves = new List<Wave>();
    private int _level;

    private bool _isWaiting;
    private float _timeUntilNextWave;
    private bool _skipRequested;
    private int _currentWaveNumber;

    public bool IsWaiting => _isWaiting;
    public float TimeUntilNextWave => _timeUntilNextWave;

    private void Start()
    {
        _level = Mathf.Max(1, GameProgress.Level);

        if (waypoint == null || enemyPrefab == null)
        {
            Debug.LogError("WaveSpawner: не назначены Waypoint или Enemy Prefab!");
            enabled = false;
            return;
        }

        if (baseMarkers == null)
            baseMarkers = FindObjectOfType<BaseMarkers>();

        if (roadBuilder == null)
            roadBuilder = FindObjectOfType<RoadBuilder>();

        waypoint.GenerateRandom(_level);
        Vector3[] path = waypoint.GetWorldPoints();

        if (roadBuilder != null)
            roadBuilder.Build(path);

        if (baseMarkers != null)
            baseMarkers.Place(path);

        GenerateWaves(_level);
        StartCoroutine(RunWaves());
    }

    public void RequestSkipWait()
    {
        if (_isWaiting) _skipRequested = true;
    }

    private void GenerateWaves(int level)
    {
        _waves.Clear();

        if (allEnemies == null || allEnemies.Length == 0)
        {
            Debug.LogError("WaveSpawner: не назначены типы врагов (All Enemies)!");
            return;
        }

        var available = new List<EnemyData>();
        foreach (var e in allEnemies)
            if (e != null && e.minLevel <= level)
                available.Add(e);

        if (available.Count == 0)
        {
            Debug.LogError("WaveSpawner: нет врагов, доступных на этом уровне!");
            return;
        }

        int waveCount = baseWaveCount + Mathf.Min(level, 6);

        for (int i = 0; i < waveCount; i++)
        {
            var w = new Wave();
            int count = 3 + i * 2 + (level - 1) * 2;
            if (i == waveCount - 1) count += 3;

            for (int n = 0; n < count; n++)
                w.enemies.Add(PickEnemy(available));

            Shuffle(w.enemies);
            w.spawnInterval = Mathf.Clamp(0.9f - 0.04f * level - 0.02f * i, 0.25f, 1f);
            _waves.Add(w);
        }
    }

    private EnemyData PickEnemy(List<EnemyData> available)
    {
        float total = 0f;
        foreach (var e in available) total += Mathf.Max(0.01f, e.weight);

        float r = Random.value * total;
        foreach (var e in available)
        {
            float w = Mathf.Max(0.01f, e.weight);
            if (r < w) return e;
            r -= w;
        }
        return available[0];
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }

    private IEnumerator RunWaves()
    {
        Vector3[] path = waypoint.GetWorldPoints();

        for (int i = 0; i < _waves.Count; i++)
        {
            if (GameManager.Instance != null && GameManager.Instance.IsEnded)
                yield break;

            _currentWaveNumber = i + 1;
            if (GameManager.Instance != null)
                GameManager.Instance.wave = _currentWaveNumber;

            _timeUntilNextWave = timeBetweenWaves;
            _isWaiting = true;
            _skipRequested = false;

            while (_timeUntilNextWave > 0f && !_skipRequested)
            {
                if (GameManager.Instance != null && GameManager.Instance.IsEnded)
                {
                    _isWaiting = false;
                    yield break;
                }

                _timeUntilNextWave -= Time.deltaTime;
                yield return null;
            }
            _isWaiting = false;

            Wave wave = _waves[i];
            for (int n = 0; n < wave.enemies.Count; n++)
            {
                if (GameManager.Instance != null && GameManager.Instance.IsEnded)
                    yield break;

                Enemy enemy = Instantiate(enemyPrefab, path[0], Quaternion.identity);
                enemy.Setup(wave.enemies[n], _level);
                enemy.Init(path);
                yield return new WaitForSeconds(wave.spawnInterval);
            }
        }

        yield return null;
        while (GameManager.Instance != null &&
               !GameManager.Instance.IsEnded &&
               GameManager.Instance.aliveEnemies > 0)
        {
            yield return null;
        }

        if (GameManager.Instance != null && !GameManager.Instance.isGameOver)
            GameManager.Instance.TriggerVictory();
    }

    private void OnGUI()
    {
        if (!_isWaiting || GameManager.Instance == null || GameManager.Instance.IsEnded) return;

        GUIStyle style = new GUIStyle(GUI.skin.button) { fontSize = 16 };
        string info = $"Волна {_currentWaveNumber} через {Mathf.CeilToInt(_timeUntilNextWave)} с";
        var labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            alignment = TextAnchor.MiddleCenter
        };

        GUI.Label(new Rect(Screen.width / 2 - 150, 15, 300, 30), info, labelStyle);

        if (GUI.Button(new Rect(Screen.width / 2 - 140, 50, 280, 40), "Начать волну сейчас", style))
            RequestSkipWait();
    }
}