using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BuildingInfoPanel : MonoBehaviour
{
	public static BuildingInfoPanel Instance { get; private set; }

	[Header("Existing UI References")]
	[SerializeField] private GameObject _panel;
	[SerializeField] private TextMeshProUGUI _nameText;
	[SerializeField] private TextMeshProUGUI _descText;
	[SerializeField] private TextMeshProUGUI _costText;
	[SerializeField] private TextMeshProUGUI _requirementText;
	[SerializeField] private TextMeshProUGUI _statsText;
	[SerializeField] private TextMeshProUGUI _upkeepText;

	[Header("Riftbreaker Card Style")]
	[SerializeField] private Color _cardBgColor = new Color(0.04f, 0.11f, 0.20f, 0.86f);
	[SerializeField] private Color _cardBorderColor = new Color(0.18f, 0.72f, 0.98f, 0.85f);
	[SerializeField] private Color _headerBgColor = new Color(0.08f, 0.28f, 0.48f, 0.92f);

	private BuildingData _currentData;
	private bool _isStyled = false;

	private void Awake()
	{
		if (Instance != null && Instance != this) { Destroy(gameObject); return; }
		Instance = this;
	}

	private void Start()
	{
		ApplyRiftbreakerCardStyle();
		if (_panel != null) _panel.SetActive(false);
	}

	private void Update()
	{
		// C?p nh?t l?i màu xanh/?? c?a chi phí theo th?i gian th?c khi tài nguyên ?ang t?ng/gi?m
		if (_panel != null && _panel.activeSelf && _currentData != null)
		{
			UpdateCostSection(_currentData);
		}
	}

	private void ApplyRiftbreakerCardStyle()
	{
		if (_isStyled || _panel == null) return;
		_isStyled = true;

		// 1. N?n kính t?i & vi?n phát sáng Cyan cho khung chính
		var bg = _panel.GetComponent<Image>();
		if (bg != null)
		{
			bg.sprite = null; // B? sprite bo tròn m?c ??nh c?a Unity ?? th? vuông v?c s?c nét
			bg.color = _cardBgColor;
		}

		var outline = _panel.GetComponent<Outline>() ?? _panel.AddComponent<Outline>();
		outline.effectColor = _cardBorderColor;
		outline.effectDistance = new Vector2(1.5f, -1.5f);

		// 2. T? ??ng s?p x?p các kh?i thông tin theo chi?u d?c & co giãn chi?u cao v?a khít n?i dung
		var vlg = _panel.GetComponent<VerticalLayoutGroup>() ?? _panel.AddComponent<VerticalLayoutGroup>();
		vlg.padding = new RectOffset(14, 14, 12, 14);
		vlg.spacing = 8f;
		vlg.childAlignment = TextAnchor.UpperLeft;
		vlg.childControlWidth = true;
		vlg.childControlHeight = true;
		vlg.childForceExpandWidth = true;
		vlg.childForceExpandHeight = false;

		var csf = _panel.GetComponent<ContentSizeFitter>() ?? _panel.AddComponent<ContentSizeFitter>();
		csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
		csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

		// 3. Làm n?i b?t Tên công trình (_nameText) b?ng thanh tiêu ?? tách bi?t + vi?n ch? s?c nét
		if (_nameText != null)
		{
			// G? Header_Bg c? n?u ?ang n?m nh?m bên trong _nameText
			Transform oldHeader = _nameText.transform.Find("Header_Bg");
			if (oldHeader != null) Destroy(oldHeader.gameObject);

			// T?o container riêng cho thanh tiêu ?? n?m trên cùng c?a th?
			Transform existingBar = _panel.transform.Find("Title_HeaderBar");
			GameObject headerBarObj;
			if (existingBar != null)
			{
				headerBarObj = existingBar.gameObject;
			}
			else
			{
				headerBarObj = new GameObject("Title_HeaderBar", typeof(RectTransform), typeof(Image));
				headerBarObj.transform.SetParent(_panel.transform, false);
				headerBarObj.transform.SetAsFirstSibling();

				var barVlg = headerBarObj.AddComponent<VerticalLayoutGroup>();
				barVlg.padding = new RectOffset(10, 10, 6, 6);
				barVlg.childControlWidth = true;
				barVlg.childControlHeight = true;
				barVlg.childForceExpandWidth = true;
				barVlg.childForceExpandHeight = false;

				_nameText.transform.SetParent(headerBarObj.transform, false);
			}

			var barImg = headerBarObj.GetComponent<Image>();
			barImg.color = new Color(0.06f, 0.34f, 0.58f, 0.96f); // Xanh d??ng ??m n?i b?t

			var barOutline = headerBarObj.GetComponent<Outline>() ?? headerBarObj.AddComponent<Outline>();
			barOutline.effectColor = new Color(0.25f, 0.85f, 1f, 0.9f); // Vi?n sáng Cyan quanh thanh tiêu ??
			barOutline.effectDistance = new Vector2(1.2f, -1.2f);

			// T?ng ?? s?c nét cho ch? tên công trình
			_nameText.fontSize = 21f;
			_nameText.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
			_nameText.color = new Color(1f, 0.96f, 0.82f, 1f); // Tr?ng ánh vàng sáng
			_nameText.alignment = TextAlignmentOptions.MidlineLeft;
			_nameText.outlineWidth = 0.22f;
			_nameText.outlineColor = new Color32(5, 15, 28, 255); // Vi?n ch? ?en ??m ch?ng chìm n?n
		}

		// 4. Chu?n hóa font & b?t RichText cho các kh?i bên d??i
		SetupTextBlock(_descText, 13.5f, new Color(0.84f, 0.90f, 0.96f, 1f));
		SetupTextBlock(_statsText, 14f, Color.white);
		SetupTextBlock(_costText, 14f, Color.white);
		SetupTextBlock(_requirementText, 13.5f, Color.white);
		SetupTextBlock(_upkeepText, 14f, Color.white);

		// S?p x?p l?i th? t? hi?n th? chu?n: Tên -> Mô t? -> Máu & Ch? s? -> Chi phí -> Yêu c?u -> Tiêu th? ?i?n
		if (_nameText != null) _nameText.transform.SetSiblingIndex(0);
		if (_descText != null) _descText.transform.SetSiblingIndex(1);
		if (_statsText != null) _statsText.transform.SetSiblingIndex(2);
		if (_costText != null) _costText.transform.SetSiblingIndex(3);
		if (_requirementText != null) _requirementText.transform.SetSiblingIndex(4);
		if (_upkeepText != null) _upkeepText.transform.SetSiblingIndex(5);
	}

	private void SetupTextBlock(TextMeshProUGUI tmp, float fontSize, Color defaultColor)
	{
		if (tmp == null) return;
		tmp.fontSize = fontSize;
		tmp.color = defaultColor;
		tmp.richText = true;
		tmp.textWrappingMode = TextWrappingModes.Normal;
	}

	public void Show(BuildingData data)
	{
		if (data == null || _panel == null) return;

		ApplyRiftbreakerCardStyle();
		_currentData = data;
		_panel.SetActive(true);

		// 1. Tên & Mô t?
		if (_nameText != null)
			_nameText.text = data.BuildingName;

		if (_descText != null)
		{
			bool hasDesc = !string.IsNullOrWhiteSpace(data.Description);
			_descText.gameObject.SetActive(hasDesc);
			_descText.text = data.Description;
		}

		// 2. Ch? s? & Tính n?ng ??c tr?ng (Ch? hi?n thông s? > 0)
		if (_statsText != null)
		{
			string stats = BuildHeader("Specifications:");
			stats += $"\n<color=#4CD964><b>HP:</b></color> <b>{data.Health}</b>   <color=#8E9BAE>({data.Width}x{data.Height})</color>";

			if (data.EnergyProduction > 0)
				stats += $"\n<color=#38D9FF>Energy Output:</color> <color=#4CD964><b>+{data.EnergyProduction}/s</b></color>";

			if (data.PowerRadius > 0)
				stats += $"\n<color=#38D9FF>Power Grid Radius:</color> <b>{data.PowerRadius}m</b>";

			if (data.MiningRatePerSecond > 0 && data.RequiresDeposit)
				stats += $"\n<color=#FFD166>Extraction Rate:</color> <color=#4CD964><b>+{data.MiningRatePerSecond}/s</b></color> ({data.TargetResourceType})";

			if (data.EnergyStorageCapacity > 0)
				stats += $"\n<color=#38D9FF>Energy Storage:</color> <color=#4CD964><b>+{data.EnergyStorageCapacity}</b></color>";

			if (data.CarboniumStorageCapacity > 0)
				stats += $"\n<color=#38D9FF>Carbonium Capacity:</color> <color=#4CD964><b>+{data.CarboniumStorageCapacity}</b></color>";

			if (data.MetalStorageCapacity > 0)
				stats += $"\n<color=#38D9FF>Metal Capacity:</color> <color=#4CD964><b>+{data.MetalStorageCapacity}</b></color>";

			if (data.Damage > 0)
				stats += $"\n<color=#FF6B6B>Damage:</color> <b>{data.Damage}</b>";

			if (data.FireRate > 0)
				stats += $"\n<color=#FFD166>Fire Rate:</color> <b>{data.FireRate}/s</b>";

			if (data.Range > 0)
				stats += $"\n<color=#70D6FF>Attack Range:</color> <b>{data.Range}m</b>";

			_statsText.text = stats;
		}

		// 3. Chi phí xây d?ng (So sánh v?i kho hi?n có)
		UpdateCostSection(data);

		// 4. ?i?u ki?n yêu c?u (?n hoàn toàn n?u là None)
		if (_requirementText != null)
		{
			bool hasReq = !string.IsNullOrWhiteSpace(data.Requirement)
						  && !data.Requirement.Trim().Equals("None", System.StringComparison.OrdinalIgnoreCase);
			_requirementText.gameObject.SetActive(hasReq);
			if (hasReq)
			{
				_requirementText.text = BuildHeader("Requirements:") + $"\n<color=#4CD964>• {data.Requirement}</color>";
			}
		}

		// 5. Tiêu th? ?i?n duy trì (?n hoàn toàn n?u = 0)
		if (_upkeepText != null)
		{
			bool hasUpkeep = data.EnergyUpkeep > 0;
			_upkeepText.gameObject.SetActive(hasUpkeep);
			if (hasUpkeep)
			{
				_upkeepText.text = BuildHeader("Upkeep:") + $"\n<color=#FF453A>Energy Upkeep: <b>-{data.EnergyUpkeep}/s</b></color>";
			}
		}

		LayoutRebuilder.ForceRebuildLayoutImmediate(_panel.GetComponent<RectTransform>());
	}

	private void UpdateCostSection(BuildingData data)
	{
		if (_costText == null) return;

		string costBlock = BuildHeader("Build cost:");
		bool hasAnyCost = false;

		if (data.CarboniumCost > 0)
		{
			hasAnyCost = true;
			costBlock += "\n" + FormatResourceCost(ResourceType.Carbonium, "Carbonium", data.CarboniumCost);
		}

		if (data.MetalCost > 0)
		{
			hasAnyCost = true;
			costBlock += "\n" + FormatResourceCost(ResourceType.Metal, "Metal", data.MetalCost);
		}

		if (data.EnergyCost > 0)
		{
			hasAnyCost = true;
			costBlock += "\n" + FormatResourceCost(ResourceType.Energy, "Energy", data.EnergyCost);
		}

		if (!hasAnyCost)
			costBlock += "\n<color=#4CD964>Free</color>";

		_costText.text = costBlock;
	}

	private string FormatResourceCost(ResourceType type, string label, int required)
	{
		int current = 0;
		if (type == ResourceType.Energy)
			current = PowerGridManager.Instance != null ? Mathf.RoundToInt(PowerGridManager.Instance.CurrentStoredEnergy) : 0;
		else if (ResourceManager.Instance != null)
			current = ResourceManager.Instance.Get(type);

		string statusColor = (current >= required) ? "#4CD964" : "#FF453A";
		return $"• {label}: <color={statusColor}><b>{required}</b></color><color=#8E9BAE>/{current}</color>";
	}

	private string BuildHeader(string title)
	{
		return $"<color=#56CCF2><b>{title}</b></color>";
	}

	public void Hide()
	{
		_currentData = null;
		if (_panel != null)
			_panel.SetActive(false);
	}
}