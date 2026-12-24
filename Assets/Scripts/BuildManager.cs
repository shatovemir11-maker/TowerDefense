using System.Collections.Generic;
using UnityEngine;

public class BuildManager : MonoBehaviour
{
    [SerializeField] private Tower towerPrefab;
    [SerializeField] private TowerData[] towerTypes;
    [SerializeField] private Waypoint waypoint;
    [SerializeField] private float minDistanceFromPath = 1f;
    [SerializeField] private float minDistanceFromBase = 1.4f;

    private bool _isBuildMode;
    private int _selectedIndex = 0;

    private GameObject _preview;
    private SpriteRenderer _previewRenderer;

    private LineRenderer _rangeCircle;
    private GameObject _rangeCircleObj;

    private Tower _selectedTower;
    private HashSet<Vector2Int> _occupiedCells = new HashSet<Vector2Int>();
    private List<Tower> _spawnedTowers = new List<Tower>();

    private void Start()
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        _preview = new GameObject("BuildPreview");
        _previewRenderer = _preview.AddComponent<SpriteRenderer>();
        _previewRenderer.sprite = sprite;
        _preview.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
        _preview.SetActive(false);

        _rangeCircleObj = new GameObject("RangeCircle");
        _rangeCircle = _rangeCircleObj.AddComponent<LineRenderer>();
        _rangeCircle.positionCount = 64;
        _rangeCircle.loop = true;
        _rangeCircle.startWidth = 0.08f;
        _rangeCircle.endWidth = 0.08f;
        _rangeCircle.useWorldSpace = true;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader != null) _rangeCircle.material = new Material(shader);
        _rangeCircleObj.SetActive(false);
    }

    private void Update()
    {
        // После победы или поражения ничего не строим и не выбираем
        if (GameManager.Instance != null && GameManager.Instance.IsEnded)
        {
            _isBuildMode = false;
            _selectedTower = null;
            if (_preview != null && _preview.activeSelf) _preview.SetActive(false);
            if (_rangeCircleObj != null && _rangeCircleObj.activeSelf) _rangeCircleObj.SetActive(false);
            return;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1) && towerTypes.Length > 0) SelectTower(0);
        if (Input.GetKeyDown(KeyCode.Alpha2) && towerTypes.Length > 1) SelectTower(1);
        if (Input.GetKeyDown(KeyCode.Alpha3) && towerTypes.Length > 2) SelectTower(2);

        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
        {
            _isBuildMode = false;
            _selectedTower = null;
        }

        if (_isBuildMode)
            UpdateBuildMode();
        else
            UpdateSelectionMode();
    }

    private bool IsMouseOverUI()
    {
        // Input.mousePosition: (0,0) снизу слева, а GUI: (0,0) сверху слева
        Vector2 guiMouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);

        // HUD-надписи слева сверху (Золото / Жизни / Волна / Уровень)
        if (new Rect(15, 15, 300, 120).Contains(guiMouse))
            return true;

        // Панель выбранной башни слева
        if (!_isBuildMode && _selectedTower != null && new Rect(15, 200, 300, 170).Contains(guiMouse))
            return true;

        // Кнопки типов башен справа сверху
        if (towerTypes != null)
        {
            int y = 15;
            for (int i = 0; i < towerTypes.Length; i++)
            {
                if (new Rect(Screen.width - 290, y, 270, 40).Contains(guiMouse))
                    return true;
                y += 45;
            }
        }

        // Таймер и кнопка запуска волны по центру сверху (WaveSpawner)
        if (new Rect(Screen.width / 2 - 150, 10, 300, 85).Contains(guiMouse))
            return true;

        return false;
    }

    private void UpdateBuildMode()
    {
        _selectedTower = null;
        TowerData data = towerTypes[_selectedIndex];

        Vector3 mouseWorld = GetMouseWorldPosition();
        Vector2Int cell = new Vector2Int(Mathf.RoundToInt(mouseWorld.x), Mathf.RoundToInt(mouseWorld.y));
        Vector3 snapPos = new Vector3(cell.x, cell.y, 0f);

        _preview.SetActive(true);
        _preview.transform.position = snapPos;

        bool valid = IsValidCell(cell, snapPos, data.cost);
        _previewRenderer.color = valid ? new Color(0f, 1f, 0f, 0.6f) : new Color(1f, 0f, 0f, 0.6f);

        DrawRangeCircle(snapPos, data.range, new Color(data.towerColor.r, data.towerColor.g, data.towerColor.b, 0.8f));

        if (Input.GetMouseButtonDown(0) && !IsMouseOverUI())
        {
            if (valid)
                BuildTower(snapPos, cell, data);
            else
                Debug.Log("Здесь нельзя строить (занято, мало золота, путь или база)!");
        }
    }

    private void UpdateSelectionMode()
    {
        if (_preview.activeSelf) _preview.SetActive(false);

        // Убираем удалённые башни из списка
        _spawnedTowers.RemoveAll(t => t == null);

        if (Input.GetMouseButtonDown(0) && !IsMouseOverUI())
        {
            Vector3 mouseWorld = GetMouseWorldPosition();

            Tower found = null;
            float minDist = 0.75f; // радиус клика по башне в мировых единицах

            foreach (var t in _spawnedTowers)
            {
                float d = Vector2.Distance(mouseWorld, t.transform.position);
                if (d < minDist)
                {
                    minDist = d;
                    found = t;
                }
            }

            _selectedTower = found;
        }

        if (_selectedTower != null)
            DrawRangeCircle(_selectedTower.transform.position, _selectedTower.Range, new Color(1f, 1f, 0f, 0.8f));
        else
            _rangeCircleObj.SetActive(false);
    }

    private void DrawRangeCircle(Vector3 center, float radius, Color color)
    {
        _rangeCircleObj.SetActive(true);
        int segments = _rangeCircle.positionCount;
        for (int i = 0; i < segments; i++)
        {
            float angle = (float)i / segments * Mathf.PI * 2f;
            float x = Mathf.Cos(angle) * radius;
            float y = Mathf.Sin(angle) * radius;
            _rangeCircle.SetPosition(i, new Vector3(center.x + x, center.y + y, 0f));
        }
        _rangeCircle.startColor = color;
        _rangeCircle.endColor = color;
    }

    private void SelectTower(int index)
    {
        if (towerTypes == null || index >= towerTypes.Length) return;
        _selectedIndex = index;
        _isBuildMode = true;
        _selectedTower = null;
    }

    private Vector3 GetMouseWorldPosition()
    {
        float zDistance = Mathf.Abs(Camera.main.transform.position.z);
        Vector3 pos = Camera.main.ScreenToWorldPoint(
            new Vector3(Input.mousePosition.x, Input.mousePosition.y, zDistance));
        pos.z = 0f;
        return pos;
    }

    private bool IsValidCell(Vector2Int cell, Vector3 worldPos, int cost)
    {
        if (_occupiedCells.Contains(cell)) return false;
        if (GameManager.Instance.gold < cost) return false;
        if (IsNearPath(worldPos)) return false;
        if (IsNearBase(worldPos)) return false;
        return true;
    }

    private bool IsNearBase(Vector3 pos)
    {
        if (waypoint == null) return false;
        Vector3[] path = waypoint.GetWorldPoints();
        if (path == null || path.Length < 2) return false;

        if (Vector2.Distance(pos, path[0]) < minDistanceFromBase) return true;
        if (Vector2.Distance(pos, path[path.Length - 1]) < minDistanceFromBase) return true;

        return false;
    }

    private void BuildTower(Vector3 pos, Vector2Int cell, TowerData data)
    {
        if (!GameManager.Instance.SpendGold(data.cost)) return;

        Tower tower = Instantiate(towerPrefab, pos, Quaternion.identity);
        tower.Setup(data);

        _occupiedCells.Add(cell);
        _spawnedTowers.Add(tower);
        _isBuildMode = false;
        Debug.Log($"Построена башня «{data.towerName}» за {data.cost} золота");
    }

    private bool IsNearPath(Vector3 pos)
    {
        if (waypoint == null) return false;
        Vector3[] path = waypoint.GetWorldPoints();
        for (int i = 0; i < path.Length - 1; i++)
        {
            if (DistancePointSegment(pos, path[i], path[i + 1]) < minDistanceFromPath)
                return true;
        }
        return false;
    }

    private float DistancePointSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        if (ab.sqrMagnitude < 0.0001f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        Vector2 projection = a + t * ab;
        return Vector2.Distance(p, projection);
    }

    private void OnGUI()
    {
        // После конца игры не рисуем панели постройки, чтобы не мешать экрану победы/поражения
        if (GameManager.Instance != null && GameManager.Instance.IsEnded) return;

        if (towerTypes == null || towerTypes.Length == 0) return;

        GUIStyle style = new GUIStyle(GUI.skin.button) { fontSize = 16 };
        int y = 15;

        for (int i = 0; i < towerTypes.Length; i++)
        {
            TowerData data = towerTypes[i];
            bool selected = _isBuildMode && _selectedIndex == i;
            string prefix = selected ? "▶ " : "";
            string label = $"{prefix}[{i + 1}] {data.towerName} — {data.cost} зол.";

            if (GUI.Button(new Rect(Screen.width - 290, y, 270, 40), label, style))
            {
                if (selected) _isBuildMode = false;
                else SelectTower(i);
            }

            y += 45;
        }

        if (_isBuildMode)
            GUI.Label(new Rect(Screen.width - 290, y + 5, 270, 30), "ПКМ / Esc — отмена", style);

        if (!_isBuildMode && _selectedTower != null)
        {
            GUI.Box(new Rect(15, 200, 300, 170), "");
            GUI.Label(new Rect(25, 205, 280, 25),
                $"{_selectedTower.TowerName} (Ур. {_selectedTower.Level})",
                new GUIStyle(GUI.skin.label) { fontSize = 18 });

            if (GUI.Button(new Rect(25, 240, 280, 35), $"Улучшить ({_selectedTower.UpgradeCost} зол.)", style))
            {
                if (_selectedTower.TryUpgrade())
                    Debug.Log("Башня улучшена!");
                else
                    Debug.Log("Недостаточно золота для улучшения!");
            }

            if (GUI.Button(new Rect(25, 285, 280, 35), $"Продать (+{_selectedTower.SellValue} зол.)", style))
            {
                Vector3 pos = _selectedTower.transform.position;
                Vector2Int cell = new Vector2Int(Mathf.RoundToInt(pos.x), Mathf.RoundToInt(pos.y));

                _occupiedCells.Remove(cell);
                _spawnedTowers.Remove(_selectedTower);
                GameManager.Instance.gold += _selectedTower.SellValue;

                Debug.Log($"Башня продана за {_selectedTower.SellValue} золота");
                Destroy(_selectedTower.gameObject);
                _selectedTower = null;
                _rangeCircleObj.SetActive(false);
            }

            if (GUI.Button(new Rect(25, 330, 280, 30), "Закрыть", style))
            {
                _selectedTower = null;
                _rangeCircleObj.SetActive(false);
            }
        }
    }
}