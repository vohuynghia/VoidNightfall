// ??t trong Assets/_Project/Editor/
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class PlasmaShotBuilder
{
	const string Dir = "Assets/_Project/VFX/PlasmaShot";
	const string PrefabDir = "Assets/_Project/Prefabs/VFX";
	const string BulletPath = "Assets/_Project/Prefabs/Projectile/Projectile_Player.prefab";
	const string GlowPath = "Assets/_Project/VFX/MissileExplosion/T_Glow.png";

	[MenuItem("Tools/VoidNightfall/Build Plasma Shot VFX")]
	static void Build()
	{
		var glow = AssetDatabase.LoadAssetAtPath<Texture2D>(GlowPath);
		if (!glow || !File.Exists(BulletPath))
		{
			Debug.LogError("Không tìm th?y T_Glow ho?c Projectile_Player, ki?m tra l?i ???ng d?n.");
			return;
		}
		Directory.CreateDirectory(Dir);
		Directory.CreateDirectory(PrefabDir);
		AssetDatabase.Refresh();

		var core = Mat("M_PlasmaCore", null, new Color(0.45f, 0.9f, 1f), 6f);
		var blue = Mat("M_PlasmaGlow", glow, new Color(0.1f, 0.55f, 1f), 4f);
		var orange = Mat("M_PlasmaSpark", glow, new Color(1f, 0.45f, 0.1f), 6f);

		// Hi?u ?ng trúng ??n
		var hit = new GameObject("VFX_PlasmaHit");
		Particles(hit, "Flash", blue, 1, 0.1f, 0, 2.2f);
		Particles(hit, "Core", orange, 6, 0.18f, 2f, 0.8f);
		var sparks = Particles(hit, "Sparks", orange, 16, 0.3f, 9f, 0.14f);
		Stretch(sparks);
		var hitPrefab = Save(hit);

		// Ch?p ??u nòng
		var muzzle = new GameObject("VFX_MuzzleFlash");
		Particles(muzzle, "Flash", blue, 1, 0.06f, 0, 1.3f);
		var ms = Particles(muzzle, "Sparks", orange, 4, 0.12f, 5f, 0.1f);
		Stretch(ms);
		Save(muzzle);

		// Viên ??n
		var bullet = PrefabUtility.LoadPrefabContents(BulletPath);
		bullet.GetComponent<MeshRenderer>().sharedMaterial = core;
		var old = bullet.transform.Find("PlasmaTrail");
		if (old) Object.DestroyImmediate(old.gameObject);

		var trail = NewSystem(bullet, "PlasmaTrail", blue);
		var m = trail.main;
		m.loop = true;
		m.startLifetime = 0.12f;
		m.startSpeed = 0;
		m.startSize = 0.45f;
		var e = trail.emission;
		e.rateOverTime = 0;
		e.rateOverDistance = 8;
		Shrink(trail);

		var so = new SerializedObject(bullet.GetComponent<Projectile>());
		so.FindProperty("_impactVfxPrefab").objectReferenceValue = hitPrefab;
		so.FindProperty("_vfxLifeTime").floatValue = 0.6f;
		so.ApplyModifiedPropertiesWithoutUndo();
		PrefabUtility.SaveAsPrefabAsset(bullet, BulletPath);
		PrefabUtility.UnloadPrefabContents(bullet);

		AssetDatabase.SaveAssets();
		Debug.Log("?ã t?o ??n plasma, VFX_PlasmaHit và VFX_MuzzleFlash.");
	}

	static GameObject Save(GameObject go)
	{
		var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/" + go.name + ".prefab");
		Object.DestroyImmediate(go);
		return prefab;
	}

	static ParticleSystem NewSystem(GameObject parent, string name, Material mat)
	{
		var go = new GameObject(name);
		go.transform.SetParent(parent.transform, false);
		var ps = go.AddComponent<ParticleSystem>();
		ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
		var m = ps.main;
		m.duration = 1;
		m.loop = false;
		m.simulationSpace = ParticleSystemSimulationSpace.World;
		m.scalingMode = ParticleSystemScalingMode.Local; // không b? scale d?t c?a viên ??n
		var s = ps.shape;
		s.enabled = false;
		go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
		return ps;
	}

	static ParticleSystem Particles(GameObject parent, string name, Material mat,
		int count, float life, float speed, float size)
	{
		var ps = NewSystem(parent, name, mat);
		var m = ps.main;
		m.startLifetime = life;
		m.startSpeed = speed;
		m.startSize = size;
		var e = ps.emission;
		e.rateOverTime = 0;
		e.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
		if (speed > 0)
		{
			var s = ps.shape;
			s.enabled = true;
			s.shapeType = ParticleSystemShapeType.Sphere;
			s.radius = 0.1f;
		}
		Shrink(ps);
		return ps;
	}

	static void Shrink(ParticleSystem ps)
	{
		var s = ps.sizeOverLifetime;
		s.enabled = true;
		s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
	}

	static void Stretch(ParticleSystem ps)
	{
		var r = ps.GetComponent<ParticleSystemRenderer>();
		r.renderMode = ParticleSystemRenderMode.Stretch;
		r.lengthScale = 2;
		r.velocityScale = 0.08f;
	}

	static Material Mat(string name, Texture2D tex, Color c, float intensity)
	{
		var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
		if (tex) m.SetTexture("_BaseMap", tex);
		m.SetColor("_BaseColor", new Color(c.r * intensity, c.g * intensity, c.b * intensity, 1));
		m.SetFloat("_Surface", 1);
		m.SetFloat("_Blend", 2);
		m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
		m.SetFloat("_DstBlend", (float)BlendMode.One);
		m.SetFloat("_ZWrite", 0);
		m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
		m.SetOverrideTag("RenderType", "Transparent");
		m.renderQueue = (int)RenderQueue.Transparent;
		AssetDatabase.CreateAsset(m, Dir + "/" + name + ".mat");
		return m;
	}
}