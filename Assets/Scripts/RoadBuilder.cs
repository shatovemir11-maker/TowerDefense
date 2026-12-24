using System.Collections.Generic;
using UnityEngine;

public class RoadBuilder : MonoBehaviour
{
    [Header("Базовые тайлы")]
    [SerializeField] private Sprite grassSprite; // сплошная трава
    [SerializeField] private Sprite dirtSprite;  // сплошная земля (дорога)

    [Header("Стыки и углы")]
    [Tooltip("Прямой стык: по умолчанию ЗЕМЛЯ СНИЗУ, ТРАВА СВЕРХУ")]
    [SerializeField] private Sprite edgeSprite;
    [Tooltip("Внутренний угол: 3/4 ЗЕМЛИ + 1/4 ТРАВЫ (по умолчанию трава в SW)")]
    [SerializeField] private Sprite innerCornerSprite;
    [Tooltip("Внешний угол: 1/4 ЗЕМЛИ + 3/4 ТРАВЫ (по умолчанию земля в SW)")]
    [SerializeField] private Sprite outerCornerSprite;

    [Header("Поправки поворотов в градусах")]
    [SerializeField] private float edgeRotationOffset = 0f;
    [SerializeField] private float innerCornerRotationOffset = 0f;
    [SerializeField] private float outerCornerRotationOffset = 0f;

    [Header("Декорации")]
    [SerializeField] private Sprite[] decorSprites;
    [SerializeField] private float decorChance = 0.12f;
    [SerializeField] private float decorMinScale = 0.85f;
    [SerializeField] private float decorMaxScale = 1.1f;
    [SerializeField] private float baseClearRadius = 2f;

    [Header("Карта и слои")]
    [SerializeField] private Vector2Int mapMin = new Vector2Int(-16, -10);
    [SerializeField] private Vector2Int mapMax = new Vector2Int(16, 10);
    [SerializeField] private float tileScale = 1.02f;
    [SerializeField] private int grassOrder = -10;
    [SerializeField] private int roadOrder = -8;
    [SerializeField] private int borderOrder = -7;
    [SerializeField] private int decorOrder = -4;

    private readonly List<GameObject> _tiles = new List<GameObject>();

    public void Build(Vector3[] path)
    {
        Clear();
        if (path == null || path.Length < 2) return;

        var roadCells = new HashSet<Vector2Int>();
        for (int i = 0; i < path.Length - 1; i++)
        {
            Vector2Int a = new Vector2Int(Mathf.RoundToInt(path[i].x), Mathf.RoundToInt(path[i].y));
            Vector2Int b = new Vector2Int(Mathf.RoundToInt(path[i + 1].x), Mathf.RoundToInt(path[i + 1].y));
            AddLineCells(roadCells, a, b);
        }

        var edgeAngles = new Dictionary<Vector2Int, float>();
        var innerAngles = new Dictionary<Vector2Int, float>();
        var outerDirtDir = new Dictionary<Vector2Int, float>();

        // Внутренние углы и прямые стыки
        for (int x = mapMin.x; x <= mapMax.x; x++)
        {
            for (int y = mapMin.y; y <= mapMax.y; y++)
            {
                Vector2Int cell = new Vector2Int(x, y);
                if (roadCells.Contains(cell)) continue;

                bool n = roadCells.Contains(cell + Vector2Int.up);
                bool s = roadCells.Contains(cell + Vector2Int.down);
                bool e = roadCells.Contains(cell + Vector2Int.right);
                bool w = roadCells.Contains(cell + Vector2Int.left);

                int roadCount = (n ? 1 : 0) + (s ? 1 : 0) + (e ? 1 : 0) + (w ? 1 : 0);

                if (roadCount == 1)
                {
                    float angle = 0f;
                    if (s) angle = 0f;        // земля снизу
                    else if (e) angle = 90f;  // земля справа
                    else if (n) angle = 180f; // земля сверху
                    else if (w) angle = 270f; // земля слева
                    edgeAngles[cell] = angle + edgeRotationOffset;
                }
                else if (roadCount == 2 && ((n && e) || (e && s) || (s && w) || (w && n)))
                {
                    // Исправлено: в Unity +90° идёт против часовой стрелки
                    float angle = 0f;
                    if (n && e) angle = 0f;        // дорога N+E -> трава SW
                    else if (e && s) angle = 270f; // дорога E+S -> трава NW
                    else if (s && w) angle = 180f; // дорога S+W -> трава NE
                    else if (w && n) angle = 90f;  // дорога W+N -> трава SE

                    innerAngles[cell] = angle + innerCornerRotationOffset;
                }
            }
        }

        // Внешние углы
        for (int x = mapMin.x; x <= mapMax.x; x++)
        {
            for (int y = mapMin.y; y <= mapMax.y; y++)
            {
                Vector2Int cell = new Vector2Int(x, y);
                if (roadCells.Contains(cell)) continue;
                if (edgeAngles.ContainsKey(cell) || innerAngles.ContainsKey(cell)) continue;

                bool n = roadCells.Contains(cell + Vector2Int.up);
                bool s = roadCells.Contains(cell + Vector2Int.down);
                bool e = roadCells.Contains(cell + Vector2Int.right);
                bool w = roadCells.Contains(cell + Vector2Int.left);
                if (n || s || e || w) continue;

                if (roadCells.Contains(cell + Vector2Int.up + Vector2Int.right))
                    outerDirtDir[cell] = 0f;
                else if (roadCells.Contains(cell + Vector2Int.up + Vector2Int.left))
                    outerDirtDir[cell] = 90f;
                else if (roadCells.Contains(cell + Vector2Int.down + Vector2Int.left))
                    outerDirtDir[cell] = 180f;
                else if (roadCells.Contains(cell + Vector2Int.down + Vector2Int.right))
                    outerDirtDir[cell] = 270f;
            }
        }

        Vector3 startPoint = path[0];
        Vector3 endPoint = path[path.Length - 1];

        // Расстановка
        for (int x = mapMin.x; x <= mapMax.x; x++)
        {
            for (int y = mapMin.y; y <= mapMax.y; y++)
            {
                Vector2Int cell = new Vector2Int(x, y);
                Vector3 pos = new Vector3(x, y, 0f);

                if (roadCells.Contains(cell))
                {
                    CreateTile($"Road_{x}_{y}", pos, dirtSprite, 0f, tileScale, roadOrder);
                }
                else if (innerAngles.TryGetValue(cell, out float inAngle) && innerCornerSprite != null)
                {
                    CreateTile($"Inner_{x}_{y}", pos, innerCornerSprite, inAngle, tileScale, borderOrder);
                }
                else if (edgeAngles.TryGetValue(cell, out float edAngle) && edgeSprite != null)
                {
                    CreateTile($"Edge_{x}_{y}", pos, edgeSprite, edAngle, tileScale, borderOrder);
                }
                else if (outerDirtDir.TryGetValue(cell, out float outAngle) && outerCornerSprite != null)
                {
                    CreateTile($"Outer_{x}_{y}", pos, outerCornerSprite, outAngle + outerCornerRotationOffset, tileScale, borderOrder);
                }
                else
                {
                    CreateTile($"Grass_{x}_{y}", pos, grassSprite, 0f, tileScale, grassOrder);

                    if (decorSprites != null && decorSprites.Length > 0 &&
                        Vector2.Distance(pos, startPoint) > baseClearRadius &&
                        Vector2.Distance(pos, endPoint) > baseClearRadius &&
                        Random.value < decorChance)
                    {
                        Sprite sp = decorSprites[Random.Range(0, decorSprites.Length)];
                        float ang = Random.Range(0, 4) * 90f;
                        float sc = tileScale * Random.Range(decorMinScale, decorMaxScale);
                        CreateTile($"Decor_{x}_{y}", pos, sp, ang, sc, decorOrder);
                    }
                }
            }
        }
    }

    private void AddLineCells(HashSet<Vector2Int> cells, Vector2Int a, Vector2Int b)
    {
        Vector2Int cur = a;
        cells.Add(cur);
        while (cur != b)
        {
            if (cur.x != b.x) cur.x += (b.x > cur.x ? 1 : -1);
            else if (cur.y != b.y) cur.y += (b.y > cur.y ? 1 : -1);
            cells.Add(cur);
        }
    }

    private void CreateTile(string objName, Vector3 pos, Sprite sprite, float angle, float scale, int order)
    {
        if (sprite == null) return;

        GameObject go = new GameObject(objName);
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        go.transform.localScale = Vector3.one * scale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;

        _tiles.Add(go);
    }

    public void Clear()
    {
        foreach (var go in _tiles)
            if (go != null) Destroy(go);
        _tiles.Clear();
    }
}