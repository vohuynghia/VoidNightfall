using System.Collections.Generic;
using UnityEngine;

public enum BuildingCategory
{
    MainBase,
    Energy,
	Defense,
	Resource,
    Repair
}

[CreateAssetMenu(fileName = "BuildingData", menuName = "VoidNightfall/Building Data")]
public class BuildingData : ScriptableObject
{
    [Header("Info")]
    public string BuildingName;
    public string Description;
    public Sprite Icon;
    public BuildingCategory Category;

    [Header("Size")]
    public int Width = 1;
    public int Height = 1;

    [Header("Cost")]
    public int CarboniumCost;
    public int MetalCost;
    public int EnergyCost;

    [Header("Requirements")]
    public string Requirement = "None";

    [Header("Stats")]
    public float Health = 100f;
    public float BuildTime = 5f;
    public float Damage;
    public float FireRate;
    public float Range;
    public int EnergyUpkeep;

    [Header("Prefab")]
    public GameObject Prefab;

	[Header("Energy & Power Grid")]
	[Tooltip("Lượng điện công trình này tạo ra mỗi giây (ví dụ: Nhà chính, Máy phát điện)")]
	[SerializeField] private int _energyProduction = 0;

	[Tooltip("Bán kính truyền tải/phủ sóng điện của công trình này (0 nếu không phát điện/không phải cột điện)")]
	[SerializeField] private float _powerRadius = 0f;

	[Header("Resource Mining")]
	[Tooltip("Tích chọn nếu công trình này bắt buộc phải đặt trên vỉa quặng (Carbonium Miner, Metal Miner)")]
	public bool RequiresDeposit = false;

	[Tooltip("Loại tài nguyên mà máy này chuyên khai thác")]
	public ResourceType TargetResourceType = ResourceType.Carbonium;

	[Tooltip("Sản lượng khai thác mỗi giây (hiển thị trên RiftResourceHUD)")]
	public int MiningRatePerSecond = 15;

	public int EnergyStorageCapacity;

	[Header("Resource Storage")]
	[Tooltip("Lượng sức chứa tối đa cộng thêm cho kho Carbonium (vd: +1000)")]
	public int CarboniumStorageCapacity;

	[Tooltip("Lượng sức chứa tối đa cộng thêm cho kho Metal (vd: +1000)")]
	public int MetalStorageCapacity;

	// Public properties để truy xuất
	public int EnergyProduction => _energyProduction;
	public float PowerRadius => _powerRadius;

	public Dictionary<ResourceType, int> GetCosts()
    {
        var costs = new Dictionary<ResourceType, int>();
        if (CarboniumCost > 0) costs[ResourceType.Carbonium] = CarboniumCost;
        if (MetalCost > 0) costs[ResourceType.Metal] = MetalCost;
        if (EnergyCost > 0) costs[ResourceType.Energy] = EnergyCost;
        return costs;
    }
}