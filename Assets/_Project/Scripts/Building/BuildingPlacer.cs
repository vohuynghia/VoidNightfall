using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public enum PlacementMode
{
	None,
	Placing,
	Moving,
	Selling,
	Repairing
}

public class BuildingPlacer : MonoBehaviour
{
	public static BuildingPlacer Instance { get; private set; }

	[Header("Settings")]
	[SerializeField] private LayerMask _groundLayer;
	[SerializeField] private Material _previewValidMaterial;
	[SerializeField] private Material _previewInvalidMaterial;
	[SerializeField] private PlacementGridVisualizer _gridVisualizer;

	[Header("Move / Sell")]
	[SerializeField, Range(0f, 1f)] private float _sellRefundPercent = 0.5f;
	[SerializeField] private Color _moveHighlightColor = new Color(0.2f, 0.6f, 1f);
	[SerializeField] private Color _sellHighlightColor = Color.red;

	[Header("Repair System")]
	[SerializeField] private Color _repairHighlightColor = Color.green;
	[SerializeField] private int _repairAreaSize = 5; // Kích thước lưới quét mặc định 5x5
	[SerializeField] private GameObject _repairGridVisualPrefab; // Prefab hiển thị khung lưới xanh trên mặt đất
	[SerializeField] private GameObject _repairDronePrefab;       // Drone Prefab
	[SerializeField] private GameObject _worldHealthBarPrefab;    // Prefab WorldHealthBar
	[SerializeField] private TextMeshProUGUI _repairCostText;     // Text hiển thị chi phí sửa chữa góc dưới trái

	private static readonly int BaseColorID = Shader.PropertyToID("_BaseColor");
	private static readonly int LegacyColorID = Shader.PropertyToID("_Color");

	private BuildingData _selectedBuilding;
	private int _currentRotationSteps = 0; // 0 = 0°, 1 = 90°, 2 = 180°, 3 = 270°
	private GameObject _previewObject;
	private PlacementMode _mode = PlacementMode.None;
	private Camera _camera;

	private PlacedBuildingInfo _movingBuildingInfo;
	private bool _isHoldingMovedBuilding = false;
	private PlacedBuildingInfo _hoveredBuilding;
	
	// Hỗ trợ kéo thả tường
	private Vector3Int _lastDragGridPos = Vector3Int.one * -999;

	private bool IsWallBuilding(BuildingData data)
	{
		return data != null && data.Prefab != null && data.Prefab.GetComponent<WallConnector>() != null;
	}

	private bool IsGateBuilding(BuildingData data)
	{
		return data != null && data.Prefab != null && data.Prefab.GetComponentInChildren<WallGate>(true) != null;
	}

	// Dữ liệu quét sửa chữa
	private GameObject _repairGridVisualInstance;
	private List<PlacedBuildingInfo> _buildingsInRepairArea = new List<PlacedBuildingInfo>();
	private Dictionary<PlacedBuildingInfo, GameObject> _tempHealthBars = new Dictionary<PlacedBuildingInfo, GameObject>();
	private Dictionary<ResourceType, int> _totalRepairCost = new Dictionary<ResourceType, int>();

	public bool IsPlacingOrMoving => _mode == PlacementMode.Placing || _mode == PlacementMode.Moving;

	private int GetEffectiveWidth(BuildingData data)
	{
		if (data == null) return 1;
		return (_currentRotationSteps % 2 == 0) ? data.Width : data.Height;
	}

	private int GetEffectiveHeight(BuildingData data)
	{
		if (data == null) return 1;
		return (_currentRotationSteps % 2 == 0) ? data.Height : data.Width;
	}

	private Quaternion GetPlacementRotation(BuildingData data)
	{
		if (data == null || data.Prefab == null) return Quaternion.Euler(0f, _currentRotationSteps * 90f, 0f);
		return data.Prefab.transform.rotation * Quaternion.Euler(0f, _currentRotationSteps * 90f, 0f);
	}

	private void Awake()
	{
		if (Instance != null && Instance != this) { Destroy(gameObject); return; }
		Instance = this;
		_camera = Camera.main;
		if (_gridVisualizer == null) _gridVisualizer = GetComponent<PlacementGridVisualizer>();
	}

	private void Update()
	{
		switch (_mode)
		{
			case PlacementMode.Placing: UpdatePlacing(); break;
			case PlacementMode.Moving: UpdateMoving(); break;
			case PlacementMode.Selling: UpdateSelling(); break;
			case PlacementMode.Repairing: UpdateRepairing(); break;
		}
	}

	// ---------- REPAIR MODE ----------

	public void EnterRepairMode()
	{
		_mode = PlacementMode.Repairing;
		ClearPreview();
		ClearHoverHighlight();

		if (_repairGridVisualPrefab != null && _repairGridVisualInstance == null)
		{
			_repairGridVisualInstance = Instantiate(_repairGridVisualPrefab);
		}
		UpdateRepairGridScale();
		Debug.Log("[BuildingPlacer] Enter Repair Mode — Lăn chuột để thay đổi vùng quét");
	}

	void UpdateRepairing()
	{
		// 1. Lăn con trỏ chuột để thay đổi diện tích lưới (3, 5, 7, 9)
		float scroll = Input.GetAxis("Mouse ScrollWheel");
		if (scroll > 0.05f && _repairAreaSize < 9)
		{
			_repairAreaSize += 2;
			UpdateRepairGridScale();
		}
		else if (scroll < -0.05f && _repairAreaSize > 3)
		{
			_repairAreaSize -= 2;
			UpdateRepairGridScale();
		}

		// 2. Cập nhật vị trí khung lưới theo con trỏ chuột
		Vector3Int centerGridPos = GetGridPositionFromMouse();
		if (centerGridPos != Vector3Int.one * -999)
		{
			Vector3 worldPos = GridManager.Instance.GridToWorld(centerGridPos);
			if (_repairGridVisualInstance != null)
			{
				_repairGridVisualInstance.SetActive(true);
				_repairGridVisualInstance.transform.position = worldPos + Vector3.up * 0.05f;
			}

			// 3. Quét các công trình trong diện tích lưới
			ScanBuildingsInRepairArea(centerGridPos);
		}
		else
		{
			if (_repairGridVisualInstance != null) _repairGridVisualInstance.SetActive(false);
			ClearRepairAreaVisuals();
		}

		if (Input.GetMouseButtonDown(0) && !IsPointerOverUI())
		{
			TryExecuteRepair();
		}

		if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
		{
			ExitMode();
		}
	}

	void UpdateRepairGridScale()
	{
		if (_repairGridVisualInstance != null)
		{
			_repairGridVisualInstance.transform.localScale = new Vector3(_repairAreaSize, _repairAreaSize, 1f);
		}
	}

	void ScanBuildingsInRepairArea(Vector3Int center)
	{
		int radius = _repairAreaSize / 2;
		HashSet<PlacedBuildingInfo> currentFound = new HashSet<PlacedBuildingInfo>();
		_totalRepairCost.Clear();

		for (int x = -radius; x <= radius; x++)
		{
			for (int z = -radius; z <= radius; z++)
			{
				Vector3Int checkPos = new Vector3Int(center.x + x, center.y, center.z + z);
				var cell = GridManager.Instance.GetCell(checkPos);
				if (cell != null && cell.PlacedObject != null)
				{
					if (cell.PlacedObject.TryGetComponent<PlacedBuildingInfo>(out var info))
					{
						var health = info.GetComponent<HealthSystem>();
						// Chỉ tác động vào công trình mất máu hoặc đã bị sập
						if (health != null && (health.CurrentHealth < health.MaxHealth || health.IsDead))
						{
							currentFound.Add(info);
						}
					}
				}
			}
		}

		// Dọn dẹp những công trình vừa ra khỏi vùng quét
		List<PlacedBuildingInfo> toRemove = new List<PlacedBuildingInfo>();
		foreach (var b in _buildingsInRepairArea)
		{
			if (!currentFound.Contains(b))
			{
				toRemove.Add(b);
				RemoveHighlight(b);
				if (_tempHealthBars.TryGetValue(b, out var bar))
				{
					Destroy(bar);
					_tempHealthBars.Remove(b);
				}
			}
		}
		foreach (var r in toRemove) _buildingsInRepairArea.Remove(r);

		// Thêm và cập nhật những công trình nằm trong vùng quét
		foreach (var b in currentFound)
		{
			if (!_buildingsInRepairArea.Contains(b))
			{
				_buildingsInRepairArea.Add(b);
				ApplyHighlight(b, _repairHighlightColor);

				if (_worldHealthBarPrefab != null && !_tempHealthBars.ContainsKey(b))
				{
					var bar = Instantiate(_worldHealthBarPrefab, b.transform.position + Vector3.up * 2.5f, Quaternion.identity);
					_tempHealthBars[b] = bar;
				}
			}

			// Cập nhật giá trị thanh máu tạm
			if (_tempHealthBars.TryGetValue(b, out var hpBar))
			{
				var slider = hpBar.GetComponentInChildren<UnityEngine.UI.Slider>();
				var h = b.GetComponent<HealthSystem>();
				if (slider != null && h != null)
					slider.value = h.CurrentHealth / h.MaxHealth;
			}

			// Tính toán chi phí tài nguyên theo tỷ lệ máu mất
			CalculateRepairCostForBuilding(b);
		}

		UpdateRepairCostDisplayUI();
	}

	void CalculateRepairCostForBuilding(PlacedBuildingInfo b)
	{
		var health = b.GetComponent<HealthSystem>();
		if (health == null || b.Data == null) return;

		float missingPercent = 1f - (health.CurrentHealth / health.MaxHealth);
		if (missingPercent <= 0) return;

		foreach (var kvp in b.Data.GetCosts())
		{
			// Tỷ lệ sửa: mất bao nhiêu % máu thì tốn bấy nhiêu % tài nguyên gốc (ít nhất 1 đơn vị)
			int cost = Mathf.Max(1, Mathf.RoundToInt(kvp.Value * missingPercent * 0.6f));
			if (_totalRepairCost.ContainsKey(kvp.Key))
				_totalRepairCost[kvp.Key] += cost;
			else
				_totalRepairCost[kvp.Key] = cost;
		}
	}

	void UpdateRepairCostDisplayUI()
	{
		if (_repairCostText == null) return;

		if (_buildingsInRepairArea.Count == 0 || _totalRepairCost.Count == 0)
		{
			_repairCostText.text = "";
			return;
		}

		string text = "<color=#00FF88>Chi phí sửa chữa:</color>\n";
		foreach (var kvp in _totalRepairCost)
		{
			bool hasEnough = ResourceManager.Instance.HasEnough(kvp.Key, kvp.Value);
			string colorCode = hasEnough ? "#FFFFFF" : "#FF4444";
			text += $"<color={colorCode}>{kvp.Key}: {kvp.Value}</color> ";
		}
		_repairCostText.text = text;
	}

	void TryExecuteRepair()
	{
		if (_buildingsInRepairArea.Count == 0) return;

		// Kiểm tra đủ tài nguyên không
		foreach (var kvp in _totalRepairCost)
		{
			if (!ResourceManager.Instance.HasEnough(kvp.Key, kvp.Value))
			{
				Debug.Log("[BuildingPlacer] Không đủ tài nguyên để sửa chữa!");
				return;
			}
		}

		// Trừ tài nguyên
		ResourceManager.Instance.SpendMultiple(_totalRepairCost);

		// Tìm vị trí lưng người chơi để phóng Drone
		GameObject player = GameObject.FindGameObjectWithTag("Player");
		Vector3 droneSpawnPos = player != null ? player.transform.position + Vector3.up * 1.5f - player.transform.forward * 0.5f : transform.position;

		// Phóng Drone đến từng công trình cần sửa
		foreach (var b in _buildingsInRepairArea)
		{
			RemoveHighlight(b);

			if (_repairDronePrefab != null)
			{
				GameObject droneObj = Instantiate(_repairDronePrefab, droneSpawnPos, Quaternion.identity);
				var drone = droneObj.GetComponent<RepairDrone>();
				drone.Launch(droneSpawnPos, b, _worldHealthBarPrefab);
			}
			else
			{
				// Fallback nếu chưa làm prefab Drone: hồi đầy máu ngay lập tức
				var h = b.GetComponent<HealthSystem>();
				if (h != null) h.Heal(h.MaxHealth);
				if (b.TryGetComponent<BuildingLifecycle>(out var lc) && lc.State == BuildingState.Ruined)
					lc.ReviveFromRuin();
			}
		}

		// Xóa các thanh máu preview và reset danh sách
		foreach (var pair in _tempHealthBars)
		{
			if (pair.Value != null) Destroy(pair.Value);
		}
		_tempHealthBars.Clear();
		_buildingsInRepairArea.Clear();
		_totalRepairCost.Clear();
		UpdateRepairCostDisplayUI();

		Debug.Log("[BuildingPlacer] Đã phóng Drone nano sửa chữa toàn bộ khu vực!");
	}

	void ClearRepairAreaVisuals()
	{
		foreach (var b in _buildingsInRepairArea)
		{
			RemoveHighlight(b);
		}
		_buildingsInRepairArea.Clear();

		foreach (var pair in _tempHealthBars)
		{
			if (pair.Value != null) Destroy(pair.Value);
		}
		_tempHealthBars.Clear();
		_totalRepairCost.Clear();
		UpdateRepairCostDisplayUI();
	}

	// ---------- CÁC HÀM ĐẶT, XOAY, DI CHUYỂN & BÁN CÔNG TRÌNH ----------

	public void SelectBuilding(BuildingData data)
	{
		_selectedBuilding = data;
		EnterPlacingMode();
	}

	void EnterPlacingMode()
	{
		_mode = PlacementMode.Placing;
		_currentRotationSteps = 0; // Reset góc xoay về 0° khi chọn công trình mới
		ClearHoverHighlight();
		ClearRepairAreaVisuals();
		SpawnPreview(_selectedBuilding);
	}

	void UpdatePlacing()
	{
		HandleRotationScroll();
		UpdatePreviewPosition();
		bool pointerOverUI = IsPointerOverUI();

		if (!pointerOverUI)
		{
			if (IsWallBuilding(_selectedBuilding))
			{
				if (Input.GetMouseButtonDown(0))
				{
					_lastDragGridPos = Vector3Int.one * -999;
				}

				if (Input.GetMouseButton(0))
				{
					Vector3Int currentGridPos = GetGridPositionFromMouse();
					if (currentGridPos != Vector3Int.one * -999 && currentGridPos != _lastDragGridPos)
					{
						_lastDragGridPos = currentGridPos;
						TryPlaceNewBuilding();
					}
				}

				if (Input.GetMouseButtonUp(0))
				{
					_lastDragGridPos = Vector3Int.one * -999;
				}
			}
			else if (Input.GetMouseButtonDown(0))
			{
				TryPlaceNewBuilding();
			}
		}

		if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
			ExitMode();
	}

	void HandleRotationScroll()
	{
		if (_selectedBuilding == null) return;

		float scroll = Input.GetAxis("Mouse ScrollWheel");
		if (scroll > 0.05f || Input.GetKeyDown(KeyCode.R))
		{
			_currentRotationSteps = (_currentRotationSteps + 1) % 4;
		}
		else if (scroll < -0.05f)
		{
			_currentRotationSteps = (_currentRotationSteps + 3) % 4; // Xoay ngược lại 90°
		}
	}

		void TryPlaceNewBuilding()
	{
		Vector3Int gridPos = GetGridPositionFromMouse();
		if (gridPos == Vector3Int.one * -999 || _selectedBuilding == null) return;

		int effW = GetEffectiveWidth(_selectedBuilding);
		int effH = GetEffectiveHeight(_selectedBuilding);
		Vector3 centerWorldPos = GetBuildingCenterWorldPos(gridPos, effW, effH);

		bool isGate = IsGateBuilding(_selectedBuilding);
		bool areaValid = isGate
			? CanPlaceGateAt(gridPos, effW, effH)
			: GridManager.Instance.CanPlaceArea(gridPos, effW, effH);

		if (!areaValid || !IsValidDepositCondition(centerWorldPos, effW, effH))
			return;

		if (!ResourceManager.Instance.SpendMultiple(_selectedBuilding.GetCosts()))
			return;

		if (isGate)
		{
			for (int x = 0; x < effW; x++)
			{
				for (int z = 0; z < effH; z++)
					RemoveExistingWallAt(new Vector3Int(gridPos.x + x, 0, gridPos.z + z));
			}
		}

		SpawnBuildingAt(gridPos, _selectedBuilding, true);

		EventBus.Publish(new BuildingPlacedEvent
		{
			BuildingType = _selectedBuilding.BuildingName,
			GridPosition = gridPos
		});

		SpawnPreview(_selectedBuilding);
}

	public void EnterMoveMode()
	{
		_mode = PlacementMode.Moving;
		_movingBuildingInfo = null;
		_isHoldingMovedBuilding = false;
		_currentRotationSteps = 0;
		ClearPreview();
		ClearHoverHighlight();
		ClearRepairAreaVisuals();
	}

	void UpdateMoving()
	{
		bool pointerOverUI = IsPointerOverUI();

		if (!_isHoldingMovedBuilding)
		{
			UpdateHoverHighlight(_moveHighlightColor);
			if (Input.GetMouseButtonDown(0) && !pointerOverUI)
				TryPickBuildingToMove();
		}
		else
		{
			HandleRotationScroll();
			UpdatePreviewPosition();
			if (Input.GetMouseButtonDown(0) && !pointerOverUI)
				TryDropMovedBuilding();
		}

		if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
			ExitMode();
	}

	void TryPickBuildingToMove()
	{
		var info = RaycastForBuilding();
		if (info == null) return;

		if (info.TryGetComponent<BuildingLifecycle>(out var lifecycle) && lifecycle.State == BuildingState.Constructing)
			return;

		if (info.Data == null) return;

		ClearHoverHighlight();
		_movingBuildingInfo = info;
		_selectedBuilding = info.Data;
		_currentRotationSteps = info.RotationSteps; // Giữ nguyên góc xoay hiện tại của nhà khi nhấc lên
		_isHoldingMovedBuilding = true;

		// Xóa đúng kích thước vùng ô đã xoay của công trình cũ
		GridManager.Instance.RemoveAreaFromGrid(info.GridPosition, info.EffectiveWidth, info.EffectiveHeight);
		Destroy(info.gameObject);
		WallConnector.NotifyNeighborsAt(info.GridPosition);

		SpawnPreview(_selectedBuilding);
	}

	void TryDropMovedBuilding()
	{
		Vector3Int gridPos = GetGridPositionFromMouse();
		if (gridPos == Vector3Int.one * -999 || _selectedBuilding == null) return;

		int effW = GetEffectiveWidth(_selectedBuilding);
		int effH = GetEffectiveHeight(_selectedBuilding);
		Vector3 centerWorldPos = GetBuildingCenterWorldPos(gridPos, effW, effH);

		if (!GridManager.Instance.CanPlaceArea(gridPos, effW, effH) || !IsValidDepositCondition(centerWorldPos, effW, effH))
			return;

		SpawnBuildingAt(gridPos, _selectedBuilding, false);

		_movingBuildingInfo = null;
		_isHoldingMovedBuilding = false;
		_selectedBuilding = null;
		_currentRotationSteps = 0;
		ClearPreview();
	}

	public void EnterSellMode()
	{
		_mode = PlacementMode.Selling;
		ClearPreview();
		ClearHoverHighlight();
		ClearRepairAreaVisuals();
	}

	void UpdateSelling()
	{
		UpdateHoverHighlight(_sellHighlightColor);
		bool pointerOverUI = IsPointerOverUI();

		if (Input.GetMouseButtonDown(0) && !pointerOverUI)
			TrySellBuilding();

		if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
			ExitMode();
	}

	void TrySellBuilding()
	{
		var info = RaycastForBuilding();
		if (info == null) return;

		if (info.TryGetComponent<BuildingLifecycle>(out var lifecycle) && lifecycle.State == BuildingState.Constructing)
			return;

		if (info.Data == null)
		{
			GridManager.Instance.RemoveFromGrid(info.GridPosition);
			Destroy(info.gameObject);
			ClearHoverHighlight();
			return;
		}

		var data = info.Data;
		var gridPos = info.GridPosition;
		int effW = info.EffectiveWidth;
		int effH = info.EffectiveHeight;

		ClearHoverHighlight();
		GridManager.Instance.RemoveAreaFromGrid(gridPos, effW, effH);
		Destroy(info.gameObject);
		WallConnector.NotifyNeighborsAt(gridPos);

		foreach (var kvp in data.GetCosts())
		{
			int refund = Mathf.RoundToInt(kvp.Value * _sellRefundPercent);
			if (refund > 0)
				ResourceManager.Instance.Add(kvp.Key, refund);
		}
	}

	void UpdateHoverHighlight(Color highlightColor)
	{
		var info = RaycastForBuilding();

		if (info != null && info.TryGetComponent<BuildingLifecycle>(out var lifecycle) && lifecycle.State == BuildingState.Constructing)
		{
			ClearHoverHighlight();
			return;
		}

		if (info != _hoveredBuilding)
		{
			ClearHoverHighlight();
			_hoveredBuilding = info;
		}

		if (_hoveredBuilding != null)
			ApplyHighlight(_hoveredBuilding, highlightColor);
	}

	void ApplyHighlight(PlacedBuildingInfo info, Color color)
	{
		foreach (var renderer in info.GetComponentsInChildren<Renderer>())
		{
			int materialCount = renderer.sharedMaterials.Length;
			for (int i = 0; i < materialCount; i++)
			{
				var block = new MaterialPropertyBlock();
				renderer.GetPropertyBlock(block, i);

				var mat = renderer.sharedMaterials[i];
				if (mat != null && mat.HasProperty(BaseColorID))
					block.SetColor(BaseColorID, color);
				else if (mat != null && mat.HasProperty(LegacyColorID))
					block.SetColor(LegacyColorID, color);

				renderer.SetPropertyBlock(block, i);
			}
		}
	}

	void RemoveHighlight(PlacedBuildingInfo info)
	{
		if (info == null) return;
		foreach (var renderer in info.GetComponentsInChildren<Renderer>())
		{
			int materialCount = renderer.sharedMaterials.Length;
			for (int i = 0; i < materialCount; i++)
				renderer.SetPropertyBlock(null, i);
		}
	}

	void ClearHoverHighlight()
	{
		if (_hoveredBuilding == null) return;
		RemoveHighlight(_hoveredBuilding);
		_hoveredBuilding = null;
	}

	void SpawnBuildingAt(Vector3Int gridPos, BuildingData data, bool isNewConstruction = true)
	{
		int effW = GetEffectiveWidth(data);
		int effH = GetEffectiveHeight(data);
		Vector3 worldPos = GetBuildingCenterWorldPos(gridPos, effW, effH);
		Quaternion spawnRot = GetPlacementRotation(data);

		GameObject obj = Instantiate(data.Prefab, worldPos, spawnRot);

		if (!obj.TryGetComponent<PlacedBuildingInfo>(out var info))
			info = obj.AddComponent<PlacedBuildingInfo>();
		info.Init(data, gridPos, _currentRotationSteps);

		if (!obj.TryGetComponent<BuildingLifecycle>(out var lifecycle))
			lifecycle = obj.AddComponent<BuildingLifecycle>();

		if (isNewConstruction)
			lifecycle.InitLifecycle(data);
		else
			lifecycle.SetActiveInstantly();

		GridManager.Instance.PlaceAreaOnGrid(gridPos, obj, data, effW, effH);

		if (obj.TryGetComponent<WallConnector>(out var wall))
		{
			wall.UpdateConnectionAndNeighbors();
		}

		ClearPreview();
	}

	PlacedBuildingInfo RaycastForBuilding()
	{
		Ray ray = _camera.ScreenPointToRay(Input.mousePosition);
		if (Physics.Raycast(ray, out RaycastHit hit, 200f))
			return hit.collider.GetComponentInParent<PlacedBuildingInfo>();
		return null;
	}

	void SpawnPreview(BuildingData data)
	{
		if (_previewObject != null) Destroy(_previewObject);
		_previewObject = Instantiate(data.Prefab);

		foreach (var col in _previewObject.GetComponentsInChildren<Collider>()) col.enabled = false;
		foreach (var mono in _previewObject.GetComponentsInChildren<MonoBehaviour>()) mono.enabled = false;
		foreach (var rb in _previewObject.GetComponentsInChildren<Rigidbody>()) rb.isKinematic = true;
	}

	void ClearPreview()
	{
		if (_previewObject != null) Destroy(_previewObject);
		_previewObject = null;
		if (_gridVisualizer != null) _gridVisualizer.Hide();
	}

	void UpdatePreviewPosition()
	{
		if (_previewObject == null || _selectedBuilding == null) return;

		Vector3Int gridPos = GetGridPositionFromMouse();
		if (gridPos == Vector3Int.one * -999)
		{
			if (_gridVisualizer != null) _gridVisualizer.Hide();
			return;
		}

		int effW = GetEffectiveWidth(_selectedBuilding);
		int effH = GetEffectiveHeight(_selectedBuilding);
		Vector3 centerWorldPos = GetBuildingCenterWorldPos(gridPos, effW, effH);

		_previewObject.transform.position = centerWorldPos + Vector3.up * 0.05f;
		_previewObject.transform.rotation = GetPlacementRotation(_selectedBuilding);

		bool hasResources = (_mode == PlacementMode.Moving) || HasEnoughResourcesForSelected();
		bool validDeposit = IsValidDepositCondition(centerWorldPos, effW, effH);
		bool areaFree = IsGateBuilding(_selectedBuilding)
			? CanPlaceGateAt(gridPos, effW, effH)
			: GridManager.Instance.CanPlaceArea(gridPos, effW, effH);
		bool canPlace = areaFree && validDeposit && hasResources;

		SetPreviewColor(canPlace);

		if (_gridVisualizer != null)
			_gridVisualizer.UpdateVisual(gridPos, _selectedBuilding, validDeposit && hasResources, effW, effH);
	}

	void ExitMode()
	{
		_mode = PlacementMode.None;
		_selectedBuilding = null;
		_movingBuildingInfo = null;
		_isHoldingMovedBuilding = false;
		_currentRotationSteps = 0;
		ClearPreview();
		ClearHoverHighlight();
		ClearRepairAreaVisuals();

		if (_repairGridVisualInstance != null)
			_repairGridVisualInstance.SetActive(false);

		if (BuildingToolbarManager.Instance != null)
			BuildingToolbarManager.Instance.Deselect();
		if (BuildingInfoPanel.Instance != null)
			BuildingInfoPanel.Instance.Hide();
		if (_gridVisualizer != null) _gridVisualizer.Hide();
	
	}

	public void CancelPlacement()
	{
		if (_mode != PlacementMode.None) ExitMode();
	}

	bool IsPointerOverUI()
	{
		return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
	}

	Vector3Int GetGridPositionFromMouse()
	{
		Ray ray = _camera.ScreenPointToRay(Input.mousePosition);
		if (Physics.Raycast(ray, out RaycastHit hit, 200f, _groundLayer))
			return GridManager.Instance.WorldToGrid(hit.point);

		return Vector3Int.one * -999;
	}

	void SetPreviewColor(bool valid)
	{
		if (_previewObject == null) return;
		var material = valid ? _previewValidMaterial : _previewInvalidMaterial;
		if (material == null) return;

		foreach (var renderer in _previewObject.GetComponentsInChildren<Renderer>())
		{
			Material[] mats = new Material[renderer.sharedMaterials.Length];
			for (int i = 0; i < mats.Length; i++)
				mats[i] = material;
			renderer.sharedMaterials = mats;
		}
	}

	bool HasEnoughResourcesForSelected()
	{
		if (_selectedBuilding == null) return false;
		foreach (var kvp in _selectedBuilding.GetCosts())
		{
			if (!ResourceManager.Instance.HasEnough(kvp.Key, kvp.Value))
				return false;
		}
		return true;
	}

	bool IsValidDepositCondition(Vector3 worldPos, int effectiveWidth, int effectiveHeight)
	{
		if (_selectedBuilding == null) return false;

		// 1. Công trình khai thác (RequiresDeposit = true): Bắt buộc phải đặt trúng vỉa quặng đúng loại và chưa có máy chiếm
		if (_selectedBuilding.RequiresDeposit)
		{
			var deposit = ResourceDeposit.FindDepositAt(worldPos, 2.5f, _selectedBuilding.TargetResourceType, mustBeUnoccupied: true);
			return deposit != null;
		}

		// 2. Công trình thường (RequiresDeposit = false): Cấm đặt đè lên bất kỳ vỉa quặng nào trong phạm vi kích thước nhà
		float cellSize = GridManager.Instance != null ? GridManager.Instance.CellSize : 2f;
		float halfW = (effectiveWidth * cellSize) * 0.5f;
		float halfH = (effectiveHeight * cellSize) * 0.5f;

		var allDeposits = FindObjectsByType<ResourceDeposit>(FindObjectsSortMode.None);
		foreach (var dep in allDeposits)
		{
			if (dep == null || !dep.gameObject.activeInHierarchy || dep.IsDepleted) continue;

			// Lấy trực tiếp bán kính tác dụng trên Inspector của vỉa quặng (trừ đi 1.0m để không chặn sát mép ngoài quá gắt)
			float depositRadius = Mathf.Max(0.8f, dep.InteractRadius - 1.0f);

			Vector3 depPos = dep.transform.position;
			bool overlapX = Mathf.Abs(depPos.x - worldPos.x) < (halfW + depositRadius);
			bool overlapZ = Mathf.Abs(depPos.z - worldPos.z) < (halfH + depositRadius);

			if (overlapX && overlapZ)
				return false; // Vướng vùng vỉa quặng -> báo đỏ và chặn đặt
		}

		return true;
	}

	/// <summary>
	/// Cửa được phép đặt lên ô trống HOẶC ô đang có Wall thường (không đè lên cửa khác hoặc nhà khác).
	/// </summary>
	private bool CanPlaceGateAt(Vector3Int gridPos, int effW, int effH)
	{
		for (int x = 0; x < effW; x++)
		{
			for (int z = 0; z < effH; z++)
			{
				var cell = GridManager.Instance.GetCell(new Vector3Int(gridPos.x + x, 0, gridPos.z + z));
				if (cell == null) return false;
				if (!cell.IsOccupied) continue;

				// Cho phép thay thế nếu ô đó là WallConnector nhưng KHÔNG phải WallGate
				if (cell.PlacedObject != null &&
					cell.PlacedObject.GetComponent<WallConnector>() != null &&
					cell.PlacedObject.GetComponentInChildren<WallGate>(true) == null)
				{
					continue;
				}

				return false;
			}
		}
		return true;
	}

	private void RemoveExistingWallAt(Vector3Int gridPos)
	{
		var cell = GridManager.Instance.GetCell(gridPos);
		if (cell != null && cell.IsOccupied && cell.PlacedObject != null)
		{
			if (cell.PlacedObject.GetComponent<WallConnector>() != null &&
				cell.PlacedObject.GetComponentInChildren<WallGate>(true) == null)
			{
				GameObject oldWall = cell.PlacedObject;
				GridManager.Instance.RemoveFromGrid(gridPos);
				Destroy(oldWall);
			}
		}
	}

	Vector3 GetBuildingCenterWorldPos(Vector3Int originGridPos, int effectiveWidth, int effectiveHeight)
	{
		Vector3 corner = GridManager.Instance.GridToWorld(originGridPos);
		float cellSize = GridManager.Instance.CellSize;
		return corner + new Vector3(effectiveWidth * cellSize * 0.5f, 0f, effectiveHeight * cellSize * 0.5f);
	}
}