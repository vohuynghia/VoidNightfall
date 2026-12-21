using UnityEngine;

public class Turret : MonoBehaviour
{
	[Header("Data Configuration (Tùy chọn - Ưu tiên lấy từ TurretData)")]
	[SerializeField] private TurretData _turretData;

	[Header("Power & Lifecycle Connection")]
	[SerializeField] private BuildingLifecycle _lifecycle;
	[SerializeField] private GameObject _noPowerIndicator; // Icon tia sét mất điện trên đầu trụ

	[Header("Turret Targeting & Rotation")]
	[SerializeField] private Transform _turretHead;        // Kéo HeadPivot vào đây
	[SerializeField] private LayerMask _enemyLayer;

	[Header("Weapon Prefabs & VFX")]
	[SerializeField] private GameObject _turretProjectilePrefab; // Prefab gắn TurretProjectile (CellAmmo1 hoặc CellAmmo2)
	[SerializeField] private Transform _firePoint;               // Điểm đầu nòng súng
	[SerializeField] private ParticleSystem _flameVFX;           // Particle System lửa (dành riêng cho Flamethrower)
	[SerializeField] private GameObject _muzzleVfxPrefab;

	[Header("Fallback Stats (Dùng khi không gán TurretData)")]
	[SerializeField] private TurretWeaponType _weaponType = TurretWeaponType.RapidBullet;
	[SerializeField] private TurretAmmoType _ammoType = TurretAmmoType.CellAmmo1;
	[SerializeField] private float _range = 10f;
	[SerializeField] private float _rotationSpeed = 8f;
	[SerializeField] private float _fireRate = 0.25f;
	[SerializeField] private float _bulletSpeed = 28f;
	[SerializeField] private float _damage = 15f;
	[SerializeField] private float _explosionRadius = 4.0f;
	[SerializeField] private float _flameConeAngle = 35f;

	private Transform _currentTarget;
	private float _nextFireTime;
	private float _scanTimer;

	// Thuộc tính đọc thông số ưu tiên từ TurretData
	private TurretWeaponType WeaponType => _turretData != null ? _turretData.WeaponType : _weaponType;
	private TurretAmmoType AmmoType => _turretData != null ? _turretData.AmmoType : _ammoType;
	private float Range => _turretData != null ? _turretData.DetectionRange : _range;
	private float RotationSpeed => _turretData != null ? _turretData.RotateSpeed : _rotationSpeed;
	private float FireRate => _turretData != null ? _turretData.FireRate : _fireRate;
	private float BulletSpeed => _turretData != null ? _turretData.BulletSpeed : _bulletSpeed;
	private float Damage => _turretData != null ? _turretData.BulletDamage : _damage;
	private float ExplosionRadius => _turretData != null ? _turretData.ExplosionRadius : _explosionRadius;
	private float FlameConeAngle => _turretData != null ? _turretData.FlameConeAngle : _flameConeAngle;

	private void Awake()
	{
		if (_lifecycle == null)
			_lifecycle = GetComponentInParent<BuildingLifecycle>();

		if (_noPowerIndicator != null)
			_noPowerIndicator.SetActive(false);

		StopFlameVFX();
	}

	private void Update()
	{
		// 1. Kiểm tra công trình đã xây xong chưa (Constructing / Ruined thì không hoạt động)
		if (_lifecycle != null && _lifecycle.State != BuildingState.Active)
		{
			if (_noPowerIndicator != null) _noPowerIndicator.SetActive(false);
			StopFlameVFX();
			_currentTarget = null;
			return;
		}

		// 2. Kiểm tra trạng thái cấp điện
		bool isPowered = _lifecycle == null || _lifecycle.IsPowered;
		if (_noPowerIndicator != null)
			_noPowerIndicator.SetActive(!isPowered);

		if (!isPowered)
		{
			StopFlameVFX();
			_currentTarget = null;
			return;
		}

		// 3. Quét tìm mục tiêu định kỳ mỗi 0.2s để tối ưu hiệu năng
		_scanTimer -= Time.deltaTime;
		if (_scanTimer <= 0f)
		{
			_scanTimer = 0.2f;
			FindTarget();
		}

		// 4. Xoay nòng và khai hỏa
		if (_currentTarget != null)
		{
			RotateTowardsTarget();
			HandleWeaponAttack();
		}
		else
		{
			StopFlameVFX();
		}
	}

	private void FindTarget()
	{
		if (_currentTarget != null)
		{
			float dist = Vector3.Distance(transform.position, _currentTarget.position);
			HealthSystem hp = _currentTarget.GetComponentInParent<HealthSystem>();
			if (dist > Range || !_currentTarget.gameObject.activeInHierarchy || (hp != null && hp.CurrentHealth <= 0f))
			{
				_currentTarget = null;
			}
		}

		if (_currentTarget == null)
		{
			Collider[] hits = Physics.OverlapSphere(transform.position, Range, _enemyLayer, QueryTriggerInteraction.Collide);
			float closestDistance = Mathf.Infinity;
			Transform closestEnemy = null;

			foreach (var hit in hits)
			{
				HealthSystem hp = hit.GetComponentInParent<HealthSystem>();
				if (hp != null && hp.CurrentHealth <= 0f) continue;

				float distanceToEnemy = Vector3.Distance(transform.position, hit.transform.position);
				if (distanceToEnemy < closestDistance)
				{
					closestDistance = distanceToEnemy;
					closestEnemy = hp != null ? hp.transform : hit.transform;
				}
			}

			_currentTarget = closestEnemy;
		}
	}

	private void RotateTowardsTarget()
	{
		if (_turretHead == null || _currentTarget == null) return;

		Vector3 direction = _currentTarget.position - _turretHead.position;
		direction.y = 0f; // Giữ đầu tháp xoay ngang quanh trục Y

		if (direction.sqrMagnitude > 0.001f)
		{
			Quaternion targetRotation = Quaternion.LookRotation(direction);
			_turretHead.rotation = Quaternion.Slerp(_turretHead.rotation, targetRotation, RotationSpeed * Time.deltaTime);
		}
	}

	private void HandleWeaponAttack()
	{
		if (_turretHead == null || _currentTarget == null) return;

		// Chỉ khai hỏa khi nòng súng đã quay gần đúng hướng mục tiêu (sai số < 20 độ)
		Vector3 flatDir = _currentTarget.position - _turretHead.position;
		flatDir.y = 0f;
		if (Vector3.Angle(_turretHead.forward, flatDir) > 20f)
		{
			StopFlameVFX();
			return;
		}

		if (WeaponType == TurretWeaponType.Flamethrower)
		{
			if (_flameVFX != null && !_flameVFX.isPlaying)
				_flameVFX.Play();

			ApplyFlamethrowerDamage();
		}
		else
		{
			if (Time.time >= _nextFireTime)
			{
				ShootProjectile();
				_nextFireTime = Time.time + FireRate;
			}
		}
	}

	private void ShootProjectile()
	{
		if (_turretProjectilePrefab == null || _firePoint == null) return;

		// Với tên lửa vòng cung (CellAmmo2), nhắm thấp gần chân quái để dễ nổ lan trúng cả bầy
		Vector3 aimPoint = (AmmoType == TurretAmmoType.CellAmmo2)
			? _currentTarget.position + Vector3.up * 0.3f
			: _currentTarget.position + Vector3.up * 0.9f;

		Vector3 shootDirection = (aimPoint - _firePoint.position).normalized;

		GameObject projObj = Instantiate(_turretProjectilePrefab, _firePoint.position, Quaternion.LookRotation(shootDirection));
		if (_muzzleVfxPrefab != null)
			Destroy(Instantiate(_muzzleVfxPrefab, _firePoint.position, Quaternion.LookRotation(shootDirection)), 0.3f);

		if (projObj.TryGetComponent<TurretProjectile>(out var turretProj))
		{
			turretProj.Init(shootDirection, BulletSpeed, Damage, AmmoType, ExplosionRadius, _enemyLayer, aimPoint, _currentTarget);
		}
	}

	private void ApplyFlamethrowerDamage()
	{
		Collider[] hits = Physics.OverlapSphere(transform.position, Range, _enemyLayer, QueryTriggerInteraction.Collide);
		foreach (var hit in hits)
		{
			Vector3 toEnemy = hit.transform.position - _turretHead.position;
			toEnemy.y = 0f;

			if (Vector3.Angle(_turretHead.forward, toEnemy) <= FlameConeAngle)
			{
				HealthSystem hp = hit.GetComponentInParent<HealthSystem>();
				if (hp != null && hp.CurrentHealth > 0f)
				{
					hp.TakeDamage(Damage * Time.deltaTime);
				}
			}
		}
	}

	private void StopFlameVFX()
	{
		if (_flameVFX != null && _flameVFX.isPlaying)
			_flameVFX.Stop();
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.yellow;
		Gizmos.DrawWireSphere(transform.position, Range);
	}
}