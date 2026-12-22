using UnityEngine;

/// <summary>
/// T? ??ng n?i t??ng theo 4 h??ng (B?c, ?ông, Nam, Tây) d?a trên GridManager.
/// H? tr? ?? 5 tr?ng thái: ??ng l?, Th?ng, Góc vuông (L), Ngã ba (T), Ngã t? (+).
/// </summary>
public class WallConnector : MonoBehaviour
{
	[Header("Visual Parts")]
	[SerializeField] private GameObject _centerPillar; // C?t tr? ? tâm ô (luôn b?t ho?c b?t khi giao nhau)
	[SerializeField] private GameObject _armNorth;     // ?o?n n?i h??ng +Z
	[SerializeField] private GameObject _armEast;      // ?o?n n?i h??ng +X
	[SerializeField] private GameObject _armSouth;     // ?o?n n?i h??ng -Z
	[SerializeField] private GameObject _armWest;      // ?o?n n?i h??ng -X

	[Header("Optional: Mesh g?c khi ??ng l?")]
	[SerializeField] private GameObject _standaloneVisual; // N?u mu?n dùng SM_DefenseWall g?c khi ??ng 1 mình

	private PlacedBuildingInfo _info;

	private void Awake()
	{
		_info = GetComponent<PlacedBuildingInfo>();
	}

	private void Start()
	{
		UpdateConnectionAndNeighbors();
	}

	/// <summary>
	/// C?p nh?t hình dáng c?a ô t??ng này và 4 ô t??ng li?n k?.
	/// </summary>
	public void UpdateConnectionAndNeighbors()
	{
		if (_info == null) _info = GetComponent<PlacedBuildingInfo>();
		if (_info == null || GridManager.Instance == null) return;

		UpdateConnection();

		// C?p nh?t l?i 4 ô xung quanh
		NotifyNeighborsAt(_info.GridPosition);
	}

	/// <summary>
	/// Ch? c?p nh?t hình dáng c?a riêng ô t??ng này d?a trên 4 h??ng xung quanh.
	/// </summary>
	public void UpdateConnection()
	{
		if (_info == null) _info = GetComponent<PlacedBuildingInfo>();
		if (_info == null || GridManager.Instance == null) return;

		Vector3Int pos = _info.GridPosition;

		bool hasNorth = HasWallAt(pos + new Vector3Int(0, 0, 1));
		bool hasEast = HasWallAt(pos + new Vector3Int(1, 0, 0));
		bool hasSouth = HasWallAt(pos + new Vector3Int(0, 0, -1));
		bool hasWest = HasWallAt(pos + new Vector3Int(-1, 0, 0));

		int connectionCount = (hasNorth ? 1 : 0) + (hasEast ? 1 : 0) + (hasSouth ? 1 : 0) + (hasWest ? 1 : 0);

		// N?u có g?n _standaloneVisual thì ch? hi?n khi ??ng l? (0 k?t n?i)
		if (_standaloneVisual != null)
		{
			bool isStandalone = connectionCount == 0;
			_standaloneVisual.SetActive(isStandalone);

			if (_centerPillar != null) _centerPillar.SetActive(!isStandalone);
			if (_armNorth != null) _armNorth.SetActive(!isStandalone && hasNorth);
			if (_armEast != null) _armEast.SetActive(!isStandalone && hasEast);
			if (_armSouth != null) _armSouth.SetActive(!isStandalone && hasSouth);
			if (_armWest != null) _armWest.SetActive(!isStandalone && hasWest);
			return;
		}

		// M?c ??nh: luôn b?t tr? tâm, b?t/t?t 4 nhánh t??ng ?ng
		if (_centerPillar != null) _centerPillar.SetActive(true);
		if (_armNorth != null) _armNorth.SetActive(hasNorth);
		if (_armEast != null) _armEast.SetActive(hasEast);
		if (_armSouth != null) _armSouth.SetActive(hasSouth);
		if (_armWest != null) _armWest.SetActive(hasWest);
	}

	public static bool HasWallAt(Vector3Int gridPos)
	{
		if (GridManager.Instance == null) return false;
		GridCell cell = GridManager.Instance.GetCell(gridPos);
		if (cell == null || !cell.IsOccupied || cell.PlacedObject == null) return false;

		return cell.PlacedObject.GetComponent<WallConnector>() != null;
	}

	/// <summary>
	/// G?i hàm này sau khi ??t, xóa, bán ho?c di chuy?n 1 t??ng t?i gridPos.
	/// </summary>
	public static void NotifyNeighborsAt(Vector3Int gridPos)
	{
		Vector3Int[] offsets =
		{
			new Vector3Int(0, 0, 1),
			new Vector3Int(1, 0, 0),
			new Vector3Int(0, 0, -1),
			new Vector3Int(-1, 0, 0)
		};

		foreach (var offset in offsets)
		{
			GridCell cell = GridManager.Instance.GetCell(gridPos + offset);
			if (cell != null && cell.PlacedObject != null &&
				cell.PlacedObject.TryGetComponent<WallConnector>(out var neighborWall))
			{
				neighborWall.UpdateConnection();
			}
		}
	}
}