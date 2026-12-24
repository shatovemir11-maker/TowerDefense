using UnityEngine;

public class Enemy : MonoBehaviour
{
    [SerializeField] private float speed = 3f;
    [SerializeField] private int health = 100;
    [SerializeField] private int goldReward = 10;
    [SerializeField] private float rotationOffset = 0f;

    private Vector3[] _path;
    private int _index;
    private bool _isDead;
    private int _maxHealth;

    private Transform _hpBarFill;
    private Transform _hpBarRoot;
    private static Sprite _whiteSprite;

    public void Setup(EnemyData data, int level)
    {
        if (data == null) return;

        speed = data.speed;
        health = Mathf.RoundToInt(data.health * (1f + 0.3f * (level - 1)));
        goldReward = Mathf.RoundToInt(data.goldReward * (1f + 0.15f * (level - 1)));
        _maxHealth = health;

        var sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            if (data.sprite != null) sr.sprite = data.sprite;
            sr.color = data.color;
        }

        transform.localScale = Vector3.one * Mathf.Max(0.1f, data.scale);
    }

    public void Init(Vector3[] path)
    {
        _path = path;
        _index = 0;
        GameManager.Instance?.RegisterEnemy();
    }

    private void Start()
    {
        _maxHealth = health;
        CreateHealthBar();
    }

    private void CreateHealthBar()
    {
        if (_whiteSprite == null)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        GameObject barRoot = new GameObject("HP_Bar");
        barRoot.transform.SetParent(null); // не зависим от поворота танка
        _hpBarRoot = barRoot.transform;

        GameObject bg = new GameObject("HP_BG");
        bg.transform.SetParent(barRoot.transform, false);
        bg.transform.localPosition = new Vector3(0f, 0f, 0f);
        bg.transform.localScale = new Vector3(1.0f, 0.12f, 1f);
        var bgSr = bg.AddComponent<SpriteRenderer>();
        bgSr.sprite = _whiteSprite;
        bgSr.color = Color.black;
        bgSr.sortingOrder = 5;

        GameObject fill = new GameObject("HP_Fill");
        fill.transform.SetParent(barRoot.transform, false);
        fill.transform.localPosition = new Vector3(0f, 0f, -0.01f);
        fill.transform.localScale = new Vector3(0.96f, 0.08f, 1f);
        var fillSr = fill.AddComponent<SpriteRenderer>();
        fillSr.sprite = _whiteSprite;
        fillSr.color = Color.green;
        fillSr.sortingOrder = 6;

        _hpBarFill = fill.transform;
    }

    private void LateUpdate()
    {
        if (_hpBarRoot != null)
        {
            _hpBarRoot.position = transform.position + Vector3.up * 0.85f;
            _hpBarRoot.rotation = Quaternion.identity;
            _hpBarRoot.localScale = Vector3.one * Mathf.Max(0.5f, transform.localScale.x);
        }
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsEnded) return;
        if (_path == null || _path.Length == 0 || _index >= _path.Length) return;

        Vector3 target = _path[_index];

        Vector3 dir = target - transform.position;
        if (dir.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle + rotationOffset);
        }

        transform.position = Vector3.MoveTowards(
            transform.position, target, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, target) < 0.1f)
        {
            _index++;
            if (_index >= _path.Length)
            {
                GameManager.Instance.EnemyReachedEnd();
                Destroy(gameObject);
            }
        }
    }

    public void TakeDamage(int damage)
    {
        if (_isDead) return;
        health -= damage;

        if (_hpBarFill != null)
        {
            float ratio = Mathf.Clamp01((float)health / _maxHealth);
            _hpBarFill.localScale = new Vector3(0.96f * ratio, 0.08f, 1f);
        }

        if (health <= 0)
        {
            _isDead = true;
            GameManager.Instance.EnemyKilled(goldReward);
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (_hpBarRoot != null)
            Destroy(_hpBarRoot.gameObject);
    }
}