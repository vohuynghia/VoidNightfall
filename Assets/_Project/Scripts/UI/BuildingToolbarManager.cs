using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BuildingToolbarManager : MonoBehaviour
{
	public static BuildingToolbarManager Instance { get; private set; }

	[Header("Categories")]
	[SerializeField] private Button _tabMainBase;
	[SerializeField] private Button _tabEnergy;
	[SerializeField] private Button _tabDefense;
	[SerializeField] private Button _tabResource;
	[SerializeField] private Button _tabRepair;

	[Header("Repair Actions")]
	[SerializeField] private GameObject _moveButtonObj;
	[SerializeField] private GameObject _sellButtonObj;
	[SerializeField] private GameObject _repairButtonObj;

	[Header("Building Panel")]
	[SerializeField] private GameObject _buildingPanel;
	[SerializeField] private GameObject _buildingButtonPrefab;

	[Header("All Buildings")]
	[SerializeField] private List<BuildingData> _allBuildings;

	[Header("Riftbreaker Colors")]
	[SerializeField] private Color _selectedTabColor = new Color(0.96f, 0.68f, 0.05f, 0.95f); // Nền vàng cam phát sáng
	[SerializeField] private Color _normalTabColor = new Color(0.06f, 0.16f, 0.28f, 0.85f);   // Xanh đen bán trong suốt
	[SerializeField] private Color _panelGlassColor = new Color(0.04f, 0.10f, 0.18f, 0.72f);  // Khung kính tối trong suốt
	[SerializeField] private Color _panelBorderColor = new Color(0.20f, 0.62f, 0.95f, 0.60f); // Viền xanh công nghệ

	[Header("Slide Animation")]
	[SerializeField] private RectTransform _panelRect;
	[SerializeField] private float _slideDistance = 250f;
	[SerializeField] private float _slideDuration = 0.25f;
	[SerializeField] private AnimationCurve _slideCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

	private BuildingCategory _currentCategory = BuildingCategory.Defense;
	private Button _selectedTab;
	private BuildingButton _selectedBuildingBtn;
	private readonly List<BuildingButton> _spawnedButtons = new List<BuildingButton>();

	private CanvasGroup _canvasGroup;
	private Vector2 _shownPos;
	private Vector2 _hiddenPos;
	private Coroutine _slideRoutine;

	public bool IsOpen { get; private set; } = false;

	private void Awake()
	{
		if (Instance != null && Instance != this) { Destroy(gameObject); return; }
		Instance = this;

		if (_panelRect == null)
			_panelRect = GetComponent<RectTransform>();

		_canvasGroup = GetComponent<CanvasGroup>();
		if (_canvasGroup == null)
			_canvasGroup = gameObject.AddComponent<CanvasGroup>();

		ApplyRiftbreakerGlassStyle();

		_shownPos = _panelRect.anchoredPosition;
		_hiddenPos = _shownPos + Vector2.down * _slideDistance;

		_panelRect.anchoredPosition = _hiddenPos;
		SetInteractable(false);
	}

	private void ApplyRiftbreakerGlassStyle()
	{
		// 1. Làm mờ khung nền chính & thêm viền công nghệ kiểu The Riftbreaker
		StyleGlassContainer(gameObject, new Color(0.03f, 0.08f, 0.15f, 0.65f));
		if (_buildingPanel != null)
		{
			StyleGlassContainer(_buildingPanel, _panelGlassColor);
			// Xóa/ẩn mọi chữ "New Text" mặc định nằm lạc trong BuildingPanel
			foreach (var tmp in _buildingPanel.GetComponentsInChildren<TextMeshProUGUI>(true))
			{
				if (tmp.text == "New Text")
					tmp.gameObject.SetActive(false);
			}
		}

		// 2. Đồng bộ màu cho toàn bộ 5 nút Tab danh mục
		Button[] tabs = { _tabMainBase, _tabEnergy, _tabDefense, _tabResource, _tabRepair };
		foreach (var tab in tabs)
		{
			if (tab == null) continue;
			tab.transition = Selectable.Transition.None;
			var img = tab.GetComponent<Image>();
			if (img != null) img.color = _normalTabColor;

			var outline = tab.GetComponent<Outline>() ?? tab.gameObject.AddComponent<Outline>();
			outline.effectColor = _panelBorderColor;
			outline.effectDistance = new Vector2(1.5f, -1.5f);
		}
	}

	private void StyleGlassContainer(GameObject container, Color bgColor)
	{
		var img = container.GetComponent<Image>();
		if (img != null)
			img.color = bgColor;

		var outline = container.GetComponent<Outline>() ?? container.AddComponent<Outline>();
		outline.effectColor = _panelBorderColor;
		outline.effectDistance = new Vector2(1.5f, -1.5f);
	}

	private void Start()
	{
		_tabMainBase.onClick.AddListener(() => SelectCategory(BuildingCategory.MainBase, _tabMainBase));
		_tabEnergy.onClick.AddListener(() => SelectCategory(BuildingCategory.Energy, _tabEnergy));
		_tabDefense.onClick.AddListener(() => SelectCategory(BuildingCategory.Defense, _tabDefense));
		_tabResource.onClick.AddListener(() => SelectCategory(BuildingCategory.Resource, _tabResource));
		_tabRepair.onClick.AddListener(() => SelectCategory(BuildingCategory.Repair, _tabRepair));

		if (_moveButtonObj != null)
			_moveButtonObj.GetComponent<Button>().onClick.AddListener(() => { ClearBuildingSelectionHighlight(); BuildingPlacer.Instance.EnterMoveMode(); });
		if (_sellButtonObj != null)
			_sellButtonObj.GetComponent<Button>().onClick.AddListener(() => { ClearBuildingSelectionHighlight(); BuildingPlacer.Instance.EnterSellMode(); });
		if (_repairButtonObj != null)
			_repairButtonObj.GetComponent<Button>().onClick.AddListener(OnClickRepair);

		SelectCategory(BuildingCategory.MainBase, _tabMainBase);
	}

	public void ToggleToolbar(bool show)
	{
		if (IsOpen == show) return;
		IsOpen = show;

		if (!show)
			BuildingPlacer.Instance.CancelPlacement();

		if (_slideRoutine != null) StopCoroutine(_slideRoutine);
		_slideRoutine = StartCoroutine(SlideRoutine(show));
	}

	IEnumerator SlideRoutine(bool show)
	{
		Vector2 from = _panelRect.anchoredPosition;
		Vector2 to = show ? _shownPos : _hiddenPos;

		if (show) SetInteractable(true);

		float t = 0f;
		while (t < _slideDuration)
		{
			t += Time.deltaTime;
			float lerpT = _slideCurve.Evaluate(Mathf.Clamp01(t / _slideDuration));
			_panelRect.anchoredPosition = Vector2.LerpUnclamped(from, to, lerpT);
			yield return null;
		}
		_panelRect.anchoredPosition = to;

		if (!show) SetInteractable(false);
	}

	void SetInteractable(bool value)
	{
		_canvasGroup.interactable = value;
		_canvasGroup.blocksRaycasts = value;
	}

	void SelectCategory(BuildingCategory category, Button tab)
	{
		_currentCategory = category;

		// Trả tab cũ về màu xanh tối & làm sáng vàng cam tab đang chọn
		if (_selectedTab != null)
			SetTabHighlight(_selectedTab, false);

		_selectedTab = tab;
		SetTabHighlight(_selectedTab, true);

		bool isRepair = category == BuildingCategory.Repair;
		if (_moveButtonObj != null) _moveButtonObj.SetActive(isRepair);
		if (_sellButtonObj != null) _sellButtonObj.SetActive(isRepair);
		if (_repairButtonObj != null) _repairButtonObj.SetActive(isRepair);

		RefreshBuildingPanel();
		BuildingPlacer.Instance.CancelPlacement();
	}

	private void SetTabHighlight(Button tab, bool selected)
	{
		if (tab == null) return;
		var img = tab.GetComponent<Image>();
		if (img != null)
			img.color = selected ? _selectedTabColor : _normalTabColor;

		var outline = tab.GetComponent<Outline>();
		if (outline != null)
			outline.effectColor = selected ? new Color(1f, 0.9f, 0.3f, 1f) : _panelBorderColor;
	}

	void RefreshBuildingPanel()
	{
		_selectedBuildingBtn = null;
		_spawnedButtons.Clear();

		foreach (Transform child in _buildingPanel.transform)
		{
			// Giữ lại nếu có object con không phải button (như chữ New Text ẩn) nhưng dọn sạch button cũ
			if (child.GetComponent<BuildingButton>() != null)
				Destroy(child.gameObject);
		}

		if (_currentCategory == BuildingCategory.Repair) return;

		foreach (var data in _allBuildings)
		{
			if (data == null || data.Category != _currentCategory) continue;

			GameObject btnObj = Instantiate(_buildingButtonPrefab, _buildingPanel.transform);
			var btn = btnObj.GetComponent<BuildingButton>();
			if (btn != null)
			{
				btn.Init(data);
				_spawnedButtons.Add(btn);
			}
		}
	}

	public void OnBuildingButtonSelected(BuildingButton clickedBtn)
	{
		_selectedBuildingBtn = clickedBtn;
		foreach (var btn in _spawnedButtons)
		{
			if (btn != null)
				btn.SetSelected(btn == clickedBtn);
		}
	}

	public void ClearBuildingSelectionHighlight()
	{
		_selectedBuildingBtn = null;
		foreach (var btn in _spawnedButtons)
		{
			if (btn != null)
				btn.SetSelected(false);
		}
	}

	public void OnClickRepair()
	{
		Deselect();

		if (BuildingPlacer.Instance != null)
		{
			BuildingPlacer.Instance.EnterRepairMode();
		}
	}

	public void Deselect()
	{
		ClearBuildingSelectionHighlight();
		if (BuildingPlacer.Instance != null)
			BuildingPlacer.Instance.CancelPlacement();
	}
}