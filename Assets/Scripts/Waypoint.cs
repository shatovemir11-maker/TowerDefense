using UnityEngine;

public class Waypoint : MonoBehaviour
{
    [SerializeField] private Vector3[] points;

    [Header("Дорога")]
    [SerializeField] private Sprite roadSprite;
    [SerializeField] private float roadWidth = 0.8f;
    [SerializeField] private int roadSortingOrder = -50;

    private Vector3 _origin;

    private void Awake()
    {
        _origin = transform.position;
    }

    public Vector3[] GetWorldPoints()
    {
        if (points == null) return new Vector3[0];

        var result = new Vector3[points.Length];
        for (int i = 0; i < points.Length; i++)
            result[i] = _origin + points[i];
        return result;
    }

    public void GenerateRandom(int level)
    {
        transform.position = Vector3.zero;
        _origin = Vector3.zero;

        int maxCols = Mathf.Clamp(4 + level / 2, 4, 7);
        int columns = Random.Range(3, maxCols + 1);

        int top = Random.Range(5, 7);
        int bottom = Random.Range(-7, -5);
        bool startTop = Random.value > 0.5f;

        int step = Mathf.Clamp(Mathf.RoundToInt(24f / Mathf.Max(1, columns - 1)), 3, 8);
        int totalWidth = step * (columns - 1);
        int xStart = -totalWidth / 2 - Random.Range(0, 2);
        int xEnd = xStart + totalWidth;

        if (xEnd > 14) { int shift = xEnd - 14; xStart -= shift; xEnd -= shift; }
        if (xStart < -14) { int shift = -14 - xStart; xStart += shift; xEnd += shift; }

        Vector3[] pts = new Vector3[columns * 2];
        int idx = 0;

        for (int i = 0; i < columns; i++)
        {
            int x = xStart + i * step;
            bool firstTop = (i % 2 == 0) ? startTop : !startTop;
            int yFirst = firstTop ? top : bottom;
            int ySecond = firstTop ? bottom : top;

            pts[idx++] = new Vector3(x, yFirst, 0f);
            pts[idx++] = new Vector3(x, ySecond, 0f);
        }

        points = pts;
    }

    private void BuildRoad(Vector3[] pts)
    {
        Transform oldRoad = transform.Find("Road");
        if (oldRoad != null) Destroy(oldRoad.gameObject);

        if (roadSprite == null) return;

        GameObject roadRoot = new GameObject("Road");
        roadRoot.transform.SetParent(transform, false);

        for (int i = 0; i < pts.Length - 1; i++)
        {
            Vector3 a = pts[i];
            Vector3 b = pts[i + 1];
            float dist = Vector3.Distance(a, b);
            if (dist < 0.001f) continue;

            Vector3 dir = (b - a).normalized;
            int steps = Mathf.Max(1, Mathf.CeilToInt(dist / Mathf.Max(0.1f, roadWidth)));
            float stepLen = dist / steps;

            for (int s = 0; s <= steps; s++)
            {
                GameObject tile = new GameObject($"RoadTile_{i}_{s}");
                tile.transform.SetParent(roadRoot.transform, false);
                tile.transform.localPosition = a + dir * (s * stepLen);
                tile.transform.localScale = Vector3.one * roadWidth;

                SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
                sr.sprite = roadSprite;
                sr.color = Color.white;
                sr.sortingOrder = roadSortingOrder;
            }
        }
    }

    private void OnDrawGizmos()
    {
        Vector3 origin = Application.isPlaying ? _origin : transform.position;
        if (points == null) return;

        Gizmos.color = Color.green;
        for (int i = 0; i < points.Length; i++)
        {
            Gizmos.DrawWireSphere(origin + points[i], 0.3f);
            if (i < points.Length - 1)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(origin + points[i], origin + points[i + 1]);
            }
        }
    }
}