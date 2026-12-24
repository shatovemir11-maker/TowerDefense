using UnityEngine;

public class Tower : MonoBehaviour
{
    [SerializeField] private float range = 5f;
    [SerializeField] private float fireRate = 2f;
    [SerializeField] private int damage = 25;
    [SerializeField] private Projectile projectilePrefab;

    private TowerData _data;
    private float _cooldown;
    private SpriteRenderer _sr;
    private int _level = 1;
    private int _totalSpent;

    public float Range => range;
    public int Level => _level;
    public string TowerName => _data != null ? _data.towerName : "Башня";
    public int UpgradeCost => _data.upgradeCost * _level;
    public int SellValue => Mathf.RoundToInt(_totalSpent * 0.7f);

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
    }

    public void Setup(TowerData data)
    {
        _data = data;
        range = data.range;
        fireRate = data.fireRate;
        damage = data.damage;
        _totalSpent = data.cost;
        _level = 1;

        if (_sr != null)
        {
            if (data.sprite != null) _sr.sprite = data.sprite;
            _sr.color = Color.white;
        }
    }

    public bool TryUpgrade()
    {
        if (_data == null) return false;
        int cost = UpgradeCost;
        if (!GameManager.Instance.SpendGold(cost)) return false;

        _level++;
        _totalSpent += cost;
        damage += _data.damageBonus;
        range += _data.rangeBonus;
        fireRate += _data.fireRateBonus;

        transform.localScale *= 1.12f;
        return true;
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsEnded) return;

        _cooldown -= Time.deltaTime;
        if (_cooldown > 0f) return;

        Enemy target = FindTarget();
        if (target != null)
        {
            Shoot(target);
            _cooldown = 1f / Mathf.Max(0.01f, fireRate);
        }
    }

    private Enemy FindTarget()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, range);
        Enemy closest = null;
        float minDist = float.MaxValue;

        foreach (var hit in hits)
        {
            if (hit.TryGetComponent<Enemy>(out var enemy))
            {
                float d = Vector2.Distance(transform.position, enemy.transform.position);
                if (d < minDist)
                {
                    minDist = d;
                    closest = enemy;
                }
            }
        }
        return closest;
    }

    private void Shoot(Enemy target)
    {
        // Поворачиваем турель к цели (-90, т.к. спрайт смотрит вверх)
        Vector3 dir = target.transform.position - transform.position;
        if (dir.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
        }

        Projectile proj = Instantiate(projectilePrefab, transform.position, Quaternion.identity);
        proj.Init(target, damage);
    }
}