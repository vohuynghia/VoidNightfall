using UnityEngine;

public class TurretProjectile : MonoBehaviour
{
	[Header("Visual & Effects")]
	[SerializeField] private GameObject _impactVfxPrefab; // Prefab v? n? khi ch?m ?ích
	[SerializeField] private float _vfxLifeTime = 1.5f;
	[SerializeField] private float _maxLifeTime = 6.0f;
	[SerializeField] private float _trailFadeTime = 2.0f; // Th?i gian ch? khói tan sau khi n?

	[Header("Missile Ballistic Arc (Ch? dùng cho CellAmmo2)")]
	[SerializeField] private float _arcHeightRatio = 0.22f; // ?? cao vòng cung = % kho?ng cách (0.2 = cao v?a, 0.3 = r?t cao)
	[SerializeField] private float _minArcHeight = 3.0f;    // ?? cao t?i thi?u khi b?n g?n
	[SerializeField] private float _maxArcHeight = 14.0f;   // ?? cao t?i ?a khi b?n c?c xa
	[SerializeField] private LayerMask _groundLayer;        // Ch?n Ground / Terrain ?? n? khi ch?m ??t

	[Header("Soft Homing (Bám m?c tiêu nh? cho CellAmmo2)")]
	[SerializeField] private float _homingStrength = 3.5f;   // ?? bám (2-4: bám m??t t? nhiên, >8: bám g?t nh? khóa m?c tiêu)
	[SerializeField] private float _stopHomingAtT = 0.85f;   // Ng?ng b? lái ? 15% cu?i qu? ??o ?? cú lao xu?ng nhìn th?t


	private Vector3 _direction;
	private Vector3 _startPos;
	private Vector3 _targetPos;
	private Vector3 _lastPos;
	private float _speed;
	private float _damage;
	private TurretAmmoType _ammoType;
	private float _explosionRadius;
	private LayerMask _enemyLayer;

	private bool _useArc;
	private float _flightDuration;
	private float _elapsedTime;
	private float _arcHeight;
	private bool _hasExploded;
	private Transform _targetTransform;

	public void Init(
	Vector3 direction,
	float speed,
	float damage,
	TurretAmmoType ammoType,
	float explosionRadius,
	LayerMask enemyLayer,
	Vector3? targetPosition = null,
	Transform targetTransform = null)
	{
		_direction = direction.normalized;
		_speed = Mathf.Max(0.1f, speed);
		_damage = damage;
		_ammoType = ammoType;
		_explosionRadius = explosionRadius;
		_enemyLayer = enemyLayer;
		_targetTransform = targetTransform;

		_startPos = transform.position;
		_lastPos = _startPos;

		if (_ammoType == TurretAmmoType.CellAmmo2 && targetPosition.HasValue)
		{
			_useArc = true;
			_targetPos = targetPosition.Value;

			float flatDist = Vector3.Distance(
				new Vector3(_startPos.x, 0f, _startPos.z),
				new Vector3(_targetPos.x, 0f, _targetPos.z)
			);

			_arcHeight = Mathf.Clamp(flatDist * _arcHeightRatio, _minArcHeight, _maxArcHeight);
			_flightDuration = Mathf.Max(0.35f, flatDist / _speed);
			_elapsedTime = 0f;
		}
		else
		{
			_useArc = false;
			if (_direction != Vector3.zero)
				transform.rotation = Quaternion.LookRotation(_direction);
		}

		Invoke(nameof(CleanupSelf), _maxLifeTime);
	}

	private void Update()
	{
		if (_hasExploded) return;

		if (_useArc)
			UpdateArcFlight();
		else
			UpdateStraightFlight();
	}

	private void UpdateStraightFlight()
	{
		float step = _speed * Time.deltaTime;
		if (Physics.Raycast(transform.position, _direction, out RaycastHit hit, step, _enemyLayer, QueryTriggerInteraction.Collide))
		{
			transform.position = hit.point;
			Detonate(hit.collider);
			return;
		}

		transform.position += _direction * step;
	}

	private void UpdateArcFlight()
	{
		_elapsedTime += Time.deltaTime;
		float t = Mathf.Clamp01(_elapsedTime / _flightDuration);

		// C?p nh?t nh? ?i?m r?i n?u m?c tiêu còn s?ng và ch?a t?i ?o?n lao xu?ng cu?i
		if (_targetTransform != null && _targetTransform.gameObject.activeInHierarchy && t < _stopHomingAtT)
		{
			Vector3 desiredPos = _targetTransform.position + Vector3.up * 0.3f;
			_targetPos = Vector3.Lerp(_targetPos, desiredPos, _homingStrength * Time.deltaTime);
		}

		// Tính v? trí m?i trên ???ng cong Parabol
		Vector3 nextPos = Vector3.Lerp(_startPos, _targetPos, t);
		nextPos.y += 4f * _arcHeight * t * (1f - t);

		Vector3 moveVec = nextPos - _lastPos;
		float moveDist = moveVec.magnitude;

		if (moveVec.sqrMagnitude > 0.0001f)
			transform.rotation = Quaternion.LookRotation(moveVec.normalized);

		LayerMask hitMask = _enemyLayer | _groundLayer;
		if (moveDist > 0.001f && Physics.Raycast(_lastPos, moveVec.normalized, out RaycastHit hit, moveDist, hitMask, QueryTriggerInteraction.Collide))
		{
			transform.position = hit.point;
			Detonate(hit.collider);
			return;
		}

		transform.position = nextPos;
		_lastPos = nextPos;

		if (t >= 1f)
		{
			Detonate(null);
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (_hasExploded) return;

		bool isEnemy = other.CompareTag("Enemy") || ((_enemyLayer.value & (1 << other.gameObject.layer)) != 0);
		bool isGround = _useArc && ((_groundLayer.value & (1 << other.gameObject.layer)) != 0);

		if (!isEnemy && !isGround) return;

		Detonate(isEnemy ? other : null);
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