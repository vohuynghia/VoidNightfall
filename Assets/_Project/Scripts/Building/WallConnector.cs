using UnityEngine;

/// <summary>
/// T? ??ng n?i t??ng mô-?un theo 4 h??ng (B?c, ?ông, Nam, Tây) d?a trên GridManager.
/// Ch? s? d?ng b? t??ng mô-?un m?i (CenterPillar + 4 nhánh).
/// </summary>
public class WallConnector : MonoBehaviour
{
	[Header("Visual Parts (Modular Wall)")]
	[SerializeField] private GameObject _centerPillar;
	[SerializeField] private GameObject _armNorth; // +Z (World)
	[SerializeField] private GameObject _armEast;  // +X (World)
	[SerializeField] private GameObject _armSouth; // -Z (World)
	[SerializeField] private GameObject _armWest;  // -X (World)

	[Header("Fix h??ng t? Blender sang Unity")]
	[SerializeField] private bool _flipNorthSouth = false; // Tích n?u B?c/Nam b? ng??c
	[SerializeField] private bool _flipEastWest = false;   // Tích n?u ?ông/Tây b? ng??c
	[SerializeField] private bool _lockWorldRotation = true; // Gi? t??ng luôn th?ng theo tr?c l??i

	private PlacedBuildingInfo _info;

	private void Awake()
	{
		_info = GetComponent<PlacedBuildingInfo>();
		if (_lockWorldRotation)
		{
			transform.rotation = Quaternion.identity;
		}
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

		if (_lockWorldRotation)
		{
			transform.rotation = Quaternion.identity;
		}

		UpdateConnection();
		NotifyNeighborsAt(_info.GridPosition);
	}

	/// <summary>
	/// Ch? c?p nh?t hình dáng c?a riêng ô t??ng này d?a trên 4 ô xung quanh trong GridManager.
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

		if (_flipNorthSouth)
		{
			bool temp = hasNorth;
			hasNorth = hasSouth;
			hasSouth = temp;
		}

		if (_flipEastWest)
		{
			bool temp = hasEast;
			hasEast = hasWest;
			hasWest = temp;
		}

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

	public static void NotifyNeighborsAt(Vector3Int gridPos)
	{
		if (GridManager.Instance == null) return;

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