using UnityEngine;

[RequireComponent(typeof(BuildingLifecycle))]
public class FuelPowerGenerator : MonoBehaviour
{
	[Header("C?u hình tiêu th? nhiên li?u")]
	[SerializeField] private int carboniumPerSecond = 2;
	[SerializeField] private float tickInterval = 1.0f;

	private BuildingLifecycle _lifecycle;
	private float _timer;
	private bool _hasFuel = true;

	public bool HasFuel => _hasFuel;

	private void Awake()
	{
		_lifecycle = GetComponent<BuildingLifecycle>();
	}

	private void Update()
	{
		if (_lifecycle == null || _lifecycle.State != BuildingState.Active)
			return;

		_timer += Time.deltaTime;
		if (_timer >= tickInterval)
		{
			_timer -= tickInterval;
			ConsumeFuelTick();
		}
	}

	private void ConsumeFuelTick()
	{
		// Ki?m tra và tr? 2 Carbonium m?i giây qua ResourceManager
		bool canSpend = ResourceManager.Instance != null &&
						ResourceManager.Instance.HasEnough(ResourceType.Carbonium, carboniumPerSecond);

		if (canSpend)
		{
			ResourceManager.Instance.Add(ResourceType.Carbonium, -carboniumPerSecond);
			SetFuelState(true);
		}
		else
		{
			SetFuelState(false);
		}
	}

	private void SetFuelState(bool newState)
	{
		if (_hasFuel == newState) return;
		_hasFuel = newState;

		// Kích ho?t tính toán l?i l??i ?i?n BFS khi lò phát ?i?n b?t/t?t
		if (PowerGridManager.Instance != null)
		{
			PowerGridManager.Instance.RecalculatePowerGrid();
		}
	}
}