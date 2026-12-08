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
	[Header("Construction Visual Settings")]
	[Tooltip("Kéo Shader VoidNightfall/BuildingConstruction vào đây (hoặc để trống code tự tìm)")]
	[SerializeField] private Shader _constructionShader;
	[SerializeField] private Color _hologramColor = new Color(0.06f, 0.68f, 1f, 0.25f);
	[SerializeField] private Color _scanlineColor = new Color(0.15f, 0.95f, 1f, 1f);
	[SerializeField] private Color _scaffoldSteelColor = new Color(0.22f, 0.25f, 0.29f, 1f);

	[Header("Ruined Visual Settings")]
	[SerializeField] private Color _ruinedColor = new Color(0.22f, 0.22f, 0.24f, 1f);
	[SerializeField] private GameObject _ruinedFireVfxPrefab;

	[Header("Power Settings")]
	[Tooltip("Kéo file Prefab NoPowerIndicator vào đây")]
	[SerializeField] private GameObject _noPowerPrefab;
	[Tooltip("Độ cao cộng thêm trên đỉnh công trình cho icon mất điện & bộ đếm")]
	[SerializeField] private float _topUiPadding = 0.85f;

	[Header("Placement Mode")]
	[Tooltip("Tích chọn nếu công trình này được đặt sẵn trên Scene từ trước")]
	[SerializeField] private bool _startActive = false;

	public BuildingState State { get; private set; } = BuildingState.Constructing;
	public float ConstructionProgress { get; private set; }
	public bool IsPowered { get; private set; } = true;

	private PlacedBuildingInfo _buildingInfo;
	private HealthSystem _healthSystem;
	private GameObject _spawnedNoPowerIcon;

	private struct RendererData
	{
		public Renderer renderer;
		public Material[] originalMaterials;
	}
	private readonly List<RendererData> _renderersData = new List<RendererData>();
	private readonly List<Material> _runtimeConstructionMats = new List<Material>();

	private GameObject _scaffoldRoot;
	private readonly List<LineRenderer> _weldingLasers = new List<LineRenderer>();
	private readonly List<Vector3> _laserOrigins = new List<Vector3>();

	private GameObject _activeFireVfx;
	private TextMeshPro _worldCountdownText;
	private MaterialPropertyBlock _propBlock;
	private bool _isStorageApplied = false;

	private float _minWorldY;
	private float _maxWorldY;
	private Bounds _buildingBounds;

	private static readonly int CutoffYID = Shader.PropertyToID("_CutoffY");
	private static readonly int HoloColorID = Shader.PropertyToID("_HoloColor");
	private static readonly int ScanlineColorID = Shader.PropertyToID("_ScanlineColor");
	private static readonly int BaseColorID = Shader.PropertyToID("_BaseColor");
	private static readonly int BaseMapID = Shader.PropertyToID("_BaseMap");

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
			// Bỏ qua các renderer thuộc khung giàn giáo hoặc text đếm ngược
			if (_scaffoldRoot != null && r.transform.IsChildOf(_scaffoldRoot.transform)) continue;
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

		CleanupConstructionVisuals();
		ApplyStorageCapacity(-1);
	}

	/// <summary>
	/// Dùng khi di chuyển công trình hoặc đặt sẵn trên Scene: Hoạt động ngay lập tức.
	/// </summary>
	public void SetActiveInstantly()
	{
		CacheRenderers();
		CleanupConstructionVisuals();
		State = BuildingState.Active;
		RestoreOriginalVisual();
		SetFunctionalityEnabled(IsPowered);

		if (PowerGridManager.Instance != null)
		{
			PowerGridManager.Instance.RegisterBuilding(this);
			if (TryGetComponent<EnergyNode>(out var energyNode))
				energyNode.RefreshConnections();
		}

		ApplyStorageCapacity(1);
	}

	// ================== GIAI ĐOẠN 1: XÂY DỰNG KIỂU THE RIFTBREAKER ==================

	public void InitLifecycle(BuildingData data)
	{
		CacheRenderers();
		StartConstruction(data.BuildTime);
	}

	public void StartConstruction(float duration)
	{
		State = BuildingState.Constructing;
		SetFunctionalityEnabled(false);

		CalculateBuildingBounds();
		ApplyBottomUpConstructionShader();
		BuildSteelScaffoldingAndLasers();
		CreateCountdownUI();

		StartCoroutine(ConstructionRoutine(Mathf.Max(0.1f, duration)));
	}

	private void CalculateBuildingBounds()
	{
		bool hasBounds = false;
		Bounds combined = new Bounds(transform.position, Vector3.zero);

		foreach (var data in _renderersData)
		{
			if (data.renderer == null) continue;
			if (!hasBounds)
			{
				combined = data.renderer.bounds;
				hasBounds = true;
			}
			else
			{
				combined.Encapsulate(data.renderer.bounds);
			}
		}

		if (!hasBounds)
		{
			combined = new Bounds(transform.position + Vector3.up * 1.5f, new Vector3(2f, 3f, 2f));
		}

		_buildingBounds = combined;
		_minWorldY = combined.min.y - 0.05f;
		_maxWorldY = combined.max.y + 0.15f;
	}

	private void ApplyBottomUpConstructionShader()
	{
		CleanupRuntimeMaterials();

		Shader shader = _constructionShader != null ? _constructionShader : Shader.Find("Custom/BuildingConstruction");
		if (shader == null)
		{
			Debug.LogWarning("[BuildingLifecycle] Không tìm thấy Shader 'Custom/BuildingConstruction'. Hãy kiểm tra file shader!");
			return;
		}

		foreach (var data in _renderersData)
		{
			if (data.renderer == null) continue;
			Material[] newMats = new Material[data.originalMaterials.Length];

			for (int i = 0; i < data.originalMaterials.Length; i++)
			{
				Material orig = data.originalMaterials[i];
				Material mat = new Material(shader);

				if (orig != null)
				{
					if (orig.HasProperty(BaseColorID))
						mat.SetColor(BaseColorID, orig.GetColor(BaseColorID));
					else if (orig.HasProperty("_Color"))
						mat.SetColor(BaseColorID, orig.color);

					if (orig.HasProperty(BaseMapID))
						mat.SetTexture(BaseMapID, orig.GetTexture(BaseMapID));
				}

				mat.SetColor(HoloColorID, _hologramColor);
				mat.SetColor(ScanlineColorID, _scanlineColor);
				mat.SetFloat(CutoffYID, _minWorldY);

				_runtimeConstructionMats.Add(mat);
				newMats[i] = mat;
			}

			data.renderer.sharedMaterials = newMats;
		}
	}

	private void BuildSteelScaffoldingAndLasers()
	{
		if (_scaffoldRoot != null) Destroy(_scaffoldRoot);

		_scaffoldRoot = new GameObject("Construction_Scaffolding_Rig");
		_scaffoldRoot.transform.SetParent(transform);
		_scaffoldRoot.transform.position = Vector3.zero;
		_scaffoldRoot.transform.rotation = Quaternion.identity;

		_weldingLasers.Clear();
		_laserOrigins.Clear();

		// Tính kích thước khung thép dựa trên ô lưới thực tế hoặc Bounds
		float cellSize = GridManager.Instance != null ? GridManager.Instance.CellSize : 2f;
		float halfW = (_buildingInfo != null && _buildingInfo.Data != null)
			? (_buildingInfo.EffectiveWidth * cellSize * 0.5f) + 0.12f
			: _buildingBounds.extents.x + 0.25f;
		float halfD = (_buildingInfo != null && _buildingInfo.Data != null)
			? (_buildingInfo.EffectiveHeight * cellSize * 0.5f) + 0.12f
			: _buildingBounds.extents.z + 0.25f;

		float bottomY = transform.position.y;
		float topY = _maxWorldY + 0.25f;
		float height = Mathf.Max(1.2f, topY - bottomY);
		float midY = bottomY + height * 0.5f;
		Vector3 center = new Vector3(_buildingBounds.center.x, 0f, _buildingBounds.center.z);

		Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
		Material steelMat = new Material(litShader);
		steelMat.color = _scaffoldSteelColor;
		if (steelMat.HasProperty(BaseColorID)) steelMat.SetColor(BaseColorID, _scaffoldSteelColor);
		if (steelMat.HasProperty("_Metallic")) steelMat.SetFloat("_Metallic", 0.8f);
		if (steelMat.HasProperty("_Smoothness")) steelMat.SetFloat("_Smoothness", 0.55f);
		_runtimeConstructionMats.Add(steelMat);

		Material glowMat = new Material(litShader);
		glowMat.color = _scanlineColor;
		if (glowMat.HasProperty(BaseColorID)) glowMat.SetColor(BaseColorID, _scanlineColor);
		if (glowMat.HasProperty("_EmissionColor"))
		{
			glowMat.EnableKeyword("_EMISSION");
			glowMat.SetColor("_EmissionColor", _scanlineColor * 3.0f);
		}
		_runtimeConstructionMats.Add(glowMat);

		// 4 Trụ cột thép đứng ở 4 góc + 4 đầu phát laser Cyan
		Vector3[] corners = new Vector3[]
		{
			center + new Vector3(-halfW, 0f, -halfD),
			center + new Vector3( halfW, 0f, -halfD),
			center + new Vector3( halfW, 0f,  halfD),
			center + new Vector3(-halfW, 0f,  halfD)
		};

		float beamThick = Mathf.Clamp(Mathf.Min(halfW, halfD) * 0.08f, 0.08f, 0.18f);

		for (int i = 0; i < 4; i++)
		{
			Vector3 c = corners[i];
			// Cột đứng
			CreateScaffoldBar($"CornerPost_{i}", new Vector3(c.x, midY, c.z), new Vector3(beamThick, height, beamThick), steelMat);
			// Chân đế cột
			CreateScaffoldBar($"CornerFoot_{i}", new Vector3(c.x, bottomY + 0.12f, c.z), new Vector3(beamThick * 2.2f, 0.24f, beamThick * 2.2f), steelMat);
			// Khớp đỉnh cột phát sáng Cyan
			Vector3 emitterPos = new Vector3(c.x, topY - 0.15f, c.z);
			CreateScaffoldBar($"LaserEmitter_{i}", emitterPos, new Vector3(beamThick * 1.8f, 0.25f, beamThick * 1.8f), glowMat);

			// Tạo tia Laser hàn chĩa từ đỉnh trụ góc vào công trình
			GameObject laserObj = new GameObject($"WeldingLaser_{i}");
			laserObj.transform.SetParent(_scaffoldRoot.transform);
			var lr = laserObj.AddComponent<LineRenderer>();
			lr.material = glowMat;
			lr.startWidth = 0.05f;
			lr.endWidth = 0.025f;
			lr.positionCount = 2;
			lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			lr.receiveShadows = false;
			lr.SetPosition(0, emitterPos);
			lr.SetPosition(1, new Vector3(center.x, _minWorldY, center.z));

			_weldingLasers.Add(lr);
			_laserOrigins.Add(emitterPos);
		}

		// 4 Thanh xà ngang nối đỉnh 4 trụ tạo thành khung lồng thép bao quanh
		float spanX = halfW * 2f + beamThick;
		float spanZ = halfD * 2f + beamThick;
		CreateScaffoldBar("TopBeam_Front", new Vector3(center.x, topY, center.z - halfD), new Vector3(spanX, beamThick, beamThick), steelMat);
		CreateScaffoldBar("TopBeam_Back", new Vector3(center.x, topY, center.z + halfD), new Vector3(spanX, beamThick, beamThick), steelMat);
		CreateScaffoldBar("TopBeam_Left", new Vector3(center.x - halfW, topY, center.z), new Vector3(beamThick, beamThick, spanZ), steelMat);
		CreateScaffoldBar("TopBeam_Right", new Vector3(center.x + halfW, topY, center.z), new Vector3(beamThick, beamThick, spanZ), steelMat);
	}

	private void CreateScaffoldBar(string name, Vector3 worldPos, Vector3 scale, Material mat)
	{
		GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
		bar.name = name;
		bar.transform.SetParent(_scaffoldRoot.transform);
		bar.transform.position = worldPos;
		bar.transform.localScale = scale;

		// Xóa collider của giàn giáo để không cản tia chuột hoặc đạn
		if (bar.TryGetComponent<Collider>(out var col)) Destroy(col);
		if (bar.TryGetComponent<Renderer>(out var rend)) rend.sharedMaterial = mat;
	}

	private IEnumerator ConstructionRoutine(float totalTime)
	{
		float timer = 0f;

		while (timer < totalTime)
		{
			timer += Time.deltaTime;
			ConstructionProgress = Mathf.Clamp01(timer / totalTime);

			// 1. Nâng dần mực cắt _CutoffY từ đáy lên đỉnh công trình
			float currentCutoffY = Mathf.Lerp(_minWorldY, _maxWorldY, ConstructionProgress);
			for (int i = 0; i < _runtimeConstructionMats.Count; i++)
			{
				if (_runtimeConstructionMats[i] != null && _runtimeConstructionMats[i].HasProperty(CutoffYID))
					_runtimeConstructionMats[i].SetFloat(CutoffYID, currentCutoffY);
			}

			// 2. Quét 4 tia laser hàn dao động quanh ranh giới đang vật chất hóa
			UpdateWeldingLasers(currentCutoffY);

			// 3. Cập nhật chữ đếm ngược trên đỉnh khung
			if (_worldCountdownText != null)
			{
				float remain = Mathf.Max(0f, totalTime - timer);
				_worldCountdownText.text = $"{remain:F1}s";
			}

			yield return null;
		}

		CompleteConstruction();
	}

	private void UpdateWeldingLasers(float currentY)
	{
		float t = Time.time * 6.5f;
		float radX = _buildingBounds.extents.x * 0.55f;
		float radZ = _buildingBounds.extents.z * 0.55f;

		for (int i = 0; i < _weldingLasers.Count; i++)
		{
			var lr = _weldingLasers[i];
			if (lr == null) continue;

			// Nhấp nháy nhẹ cường độ tia hàn
			bool pulse = Mathf.Sin(t * 3.1f + i * 1.7f) > -0.65f;
			lr.enabled = pulse;
			if (!pulse) continue;

			float phase = t + i * (Mathf.PI * 0.5f);
			Vector3 target = new Vector3(
				_buildingBounds.center.x + Mathf.Cos(phase) * radX,
				currentY,
				_buildingBounds.center.z + Mathf.Sin(phase * 1.3f) * radZ
			);

			lr.SetPosition(0, _laserOrigins[i]);
			lr.SetPosition(1, target);
		}
	}

	private void CompleteConstruction()
	{
		State = BuildingState.Active;
		CleanupConstructionVisuals();
		RestoreOriginalVisual();
		SetFunctionalityEnabled(IsPowered);

		if (PowerGridManager.Instance != null)
		{
			PowerGridManager.Instance.RegisterBuilding(this);
			if (TryGetComponent<EnergyNode>(out var energyNode))
				energyNode.RefreshConnections();
		}

		ApplyStorageCapacity(1);
		Debug.Log($"[BuildingLifecycle] {gameObject.name} hoàn tất xây dựng!");
	}

	private void CleanupConstructionVisuals()
	{
		if (_scaffoldRoot != null)
		{
			Destroy(_scaffoldRoot);
			_scaffoldRoot = null;
		}
		_weldingLasers.Clear();
		_laserOrigins.Clear();

		if (_worldCountdownText != null)
		{
			Destroy(_worldCountdownText.gameObject);
			_worldCountdownText = null;
		}

		CleanupRuntimeMaterials();
	}

	private void CleanupRuntimeMaterials()
	{
		for (int i = 0; i < _runtimeConstructionMats.Count; i++)
		{
			if (_runtimeConstructionMats[i] != null)
				Destroy(_runtimeConstructionMats[i]);
		}
		_runtimeConstructionMats.Clear();
	}

	// ================== GIAI ĐOẠN 2: BỊ PHÁ HỦY / CHÁY HỎNG ==================

	private void OnBuildingDestroyed()
	{
		State = BuildingState.Ruined;
		CleanupConstructionVisuals();
		SetFunctionalityEnabled(false);
		UpdatePowerIndicator(false);
		ApplyRuinedVisual();

		if (_ruinedFireVfxPrefab != null && _activeFireVfx == null)
		{
			_activeFireVfx = Instantiate(_ruinedFireVfxPrefab, transform.position, Quaternion.identity, transform);
		}

		if (PowerGridManager.Instance != null)
		{
			PowerGridManager.Instance.UnregisterBuilding(this);
			if (TryGetComponent<EnergyNode>(out var energyNode))
				energyNode.DisconnectAll();
		}

		ApplyStorageCapacity(-1);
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
		{
			PowerGridManager.Instance.RegisterBuilding(this);
			if (TryGetComponent<EnergyNode>(out var energyNode))
				energyNode.RefreshConnections();
		}

		ApplyStorageCapacity(1);
		Debug.Log($"[BuildingLifecycle] {gameObject.name} đã được phục hồi thành công!");
	}

	private void ApplyStorageCapacity(int sign)
	{
		if (_buildingInfo == null || _buildingInfo.Data == null || ResourceManager.Instance == null)
			return;

		if (sign > 0 && _isStorageApplied) return;
		if (sign < 0 && !_isStorageApplied) return;

		var data = _buildingInfo.Data;
		if (data.CarboniumStorageCapacity > 0)
			ResourceManager.Instance.ModifyRates(ResourceType.Carbonium, 0, 0, sign * data.CarboniumStorageCapacity);

		if (data.MetalStorageCapacity > 0)
			ResourceManager.Instance.ModifyRates(ResourceType.Metal, 0, 0, sign * data.MetalStorageCapacity);

		_isStorageApplied = (sign > 0);
	}

	// ================== GIAI ĐOẠN 3: NĂNG LƯỢNG / BẬT TẮT ==================

	public void SetPowered(bool powered)
	{
		IsPowered = powered;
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
				float topY = _maxWorldY > transform.position.y ? (_maxWorldY - transform.position.y + _topUiPadding) : 2.5f;
				_spawnedNoPowerIcon.transform.localPosition = Vector3.up * topY;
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

	private void ApplyRuinedVisual()
	{
		if (_propBlock == null) _propBlock = new MaterialPropertyBlock();

		// Ép Alpha = 1 để tránh lỗi màu đen/trong suốt khi Inspector để Alpha = 0
		Color solidRuined = new Color(_ruinedColor.r, _ruinedColor.g, _ruinedColor.b, 1f);

		foreach (var data in _renderersData)
		{
			if (data.renderer == null) continue;
			int matCount = data.renderer.sharedMaterials.Length;
			for (int i = 0; i < matCount; i++)
			{
				data.renderer.GetPropertyBlock(_propBlock, i);
				_propBlock.SetColor(BaseColorID, solidRuined);
				_propBlock.SetColor("_Color", solidRuined);
				data.renderer.SetPropertyBlock(_propBlock, i);
			}
		}
	}

	private void RestoreOriginalVisual()
	{
		foreach (var data in _renderersData)
		{
			if (data.renderer == null) continue;
			data.renderer.sharedMaterials = data.originalMaterials;
			int matCount = data.renderer.sharedMaterials.Length;
			for (int i = 0; i < matCount; i++)
				data.renderer.SetPropertyBlock(null, i);
		}
	}

	private void CreateCountdownUI()
	{
		GameObject textObj = new GameObject("Build_Countdown_Text");
		textObj.transform.SetParent(transform);
		// Đặt chữ đếm ngược nổi rõ phía trên đỉnh khung giàn thép thay vì kẹt bên trong nhà
		textObj.transform.position = new Vector3(_buildingBounds.center.x, _maxWorldY + _topUiPadding, _buildingBounds.center.z);

		_worldCountdownText = textObj.AddComponent<TextMeshPro>();
		_worldCountdownText.alignment = TextAlignmentOptions.Center;
		_worldCountdownText.fontSize = 5;
		_worldCountdownText.fontStyle = FontStyles.Bold;
		_worldCountdownText.color = new Color(0.15f, 0.95f, 1f, 1f);

		textObj.AddComponent<FaceCamera>();
	}
}