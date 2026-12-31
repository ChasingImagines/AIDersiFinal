using System.IO;
using UnityEditor;
using UnityEngine;

// Menü: Last Shift > Modelleri hazırla. Blender'dan gelen her model (Assets/Models/Ad/Ad.fbx) için
// doku ayarlarını yapar, materyalini kurar ve Assets/Prefabs/Models altına prefab'ını yazar.
// Parçaların bağlılığı addan anlaşılır: Calf → Thigh, Shin → Leg; Thigh kökte kalır, gerisi Body'ye bağlanır.
// "Lamp" ile başlayan parçalar ortak Lamp.mat'ı kullanır: renklerini oyun kodu verir.
public static class ModelSetup
{
    const string ModelFolder = "Assets/Models";
    public const string PrefabFolder = "Assets/Prefabs/Models";
    const string LampPath = "Assets/Materials/Lamp.mat";
    const float GlowStrength = 2.5f;
    const float PoolGlow = 0.25f;            // asit havuzu geniş: tam parlarsa üstündeki kabarcık ve duman görünmez
    static readonly string[] OwnPrefab = { "GuardRobot", "LabCreature" };   // bacak dizilimi özel olduğundan prefab'ları Assets/Prefabs'ta elle kurulu

    [MenuItem("Last Shift/Modelleri hazırla")]
    public static void SetupAll()
    {
        Directory.CreateDirectory(PrefabFolder);
        AssetDatabase.Refresh();
        Material lamp = LampMaterial();
        foreach (string folder in AssetDatabase.GetSubFolders(ModelFolder))
        {
            string name = Path.GetFileName(folder);
            TextureSettings(folder, name);
            Material material = ModelMaterial(folder, name);
            if (System.Array.IndexOf(OwnPrefab, name) >= 0) continue;
            MeshSettings(folder, name);
            BuildPrefab(name, material, lamp);
        }
        AssetDatabase.SaveAssets();
    }

    static void TextureSettings(string folder, string name)
    {
        var mask = (TextureImporter)AssetImporter.GetAtPath($"{folder}/{name}_MetalSmooth.png");
        if (mask.sRGBTexture)                       // metalik ve pürüzsüzlük renk değil, sayıdır
        {
            mask.sRGBTexture = false;
            mask.SaveAndReimport();
        }
        var normal = (TextureImporter)AssetImporter.GetAtPath($"{folder}/{name}_Normal.png");
        if (normal != null && normal.textureType != TextureImporterType.NormalMap)
        {
            normal.textureType = TextureImporterType.NormalMap;
            normal.SaveAndReimport();
        }
    }

    static void MeshSettings(string folder, string name)
    {
        var model = (ModelImporter)AssetImporter.GetAtPath($"{folder}/{name}.fbx");
        if (model.preserveHierarchy && model.generateSecondaryUV) return;        // daha önce ayarlanmış
        model.generateSecondaryUV = true;           // pişen ışık için ikinci UV
        model.preserveHierarchy = true;             // tek parçalı modelde de "Body" adı kalsın
        model.importAnimation = model.importCameras = model.importLights = false;
        model.animationType = ModelImporterAnimationType.None;
        model.materialImportMode = ModelImporterMaterialImportMode.None;
        model.SaveAndReimport();
    }

    static Material ModelMaterial(string folder, string name)
    {
        Texture2D Map(string kind) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{name}_{kind}.png");
        Material m = LoadOrCreate($"{folder}/{name}.mat", "Universal Render Pipeline/Lit");
        m.SetTexture("_BaseMap", Map("Color"));
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_MetallicGlossMap", Map("MetalSmooth"));
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetFloat("_Smoothness", 1f);
        m.SetTexture("_BumpMap", Map("Normal"));
        m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_EmissionMap", Map("Glow"));
        m.SetColor("_EmissionColor", Color.white * (name == "LeakPool" ? PoolGlow : GlowStrength));
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;   // None olursa Unity parlamayı kapatır
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material LampMaterial() => LoadOrCreate(LampPath, "Universal Render Pipeline/Unlit");

    static Material LoadOrCreate(string path, string shader)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find(shader));
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void BuildPrefab(string name, Material material, Material lamp)
    {
        string path = $"{PrefabFolder}/{name}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;    // elle eklenen bileşenler korunur
        var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/{name}/{name}.fbx"));
        PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        foreach (Renderer part in root.GetComponentsInChildren<Renderer>())
        {
            part.sharedMaterial = part.name.StartsWith("Lamp") ? lamp : material;
            part.transform.SetParent(ParentOf(part.name, root.transform), true);
        }
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }

    static Transform ParentOf(string part, Transform root)
    {
        if (part == "Body" || part == "LampTail" || part.StartsWith("Thigh")) return root;
        if (part.StartsWith("Calf")) return Find(root, "Thigh" + part.Substring(4));
        if (part.StartsWith("Shin")) return Find(root, "Leg" + part.Substring(4));
        return Find(root, "Body");
    }

    public static Transform Find(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }
}
