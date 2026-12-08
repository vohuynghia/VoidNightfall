using System.Collections.Generic;
using UnityEngine;

public class PowerGridManager : MonoBehaviour
{
	public static PowerGridManager Instance { get; private set; }

	private readonly List<EnergyNode> _allNodes = new();
	public List<EnergyNode> AllNodes => _allNodes;
	private readonly List<BuildingLifecycle> _registeredBuildings = new();

	[Header("Energy Storage Settings")]
	[SerializeField] private float _baseEnergyStorage = 500f; // Pin mặc định của MainBase
	[SerializeField] private float _startingStoredEnergy = 250f;

	public int TotalProduction { get; private set; }
	public int TotalConsumption { get; private set; }
	public int NetEnergy => TotalProduction - TotalConsumption;

	public float CurrentStoredEnergy { get; private set; }
	public float MaxEnergyStorage { get; private set; }

	private float _tickTimer;
	private bool _wasPoweredLastTick = true;

	private void Awake()
	{
		if (Instance != null && Instance != this) { Destroy(gameObject); return; }
		Instance = this;
		MaxEnergyStorage = _baseEnergyStorage;
		CurrentStoredEnergy = Mathf.Clamp(_startingStoredEnergy, 0f, MaxEnergyStorage);
	}

	private void Update()
	{
		// Cập nhật nạp/xả Pin mỗi giây (1.0s)
		_tickTimer += Time.deltaTime;
		if (_tickTimer >= 1f)
		{
			_tickTimer -= 1f;
			ProcessEnergyStorageTick();
		}
	}

	private void ProcessEnergyStorageTick()
	{
		if (NetEnergy != 0)
		{
			CurrentStoredEnergy = Mathf.Clamp(CurrentStoredEnergy + NetEnergy, 0f, MaxEnergyStorage);
		}

		// Kiểm tra xem có chuyển trạng thái từ Còn Pin <-> Cạn Pin không
		bool hasPowerNow = (NetEnergy >= 0) || (CurrentStoredEnergy > 0f);
		if (hasPowerNow != _wasPoweredLastTick)
		{
			_wasPoweredLastTick = hasPowerNow;
			RecalculatePowerGrid();
			return;
		}

		PublishEnergyEvent();
	}

	public void RegisterNode(EnergyNode node)
	{
		if (!_allNodes.Contains(node))
		{
			_allNodes.Add(node);
			node.ConnectToNearbyNodes(_allNodes);
			RecalculatePowerGrid();
		}
	}

	public void UnregisterNode(EnergyNode node)
	{
		if (_allNodes.Remove(node))
		{
			node.DisconnectAll();
			RecalculatePowerGrid();
		}
	}

	public void RegisterBuilding(BuildingLifecycle building)
	{
		if (!_registeredBuildings.Contains(building))
		{
			_registeredBuildings.Add(building);
			if (building.TryGetComponent<EnergyNode>(out var node))
				RegisterNode(node);

			RecalculatePowerGrid();
		}
	}

	public void UnregisterBuilding(BuildingLifecycle building)
	{
		if (_registeredBuildings.Remove(building))
		{
			if (building.TryGetComponent<EnergyNode>(out var node))
				UnregisterNode(node);

			RecalculatePowerGrid();
		}
	}

	public void RecalculatePowerGrid()
	{
		TotalProduction = 0;
		TotalConsumption = 0;
		MaxEnergyStorage = _baseEnergyStorage;

		List<EnergyNode> powerSources = new();

		foreach (var b in _registeredBuildings)
		{
			if (b == null || b.State != BuildingState.Active) continue;
			var data = b.GetComponent<PlacedBuildingInfo>()?.Data;
			if (data == null) continue;

			if (data.EnergyProduction > 0)
			{
				// Nếu công trình dùng nhiên liệu (CarboniumPowerGen) và đã hết nhiên liệu -> không phát điện
				bool isProducing = !b.TryGetComponent<FuelPowerGenerator>(out var fuelGen) || fuelGen.HasFuel;
				if (isProducing)
				{
					TotalProduction += data.EnergyProduction;
					if (b.TryGetComponent<EnergyNode>(out var node))
						powerSources.Add(node);
				}
			}

			if (data.EnergyUpkeep > 0)
				TotalConsumption += data.EnergyUpkeep;

			// Cộng dồn dung lượng Pin nếu công trình là trạm lưu trữ điện
			// (Mở comment dòng dưới sau khi thêm biến EnergyStorageCapacity vào BuildingData)
			if (data.EnergyStorageCapacity > 0) MaxEnergyStorage += data.EnergyStorageCapacity;
		}

		CurrentStoredEnergy = Mathf.Clamp(CurrentStoredEnergy, 0f, MaxEnergyStorage);

		// Lan truyền BFS
		HashSet<EnergyNode> energizedNodes = new();
		Queue<EnergyNode> queue = new Queue<EnergyNode>(powerSources);
		foreach (var src in powerSources) energizedNodes.Add(src);

		while (queue.Count > 0)
		{
			var curr = queue.Dequeue();
			foreach (var neighbor in curr.ConnectedNeighbors)
			{
				if (neighbor != null && !energizedNodes.Contains(neighbor))
				{
					energizedNodes.Add(neighbor);
					queue.Enqueue(neighbor);
				}
			}
		}

		// Đủ điện nếu sản xuất >= tiêu thụ HOẶC trong Pin vẫn còn điện dự trữ
		bool hasGlobalPower = (NetEnergy >= 0) || (CurrentStoredEnergy > 0f);
		_wasPoweredLastTick = hasGlobalPower;

		foreach (var b in _registeredBuildings)
		{
			if (b == null || b.State != BuildingState.Active) continue;
			var data = b.GetComponent<PlacedBuildingInfo>()?.Data;
			if (data == null) continue;

			if (data.EnergyUpkeep <= 0)
			{
				b.SetPowered(true);
				continue;
			}

			bool inCoverage = IsBuildingPowered(b, energizedNodes);
			b.SetPowered(hasGlobalPower && inCoverage);
		}

		PublishEnergyEvent();
	}

	private void PublishEnergyEvent()
	{
		EventBus.Publish(new EnergyGridChangedEvent
		{
			Production = TotalProduction,
			Consumption = TotalConsumption,
			Net = NetEnergy,
			CurrentStorage = CurrentStoredEnergy,
			MaxStorage = MaxEnergyStorage
		});
	}

	private bool IsBuildingPowered(BuildingLifecycle building, HashSet<EnergyNode> energizedNodes)
	{
		// 1. Ưu tiên kiểm tra trực tiếp: nếu chính công trình này có EnergyNode và đã được BFS nạp điện
		if (building.TryGetComponent<EnergyNode>(out var selfNode) && energizedNodes.Contains(selfNode))
			return true;

		// 2. Dự phòng cho công trình chưa gắn EnergyNode: kiểm tra khoảng cách phẳng (X, Z) tới các Node có điện
		Vector3 bPosXZ = new Vector3(building.transform.position.x, 0f, building.transform.position.z);
		foreach (var node in energizedNodes)
		{
			if (node == null) continue;
			Vector3 nPosXZ = new Vector3(node.transform.position.x, 0f, node.transform.position.z);
			if (Vector3.Distance(nPosXZ, bPosXZ) <= node.ConnectionRange)
				return true;
		}
		return false;
	}
}

public struct EnergyGridChangedEvent
{
	public int Production;
	public int Consumption;
	public int Net;
	public float CurrentStorage;
	public float MaxStorage;
}