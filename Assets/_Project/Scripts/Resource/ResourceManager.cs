using System.Collections.Generic;
using UnityEngine;

public class ResourceManager : MonoBehaviour
{
	public static ResourceManager Instance { get; private set; }

	[Header("Starting Resources")]
	[SerializeField] private int _startingCarbonium = 200;
	[SerializeField] private int _startingMetal = 100;
	[SerializeField] private int _defaultMaxStorage = 800;

	private readonly Dictionary<ResourceType, int> _resources = new();
	private readonly Dictionary<ResourceType, int> _maxStorage = new();
	private readonly Dictionary<ResourceType, int> _productionRate = new();
	private readonly Dictionary<ResourceType, int> _consumptionRate = new();

	private float _resourceTickTimer;

	private void Awake()
	{
		if (Instance != null && Instance != this) { Destroy(gameObject); return; }
		Instance = this;
	}

	private void Start()
	{
		// Khởi tạo toàn bộ loại tài nguyên trong Enum ResourceType
		foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
		{
			if (type == ResourceType.Energy) continue; // Energy do PowerGridManager quản lý
			_resources[type] = 0;
			_maxStorage[type] = _defaultMaxStorage;
			_productionRate[type] = 0;
			_consumptionRate[type] = 0;
		}

		_resources[ResourceType.Carbonium] = _startingCarbonium;
		_resources[ResourceType.Metal] = _startingMetal;

		foreach (var kvp in _resources)
			PublishChange(kvp.Key, 0);
	}

	private void Update()
	{
		// Cộng/trừ tài nguyên tự động mỗi giây dựa trên các mỏ khai thác / nhà máy đang hoạt động
		_resourceTickTimer += Time.deltaTime;
		if (_resourceTickTimer >= 1f)
		{
			_resourceTickTimer -= 1f;
			ProcessResourceTick();
		}
	}

	private void ProcessResourceTick()
	{
		foreach (var type in new List<ResourceType>(_resources.Keys))
		{
			int net = GetProduction(type) - GetConsumption(type);
			if (net > 0) Add(type, net);
			else if (net < 0) Spend(type, -net);
			else PublishChange(type, 0);
		}
	}

	public int Get(ResourceType type) => _resources.TryGetValue(type, out int val) ? val : 0;
	public int GetMaxStorage(ResourceType type) => _maxStorage.TryGetValue(type, out int val) ? val : _defaultMaxStorage;
	public int GetProduction(ResourceType type) => _productionRate.TryGetValue(type, out int val) ? val : 0;
	public int GetConsumption(ResourceType type) => _consumptionRate.TryGetValue(type, out int val) ? val : 0;

	// Gọi hàm này khi xây/phá hủy mỏ khai thác hoặc kho chứa
	public void ModifyRates(ResourceType type, int prodDelta, int consDelta, int storageDelta = 0)
	{
		if (type == ResourceType.Energy) return;
		_productionRate[type] = Mathf.Max(0, GetProduction(type) + prodDelta);
		_consumptionRate[type] = Mathf.Max(0, GetConsumption(type) + consDelta);
		_maxStorage[type] = Mathf.Max(100, GetMaxStorage(type) + storageDelta);
		_resources[type] = Mathf.Clamp(Get(type), 0, _maxStorage[type]);
		PublishChange(type, 0);
	}

	public void Add(ResourceType type, int amount)
	{
		if (amount <= 0) return;
		int max = GetMaxStorage(type);
		_resources[type] = Mathf.Clamp(Get(type) + amount, 0, max);
		PublishChange(type, amount);
	}

	public bool Spend(ResourceType type, int amount)
	{
		if (!HasEnough(type, amount)) return false;
		_resources[type] -= amount;
		PublishChange(type, -amount);
		return true;
	}

	public bool HasEnough(ResourceType type, int amount) => Get(type) >= amount;

	public bool SpendMultiple(Dictionary<ResourceType, int> costs)
	{
		foreach (var cost in costs)
			if (!HasEnough(cost.Key, cost.Value)) return false;
		foreach (var cost in costs)
			Spend(cost.Key, cost.Value);
		return true;
	}

	private void PublishChange(ResourceType type, int delta)
	{
		EventBus.Publish(new ResourceChangedEvent
		{
			ResourceType = type.ToString(),
			NewAmount = Get(type),
			MaxStorage = GetMaxStorage(type),
			Production = GetProduction(type),
			Consumption = GetConsumption(type),
			Delta = delta
		});
	}
}