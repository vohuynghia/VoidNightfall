using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Đại diện cho một điểm nút trong mạng lưới điện (Cột điện, Máy phát, Nhà chính, Công trình tiêu thụ).
/// Tự động tìm kiếm các Node lân cận, truyền điện BFS và sinh ống cáp 3D nổi khối sát mặt đất.
/// </summary>
public class EnergyNode : MonoBehaviour
{
	[Header("Node Settings")]
	[Tooltip("Bán kính truyền tải/kết nối điện (Cột điện: 8-10m, Công trình thường: 3.5-4.5m)")]
	[SerializeField] private float _connectionRange = 8f;

	[Tooltip("Độ cao ống cáp 3D tính từ mặt đất (khớp lõi của SM_EnergyNode dẹt ~0.22m)")]
	[SerializeField] private float _cableHeightOffset = 0.22f;

	[Header("3D Cable Visual")]
	[Tooltip("Prefab ống cáp 3D chuẩn dài 1m theo trục Z (để trống hệ thống sẽ tự tạo ống 3D mặc định)")]
	[SerializeField] private GameObject _cablePrefab;
	[SerializeField] private Material _cableOuterMaterial;
	[SerializeField] private Material _cableCoreMaterial;
	[SerializeField] private float _cableThickness = 0.14f;

	public float ConnectionRange => _connectionRange;
	public List<EnergyNode> ConnectedNeighbors { get; private set; } = new();

	private readonly Dictionary<EnergyNode, GameObject> _cableVisuals = new();
	private BuildingLifecycle _lifecycle;
	private PlacedBuildingInfo _buildingInfo;

	private void Awake()
	{
		_lifecycle = GetComponent<BuildingLifecycle>();
		_buildingInfo = GetComponent<PlacedBuildingInfo>();
	}

	private void Start()
	{
		if (_lifecycle == null)
		{
			RegisterToGrid();
		}
	}

	public void RegisterToGrid()
	{
		if (PowerGridManager.Instance != null)
		{
			PowerGridManager.Instance.RegisterNode(this);
		}
	} 
	public void RefreshConnections()
	{
		if (PowerGridManager.Instance != null)
		{
			PowerGridManager.Instance.RegisterNode(this);
			ConnectToNearbyNodes(PowerGridManager.Instance.AllNodes);
		}
	} 
	private void OnDisable()
	{
		DisconnectAll();
		if (PowerGridManager.Instance != null)
		{
			PowerGridManager.Instance.UnregisterNode(this);
		}
	}

	/// <summary>
	/// Tìm kiếm và nối mạng điện tới các công trình/node lân cận trong tầm
	/// </summary>
	public void ConnectToNearbyNodes(List<EnergyNode> allNodes)
	{
		foreach (var other in allNodes)
		{
			if (other == null || other == this) continue;

			if (_lifecycle != null && _lifecycle.State != BuildingState.Active) continue;
			if (other._lifecycle != null && other._lifecycle.State != BuildingState.Active) continue;

			// Chỉ cần 1 trong 2 công trình phủ sóng tới công trình kia là có thể kết nối
			float maxDist = Mathf.Max(this._connectionRange, other.ConnectionRange);
			float dist = Vector3.Distance(
				new Vector3(transform.position.x, 0f, transform.position.z),
				new Vector3(other.transform.position.x, 0f, other.transform.position.z)
			);

			if (dist <= maxDist)
			{
				ConnectWith(other);
			}
		}
	}

	private void ConnectWith(EnergyNode other)
	{
		if (!ConnectedNeighbors.Contains(other))
		{
			ConnectedNeighbors.Add(other);
			if (!other.ConnectedNeighbors.Contains(this))
				other.ConnectedNeighbors.Add(this);

			// Nếu hai công trình đặt sát cạnh/góc nhau trên lưới -> truyền điện ngầm, không sinh ống cáp
			if (IsAdjacentOnGrid(other)) return;

			// Chỉ node có InstanceID nhỏ hơn mới sinh ống cáp để tránh trùng lặp 2 chiều
			if (GetInstanceID() < other.GetInstanceID())
			{
				Create3DCableTo(other);
			}
		}
	}

	/// <summary>
	/// Kiểm tra hai công trình có đang đặt sát nhau (không có ô lưới trống ở giữa) hay không
	/// </summary>
	private bool IsAdjacentOnGrid(EnergyNode other)
	{
		if (_buildingInfo == null || _buildingInfo.Data == null ||
			other._buildingInfo == null || other._buildingInfo.Data == null)
		{
			return false;
		}

		int xA = _buildingInfo.GridPosition.x;
		int zA = _buildingInfo.GridPosition.z;
		int wA = _buildingInfo.Data.Width;
		int hA = _buildingInfo.Data.Height;

		int xB = other._buildingInfo.GridPosition.x;
		int zB = other._buildingInfo.GridPosition.z;
		int wB = other._buildingInfo.Data.Width;
		int hB = other._buildingInfo.Data.Height;

		// Tính khoảng cách theo số ô lưới giữa hai hình chữ nhật chiếm dụng
		int gapX = Mathf.Max(0, Mathf.Max(xA - (xB + wB - 1), xB - (xA + wA - 1)));
		int gapZ = Mathf.Max(0, Mathf.Max(zA - (zB + hB - 1), zB - (zA + hA - 1)));

		// gap <= 1 nghĩa là 2 công trình nằm chạm cạnh hoặc chạm góc trực tiếp với nhau
		return gapX <= 1 && gapZ <= 1;
	}

	private void Create3DCableTo(EnergyNode target)
	{
		if (_cableVisuals.ContainsKey(target)) return;

		Vector3 startPos = new Vector3(transform.position.x, transform.position.y + _cableHeightOffset, transform.position.z);
		Vector3 endPos = new Vector3(target.transform.position.x, target.transform.position.y + target._cableHeightOffset, target.transform.position.z);

		Vector3 dir = endPos - startPos;
		float distance = dir.magnitude;
		if (distance <= 0.05f) return;

		Vector3 midPoint = (startPos + endPos) * 0.5f;
		Quaternion lookRot = Quaternion.LookRotation(dir.normalized, Vector3.up);

		GameObject cableRoot;
		if (_cablePrefab != null)
		{
			cableRoot = Instantiate(_cablePrefab, midPoint, lookRot, transform);
			cableRoot.transform.localScale = new Vector3(1f, 1f, distance);
		}
		else
		{
			cableRoot = BuildProcedural3DCable(midPoint, lookRot, distance);
		}

		cableRoot.name = $"Cable3D_{gameObject.name}_To_{target.gameObject.name}";
		_cableVisuals[target] = cableRoot;
	}

	/// <summary>
	/// Tự dựng ống cáp 3D gồm lớp vỏ kim loại chịu lực và lõi dẫn điện phát sáng Cyan chạy dọc ở giữa
	/// </summary>
	private GameObject BuildProcedural3DCable(Vector3 position, Quaternion rotation, float length)
	{
		GameObject root = new GameObject();
		root.transform.SetParent(transform);
		root.transform.position = position;
		root.transform.rotation = rotation;

		// 1. Vỏ ống kim loại dẹt sát mặt đất
		GameObject outerShell = GameObject.CreatePrimitive(PrimitiveType.Cube);
		outerShell.name = "Cable_MetalShell";
		outerShell.transform.SetParent(root.transform, false);
		outerShell.transform.localScale = new Vector3(_cableThickness, _cableThickness * 0.55f, length);
		Destroy(outerShell.GetComponent<Collider>()); // Tránh cản đường đạn hoặc Raycast xây dựng

		var outerRenderer = outerShell.GetComponent<MeshRenderer>();
		if (_cableOuterMaterial != null)
		{
			outerRenderer.sharedMaterial = _cableOuterMaterial;
		}
		else
		{
			outerRenderer.material.color = new Color(0.22f, 0.25f, 0.28f, 1f);
		}

		// 2. Lõi năng lượng phát sáng Cyan nổi nhẹ ở mặt trên ống cáp
		GameObject glowCore = GameObject.CreatePrimitive(PrimitiveType.Cube);
		glowCore.name = "Cable_CyanCore";
		glowCore.transform.SetParent(root.transform, false);
		glowCore.transform.localPosition = new Vector3(0f, _cableThickness * 0.22f, 0f);
		glowCore.transform.localScale = new Vector3(_cableThickness * 0.42f, _cableThickness * 0.35f, length);
		Destroy(glowCore.GetComponent<Collider>());

		var coreRenderer = glowCore.GetComponent<MeshRenderer>();
		if (_cableCoreMaterial != null)
		{
			coreRenderer.sharedMaterial = _cableCoreMaterial;
		}
		else
		{
			coreRenderer.material.color = new Color(0.05f, 0.85f, 1f, 1f);
		}

		return root;
	}

	public void DisconnectAll()
	{
		foreach (var neighbor in ConnectedNeighbors)
		{
			if (neighbor != null)
			{
				neighbor.ConnectedNeighbors.Remove(this);
				neighbor.RemoveCableTo(this);
			}
		}
		ConnectedNeighbors.Clear();
		ClearAllCables();
	}

	public void RemoveCableTo(EnergyNode target)
	{
		if (_cableVisuals.TryGetValue(target, out var cable))
		{
			if (cable != null) Destroy(cable);
			_cableVisuals.Remove(target);
		}
	}

	private void ClearAllCables()
	{
		foreach (var pair in _cableVisuals)
		{
			if (pair.Value != null) Destroy(pair.Value);
		}
		_cableVisuals.Clear();
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.cyan;
		Gizmos.DrawWireSphere(transform.position, _connectionRange);
	}
}