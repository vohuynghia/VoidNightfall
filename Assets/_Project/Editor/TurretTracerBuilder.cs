// ??t trong Assets/_Project/Editor/
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class TurretTracerBuilder
{
	const string Dir = "Assets/_Project/VFX/TurretTracer";
	const string PrefabDir = "Assets/_Project/Prefabs/VFX";
	const string BulletPath = "Assets/_Project/Prefabs/Projectile/TurretBullet_CellAmmo1.prefab";
	const string Shared = "Assets/_Project/VFX/MissileExplosion/";

	[MenuItem("Tools/VoidNightfall/Build Turret Tracer VFX")]
	static void Build()
	{
		var glow = AssetDatabase.LoadAssetAtPath<Texture2D>(Shared + "T_Glow.png");
		var smoke = AssetDatabase.LoadAssetAtPath<Material>(Shared + "M_Smoke.mat");
		if (!glow || !smoke || !File.Exists(BulletPath))
		{
			Debug.LogError("Thi?u T_Glow, M_Smoke ho?c TurretBullet_CellAmmo1, ki?m tra ???ng d?n.");
			return;
		}
		Directory.CreateDirectory(Dir);
		Directory.CreateDirectory(PrefabDir);
		AssetDatabase.Refresh();

		var core = Mat("M_TracerCore", null, new Color(1f, 0.85f, 0.45f), 7f);
		var streak = Mat("M_TracerStreak", glow, new Color(1f, 0.4f, 0.05f), 5f);

		// Trúng ?ích: ch?p, tia l?a, b?i
		var hit = new GameObject("VFX_TracerHit");
		Burst(hit, "Flash", streak, 1, 0.07f, 0, 1.6f);
		Stretch(Burst(hit, "Sparks", core, 12, 0.25f, 10f, 0.1f));
		var dust = Burst(hit, "Dust", smoke, 4, 0.5f, 1.2f, 0.9f);
		var dm = dust.main;
		dm.startColor = new Color(0.2f, 0.15f, 0.12f, 0.6f);
		var hitPrefab = Save(hit);

		// Ch?p ??u nòng
		var muzzle = new GameObject("VFX_TracerMuzzle");
		Burst(muzzle, "Flash", streak, 1, 0.05f, 0, 1.4f);
		Stretch(Burst(muzzle, "Sparks", core, 5, 0.1f, 6f, 0.08f));
		Save(muzzle);

		// Viên ??n
		var bullet = PrefabUtility.LoadPrefabContents(BulletPath);
		bullet.GetComponent<MeshRenderer>().sharedMaterial = core;
		var old = bullet.transform.Find("TracerTrail");
		if (old) Object.DestroyImmediate(old.gameObject);

		var trail = NewSystem(bullet, "TracerTrail", streak);
		var m = trail.main;
		m.loop = true;
		m.startLifetime = 0.08f;
		m.startSpeed = 0;
		m.startSize = 0.4f;
		var e = trail.emission;
		e.rateOverTime = 0;
		e.rateOverDistance = 7;
		Shrink(trail);

		var so = new SerializedObject(bullet.GetComponent<TurretProjectile>());
		so.FindProperty("_impactVfxPrefab").objectReferenceValue = hitPrefab;
		so.FindProperty("_vfxLifeTime").floatValue = 0.7f;
		so.FindProperty("_trailFadeTime").floatValue = 0.3f;
		so.ApplyModifiedPropertiesWithoutUndo();
		PrefabUtility.SaveAsPrefabAsset(bullet, BulletPath);
		PrefabUtility.UnloadPrefabContents(bullet);
		AssetDatabase.SaveAssets();
		Debug.Log("?ã t?o ??n tr?, VFX_TracerHit và VFX_TracerMuzzle.");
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
		m.scalingMode = ParticleSystemScalingMode.Local;
		var s = ps.shape;
		s.enabled = false;
		go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
		return ps;
	}

	static ParticleSystem Burst(GameObject parent, string name, Material mat,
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