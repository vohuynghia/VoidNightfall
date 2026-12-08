using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BuildingButton : MonoBehaviour
{
	[SerializeField] private BuildingData _buildingData;
	[SerializeField] private Image _icon;
	[SerializeField] private TextMeshProUGUI _nameText;
	[SerializeField] private TextMeshProUGUI _costText;

	[Header("Riftbreaker Selection Style")]
	[SerializeField] private Color _normalBgColor = new Color(0.05f, 0.14f, 0.24f, 0.78f);
	[SerializeField] private Color _selectedBgColor = new Color(0.96f, 0.68f, 0.05f, 0.95f);
	[SerializeField] private Color _normalBorderColor = new Color(0.22f, 0.58f, 0.88f, 0.65f);
	[SerializeField] private Color _selectedBorderColor = new Color(1f, 0.88f, 0.25f, 1f);

	private Button _button;
	private Image _bgImage;
	private Outline _borderOutline;

	public BuildingData Data => _buildingData;

	private void Awake()
	{
		_button = GetComponent<Button>();
		_bgImage = GetComponent<Image>();

		// T?t ColorTint m?c ??nh c?a Button ?? không ?è lên màu highlight vàng
		if (_button != null)
		{
			_button.transition = Selectable.Transition.None;
			_button.onClick.AddListener(OnClick);
		}

		// T?o vi?n công ngh? quanh ô nút
		_borderOutline = GetComponent<Outline>();
		if (_borderOutline == null)
			_borderOutline = gameObject.AddComponent<Outline>();
		_borderOutline.effectDistance = new Vector2(1.2f, -1.2f);

		SetSelected(false);
	}

	public void Init(BuildingData data)
	{
		_buildingData = data;

		// T? ??ng tìm Image con n?u ch?a kéo tham chi?u _icon trên Inspector
		if (_icon == null)
		{
			foreach (var img in GetComponentsInChildren<Image>(true))
			{
				if (img.gameObject != gameObject) { _icon = img; break; }
			}
		}

		if (_icon != null)
		{
			if (data.Icon != null)
			{
				_icon.sprite = data.Icon;
				_icon.color = Color.white;
				_icon.preserveAspect = true;
			}
			else
			{
				_icon.color = new Color(1f, 1f, 1f, 0.15f);
			}
		}

		// ?n ch? m?u "New Text" n?u Prefab có TextMeshPro nh?ng ch?a dùng t?i
		foreach (var tmp in GetComponentsInChildren<TextMeshProUGUI>(true))
		{
			if (tmp == _nameText || tmp == _costText) continue;
			if (tmp.text == "New Text") tmp.gameObject.SetActive(false);
		}

		if (_nameText != null)
			_nameText.text = data.BuildingName;

		if (_costText != null)
			_costText.text = $"{data.CarboniumCost}C {data.MetalCost}M";

		SetSelected(false);
	}

	public void SetSelected(bool selected)
	{
		if (_bgImage != null)
			_bgImage.color = selected ? _selectedBgColor : _normalBgColor;

		if (_borderOutline != null)
			_borderOutline.effectColor = selected ? _selectedBorderColor : _normalBorderColor;
	}

	private void OnClick()
	{
		if (_buildingData == null) return;

		if (BuildingToolbarManager.Instance != null)
			BuildingToolbarManager.Instance.OnBuildingButtonSelected(this);

		BuildingPlacer.Instance.SelectBuilding(_buildingData);
		if (BuildingInfoPanel.Instance != null)
			BuildingInfoPanel.Instance.Show(_buildingData);
	}
}