using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 10f;

    private Enemy _target;
    private int _damage;

    public void Init(Enemy target, int damage)
    {
        _target = target;
        _damage = damage;
    }

    private void Update()
    {
        if (_target == null)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = Vector3.MoveTowards(
            transform.position, _target.transform.position, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, _target.transform.position) < 0.2f)
        {
            _target.TakeDamage(_damage);
            Destroy(gameObject);
        }
    }
}