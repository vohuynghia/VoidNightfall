using UnityEngine;

/// <summary>
/// Xử lý combat của player:
/// Chuột trái giữ = bắn đạn
/// Chuột phải click = chém gần
/// Thân trên xoay theo chuột, chân xoay theo di chuyển
/// </summary>
public class PlayerCombat : MonoBehaviour
{
	[Header("Upper Body Aiming")]
	[Tooltip("Kéo khớp xương thân trên/ngực của Robot vào đây (Torso / Spine)")]
	[SerializeField] private Transform _upperBodyBone;
	[SerializeField] private float _upperBodyTurnSpeed = 20f;
	[SerializeField] private GameObject _muzzleVfxPrefab;

	[Header("Gun - Chuột trái")]
	[SerializeField] private GameObject _projectilePrefab;
	[SerializeField] private Transform _gunPoint;       // Điểm bắn đạn
	[SerializeField] private float _fireRate = 0.15f;   // Giây giữa mỗi viên
	[SerializeField] private float _bulletSpeed = 20f;
	[SerializeField] private float _bulletDamage = 10f;

	[Header("Melee - Chuột phải")]
	[SerializeField] private float _meleeRange = 2f;
	[SerializeField] private float _meleeDamage = 30f;
	[SerializeField] private float _meleeCooldown = 0.5f;
	[SerializeField] private LayerMask _enemyLayer;

	private float _nextFireTime;
	private float _nextMeleeTime;
	private Camera _camera;
	private PlayerController _controller;
	private Vector3 _mouseAimPoint;

	private void Awake()
	{
		_camera = Camera.main;
		_controller = GetComponent<PlayerController>();
	}

	private void Update()
	{
		UpdateMouseAimPoint();

		if (_controller != null && _controller.IsDashing)
			return;

		if (Input.GetMouseButton(0) && !IsPointerOverUI())
			TryShoot();

		if (Input.GetMouseButtonDown(1) && !IsPointerOverUI())
			TryMelee();
	}

	private void UpdateMouseAimPoint()
	{
		Ray ray = _camera.ScreenPointToRay(Input.mousePosition);
		float aimHeight = _gunPoint != null ? _gunPoint.position.y : transform.position.y;
		Plane groundPlane = new Plane(Vector3.up, new Vector3(0, aimHeight, 0));

		if (groundPlane.Raycast(ray, out float enter))
		{
			_mouseAimPoint = ray.GetPoint(enter);
		}
		else if (Physics.Raycast(ray, out RaycastHit hit, 200f))
		{
			_mouseAimPoint = hit.point;
		}
	}

	// LateUpdate chạy SAU KHI Animation tính toán xong -> ghi đè góc xoay của thân trên
	private void LateUpdate()
	{
		if (_upperBodyBone != null)
		{
			Vector3 dir = _mouseAimPoint - _upperBodyBone.position;
			dir.y = 0;

			if (dir.sqrMagnitude > 0.001f)
			{
				Quaternion targetRot = Quaternion.LookRotation(dir);
				_upperBodyBone.rotation = targetRot;
			}
		}
	}

	void TryShoot()
	{
		if (Time.time < _nextFireTime) return;
		if (_projectilePrefab == null || _gunPoint == null) return;

		_nextFireTime = Time.time + _fireRate;

		Vector3 direction = (_mouseAimPoint - _gunPoint.position).normalized;
		direction.y = 0;

		GameObject bullet = Instantiate(_projectilePrefab, _gunPoint.position, Quaternion.identity);
		bullet.GetComponent<Projectile>().Init(direction, _bulletSpeed, _bulletDamage, "Enemy");

		if (_muzzleVfxPrefab != null)
			Destroy(Instantiate(_muzzleVfxPrefab, _gunPoint.position, Quaternion.LookRotation(direction)), 0.3f);
	}

	void TryMelee()
	{
		if (Time.time < _nextMeleeTime) return;
		_nextMeleeTime = Time.time + _meleeCooldown;

		Vector3 aim = _mouseAimPoint - transform.position;
		aim.y = 0;
		if (TryGetComponent<PlasmaSword>(out var sword)) sword.Play(aim);

		Collider[] hits = Physics.OverlapSphere(transform.position, _meleeRange, _enemyLayer, QueryTriggerInteraction.Collide);
		var damaged = new System.Collections.Generic.HashSet<HealthSystem>();

		foreach (var hit in hits)
		{
			Vector3 toEnemy = hit.transform.position - transform.position;
			toEnemy.y = 0;
			if (Vector3.Angle(aim, toEnemy) > 60f) continue; // chỉ chém trong cung 120°

			HealthSystem health = hit.GetComponentInParent<HealthSystem>();
			if (health != null && health.CurrentHealth > 0f && damaged.Add(health))
				health.TakeDamage(_meleeDamage);
		}
	}

	bool IsPointerOverUI()
	{
		return UnityEngine.EventSystems.EventSystem.current != null &&
			   UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.red;
		Gizmos.DrawWireSphere(transform.position, _meleeRange);
	}
}