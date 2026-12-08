using System.Collections.Generic;
using UnityEngine;

public class PlacementGridVisualizer : MonoBehaviour
{
	[Header("Grid Range Around Cursor")]
	[SerializeField] private int _gridRadius = 5; // Bán kính 5 -> hi?n th? l??i 11x11 ô quanh chu?t
	[SerializeField] private Color _gridLineColor = new Color(0.55f, 0.85f, 1f, 0.35f);

	[Header("Footprint Tile Colors")]
	[SerializeField] private Color _validTileColor = new Color(0.2f, 0.95f, 0.35f, 0.45f);
	[SerializeField] private Color _invalidTileColor = new Color(1f, 0.2f, 0.2f, 0.55f);

	private readonly List<LineRenderer> _linePool = new();
	private readonly List<MeshRenderer> _tilePool = new();
	private Material _lineMat;
	private Material _tileMat;
	private Mesh _quadMesh;

	private void Awake()
	{
		// T?o Material URP Unlit trong su?t b?ng code ?? không b? l?i h?ng
		Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
		if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");

		_lineMat = new Material(unlitShader);
		SetupTransparentMaterial(_lineMat, _gridLineColor);

		_tileMat = new Material(unlitShader);
		SetupTransparentMaterial(_tileMat, _validTileColor);

		_quadMesh = CreateFlatQuadMesh();
	}

	private void SetupTransparentMaterial(Material mat, Color color)
	{
		mat.SetFloat("_Surface", 1f); // Transparent trong URP
		mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
		mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
		mat.SetInt("_ZWrite", 0);
		mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
		mat.renderQueue = 3000;
		if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
		mat.color = color;
	}

	private Mesh CreateFlatQuadMesh()
	{
		Mesh m = new Mesh();
		m.vertices = new[]
		{
			new Vector3(0.03f, 0.03f, 0.03f),
			new Vector3(0.97f, 0.03f, 0.03f),
			new Vector3(0.97f, 0.03f, 0.97f),
			new Vector3(0.03f, 0.03f, 0.97f)
		};
		m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
		m.RecalculateNormals();
		return m;
	}

	public void Hide()
	{
		foreach (var l in _linePool) if (l != null) l.gameObject.SetActive(false);
		foreach (var t in _tilePool) if (t != null) t.gameObject.SetActive(false);
	}

	public void UpdateVisual(Vector3Int originGridPos, BuildingData data, bool depositAndResourceValid, int effectiveWidth = -1, int effectiveHeight = -1)
	{
		if (GridManager.Instance == null || data == null) { Hide(); return; }

		int width = effectiveWidth > 0 ? effectiveWidth : data.Width;
		int height = effectiveHeight > 0 ? effectiveHeight : data.Height;

		float cellSize = GridManager.Instance.CellSize;
		int lineIdx = 0;

		// 1. V? các ???ng k? l??i xung quanh con tr? chu?t
		int minX = originGridPos.x - _gridRadius;
		int maxX = originGridPos.x + width + _gridRadius;
		int minZ = originGridPos.z - _gridRadius;
		int maxZ = originGridPos.z + height + _gridRadius;

		for (int x = minX; x <= maxX; x++)
		{
			Vector3 start = new Vector3(x * cellSize, 0.04f, minZ * cellSize);
			Vector3 end = new Vector3(x * cellSize, 0.04f, maxZ * cellSize);
			SetLine(lineIdx++, start, end);
		}

		for (int z = minZ; z <= maxZ; z++)
		{
			Vector3 start = new Vector3(minX * cellSize, 0.04f, z * cellSize);
			Vector3 end = new Vector3(maxX * cellSize, 0.04f, z * cellSize);
			SetLine(lineIdx++, start, end);
		}

		for (int i = lineIdx; i < _linePool.Count; i++)
			_linePool[i].gameObject.SetActive(false);

		// 2. Tô màu t?ng ô trong ph?m vi Width x Height sau khi xoay c?a công trình
		int tileIdx = 0;
		for (int x = 0; x < width; x++)
		{
			for (int z = 0; z < height; z++)
			{
				Vector3Int checkPos = new Vector3Int(originGridPos.x + x, 0, originGridPos.z + z);
				bool cellFree = GridManager.Instance.CanPlace(checkPos);
				bool tileValid = cellFree && depositAndResourceValid;

				Vector3 worldCorner = GridManager.Instance.GridToWorld(checkPos);
				SetTile(tileIdx++, worldCorner, cellSize, tileValid ? _validTileColor : _invalidTileColor);
			}
		}

		for (int i = tileIdx; i < _tilePool.Count; i++)
			_tilePool[i].gameObject.SetActive(false);
	}

	private void SetLine(int index, Vector3 start, Vector3 end)
	{
		while (_linePool.Count <= index)
		{
			GameObject go = new GameObject($"GridLine_{_linePool.Count}");
			go.transform.SetParent(transform);
			var lr = go.AddComponent<LineRenderer>();
			lr.material = _lineMat;
			lr.startWidth = 0.04f;
			lr.endWidth = 0.04f;
			lr.positionCount = 2;
			lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			lr.receiveShadows = false;
			_linePool.Add(lr);
		}

		var line = _linePool[index];
		line.gameObject.SetActive(true);
		line.SetPosition(0, start);
		line.SetPosition(1, end);
	}

	private void SetTile(int index, Vector3 worldPos, float cellSize, Color color)
	{
		while (_tilePool.Count <= index)
		{
			GameObject go = new GameObject($"FootprintTile_{_tilePool.Count}");
			go.transform.SetParent(transform);
			var mf = go.AddComponent<MeshFilter>();
			mf.sharedMesh = _quadMesh;
			var mr = go.AddComponent<MeshRenderer>();
			mr.material = new Material(_tileMat);
			mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			mr.receiveShadows = false;
			_tilePool.Add(mr);
		}

		var tile = _tilePool[index];
		tile.gameObject.SetActive(true);
		tile.transform.position = worldPos;
		tile.transform.localScale = new Vector3(cellSize, 1f, cellSize);
		if (tile.material.HasProperty("_BaseColor")) tile.material.SetColor("_BaseColor", color);
		tile.material.color = color;
	}
}