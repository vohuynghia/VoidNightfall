using UnityEngine;

public class TurretProjectile : MonoBehaviour
{
	[Header("Visual & Effects")]
	[SerializeField] private GameObject _impactVfxPrefab; // Prefab v? n? khi ch?m ?ích
	[SerializeField] private float _vfxLifeTime = 1.5f;
	[SerializeField] private float _maxLifeTime = 4.0f;
	[SerializeField] private float _trailFadeTime = 2.0f; // Th?i gian ch? khói tan sau khi n?

	private Vector3 _direction;
	private float _speed;
	private float _damage;
	private TurretAmmoType _ammoType;
	private float _explosionRadius;
	private LayerMask _enemyLayer;
	private bool _hasExploded;

	public void Init(
		Vector3 direction,
		float speed,
		float damage,
		TurretAmmoType ammoType,
		float explosionRadius,
		LayerMask enemyLayer)
	{
		_direction = direction.normalized;
		_speed = speed;
		_damage = damage;
		_ammoType = ammoType;
		_explosionRadius = explosionRadius;
		_enemyLayer = enemyLayer;

		if (_direction != Vector3.zero)
			transform.rotation = Quaternion.LookRotation(_direction);

		Invoke(nameof(CleanupSelf), _maxLifeTime);
	}

	private void Update()
	{
		if (_hasExploded) return;

		float step = _speed * Time.deltaTime;
		if (Physics.Raycast(transform.position, _direction, out RaycastHit hit, step, _enemyLayer, QueryTriggerInteraction.Collide))
		{
			transform.position = hit.point;
			Detonate(hit.collider);
			return;
		}

		transform.position += _direction * step;
	}

	private void OnTriggerEnter(Collider other)
	{
		if (_hasExploded) return;

		bool isEnemy = other.CompareTag("Enemy") || ((_enemyLayer.value & (1 << other.gameObject.layer)) != 0);
		if (!isEnemy) return;

		Detonate(other);
	}

	private void Detonate(Collider directHitCollider)
	{
		if (_hasExploded) return;
		_hasExploded = true;
		CancelInvoke(nameof(CleanupSelf));

		if (_ammoType == TurretAmmoType.CellAmmo2 && _explosionRadius > 0f)
		{
			Collider[] splashHits = Physics.OverlapSphere(transform.position, _explosionRadius, _enemyLayer, QueryTriggerInteraction.Collide);
			foreach (var col in splashHits)
			{
				HealthSystem hp = col.GetComponentInParent<HealthSystem>();
				if (hp != null && hp.CurrentHealth > 0f)
					hp.TakeDamage(_damage);
			}
		}
		else if (directHitCollider != null)
		{
			HealthSystem hp = directHitCollider.GetComponentInParent<HealthSystem>();
			if (hp != null && hp.CurrentHealth > 0f)
				hp.TakeDamage(_damage);
		}

		if (_impactVfxPrefab != null)
		{
			GameObject vfx = Instantiate(_impactVfxPrefab, transform.position, Quaternion.identity);
			Destroy(vfx, _vfxLifeTime);
		}

		DetachParticlesAndDestroy();
	}

	private void CleanupSelf()
	{
		DetachParticlesAndDestroy();
	}

	private void DetachParticlesAndDestroy()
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

	private void OnDrawGizmosSelected()
	{
		if (_ammoType == TurretAmmoType.CellAmmo2)
		{
			Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.4f);
			Gizmos.DrawWireSphere(transform.position, _explosionRadius);
		}
	}
}