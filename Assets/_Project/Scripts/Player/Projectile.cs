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
    [SerializeField] private LayerMask _enemyLayer;
    [SerializeField] private float _hitDepth = 3f; // dò xuống dưới viên đạn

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
        Vector3 top = transform.position;
        Vector3 bottom = top + Vector3.down * _hitDepth;

        // Quái đã nằm ngay trong vùng đạn
        Collider[] inside = Physics.OverlapCapsule(top, bottom, 0.3f, _enemyLayer, QueryTriggerInteraction.Collide);
        if (inside.Length > 0) { HandleHit(inside[0]); return; }

        // Quái nằm trên đường bay của frame này
        if (Physics.CapsuleCast(top, bottom, 0.3f, _direction, out RaycastHit hit, step, _enemyLayer, QueryTriggerInteraction.Collide))
        {
            transform.position += _direction * hit.distance;
            HandleHit(hit.collider);
            return;
        }

        transform.position += _direction * step;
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