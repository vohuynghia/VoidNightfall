using UnityEngine;

/// <summary>
/// C?a t? ??ng cho h? th?ng t??ng mô-?un:
/// - T? m? m??t khi Player ?i vào vùng c?m bi?n và t? ?óng khi Player r?i ?i.
/// - T?t Collider ch?n khi m? ?? Player ?i qua, b?t l?i khi ?óng ?? ch?n quái.
/// </summary>
public class WallGate : MonoBehaviour
{
	[Header("Door Panels (Cánh c?a tr??t)")]
	[SerializeField] private Transform _doorPanelLeft;
	[SerializeField] private Transform _doorPanelRight;
	[SerializeField] private Vector3 _leftOpenOffset = new Vector3(-0.7f, 0f, 0f);
	[SerializeField] private Vector3 _rightOpenOffset = new Vector3(0.7f, 0f, 0f);
	[SerializeField] private float _slideSpeed = 6f;

	[Header("Collision")]
	[SerializeField] private Collider _blockingCollider; // BoxCollider ??c ch?n quái khi c?a ?óng
	[SerializeField] private string _playerTag = "Player";

	[Header("Auto Close Delay")]
	[SerializeField] private float _closeDelay = 0.25f;

	private Vector3 _leftClosedPos;
	private Vector3 _rightClosedPos;
	private int _playersInRange;
	private bool _isOpen;
	private float _closeTimer;

	private void Awake()
	{
		if (_doorPanelLeft != null) _leftClosedPos = _doorPanelLeft.localPosition;
		if (_doorPanelRight != null) _rightClosedPos = _doorPanelRight.localPosition;

		SetBlocking(true);
	}

	private void Update()
	{
		if (_playersInRange > 0)
		{
			_isOpen = true;
			_closeTimer = _closeDelay;
		}
		else if (_isOpen)
		{
			_closeTimer -= Time.deltaTime;
			if (_closeTimer <= 0f)
				_isOpen = false;
		}

		// B?t/t?t collider ch?n quái & cho Player ?i qua
		SetBlocking(!_isOpen);

		// Tr??t 2 cánh c?a m??t
		if (_doorPanelLeft != null)
		{
			Vector3 targetL = _isOpen ? _leftClosedPos + _leftOpenOffset : _leftClosedPos;
			_doorPanelLeft.localPosition = Vector3.Lerp(_doorPanelLeft.localPosition, targetL, _slideSpeed * Time.deltaTime);
		}

		if (_doorPanelRight != null)
		{
			Vector3 targetR = _isOpen ? _rightClosedPos + _rightOpenOffset : _rightClosedPos;
			_doorPanelRight.localPosition = Vector3.Lerp(_doorPanelRight.localPosition, targetR, _slideSpeed * Time.deltaTime);
		}
	}

	private void SetBlocking(bool shouldBlock)
	{
		if (_blockingCollider != null && _blockingCollider.enabled != shouldBlock)
			_blockingCollider.enabled = shouldBlock;
	}

	private void OnTriggerEnter(Collider other)
	{
		if (!other.CompareTag(_playerTag)) return;
		_playersInRange++;
	}

	private void OnTriggerExit(Collider other)
	{
		if (!other.CompareTag(_playerTag)) return;
		_playersInRange = Mathf.Max(0, _playersInRange - 1);
	}
}