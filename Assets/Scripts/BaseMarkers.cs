using UnityEngine;

public class BaseMarkers : MonoBehaviour
{
    [SerializeField] private Sprite enemyBaseSprite;
    [SerializeField] private Sprite playerBaseSprite;
    [SerializeField] private float scale = 1.4f;
    [SerializeField] private int sortingOrder = 2;

    private Transform _enemyBase;
    private Transform _playerBase;
    private static Sprite _fallbackSprite;

    private void Awake()
    {
        _enemyBase = CreateMarker("EnemyBase", enemyBaseSprite, new Color(0.75f, 0.75f, 0.75f));
        _playerBase = CreateMarker("PlayerBase", playerBaseSprite, new Color(0.2f, 0.9f, 0.3f));
    }

    private Transform CreateMarker(string objName, Sprite sprite, Color fallbackColor)
    {
        GameObject obj = new GameObject(objName);
        obj.transform.SetParent(null, false);

        var sr = obj.AddComponent<SpriteRenderer>();
        if (sprite != null)
        {
            sr.sprite = sprite;
            sr.color = Color.white;
        }
        else
        {
            sr.sprite = GetFallbackSprite();
            sr.color = fallbackColor;
        }
        sr.sortingOrder = sortingOrder;

        obj.transform.localScale = Vector3.one * Mathf.Max(0.2f, scale);
        return obj.transform;
    }

    private Sprite GetFallbackSprite()
    {
        if (_fallbackSprite != null) return _fallbackSprite;
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        _fallbackSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return _fallbackSprite;
    }

    public void Place(Vector3[] path)
    {
        if (path == null || path.Length < 2) return;

        if (_enemyBase != null)
            _enemyBase.position = new Vector3(path[0].x, path[0].y, 0f);

        if (_playerBase != null)
            _playerBase.position = new Vector3(path[path.Length - 1].x, path[path.Length - 1].y, 0f);
    }
}