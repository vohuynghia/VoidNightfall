using UnityEngine;

public class ResourceCollector : MonoBehaviour
{
	[Header("Deposit Detection")]
	[SerializeField] private float _depositSearchRadius = 3.5f;

	private PlacedBuildingInfo _info;
	private Collider _col;
	private ResourceDeposit _boundDeposit;
	private float _tickTimer;
	private bool _isRegisteredToHUD;

	private void Awake()
	{
		_info = GetComponent<PlacedBuildingInfo>();
		_col = GetComponentInChildren<Collider>();
	}

	private void OnEnable()
	{
		if (_info == null || _info.Data == null) return;

		// Tìm và khóa vỉa quặng bên dưới tâm công trình (ưu tiên tâm Collider cho nhà 2x2)
		if (_boundDeposit == null && _info.Data.RequiresDeposit)
		{
			Vector3 searchCenter = _col != null ? _col.bounds.center : transform.position;
			_boundDeposit = ResourceDeposit.FindDepositAt(searchCenter, _depositSearchRadius, _info.Data.TargetResourceType, false);
			if (_boundDeposit != null)
				_boundDeposit.IsOccupiedByMiner = true;
		}

		// Nếu máy yêu cầu vỉa quặng nhưng không tìm thấy hoặc vỉa đã cạn -> tắt ngay, không cộng HUD
		if (_info.Data.RequiresDeposit && (_boundDeposit == null || _boundDeposit.IsDepleted))
		{
			enabled = false;
			return;
		}

		// Báo cho ResourceManager cộng tốc độ sản xuất lên HUD (+15/s)
		if (!_isRegisteredToHUD && ResourceManager.Instance != null)
		{
			ResourceManager.Instance.ModifyRates(_info.Data.TargetResourceType, _info.Data.MiningRatePerSecond, 0);
			_isRegisteredToHUD = true;
		}
	}

	private void OnDisable()
	{
		// Khi mất điện, cạn quặng hoặc bị phá hủy -> trừ tốc độ sản xuất trên HUD
		if (_isRegisteredToHUD && _info != null && _info.Data != null && ResourceManager.Instance != null)
		{
			ResourceManager.Instance.ModifyRates(_info.Data.TargetResourceType, -_info.Data.MiningRatePerSecond, 0);
			_isRegisteredToHUD = false;
		}
	}

	private void OnDestroy()
	{
		if (_boundDeposit != null)
			_boundDeposit.IsOccupiedByMiner = false;
	}

	private void Update()
	{
		if (_info == null || _info.Data == null) return;

		if (_info.Data.RequiresDeposit && (_boundDeposit == null || _boundDeposit.IsDepleted))
		{
			enabled = false;
			return;
		}

		_tickTimer += Time.deltaTime;
		if (_tickTimer >= 1f)
		{
			_tickTimer -= 1f;
			int rate = _info.Data.MiningRatePerSecond;

			if (_boundDeposit != null)
			{
				int actual = _boundDeposit.Extract(rate);

				// Bù trừ phần chênh lệch nếu vỉa quặng cạn giữa chừng ở giây cuối cùng
				if (actual < rate && ResourceManager.Instance != null)
				{
					int overAdded = rate - actual;
					ResourceManager.Instance.Add(_info.Data.TargetResourceType, -overAdded);
				}

				if (_boundDeposit.IsDepleted)
				{
					enabled = false;
				}
			}
		}
	}
}