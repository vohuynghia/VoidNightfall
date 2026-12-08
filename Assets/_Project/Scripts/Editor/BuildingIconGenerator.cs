#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BuildingIconGenerator
{
    [MenuItem("VoidNightfall/Generate Building Icons")]
    public static void GenerateAllBuildingIcons()
    {
        // ??m b?o th? m?c t?n t?i trong h? th?ng AssetDatabase c?a Unity
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Textures"))
            AssetDatabase.CreateFolder("Assets/_Project", "Textures");
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Textures/BuildingIcons"))
            AssetDatabase.CreateFolder("Assets/_Project/Textures", "BuildingIcons");

        string iconFolder = "Assets/_Project/Textures/BuildingIcons";

        string[] guids = AssetDatabase.FindAssets("t:BuildingData");
        Debug.Log($"[BuildingIconGenerator] Tìm th?y {guids.Length} file BuildingData.");
        if (guids.Length == 0) return;

        // T?o Camera & ?èn t?m th?i ?? ch?p ?nh Isometric n?n trong su?t
        GameObject camObj = new GameObject("Temp_IconCamera");
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.orthographic = true;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        cam.cullingMask = 1 << 31;

        GameObject lightObj = new GameObject("Temp_IconLight");
        Light dirLight = lightObj.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.intensity = 1.65f;
        dirLight.color = new Color(1f, 0.98f, 0.95f);
        lightObj.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

        int resolution = 256;
        RenderTexture rt = new RenderTexture(resolution, resolution, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        var generatedList = new System.Collections.Generic.List<(BuildingData data, string assetPath)>();

        // B??c 1: Ch?p ?nh PNG ra ? c?ng cho toàn b? Prefab
        foreach (string guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            BuildingData data = AssetDatabase.LoadAssetAtPath<BuildingData>(assetPath);
            if (data == null || data.Prefab == null)
            {
                Debug.LogWarning($"[BuildingIconGenerator] B? qua {assetPath} vì ch?a gán Prefab.");
                continue;
            }

            GameObject instance = Object.Instantiate(data.Prefab, Vector3.zero, Quaternion.Euler(0f, -35f, 0f));
            SetLayerRecursively(instance, 31);

            foreach (var mb in instance.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
            foreach (var col in instance.GetComponentsInChildren<Collider>(true)) col.enabled = false;

            Bounds bounds = CalculateBounds(instance);
            float maxExtent = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z);
            if (maxExtent < 0.1f) maxExtent = 1f;

            cam.orthographicSize = maxExtent * 1.28f;
            Vector3 viewDir = Quaternion.Euler(30f, 0f, 0f) * Vector3.back;
            cam.transform.position = bounds.center + viewDir * 25f;
            cam.transform.LookAt(bounds.center);

            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(resolution, resolution, TextureFormat.ARGB32, false);
            tex.ReadPixels(new Rect(0, 0, resolution, resolution), 0, 0);
            tex.Apply();

            string safeName = data.name.Replace(" ", "_");
            string unityAssetPath = $"{iconFolder}/Icon_{safeName}.png";
            string fullDiskPath = Path.Combine(Application.dataPath, "_Project/Textures/BuildingIcons", $"Icon_{safeName}.png");

            File.WriteAllBytes(fullDiskPath, tex.EncodeToPNG());

            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(instance);

            generatedList.Add((data, unityAssetPath));
        }

        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(camObj);
        Object.DestroyImmediate(lightObj);

        // B??c 2: Refresh ?? Unity nh?n di?n toàn b? file PNG m?i t?o
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // B??c 3: Chuy?n sang Sprite n?n trong su?t và gán vào BuildingData
        int count = 0;
        foreach (var item in generatedList)
        {
            TextureImporter importer = AssetImporter.GetAtPath(item.assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(item.assetPath);
            if (sprite != null)
            {
                item.data.Icon = sprite;
                EditorUtility.SetDirty(item.data);
                count++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[BuildingIconGenerator] Hoàn t?t! ?ã ch?p và gán t? ??ng {count}/{generatedList.Count} icon công trình n?n trong su?t.");
    }

    private static void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
            SetLayerRecursively(child.gameObject, layer);
    }

    private static Bounds CalculateBounds(GameObject obj)
    {
        var renderers = obj.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(obj.transform.position, Vector3.one);

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);
        return b;
    }
}
#endif