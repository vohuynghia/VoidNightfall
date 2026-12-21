using UnityEngine;

/// <summary>
/// Viên đạn bay thẳng cho Player: chống xuyên mục tiêu bằng Raycast,
/// tự tách Trail/Particle để tan mượt khi trúng địch.
/// </summary>
public class Projectile : MonoBehaviour
{
    [Header("Hit Effects (Tùy chọn)")]
    [SerializeField] private GameObject _impactVfxPrefab;
    [SerializeField] private float _vfxLifeTime = 0.5f;
    [SerializeField] private float _trailFadeTime = 0.4f;
    [SerializeField] private float _maxLifeTime = 3f;

    private float _speed;
    private float _damage;
    private Vector3 _direction;
    private string _targetTag;
    private bool _hasHit;

    public void Init(Vector3 direction, float speed, float damage, string targetTag)
    {
        _direction = direction.normalized;
        _speed = speed;
        _damage = damage;
        _targetTag = targetTag;
        _hasHit = false;

        if (_direction != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(_direction);

        Invoke(nameof(CleanupSelf), _maxLifeTime);
    }

    private void Update()
    {
        if (_hasHit) return;

        float step = _speed * Time.deltaTime;

        // Raycast chống đạn bay nhanh xuyên qua Collider của Enemy
        if (Physics.Raycast(transform.position, _direction, out RaycastHit hit, step, ~0, QueryTriggerInteraction.Collide))
        {
            if (hit.collider.CompareTag(_targetTag))
            {
                transform.position = hit.point;
                HandleHit(hit.collider);
                return;
            }
        }

        transform.position += _direction * step;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_hasHit || !other.CompareTag(_targetTag)) return;
        HandleHit(other);
    }

    private void HandleHit(Collider targetCollider)
    {
        _hasHit = true;
        CancelInvoke(nameof(CleanupSelf));

        HealthSystem health = targetCollider.GetComponentInParent<HealthSystem>();
        if (health != null && health.CurrentHealth > 0f)
        {
            health.TakeDamage(_damage);
        }

        if (_impactVfxPrefab != null)
        {
            GameObject spark = Instantiate(_impactVfxPrefab, transform.position, Quaternion.identity);
            Destroy(spark, _vfxLifeTime);
        }

        CleanupSelf();
    }

    private void CleanupSelf()
    {
        ParticleSystem[] particles = GetComponentsInChildren<ParticleSystem>();
        foreach (var ps in particles)
        {
            ps.transform.SetParent(null);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(ps.gameObject, _trailFadeTime);
        }

        Destroy(gameObject);
    }
}