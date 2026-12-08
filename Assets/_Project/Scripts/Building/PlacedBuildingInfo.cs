using UnityEngine;

/// <summary>
/// Gắn lên mỗi công trình khi đặt xuống — lưu lại BuildingData gốc,
/// vị trí grid và góc xoay (theo bội số 90 độ) để Move/Sell xử lý chính xác.
/// </summary>
public class PlacedBuildingInfo : MonoBehaviour
{
	[SerializeField] private BuildingData _data;
	[SerializeField] private Vector3Int _gridPosition;
	[SerializeField] private int _rotationSteps; // 0 = 0°, 1 = 90°, 2 = 180°, 3 = 270°

	public BuildingData Data => _data;
	public Vector3Int GridPosition => _gridPosition;
	public int RotationSteps => _rotationSteps;

	public int EffectiveWidth => (_data == null) ? 1 : ((_rotationSteps % 2 == 0) ? _data.Width : _data.Height);
	public int EffectiveHeight => (_data == null) ? 1 : ((_rotationSteps % 2 == 0) ? _data.Height : _data.Width);

	public void Init(BuildingData data, Vector3Int gridPosition, int rotationSteps = 0)
	{
		_data = data;
		_gridPosition = gridPosition;
		_rotationSteps = ((rotationSteps % 4) + 4) % 4;
	}
}