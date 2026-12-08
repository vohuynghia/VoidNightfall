using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WaveHUDPanel : MonoBehaviour
{
	[Header("Existing Text References (T? tìm n?u ?? tr?ng)")]
	[SerializeField] private TextMeshProUGUI _waveText;
	[SerializeField] private TextMeshProUGUI _countdownText;

	[Header("Top-Left Position")]
	[SerializeField] private Vector2 _topLeftOffset = new Vector2(18f, -18f);
	[SerializeField] private float _barWidth = 370f;
	[SerializeField] private float _barHeight = 36f;

	[Header("Riftbreaker Colors")]
	[SerializeField] private Color _prepBgColor = new Color(0.05f, 0.22f, 0.42f, 0.86f);
	[SerializeField] private Color _prepBorderColor = new Color(0.22f, 0.72f, 0.98f, 0.85f);
	[SerializeField] private Color _combatBgColor = new Color(0.42f, 0.06f, 0.08f, 0.90f);
	[SerializeField] private Color _combatBorderColor = new Color(1f, 0.30f, 0.25f, 0.95f);

	private Image _topBarBg;
	private Outline _topBarOutline;
	private Image _bottomBarBg;
	private Outline _bottomBarOutline;
	private Image _bottomCheckInner;

	private void Start()
	{
		FindTextReferences();
		BuildRiftbreakerWaveHUD();
	}

	private void FindTextReferences()
	{
		if (_waveText == null)
		{
			Transform t = transform.Find("Wave_Text");
			if (t != null) _waveText = t.GetComponent<TextMeshProUGUI>();
		}

		if (_countdownText == null)
		{
			// Kh?p ?úng tên "Countdown_Test" trong Hierarchy hi?n t?i c?a b?n
			Transform t = transform.Find("Countdown_Test") ?? transform.Find("Countdown_Text");
			if (t != null) _countdownText = t.GetComponent<TextMeshProUGUI>();
		}
	}

	private void BuildRiftbreakerWaveHUD()
	{
		if (_waveText == null || _countdownText == null)
		{
			Debug.LogWarning("[WaveHUDPanel] Không tìm th?y Wave_Text ho?c Countdown_Test trên HUD_Canvas!");
			return;
		}

		// 1. T?o khung ch?a c? ??nh ? góc trên bên trái (Anchor Top-Left)
		GameObject container = new GameObject("Riftbreaker_WaveHUD", typeof(RectTransform));
		container.transform.SetParent(transform, false);

		RectTransform rootRect = container.GetComponent<RectTransform>();
		rootRect.anchorMin = new Vector2(0f, 1f);
		rootRect.anchorMax = new Vector2(0f, 1f);
		rootRect.pivot = new Vector2(0f, 1f);
		rootRect.anchoredPosition = _topLeftOffset;
		rootRect.sizeDelta = new Vector2(_barWidth, _barHeight * 2f + 8f);

		var vlg = container.AddComponent<VerticalLayoutGroup>();
		vlg.spacing = 6f;
		vlg.childControlWidth = true;
		vlg.childControlHeight = true;
		vlg.childForceExpandWidth = true;
		vlg.childForceExpandHeight = false;

		// 2. D?ng Thanh 1 (Tr?ng thái Wave / Phòng th? c?n c?)
		CreateObjectiveBar(container.transform, "WaveStatus_Bar", _waveText, out _topBarBg, out _topBarOutline, out _);

		// 3. D?ng Thanh 2 (??m ng??c Next Wave / S? l??ng quái t?n công)
		CreateObjectiveBar(container.transform, "WaveTimer_Bar", _countdownText, out _bottomBarBg, out _bottomBarOutline, out _bottomCheckInner);
	}

	private void CreateObjectiveBar(Transform parent, string barName, TextMeshProUGUI targetText,
		out Image bgImg, out Outline outline, out Image checkInner)
	{
		GameObject barObj = new GameObject(barName, typeof(RectTransform), typeof(Image));
		barObj.transform.SetParent(parent, false);

		var layoutElem = barObj.AddComponent<LayoutElement>();
		layoutElem.preferredHeight = _barHeight;

		bgImg = barObj.GetComponent<Image>();
		bgImg.color = _prepBgColor;

		outline = barObj.AddComponent<Outline>();
		outline.effectColor = _prepBorderColor;
		outline.effectDistance = new Vector2(1.3f, -1.3f);

		var hlg = barObj.AddComponent<HorizontalLayoutGroup>();
		hlg.padding = new RectOffset(10, 14, 4, 4);
		hlg.spacing = 10f;
		hlg.childAlignment = TextAnchor.MiddleLeft;
		hlg.childControlWidth = false;
		hlg.childControlHeight = false;
		hlg.childForceExpandWidth = false;
		hlg.childForceExpandHeight = false;

		// Ô vuông m?c tiêu chu?n The Riftbreaker ? ??u dòng
		GameObject boxOuter = new GameObject("ObjectiveBox", typeof(RectTransform), typeof(Image));
		boxOuter.transform.SetParent(barObj.transform, false);
		boxOuter.GetComponent<RectTransform>().sizeDelta = new Vector2(14f, 14f);
		boxOuter.GetComponent<Image>().color = new Color(0.55f, 0.85f, 1f, 0.9f);

		GameObject boxInner = new GameObject("InnerFill", typeof(RectTransform), typeof(Image));
		boxInner.transform.SetParent(boxOuter.transform, false);
		var innerRect = boxInner.GetComponent<RectTransform>();
		innerRect.anchorMin = Vector2.zero;
		innerRect.anchorMax = Vector2.one;
		innerRect.offsetMin = new Vector2(2f, 2f);
		innerRect.offsetMax = new Vector2(-2f, -2f);
		checkInner = boxInner.GetComponent<Image>();
		checkInner.color = new Color(0.03f, 0.10f, 0.18f, 1f);

		// ??a TextMeshProUGUI có s?n vào bên trong thanh bar
		targetText.transform.SetParent(barObj.transform, false);
		targetText.transform.localScale = Vector3.one;
		targetText.alignment = TextAlignmentOptions.MidlineLeft;
		targetText.fontSize = 16.5f;
		targetText.fontStyle = FontStyles.Bold;
		targetText.color = Color.white;
		targetText.richText = true;
		targetText.textWrappingMode = TextWrappingModes.NoWrap;
		targetText.outlineWidth = 0.2f;
		targetText.outlineColor = new Color32(4, 12, 24, 255);

		var textLayout = targetText.GetComponent<LayoutElement>() ?? targetText.gameObject.AddComponent<LayoutElement>();
		textLayout.flexibleWidth = 1f;
		textLayout.preferredHeight = _barHeight - 8f;
	}

	private void Update()
	{
		if (WaveManager.Instance == null || _waveText == null || _countdownText == null) return;

		var wm = WaveManager.Instance;

		if (wm.IsWaveActive)
		{
			// TR?NG THÁI ?ANG GIAO TRANH: Chuy?n sang khung c?nh báo ??
			SetBarTheme(_topBarBg, _topBarOutline, _combatBgColor, _combatBorderColor);
			SetBarTheme(_bottomBarBg, _bottomBarOutline, _combatBgColor, _combatBorderColor);

			if (_bottomCheckInner != null)
				_bottomCheckInner.color = new Color(1f, 0.35f, 0.25f, 1f);

			_waveText.text = $"DEFEND BASE  <color=#FFAE00>WAVE {wm.CurrentWave}</color>";
			_countdownText.text = $"Hostiles remaining: <color=#FF5252><b>{wm.EnemiesAlive}</b></color><color=#B0BEC5>/{wm.TotalEnemiesInWave}</color>";
		}
		else
		{
			// TR?NG THÁI CHU?N B?: Khung xanh kính công ngh? & ??ng h? vàng cam
			SetBarTheme(_topBarBg, _topBarOutline, _prepBgColor, _prepBorderColor);
			SetBarTheme(_bottomBarBg, _bottomBarOutline, _prepBgColor, _prepBorderColor);

			if (_bottomCheckInner != null)
				_bottomCheckInner.color = new Color(0.03f, 0.10f, 0.18f, 1f);

			int nextWaveNum = wm.CurrentWave + 1;
			string statusLabel = wm.CurrentWave == 0 ? "Establish perimeter" : $"Wave {wm.CurrentWave} cleared";
			_waveText.text = $"{statusLabel}  <color=#56CCF2>[WAVE {nextWaveNum}]</color>";

			float remain = Mathf.Max(0f, wm.TimeUntilNextWave);
			int mins = Mathf.FloorToInt(remain / 60f);
			int secs = Mathf.FloorToInt(remain % 60f);
			string timeStr = $"{mins:00}:{secs:00}";

			// Nh?p nháy c?nh báo ?? cam khi còn d??i 5 giây
			if (remain <= 5f)
			{
				bool blink = Mathf.PingPong(Time.time * 4f, 1f) > 0.5f;
				string warnColor = blink ? "#FF453A" : "#FFD166";
				_countdownText.text = $"Incoming attack in: <color={warnColor}><b>{timeStr}</b></color>";
			}
			else
			{
				_countdownText.text = $"Prepare for an incoming attack: <color=#FFAE00><b>{timeStr}</b></color>";
			}
		}
	}

	private void SetBarTheme(Image bg, Outline outline, Color bgColor, Color borderColor)
	{
		if (bg != null) bg.color = bgColor;
		if (outline != null) outline.effectColor = borderColor;
	}
}