// ??t trong Assets/_Project/Editor/
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class MissileExplosionBuilder
{
	const string Dir = "Assets/_Project/VFX/MissileExplosion";
	const string PrefabDir = "Assets/_Project/Prefabs/VFX";

	[MenuItem("Tools/VoidNightfall/Build Missile Explosion VFX")]
	static void Build()
	{
		Directory.CreateDirectory(Dir);
		Directory.CreateDirectory(PrefabDir);
		AssetDatabase.Refresh();

		var glow = Tex("T_Glow", (x, y, d) => Mathf.Pow(Mathf.Clamp01(1 - d), 2));
		var puff = Tex("T_Puff", (x, y, d) =>
			Mathf.Clamp01((1 - d) * 2f) * Mathf.Clamp01(Mathf.PerlinNoise(x * 3 + 7, y * 3 + 3) * 1.6f - 0.15f));
		var ring = Tex("T_Ring", (x, y, d) => Mathf.Exp(-Mathf.Pow((d - 0.82f) / 0.07f, 2)));

		var mFlash = Mat("M_Flash", glow, new Color(1f, 0.85f, 0.55f), 6f, true);
		var mFire = Mat("M_Fire", puff, Color.white, 3f, true);
		var mSpark = Mat("M_Spark", glow, new Color(1f, 0.6f, 0.2f), 8f, true);
		var mSmoke = Mat("M_Smoke", puff, Color.white, 1f, false);
		var mRing = Mat("M_Shockwave", ring, new Color(1f, 0.75f, 0.45f), 2f, true);

		var mDebris = new Material(Shader.Find("Universal Render Pipeline/Lit"));
		mDebris.SetColor("_BaseColor", new Color(0.09f, 0.07f, 0.06f));
		AssetDatabase.CreateAsset(mDebris, Dir + "/M_Debris.mat");

		var root = new GameObject("VFX_MissleExplosion");

		// 1. Ch?p sáng
		var flash = Layer(root, "Flash", mFlash, 1, 0.08f, 0.12f, 0, 0, 7, 9);
		Fade(flash, Color.white, Color.white, 1f);

		// 2. C?u l?a
		var fire = Layer(root, "Fireball", mFire, 22, 0.3f, 0.6f, 3, 9, 1.8f, 3.5f);
		Sphere(fire, 0.5f);
		Drag(fire, 0.15f);
		Grow(fire, 0.5f, 1.3f);
		Fade(fire, new Color(1f, 0.9f, 0.5f), new Color(0.6f, 0.08f, 0.02f), 1f);
		Spin(fire);

		// 3. Khói
		var smoke = Layer(root, "Smoke", mSmoke, 18, 1.2f, 2.2f, 1, 5, 2f, 3.8f, 0.05f);
		Sphere(smoke, 0.8f);
		Drag(smoke, 0.1f);
		Grow(smoke, 0.6f, 1.6f);
		Fade(smoke, new Color(0.25f, 0.18f, 0.13f), new Color(0.12f, 0.11f, 0.11f), 0.75f);
		Spin(smoke);
		var sm = smoke.main; sm.gravityModifier = -0.08f;
		smoke.GetComponent<ParticleSystemRenderer>().sortingFudge = 10; // v? sau l?a

		// 4. Tia l?a
		var spark = Layer(root, "Sparks", mSpark, 50, 0.3f, 0.8f, 12, 28, 0.1f, 0.22f);
		Hemisphere(spark, 0.3f);
		Drag(spark, 0.08f);
		Fade(spark, Color.white, new Color(1f, 0.3f, 0.05f), 1f);
		var sp = spark.main; sp.gravityModifier = 1.2f;
		var sr = spark.GetComponent<ParticleSystemRenderer>();
		sr.renderMode = ParticleSystemRenderMode.Stretch;
		sr.lengthScale = 2f;
		sr.velocityScale = 0.06f;

		// 5. M?nh v?
		var debris = Layer(root, "Debris", mDebris, 20, 0.8f, 1.5f, 6, 14, 0.12f, 0.35f);
		Hemisphere(debris, 0.4f);
		var db = debris.main;
		db.gravityModifier = 2.5f;
		db.startRotation3D = true;
		db.startRotationX = new ParticleSystem.MinMaxCurve(0, 6.28f);
		db.startRotationY = new ParticleSystem.MinMaxCurve(0, 6.28f);
		db.startRotationZ = new ParticleSystem.MinMaxCurve(0, 6.28f);
		var dr = debris.GetComponent<ParticleSystemRenderer>();
		dr.renderMode = ParticleSystemRenderMode.Mesh;
		dr.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
		dr.alignment = ParticleSystemRenderSpace.World;

		// 6. Sóng xung kích
		var wave = Layer(root, "Shockwave", mRing, 1, 0.3f, 0.3f, 0, 0, 12, 12);
		Grow(wave, 0.1f, 1f);
		Fade(wave, Color.white, Color.white, 0.8f);
		Flat(wave, 0.15f);

		// 7. V?t cháy trên ??t
		var scorch = Layer(root, "Scorch", mSmoke, 1, 5f, 5f, 0, 0, 4.5f, 5.5f);
		Fade(scorch, new Color(0.03f, 0.02f, 0.02f), new Color(0.03f, 0.02f, 0.02f), 0.85f, 0.7f);
		Flat(scorch, 0.05f);
		scorch.GetComponent<ParticleSystemRenderer>().sortingFudge = 20;

		// 8. Ánh sáng
		var lightGo = new GameObject("Light");
		lightGo.transform.SetParent(root.transform, false);
		lightGo.transform.localPosition = Vector3.up * 1.5f;
		var light = lightGo.AddComponent<Light>();
		light.type = LightType.Point;
		light.color = new Color(1f, 0.55f, 0.2f);
		light.range = 16;
		light.intensity = 60;

		var fx = root.AddComponent<ExplosionVFX>();
		fx.flashLight = light;
		fx.scorch = scorch.transform;

		PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/VFX_MissleExplosion.prefab");
		Object.DestroyImmediate(root);
		AssetDatabase.SaveAssets();
		Debug.Log("?ã t?o " + PrefabDir + "/VFX_MissleExplosion.prefab");
	}

	static ParticleSystem Layer(GameObject root, string name, Material mat, int count,
		float lifeMin, float lifeMax, float speedMin, float speedMax,
		float sizeMin, float sizeMax, float delay = 0)
	{
		var go = new GameObject(name);
		go.transform.SetParent(root.transform, false);
		var ps = go.AddComponent<ParticleSystem>();
		ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

		var m = ps.main;
		m.duration = 1;
		m.loop = false;
		m.startDelay = delay;
		m.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
		m.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
		m.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
		m.simulationSpace = ParticleSystemSimulationSpace.World;
		m.scalingMode = ParticleSystemScalingMode.Hierarchy;

		var e = ps.emission;
		e.rateOverTime = 0;
		e.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });

		var s = ps.shape;
		s.enabled = false;

		var r = go.GetComponent<ParticleSystemRenderer>();
		r.sharedMaterial = mat;
		r.maxParticleSize = 3;
		return ps;
	}

	static void Sphere(ParticleSystem ps, float radius)
	{
		var s = ps.shape;
		s.enabled = true;
		s.shapeType = ParticleSystemShapeType.Sphere;
		s.radius = radius;
	}

	static void Hemisphere(ParticleSystem ps, float radius)
	{
		var s = ps.shape;
		s.enabled = true;
		s.shapeType = ParticleSystemShapeType.Hemisphere;
		s.radius = radius;
		s.rotation = new Vector3(-90, 0, 0); // b?n lên trên
	}

	static void Flat(ParticleSystem ps, float height)
	{
		ps.transform.localPosition = Vector3.up * height;
		ps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
	}

	static void Drag(ParticleSystem ps, float dampen)
	{
		var l = ps.limitVelocityOverLifetime;
		l.enabled = true;
		l.limit = 1f;
		l.dampen = dampen;
	}

	static void Grow(ParticleSystem ps, float from, float to)
	{
		var s = ps.sizeOverLifetime;
		s.enabled = true;
		var curve = new AnimationCurve(
			new Keyframe(0, from, 0, (to - from) * 3),
			new Keyframe(1, to, 0, 0));
		float max = Mathf.Max(1, to);
		var keys = curve.keys;
		for (int i = 0; i < keys.Length; i++)
		{
			keys[i].value /= max;
			keys[i].inTangent /= max;
			keys[i].outTangent /= max;
		}
		s.size = new ParticleSystem.MinMaxCurve(max, new AnimationCurve(keys));
	}

	static void Spin(ParticleSystem ps)
	{
		var m = ps.main;
		m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
		var r = ps.rotationOverLifetime;
		r.enabled = true;
		r.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
	}

	static void Fade(ParticleSystem ps, Color from, Color to, float alpha, float holdUntil = 0.35f)
	{
		var g = new Gradient();
		g.SetKeys(
			new[] { new GradientColorKey(from, 0), new GradientColorKey(to, 0.7f) },
			new[] { new GradientAlphaKey(alpha, 0), new GradientAlphaKey(alpha, holdUntil), new GradientAlphaKey(0, 1) });
		var c = ps.colorOverLifetime;
		c.enabled = true;
		c.color = g;
	}

	static Material Mat(string name, Texture2D tex, Color color, float intensity, bool additive)
	{
		var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
		m.SetTexture("_BaseMap", tex);
		m.SetColor("_BaseColor", new Color(color.r * intensity, color.g * intensity, color.b * intensity, 1));
		var dst = additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha;
		m.SetFloat("_Surface", 1);
		m.SetFloat("_Blend", additive ? 2 : 0);
		m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
		m.SetFloat("_DstBlend", (float)dst);
		m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
		m.SetFloat("_DstBlendAlpha", (float)dst);
		m.SetFloat("_ZWrite", 0);
		m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
		m.SetOverrideTag("RenderType", "Transparent");
		m.renderQueue = (int)RenderQueue.Transparent;
		AssetDatabase.CreateAsset(m, Dir + "/" + name + ".mat");
		return m;
	}

	static Texture2D Tex(string name, System.Func<float, float, float, float> alpha)
	{
		const int n = 128;
		var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
		for (int py = 0; py < n; py++)
			for (int px = 0; px < n; px++)
			{
				float x = px / (n - 1f), y = py / (n - 1f);
				float d = Vector2.Distance(new Vector2(x, y), Vector2.one * 0.5f) * 2;
				float a = d >= 1 ? 0 : Mathf.Clamp01(alpha(x, y, d));
				t.SetPixel(px, py, new Color(1, 1, 1, a));
			}
		string path = Dir + "/" + name + ".png";
		File.WriteAllBytes(path, t.EncodeToPNG());
		Object.DestroyImmediate(t);
		AssetDatabase.ImportAsset(path);
		var imp = (TextureImporter)AssetImporter.GetAtPath(path);
		imp.alphaIsTransparency = true;
		imp.wrapMode = TextureWrapMode.Clamp;
		imp.SaveAndReimport();
		return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
	}
}