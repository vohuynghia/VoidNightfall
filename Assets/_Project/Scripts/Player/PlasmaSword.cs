// ??t trong Assets/_Project/Scripts/Player/, g?n vào object Player
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)] // ch?y sau PlayerCombat (?ã xoay thân trên)
public class PlasmaSword : MonoBehaviour
{
	[Header("X??ng tay ph?i")]
	[SerializeField] private Transform _upperArm;   // UpperArm_R
	[SerializeField] private Transform _lowerArm;   // LowerArm_R
	[SerializeField] private Transform _hand;       // MediumMechStrikerHandRight (1)

	[Header("Material")]
	[SerializeField] private Material _bladeMaterial; // M_PlasmaCore
	[SerializeField] private Material _arcMaterial;   // M_PlasmaGlow

	[Header("Thông s?")]
	[SerializeField] private float _duration = 0.3f;
	[SerializeField] private float _arcAngle = 120f;
	[SerializeField] private float _bladeLength = 1.4f;
	[SerializeField] private float _bladeWidth = 0.2f;
	[SerializeField] private float _arcInner = 0.8f;
	[SerializeField] private float _arcOuter = 2.2f;

	const int Segments = 24;
	Transform _blade;
	MeshRenderer _arcRenderer;
	Mesh _arcMesh;
	Vector3 _aim;
	float _time = -1f;
	Quaternion _savedUpper, _savedLower;
	bool _posed;

	void Start()
	{
		// L??i ki?m: hai m?t ph?ng b?t chéo, m?i nh?n
		float w = _bladeWidth / 2, l = _bladeLength;
		var mesh = new Mesh();
		mesh.vertices = new[] {
			new Vector3(-w, 0, 0), new Vector3(w, 0, 0), new Vector3(w * 0.7f, 0, l * 0.8f),
			new Vector3(0, 0, l), new Vector3(-w * 0.7f, 0, l * 0.8f),
			new Vector3(0, -w, 0), new Vector3(0, w, 0), new Vector3(0, w * 0.7f, l * 0.8f),
			new Vector3(0, 0, l), new Vector3(0, -w * 0.7f, l * 0.8f) };
		var tris = new List<int>();
		foreach (int b in new[] { 0, 5 })
			for (int i = 1; i < 4; i++)
				tris.AddRange(new[] { b, b + i, b + i + 1, b, b + i + 1, b + i }); // hai m?t
		mesh.triangles = tris.ToArray();
		var colors = new Color[10];
		for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
		mesh.colors = colors;
		mesh.uv = Center(10);
		_blade = Create("PlasmaBlade", mesh, _bladeMaterial).transform;

		_arcMesh = new Mesh();
		_arcRenderer = Create("SlashArc", _arcMesh, _arcMaterial);
		Show(false);
	}

	public void Play(Vector3 aimDirection)
	{
		aimDirection.y = 0;
		_aim = aimDirection.sqrMagnitude > 0.001f ? aimDirection.normalized : transform.forward;
		_time = 0;
	}

	// Tr? tay v? góc c? tr??c khi Animator ch?y
	void Update()
	{
		if (!_posed) return;
		_upperArm.localRotation = _savedUpper;
		_lowerArm.localRotation = _savedLower;
		_posed = false;
	}

	void LateUpdate()
	{
		if (_time < 0) return;
		_time += Time.deltaTime;
		float t = _time / _duration;
		if (t >= 1) { _time = -1; Show(false); return; }

		// 0-25% gi? tay sang ph?i, 25-65% chém, 75-100% thu tay
		float weight = t < 0.25f ? Mathf.SmoothStep(0, 1, t / 0.25f)
					 : t > 0.75f ? (1 - t) / 0.25f : 1;
		float swing = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.25f, 0.65f, t));

		float armYaw = Mathf.Lerp(90f, -45f, swing);  // ph?i -> trái
		float lift = Mathf.Lerp(50f, -15f, swing);    // cao -> th?p
		Vector3 side = Vector3.Cross(Vector3.up, _aim);
		Vector3 armDir = Quaternion.AngleAxis(armYaw, Vector3.up)
					   * Quaternion.AngleAxis(-lift, side) * _aim;

		_savedUpper = _upperArm.localRotation;
		_savedLower = _lowerArm.localRotation;
		_posed = true;

		Point(_upperArm, _lowerArm, armDir, weight);
		Point(_lowerArm, _hand, armDir, weight);

		Show(true);
		_blade.SetPositionAndRotation(_hand.position, Quaternion.LookRotation(armDir));
		_blade.localScale = Vector3.one * Mathf.Clamp01(weight * 1.5f);

		float half = _arcAngle / 2;
		BuildArc(half, Mathf.Lerp(half, -half, swing), t);
	}

	// Xoay x??ng sao cho ?o?n t? nó t?i x??ng con h??ng theo dir
	static void Point(Transform bone, Transform child, Vector3 dir, float weight)
	{
		Quaternion delta = Quaternion.FromToRotation(child.position - bone.position, dir);
		bone.rotation = Quaternion.Slerp(Quaternion.identity, delta, weight) * bone.rotation;
	}

	void BuildArc(float startYaw, float endYaw, float t)
	{
		var v = new Vector3[(Segments + 1) * 2];
		var c = new Color[v.Length];
		var tris = new List<int>();
		Vector3 center = new Vector3(transform.position.x, _hand.position.y, transform.position.z);
		float fade = 1 - Mathf.InverseLerp(0.65f, 1f, t);

		for (int i = 0; i <= Segments; i++)
		{
			float k = i / (float)Segments;
			Vector3 d = Quaternion.AngleAxis(Mathf.Lerp(startYaw, endYaw, k), Vector3.up) * _aim;
			v[i * 2] = center + d * _arcInner;
			v[i * 2 + 1] = center + d * _arcOuter;
			c[i * 2] = new Color(1, 1, 1, 0);
			c[i * 2 + 1] = new Color(1, 1, 1, k * k * fade);
			if (i == Segments) break;
			int a = i * 2;
			tris.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2,
								  a, a + 2, a + 1, a + 1, a + 2, a + 3 });
		}
		_arcMesh.Clear();
		_arcMesh.vertices = v;
		_arcMesh.colors = c;
		_arcMesh.uv = Center(v.Length);
		_arcMesh.triangles = tris.ToArray();
		_arcMesh.RecalculateBounds();
	}

	static Vector2[] Center(int n)
	{
		var uv = new Vector2[n];
		for (int i = 0; i < n; i++) uv[i] = new Vector2(0.5f, 0.5f); // tâm texture glow
		return uv;
	}

	static MeshRenderer Create(string name, Mesh mesh, Material mat)
	{
		var go = new GameObject(name);
		go.AddComponent<MeshFilter>().sharedMesh = mesh;
		var r = go.AddComponent<MeshRenderer>();
		r.sharedMaterial = mat;
		return r;
	}

	void Show(bool on)
	{
		_blade.gameObject.SetActive(on);
		_arcRenderer.enabled = on;
	}
}