using System.IO;
using UnityEditor;
using UnityEngine;

// Menü: Last Shift > Efektleri hazırla. Parçacık efektlerinin prefab'larını kurar.
// Oyun sırasında kodla oynatılanlar Resources/Effects'e, odalarda sürekli çalışanlar Prefabs/Effects'e yazılır.
// Var olan prefab'a dokunmaz: Inspector'da yapılan ayar korunur. Baştan kurmak için prefab silinir.
public static class EffectSetup
{
    public const string AmbientFolder = "Assets/Prefabs/Effects";
    const string OneShotFolder = "Assets/Resources/Effects";
    const string DotPath = "Assets/Materials/SoftDot.png";
    const int DotSize = 64;                 // piksel

    static Material add, smoke;             // parlayan ve duman gibi örten parçacık materyali

    [MenuItem("Last Shift/Efektleri hazırla")]
    public static void SetupAll()
    {
        Directory.CreateDirectory(AmbientFolder);
        Directory.CreateDirectory(OneShotFolder);
        AssetDatabase.Refresh();
        Texture2D dot = SoftDot();
        add = ParticleMaterial("Assets/Materials/ParticleGlow.mat", dot, true);
        smoke = ParticleMaterial("Assets/Materials/ParticleSmoke.mat", dot, false);
        BulletMaterial();

        // Sürekli: ad, renk, ömür, boy, hız, saniyedeki sayı, yerçekimi
        Ambient("Dust", add, new Color(1f, 0.9f, 0.7f, 0.16f), 7f, 0.045f, 0.12f, 30f, 0f, new Vector3(26f, 5f, 18f));
        Ambient("Mist", smoke, new Color(0.45f, 0.7f, 0.72f, 0.07f), 12f, 6f, 0.25f, 2.2f, 0f, new Vector3(24f, 0.3f, 24f));
        Ambient("Spores", add, new Color(0.35f, 1f, 0.8f, 0.9f), 5f, 0.08f, 0.35f, 7f, -0.01f, new Vector3(4f, 1f, 4f));
        Ambient("CrystalMotes", add, new Color(0.75f, 0.4f, 1f, 0.9f), 4f, 0.08f, 0.4f, 7f, -0.02f, new Vector3(2f, 0.6f, 2f));
        Ambient("ToxicFumes", smoke, new Color(0.7f, 1f, 0.45f, 0.32f), 4.5f, 2.4f, 0.4f, 11f, -0.025f, new Vector3(9f, 0.2f, 5f));
        Ambient("CoreMotes", add, new Color(0.3f, 0.95f, 1f, 1f), 1.8f, 0.10f, 0.9f, 22f, -0.05f, new Vector3(1f, 0.8f, 1f));
        Swirl("HealMotes", new Color(0.05f, 0.28f, 1f, 1f), 1.4f, 0.24f, 1.4f, 45f, 0.85f, 3f);
        Jet("Steam", smoke, new Color(0.8f, 0.9f, 0.92f, 0.16f), 1.8f, 0.9f, 1.6f, 14f, -0.05f, 14f);
        Jet("PanelSparks", add, new Color(1f, 0.65f, 0.2f, 1f), 0.6f, 0.07f, 4f, 40f, 1.2f, 45f);

        // Asit: ad, ömür, boy, hız, saniyedeki sayı, yerçekimi, çıktığı alan, yön, ömür boyunca boy
        Vector3 pool = new Vector3(8.5f, 4.5f, 0.05f), up = new Vector3(-90f, 0f, 0f);
        Liquid("AcidBubbles", 1.8f, 0.42f, 0.03f, 24f, 0f, pool, up, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.9f, 1f), new Keyframe(1f, 0f)));   // kabarır, patlar
        Liquid("AcidDrops", 0.8f, 0.12f, 4f, 22f, 1f, pool, up, AnimationCurve.Constant(0f, 1f, 1f));
        Liquid("AcidPour", 0.55f, 0.17f, 2.8f, 90f, 1f, Vector3.one * 0.12f, new Vector3(-20f, 90f, 0f), AnimationCurve.Constant(0f, 1f, 1f));

        // Tek seferlik: ad, renk, ömür, boy, hız, toplam sayı, yerçekimi, saçılma açısı, ışık
        Burst("MuzzleFlash", add, new Color(1f, 0.55f, 0.2f, 1f), 0.09f, 0.5f, 3f, 8, 0f, 18f, 30f);
        Burst("Impact", add, new Color(1f, 0.6f, 0.25f, 1f), 0.35f, 0.08f, 5f, 18, 1.5f, 55f, 12f);
        Burst("PressDust", smoke, new Color(0.7f, 0.66f, 0.58f, 0.30f), 1.3f, 1.6f, 4.5f, 40, 0f, 85f, 0f);
        AssetDatabase.SaveAssets();
    }

    static void Ambient(string name, Material m, Color color, float life, float size, float speed, float rate, float gravity, Vector3 box)
    {
        if (!Create(AmbientFolder, name, m, color, life, size, speed, gravity, out ParticleSystem p)) return;
        var emission = p.emission; emission.rateOverTime = rate;
        var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box;
        var main = p.main; main.prewarm = true; main.startSpeed = 0f;
        var noise = p.noise; noise.enabled = true; noise.strength = speed; noise.frequency = 0.25f;      // havada süzülme
        Save(p, AmbientFolder, name);
    }

    static void Jet(string name, Material m, Color color, float life, float size, float speed, float rate, float gravity, float angle)
    {
        if (!Create(AmbientFolder, name, m, color, life, size, speed, gravity, out ParticleSystem p)) return;
        var emission = p.emission; emission.rateOverTime = rate;
        Cone(p, angle);
        Save(p, AmbientFolder, name);
    }

    // Karakterin çevresinde dönerek yükselen parçacıklar: radius çemberin yarıçapı (m), turn dönme hızı (radyan/sn)
    static void Swirl(string name, Color color, float life, float size, float rise, float rate, float radius, float turn)
    {
        if (!Create(AmbientFolder, name, add, color, life, size, 0f, 0f, out ParticleSystem p)) return;
        var emission = p.emission; emission.rateOverTime = rate;
        var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = radius; shape.radiusThickness = 0.1f;
        shape.rotation = new Vector3(90f, 0f, 0f);                              // çember yere yatık
        var main = p.main; main.simulationSpace = ParticleSystemSimulationSpace.Local; main.playOnAwake = false;
        var motion = p.velocityOverLifetime; motion.enabled = true; motion.y = rise; motion.orbitalY = turn;
        Save(p, AmbientFolder, name);
    }

    // Sıvı damlaları: yumuşak nokta yerine küçük küreler, ışığı ve gölgeyi alır
    static void Liquid(string name, float life, float size, float speed, float rate, float gravity, Vector3 box, Vector3 direction, AnimationCurve scale)
    {
        if (!Create(AmbientFolder, name, AcidMaterial(), Color.white, life, size, speed, gravity, out ParticleSystem p)) return;
        var emission = p.emission; emission.rateOverTime = rate;
        var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box; shape.rotation = direction;
        shape.randomDirectionAmount = 0.1f;
        var main = p.main; main.prewarm = true;
        var grow = p.sizeOverLifetime; grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1f, scale);
        var view = p.GetComponent<ParticleSystemRenderer>();
        view.renderMode = ParticleSystemRenderMode.Mesh;
        view.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        Save(p, AmbientFolder, name);
    }

    static void Burst(string name, Material m, Color color, float life, float size, float speed, int count, float gravity, float angle, float light)
    {
        if (!Create(OneShotFolder, name, m, color, life, size, speed, gravity, out ParticleSystem p)) return;
        var main = p.main; main.loop = false; main.duration = life; main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = p.emission; emission.rateOverTime = 0f; emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
        Cone(p, angle);
        if (light > 0f) AddFlash(p, color, light);
        Save(p, OneShotFolder, name);
    }

    static bool Create(string folder, string name, Material m, Color color, float life, float size, float speed, float gravity, out ParticleSystem p)
    {
        p = null;
        if (File.Exists($"{folder}/{name}.prefab")) return false;
        p = new GameObject(name).AddComponent<ParticleSystem>();
        p.Stop();
        var main = p.main;
        main.startColor = color;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var fade = p.colorOverLifetime; fade.enabled = true; fade.color = FadeInOut();
        if (m == smoke) { var grow = p.sizeOverLifetime; grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.3f)); }
        var view = p.GetComponent<ParticleSystemRenderer>();
        view.sharedMaterial = m;
        view.maxParticleSize = 2f;
        view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return true;
    }

    static void Cone(ParticleSystem p, float angle)
    {
        var shape = p.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = angle;
        shape.radius = 0.05f;
    }

    static Gradient FadeInOut()
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    // Işık parçacık bitince prefab'la birlikte silinir
    static void AddFlash(ParticleSystem p, Color color, float intensity)
    {
        var l = new GameObject("Isik").AddComponent<Light>();
        l.transform.SetParent(p.transform, false);
        l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = 6f;
    }

    static void Save(ParticleSystem p, string folder, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(p.gameObject, $"{folder}/{name}.prefab");
        Object.DestroyImmediate(p.gameObject);
    }

    static Material ParticleMaterial(string path, Texture2D dot, bool glow)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.SetTexture("_BaseMap", dot);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", glow ? 2f : 0f);                                   // 2: toplamalı, 0: saydam
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)(glow ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetColor("_BaseColor", glow ? Color.white * 2.5f : Color.white);      // 1'in üstü: bloom'da parlar
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material AcidMaterial()
    {
        const string path = "Assets/Materials/Acid.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", new Color(0.35f, 0.85f, 0.12f));
        m.SetFloat("_Smoothness", 0.9f);                                        // ıslak parlaklık
        m.SetColor("_EmissionColor", new Color(0.12f, 0.35f, 0.03f));
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void BulletMaterial()
    {
        string path = $"{OneShotFolder}/BulletGlow.mat";
        if (File.Exists(path)) return;
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetColor("_BaseColor", new Color(4f, 0.9f, 0.4f));
        AssetDatabase.CreateAsset(m, path);
    }

    // Kenarı yumuşak beyaz daire
    static Texture2D SoftDot()
    {
        if (!File.Exists(DotPath))
        {
            var t = new Texture2D(DotSize, DotSize, TextureFormat.RGBA32, false);
            for (int y = 0; y < DotSize; y++)
                for (int x = 0; x < DotSize; x++)
                {
                    float r = new Vector2(x + 0.5f - DotSize / 2f, y + 0.5f - DotSize / 2f).magnitude / (DotSize / 2f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - r), 1.6f)));
                }
            File.WriteAllBytes(DotPath, t.EncodeToPNG());
            AssetDatabase.ImportAsset(DotPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(DotPath);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(DotPath);
    }
}
