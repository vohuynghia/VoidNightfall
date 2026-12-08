using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CombatHUDStyler : MonoBehaviour
{
	[Header("HUD Position (Bottom-Left)")]
	[SerializeField] private Vector2 _hudAnchoredPos = new Vector2(18f, 16f);

	[Header("Keybind Labels")]
	[SerializeField] private string _totemKeyLabel = "Q";
	[SerializeField] private string _dashKeyLabel = "LSHIFT";

	[Header("Riftbreaker Colors")]
	[SerializeField] private Color _glassBgColor = new Color(0.04f, 0.13f, 0.24f, 0.88f);
	[SerializeField] private Color _cyanBorderColor = new Color(0.20f, 0.74f, 0.98f, 0.85f);
	[SerializeField] private Color _readySkillBorderColor = new Color(0.98f, 0.74f, 0.14f, 0.98f);
	[SerializeField] private Color _shieldFillColor = new Color(0.20f, 0.80f, 1.0f, 1f);
	[SerializeField] private Color _healthFillColor = new Color(0.28f, 0.92f, 0.18f, 1f);

	private Image _dashCooldownOverlay;
	private Outline _dashOutline;
	private Image _totemCooldownOverlay;
	private Outline _totemOutline;

	private IEnumerator Start()
	{
		yield return null;
		RebuildCombatHUD();
	}

	private void RebuildCombatHUD()
	{
		RectTransform rootRect = GetComponent<RectTransform>();
		rootRect.anchorMin = new Vector2(0f, 0f);
		rootRect.anchorMax = new Vector2(0f, 0f);
		rootRect.pivot = new Vector2(0f, 0f);
		rootRect.anchoredPosition = _hudAnchoredPos;
		rootRect.sizeDelta = new Vector2(390f, 66f);

		var rootImg = GetComponent<Image>();
		if (rootImg != null)
		{
			rootImg.color = new Color(0f, 0f, 0f, 0f);
			rootImg.raycastTarget = false;
		}

		Transform shieldSliderTr = transform.Find("Shield_Slider");
		Transform healthSliderTr = transform.Find("Health_Slider");
		Transform skillDashTr = transform.Find("Skill_Dash");
		Transform skillTotemTr = transform.Find("Skill_Totem");

		// 1. C?m 2 ô k? n?ng vuông g?n gàng bên trái: [Q] Totem và [LSHIFT] Dash
		GameObject skillsGroup = new GameObject("Skills_Container", typeof(RectTransform));
		skillsGroup.transform.SetParent(transform, false);
		RectTransform skillsRect = skillsGroup.GetComponent<RectTransform>();
		skillsRect.anchorMin = new Vector2(0f, 0f);
		skillsRect.anchorMax = new Vector2(0f, 1f);
		skillsRect.pivot = new Vector2(0f, 0.5f);
		skillsRect.anchoredPosition = Vector2.zero;
		skillsRect.sizeDelta = new Vector2(106f, 0f);

		if (skillTotemTr != null)
		{
			StyleSkillSlot(skillTotemTr as RectTransform, new Vector2(0f, 18f), _totemKeyLabel,
				out _totemCooldownOverlay, out _totemOutline);
			skillTotemTr.SetParent(skillsGroup.transform, false);
		}

		if (skillDashTr != null)
		{
			StyleSkillSlot(skillDashTr as RectTransform, new Vector2(54f, 18f), _dashKeyLabel,
				out _dashCooldownOverlay, out _dashOutline);
			skillDashTr.SetParent(skillsGroup.transform, false);
		}

		// 2. C?m 2 thanh Giáp & Máu tinh g?n, s?c nét bên ph?i
		GameObject barsGroup = new GameObject("Vitals_Container", typeof(RectTransform));
		barsGroup.transform.SetParent(transform, false);
		RectTransform barsRect = barsGroup.GetComponent<RectTransform>();
		barsRect.anchorMin = new Vector2(0f, 0f);
		barsRect.anchorMax = new Vector2(1f, 1f);
		barsRect.offsetMin = new Vector2(112f, 2f);
		barsRect.offsetMax = new Vector2(0f, 0f);

		if (shieldSliderTr != null)
		{
			StyleVitalBar(shieldSliderTr as RectTransform, barsGroup.transform, true,
				_shieldFillColor, new Color(0.32f, 0.86f, 1f, 1f));
		}

		if (healthSliderTr != null)
		{
			StyleVitalBar(healthSliderTr as RectTransform, barsGroup.transform, false,
				_healthFillColor, new Color(0.38f, 0.96f, 0.28f, 1f));
		}
	}

	private void StyleSkillSlot(RectTransform slotRect, Vector2 anchoredPos, string keyLabel,
		out Image cooldownOverlay, out Outline borderOutline)
	{
		cooldownOverlay = null;
		slotRect.anchorMin = new Vector2(0f, 0f);
		slotRect.anchorMax = new Vector2(0f, 0f);
		slotRect.pivot = new Vector2(0f, 0f);
		slotRect.anchoredPosition = anchoredPos;
		slotRect.sizeDelta = new Vector2(48f, 48f);

		// L?y sprite g?c t? component Image c?a Skill_Dash / Skill_Totem tr??c khi ??i n?n
		Sprite skillSprite = null;
		Color skillTint = Color.white;
		Image rootSlotImg = slotRect.GetComponent<Image>();
		if (rootSlotImg != null)
		{
			skillSprite = rootSlotImg.sprite;
			skillTint = rootSlotImg.color;

			// Bi?n Image g?c thành khung kính n?n t?i + vi?n sáng
			rootSlotImg.sprite = null;
			rootSlotImg.color = _glassBgColor;
		}

		borderOutline = slotRect.GetComponent<Outline>() ?? slotRect.gameObject.AddComponent<Outline>();
		borderOutline.effectColor = _readySkillBorderColor;
		borderOutline.effectDistance = new Vector2(1.3f, -1.3f);

		// T?o l?p hi?n th? Icon k? n?ng n?m trên n?n kính và d??i l?p ph? Cooldown
		GameObject iconObj = new GameObject("Skill_IconDisplay", typeof(RectTransform), typeof(Image));
		iconObj.transform.SetParent(slotRect, false);
		iconObj.transform.SetAsFirstSibling(); // N?m d??i Cooldown_Overlay và Cooldown_Text

		RectTransform iconRect = iconObj.GetComponent<RectTransform>();
		iconRect.anchorMin = Vector2.zero;
		iconRect.anchorMax = Vector2.one;
		iconRect.offsetMin = new Vector2(4f, 4f);
		iconRect.offsetMax = new Vector2(-4f, -4f);

		Image iconImg = iconObj.GetComponent<Image>();
		iconImg.sprite = skillSprite;
		iconImg.color = skillSprite != null ? skillTint : new Color(1f, 1f, 1f, 0f);
		iconImg.preserveAspect = true;
		iconImg.raycastTarget = false;

		// Tinh ch?nh l?p ph? h?i chiêu n?m ?è lên icon nh?ng d??i ch? ??m giây
		Transform overlayTr = slotRect.Find("Cooldown_Overlay");
		if (overlayTr != null)
		{
			overlayTr.SetSiblingIndex(1);
			RectTransform ovRect = overlayTr as RectTransform;
			ovRect.anchorMin = Vector2.zero;
			ovRect.anchorMax = Vector2.one;
			ovRect.offsetMin = Vector2.zero;
			ovRect.offsetMax = Vector2.zero;

			cooldownOverlay = overlayTr.GetComponent<Image>();
			if (cooldownOverlay != null)
				cooldownOverlay.color = new Color(0.02f, 0.05f, 0.10f, 0.78f);
		}

		Transform cdTextTr = slotRect.Find("Cooldown_Text");
		if (cdTextTr != null)
		{
			cdTextTr.SetAsLastSibling();
			if (cdTextTr.TryGetComponent<TextMeshProUGUI>(out var cdTmp))
			{
				cdTmp.fontSize = 15f;
				cdTmp.fontStyle = FontStyles.Bold;
				cdTmp.color = new Color(1f, 0.92f, 0.45f, 1f);
				cdTmp.outlineWidth = 0.25f;
				cdTmp.outlineColor = new Color32(4, 10, 20, 255);
			}
		}

		// H?p nhãn phím t?t [Q] / [LSHIFT] g?n bên d??i ô k? n?ng
		GameObject keyBox = new GameObject("Keybind_Badge", typeof(RectTransform), typeof(Image));
		keyBox.transform.SetParent(slotRect, false);
		RectTransform keyRect = keyBox.GetComponent<RectTransform>();
		keyRect.anchorMin = new Vector2(0.5f, 0f);
		keyRect.anchorMax = new Vector2(0.5f, 0f);
		keyRect.pivot = new Vector2(0.5f, 1f);
		keyRect.anchoredPosition = new Vector2(0f, -2f);
		keyRect.sizeDelta = new Vector2(46f, 15f);

		keyBox.GetComponent<Image>().color = new Color(0.04f, 0.12f, 0.22f, 0.96f);
		var keyOutline = keyBox.AddComponent<Outline>();
		keyOutline.effectColor = _cyanBorderColor;
		keyOutline.effectDistance = new Vector2(1f, -1f);

		GameObject keyTextObj = new GameObject("KeyText", typeof(RectTransform), typeof(TextMeshProUGUI));
		keyTextObj.transform.SetParent(keyBox.transform, false);
		RectTransform ktRect = keyTextObj.GetComponent<RectTransform>();
		ktRect.anchorMin = Vector2.zero;
		ktRect.anchorMax = Vector2.one;
		ktRect.offsetMin = Vector2.zero;
		ktRect.offsetMax = Vector2.zero;

		var ktTmp = keyTextObj.GetComponent<TextMeshProUGUI>();
		ktTmp.text = keyLabel;
		ktTmp.fontSize = 10f;
		ktTmp.fontStyle = FontStyles.Bold;
		ktTmp.alignment = TextAlignmentOptions.Center;
		ktTmp.color = new Color(0.90f, 0.96f, 1f, 1f);
	}

	private void StyleVitalBar(RectTransform sliderRect, Transform parent, bool isTopBar,
		Color fillColor, Color numberColor)
	{
		// Th? khung kính m?nh ch?a tr?n Icon + S? + Thanh Slider
		GameObject cardObj = new GameObject(isTopBar ? "Shield_Card" : "Health_Card", typeof(RectTransform), typeof(Image));
		cardObj.transform.SetParent(parent, false);
		RectTransform cardRect = cardObj.GetComponent<RectTransform>();
		cardRect.anchorMin = new Vector2(0f, isTopBar ? 0.53f : 0f);
		cardRect.anchorMax = new Vector2(1f, isTopBar ? 1f : 0.47f);
		cardRect.offsetMin = Vector2.zero;
		cardRect.offsetMax = Vector2.zero;

		cardObj.GetComponent<Image>().color = _glassBgColor;
		var outline = cardObj.AddComponent<Outline>();
		outline.effectColor = _cyanBorderColor;
		outline.effectDistance = new Vector2(1.1f, -1.1f);

		// C?n ch?nh Slider s?c nét, lo?i b? kho?ng h?t ? ??u/?uôi Fill Area
		sliderRect.SetParent(cardObj.transform, false);
		sliderRect.anchorMin = new Vector2(0f, 0.5f);
		sliderRect.anchorMax = new Vector2(1f, 0.5f);
		sliderRect.pivot = new Vector2(0f, 0.5f);
		sliderRect.offsetMin = new Vector2(72f, -7.5f);
		sliderRect.offsetMax = new Vector2(-8f, 7.5f);

		Transform bgTr = sliderRect.Find("Background");
		if (bgTr != null)
		{
			RectTransform bgRect = bgTr as RectTransform;
			bgRect.anchorMin = Vector2.zero;
			bgRect.anchorMax = Vector2.one;
			bgRect.offsetMin = Vector2.zero;
			bgRect.offsetMax = Vector2.zero;

			if (bgTr.TryGetComponent<Image>(out var bgImg))
			{
				bgImg.sprite = null;
				bgImg.color = new Color(0.02f, 0.04f, 0.08f, 0.94f);
			}
		}

		Transform fillAreaTr = sliderRect.Find("Fill Area");
		if (fillAreaTr != null)
		{
			RectTransform faRect = fillAreaTr as RectTransform;
			faRect.anchorMin = Vector2.zero;
			faRect.anchorMax = Vector2.one;
			faRect.offsetMin = Vector2.zero;
			faRect.offsetMax = Vector2.zero;
		}

		Transform fillTr = sliderRect.Find("Fill Area/Fill");
		if (fillTr != null)
		{
			RectTransform fRect = fillTr as RectTransform;
			fRect.offsetMin = Vector2.zero;
			fRect.offsetMax = Vector2.zero;

			if (fillTr.TryGetComponent<Image>(out var fillImg))
			{
				fillImg.sprite = null;
				fillImg.color = fillColor;
			}
		}

		// ??a Icon Khiên/Tim và Con s? v? bên trái thanh bar
		foreach (var img in sliderRect.GetComponentsInChildren<Image>(true))
		{
			if (img.gameObject == sliderRect.gameObject) continue;
			if (bgTr != null && img.transform == bgTr) continue;
			if (fillTr != null && img.transform == fillTr) continue;

			RectTransform iconRect = img.rectTransform;
			iconRect.SetParent(cardObj.transform, false);
			iconRect.anchorMin = new Vector2(0f, 0.5f);
			iconRect.anchorMax = new Vector2(0f, 0.5f);
			iconRect.pivot = new Vector2(0f, 0.5f);
			iconRect.anchoredPosition = new Vector2(8f, 0f);
			iconRect.sizeDelta = new Vector2(16f, 16f);
			img.color = numberColor;
			break;
		}

		foreach (var tmp in sliderRect.GetComponentsInChildren<TextMeshProUGUI>(true))
		{
			RectTransform txtRect = tmp.rectTransform;
			txtRect.SetParent(cardObj.transform, false);
			txtRect.anchorMin = new Vector2(0f, 0.5f);
			txtRect.anchorMax = new Vector2(0f, 0.5f);
			txtRect.pivot = new Vector2(0f, 0.5f);
			txtRect.anchoredPosition = new Vector2(26f, 0f);
			txtRect.sizeDelta = new Vector2(40f, 22f);

			tmp.alignment = TextAlignmentOptions.MidlineRight;
			tmp.fontSize = 16.5f;
			tmp.fontStyle = FontStyles.Bold;
			tmp.color = numberColor;
			tmp.outlineWidth = 0.22f;
			tmp.outlineColor = new Color32(4, 10, 20, 255);
			break;
		}
	}

	private void Update()
	{
		UpdateSkillBorder(_totemCooldownOverlay, _totemOutline);
		UpdateSkillBorder(_dashCooldownOverlay, _dashOutline);
	}

	private void UpdateSkillBorder(Image overlay, Outline outline)
	{
		if (outline == null) return;
		bool onCooldown = overlay != null && overlay.gameObject.activeInHierarchy && overlay.fillAmount > 0.01f;
		outline.effectColor = onCooldown ? _cyanBorderColor : _readySkillBorderColor;
	}
}