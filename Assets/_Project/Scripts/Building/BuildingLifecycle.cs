using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public enum BuildingState
{
	Constructing, // Đang xây dựng
	Active,       // Đang hoạt động bình thường
	Ruined        // Đã bị phá hủy/cháy hỏng
}

[RequireComponent(typeof(PlacedBuildingInfo))]
public class BuildingLifecycle : MonoBehaviour
{
	[Header("Visual Settings")]
	[SerializeField] private Material _hologramMaterial;
	[SerializeField] private Color _ruinedColor = new Color(0.2f, 0.2f, 0.2f, 1f);
	[SerializeField] private GameObject _ruinedFireVfxPrefab;

	[Header("Power Settings")]
	[Tooltip("Kéo file Prefab NoPowerIndicator vào đây")]
	[SerializeField] private GameObject _noPowerPrefab; 
	[Tooltip("Độ cao của icon so với mặt đất/công trình")]
	[SerializeField] private float _iconHeightOffset = 2.5f;

	[Header("Placement Mode")]
	[Tooltip("Tích chọn nếu công trình này được đặt sẵn trên Scene từ trước")]
	[SerializeField] private bool _startActive = false;

	public BuildingState State { get; private set; } = BuildingState.Constructing;
	public float ConstructionProgress { get; private set; }
	public bool IsPowered { get; private set; } = true;

	private PlacedBuildingInfo _buildingInfo;
	private HealthSystem _healthSystem;
	private GameObject _spawnedNoPowerIcon;
	private bool _isStorageApplied = false;

	private struct RendererData
	{
		public Renderer renderer;
		public Material[] originalMaterials;
	}
	private readonly List<RendererData> _renderersData = new List<RendererData>();
	private GameObject _activeFireVfx;
	private TextMeshPro _worldCountdownText;
	private MaterialPropertyBlock _propBlock;

	private void Awake()
	{
		_buildingInfo = GetComponent<PlacedBuildingInfo>();
		_healthSystem = GetComponent<HealthSystem>();
		_propBlock = new MaterialPropertyBlock();
		CacheRenderers();
	}

	private void CacheRenderers()
	{
		_renderersData.Clear();
		foreach (var r in GetComponentsInChildren<Renderer>(true))
		{
			if (r is MeshRenderer || r is SkinnedMeshRenderer)
			{
				_renderersData.Add(new RendererData
				{
					renderer = r,
					originalMaterials = r.sharedMaterials
				});
			}
		}
	}

	private void Start()
	{
		if (_healthSystem != null)
		{
			_healthSystem.OnDeath.AddListener(OnBuildingDestroyed);
		}

		// Nếu công trình được đặt sẵn trong Scene từ Editor
		if (_startActive && State == BuildingState.Constructing)
		{
			SetActiveInstantly();
		}
	}

	private void OnDestroy()
	{
		if (_healthSystem != null)
		{
			_healthSystem.OnDeath.RemoveListener(OnBuildingDestroyed);
		}

		if (PowerGridManager.Instance != null)
		{
			PowerGridManager.Instance.UnregisterBuilding(this);
		}

		ApplyStorageCapacity(-1);
	}

	/// <summary>
	/// Dùng khi di chuyển công trình hoặc load game: Bỏ qua đếm ngược và hoạt động luôn.
	/// </summary>
	public void SetActiveInstantly()
	{
		CacheRenderers();
		State = BuildingState.Active;
		RestoreOriginalVisual();
		SetFunctionalityEnabled(IsPowered);

		if (PowerGridManager.Instance != null)
			PowerGridManager.Instance.RegisterBuilding(this);

		ApplyStorageCapacity(1);

		if (TryGetComponent<EnergyNode>(out var energyNode))
			energyNode.RefreshConnections();
	}

	private void ApplyStorageCapacity(int sign)
	{
		if (_buildingInfo == null || _buildingInfo.Data == null || ResourceManager.Instance == null)
			return;

		// Chống cộng/trừ trùng lặp 2 lần
		if (sign > 0 && _isStorageApplied) return;
		if (sign < 0 && !_isStorageApplied) return;

		var data = _buildingInfo.Data;
		if (data.CarboniumStorageCapacity > 0)
			ResourceManager.Instance.ModifyRates(ResourceType.Carbonium, 0, 0, sign * data.CarboniumStorageCapacity);

		if (data.MetalStorageCapacity > 0)
			ResourceManager.Instance.ModifyRates(ResourceType.Metal, 0, 0, sign * data.MetalStorageCapacity);

		_isStorageApplied = (sign > 0);
	}
	// ================== GIAI ĐOẠN 1: XÂY DỰNG ==================

	public void InitLifecycle(BuildingData data)
	{
		CacheRenderers();
		StartConstruction(data.BuildTime);
	}

	public void StartConstruction(float duration)
	{
		State = BuildingState.Constructing;
		SetFunctionalityEnabled(false);
		ApplyHologramVisual();
		CreateCountdownUI();

		StartCoroutine(ConstructionRoutine(duration));
	}

	private IEnumerator ConstructionRoutine(float totalTime)
	{
		float timer = 0f;

		while (timer < totalTime)
		{
			timer += Time.deltaTime;
			ConstructionProgress = Mathf.Clamp01(timer / totalTime);

			if (_worldCountdownText != null)
			{
				float remain = Mathf.Max(0f, totalTime - timer);
				_worldCountdownText.text = $"{remain:F1}s";
			}

			yield return null;
		}

		CompleteConstruction();
	}

	private void CompleteConstruction()
	{
		State = BuildingState.Active;
		RestoreOriginalVisual();
		SetFunctionalityEnabled(IsPowered);

		if (_worldCountdownText != null)
			Destroy(_worldCountdownText.gameObject);

		if (PowerGridManager.Instance != null)
			PowerGridManager.Instance.RegisterBuilding(this);

		ApplyStorageCapacity(1);

		if (TryGetComponent<EnergyNode>(out var energyNode))
			energyNode.RefreshConnections();

		Debug.Log($"[BuildingLifecycle] {gameObject.name} hoàn tất xây dựng!");
	}

	// ================== GIAI ĐOẠN 2: BỊ PHÁ HỦY / CHÁY HỎNG ==================

	private void OnBuildingDestroyed()
	{
		State = BuildingState.Ruined;
		SetFunctionalityEnabled(false);
		UpdatePowerIndicator(false);
		ApplyRuinedVisual();

		if (_ruinedFireVfxPrefab != null && _activeFireVfx == null)
		{
			_activeFireVfx = Instantiate(_ruinedFireVfxPrefab, transform.position, Quaternion.identity, transform);
		}

		if (PowerGridManager.Instance != null)
			PowerGridManager.Instance.UnregisterBuilding(this);

		ApplyStorageCapacity(-1);

		if (TryGetComponent<EnergyNode>(out var energyNode))
			energyNode.DisconnectAll();

		Debug.Log($"[BuildingLifecycle] {gameObject.name} đã sập! Chuyển sang trạng thái phế tích.");
	}

	public void ReviveFromRuin()
	{
		if (State != BuildingState.Ruined) return;

		State = BuildingState.Active;
		RestoreOriginalVisual();
		SetFunctionalityEnabled(IsPowered);

		if (_activeFireVfx != null)
		{
			Destroy(_activeFireVfx);
			_activeFireVfx = null;
		}

		if (PowerGridManager.Instance != null)
			PowerGridManager.Instance.RegisterBuilding(this);

		ApplyStorageCapacity(1);

		if (TryGetComponent<EnergyNode>(out var energyNode))
			energyNode.RefreshConnections();

		Debug.Log($"[BuildingLifecycle] {gameObject.name} đã được phục hồi thành công!");
	}

	// ================== GIAI ĐOẠN 3: NĂNG LƯỢNG / BẬT TẮT ==================

	/// <summary>
	/// Được gọi bởi PowerGridManager khi trạng thái cấp điện thay đổi
	/// </summary>
	public void SetPowered(bool powered)
	{
		IsPowered = powered;

		// Quản lý hiển thị icon mất điện
		UpdatePowerIndicator(!powered && State == BuildingState.Active);
		SetFunctionalityEnabled(powered && State == BuildingState.Active);
	}

	private void SetFunctionalityEnabled(bool isEnabled)
	{
		var turret = GetComponentInChildren<Turret>();
		if (turret != null)
			turret.enabled = isEnabled;

		var collector = GetComponentInChildren<ResourceCollector>();
		if (collector != null)
			collector.enabled = isEnabled;

		var colliders = GetComponentsInChildren<Collider>();
		foreach (var col in colliders)
		{
			col.enabled = (State != BuildingState.Ruined);
		}
	}

	private void UpdatePowerIndicator(bool show)
	{
		if (show)
		{
			if (_spawnedNoPowerIcon == null && _noPowerPrefab != null)
			{
				_spawnedNoPowerIcon = Instantiate(_noPowerPrefab, transform);
				_spawnedNoPowerIcon.transform.localPosition = Vector3.up * _iconHeightOffset;
			}

			if (_spawnedNoPowerIcon != null)
				_spawnedNoPowerIcon.SetActive(true);
		}
		else
		{
			if (_spawnedNoPowerIcon != null)
				_spawnedNoPowerIcon.SetActive(false);
		}
	}

	private void ApplyHologramVisual()
	{
		if (_hologramMaterial == null) return;

		foreach (var data in _renderersData)
		{
			if (data.renderer == null) continue;
			Material[] holoMats = new Material[data.originalMaterials.Length];
			for (int i = 0; i < holoMats.Length; i++)
				holoMats[i] = _hologramMaterial;
			data.renderer.sharedMaterials = holoMats;
		}
	}

	private void ApplyRuinedVisual()
	{
		if (_propBlock == null) _propBlock = new MaterialPropertyBlock();

		foreach (var data in _renderersData)
		{
			if (data.renderer == null) continue;
			data.renderer.GetPropertyBlock(_propBlock);
			_propBlock.SetColor("_BaseColor", _ruinedColor);
			_propBlock.SetColor("_Color", _ruinedColor);
			data.renderer.SetPropertyBlock(_propBlock);
		}
	}

	private void RestoreOriginalVisual()
	{
		foreach (var data in _renderersData)
		{
			if (data.renderer == null) continue;
			data.renderer.sharedMaterials = data.originalMaterials;
			data.renderer.SetPropertyBlock(null);
		}
	}

	private void CreateCountdownUI()
	{
		GameObject textObj = new GameObject("Build_Countdown_Text");
		textObj.transform.SetParent(transform);
		textObj.transform.localPosition = Vector3.up * 2f;

		_worldCountdownText = textObj.AddComponent<TextMeshPro>();
		_worldCountdownText.alignment = TextAlignmentOptions.Center;
		_worldCountdownText.fontSize = 4;
		_worldCountdownText.color = Color.cyan;

		textObj.AddComponent<FaceCamera>();
	}
}