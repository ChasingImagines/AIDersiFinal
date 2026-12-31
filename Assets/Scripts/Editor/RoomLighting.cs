using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menü: Last Shift > Işıkları kur. Genel ışık kısıktır; odaları tavandan inen ışık havuzları, renkli köşe ışıkları ve parçacıklar kurar.
// Hepsi sahnedeki "Isiklar" nesnesinin altındadır. Tekrar çalıştırılınca baştan kurulur, elle ekleme yapılmaz.
public static class RoomLighting
{
    const string RootName = "Isiklar";
    const string ShaftMesh = "Assets/Materials/LightShaft.asset";
    const float RoomSpacing = 36f, LampHeight = 8.5f, ConeAngle = 68f;          // m, m, derece

    static readonly Color Warm = new Color(1f, 0.74f, 0.45f), Cold = new Color(0.55f, 0.82f, 1f), Teal = new Color(0.25f, 0.95f, 0.85f),
                          Red = new Color(1f, 0.16f, 0.08f), Green = new Color(0.45f, 1f, 0.25f), Violet = new Color(0.65f, 0.35f, 1f),
                          HealBlue = new Color(0.04f, 0.28f, 1f);

    // Tavan lambaları: oda, odanın ortasına göre x ve z, renk, şiddet, bozuk mu (arada kesilir)
    static readonly (int room, float x, float z, Color color, float power, bool broken)[] Lamps =
    {
        (0, -9f, 1f, Warm, 1f, false), (0, 3f, 7f, Cold, 0.8f, true), (0, 9f, -3f, Warm, 0.9f, false),
        (1, -8f, 2f, Cold, 1f, false), (1, 4f, 7f, Cold, 0.8f, true), (1, 7f, -6f, Warm, 1f, false),
        (2, -8f, 1f, Cold, 0.9f, false), (2, 1f, -6f, Warm, 0.8f, true), (2, 8f, 5f, Cold, 1f, false),
        (3, -8f, 0f, Warm, 0.9f, false), (3, 8f, 8f, Cold, 1f, false), (3, 6f, -7f, Warm, 0.8f, true),
        (4, -8f, 1f, Warm, 0.9f, false), (4, 0f, -8f, Cold, 0.8f, true), (4, 11f, 8f, Warm, 1f, false),
    };

    [MenuItem("Last Shift/Işıkları kur")]
    public static void Build()
    {
        GameObject old = GameObject.Find(RootName);
        if (old != null) Object.DestroyImmediate(old);
        Transform root = new GameObject(RootName).transform;

        foreach (var l in Lamps) Lamp(root, l.room * RoomSpacing + l.x, l.z, l.color, l.power, l.broken);
        for (int room = 0; room < 5; room++) Spawn("Mist", root, new Vector3(room * RoomSpacing, 0.4f, 0f));
        for (int i = 0; i < 4; i++) Lamp(root, (i + 0.5f) * RoomSpacing, 0f, i == 0 ? Red : Warm, 0.6f, i == 2, false);      // koridorlar

        // Oda 1: zehirli sızıntı
        Glow(root, new Vector3(0f, 1.2f, -8f), Green, 7f, 11f);
        Spawn("ToxicFumes", root, new Vector3(0f, 0.3f, -8f));
        Spawn("AcidBubbles", root, new Vector3(0f, 0.03f, -8f));
        Spawn("AcidDrops", root, new Vector3(0f, 0.1f, -8f));
        Spawn("AcidPour", root, new Vector3(-6.5f, 0.2f, -7.6f));      // patlak borunun ağzı
        // Oda 2 ve 5: dönen kırmızı alarm
        Beacon(root, new Vector3(36f, 3.6f, 13f));
        Beacon(root, new Vector3(152f, 3.4f, 3.5f));
        // Oda 3: tankların içinden gelen ışık
        foreach (Transform t in GameObject.Find("Level/Room3").transform)
            if (t.name.StartsWith("Pillar")) Glow(root, t.position + Vector3.up * 0.2f, Teal, 9f, 7f);
        DressDecor(root);
        Probes(root);
        FollowCore();
        WirePanel();
        HealLight();
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }

    // Hareketli karakterler pişmiş ışığı bu noktalardan okur: oda ve koridorlarda 3 m aralıklı, iki katlı ağ
    static void Probes(Transform root)
    {
        const float step = 3f, half = 13f;
        var points = new System.Collections.Generic.List<Vector3>();
        for (float x = -half; x <= 4 * RoomSpacing + half; x += step)
            for (float z = -half; z <= half; z += step)
                foreach (float y in new[] { 0.4f, 2.4f })
                {
                    float local = Mathf.Repeat(x + RoomSpacing / 2f, RoomSpacing) - RoomSpacing / 2f;       // odanın ortasına göre
                    bool inside = Mathf.Abs(local) <= half + 0.5f || Mathf.Abs(z) <= 1.5f;                  // dışarısı boşluk
                    if (inside && !Physics.CheckSphere(new Vector3(x, y, z), 0.2f, ~0, QueryTriggerInteraction.Ignore)) points.Add(new Vector3(x, y, z));
                }
        var group = new GameObject("IsikProblari").AddComponent<LightProbeGroup>();
        group.transform.SetParent(root, false);
        group.probePositions = points.ToArray();
    }

    // Süslerin efektleri: yosunda spor, kristalde mor toz, borularda buhar
    static void DressDecor(Transform root)
    {
        foreach (Transform t in GameObject.Find("Level/Susler").transform)
        {
            if (t.name == "GlowPlant") Spawn("Spores", root, t.position + Vector3.up);
            if (t.name == "Crystal") Spawn("CrystalMotes", root, t.position + Vector3.up * 0.8f);
            if (t.name == "PipeCluster") Spawn("Steam", root, t.position + new Vector3(0.5f, 1f, -0.3f)).rotation = Quaternion.Euler(-35f, 180f, 0f);
        }
    }

    // Çekirdek taşınınca ışığı ve parçacığı da birlikte gider
    static void FollowCore()
    {
        Transform core = Replace(GameObject.Find("EnergyCore").transform, "CekirdekIsigi");
        core.localScale = Inverse(core.parent.lossyScale);
        Glow(core, core.position, new Color(0.3f, 0.9f, 1f), 26f, 9f, 0.35f);
        Spawn("CoreMotes", core, core.position);
    }

    static void WirePanel()
    {
        var panel = Object.FindFirstObjectByType<FusePanel>();
        Transform holder = Replace(panel.transform, "Kivilcim");
        holder.localScale = Inverse(panel.transform.lossyScale);
        Transform sparks = Spawn("PanelSparks", holder, panel.transform.position + new Vector3(0.4f, 0.3f, 0f));
        sparks.rotation = Quaternion.LookRotation(Vector3.right + Vector3.up);
        panel.sparks = sparks.GetComponent<ParticleSystem>();
        var main = panel.sparks.main;
        main.playOnAwake = false;
        EditorUtility.SetDirty(panel);
    }

    // Dronun can basarken oyuncuya tuttuğu mavi ışık (HealBeam)
    static void HealLight()
    {
        var drone = Object.FindFirstObjectByType<SupportDrone>();
        Transform holder = Replace(drone.transform, "SifaIsigi");
        var beam = holder.gameObject.AddComponent<HealBeam>();
        beam.drone = drone;
        beam.spot = NewLight(holder, "Isik", holder.position, LightType.Spot, HealBlue, 260f, 9f);
        beam.spot.spotAngle = 50f;
        beam.shaft = new GameObject("Huzme").transform;
        beam.shaft.SetParent(holder, false);
        Transform cone = ShaftView(beam.shaft, HealBlue, 1.4f).transform;
        Vector3 size = ShaftCone().bounds.size;         // boyu ve taban yarıçapı 1'e indirilir
        cone.localScale = new Vector3(2f / size.x, 1f / size.y, 2f / size.z);
        beam.motes = Spawn("HealMotes", holder, holder.position).GetComponent<ParticleSystem>();
    }

    static MeshRenderer ShaftView(Transform parent, Color color, float strength)
    {
        var shaft = new GameObject("Koni", typeof(MeshFilter), typeof(MeshRenderer));
        shaft.transform.SetParent(parent, false);
        shaft.GetComponent<MeshFilter>().sharedMesh = ShaftCone();
        var view = shaft.GetComponent<MeshRenderer>();
        view.sharedMaterial = ShaftMaterial(color, strength);
        view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return view;
    }

    static Transform Replace(Transform parent, string name)
    {
        Transform old = parent.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static Vector3 Inverse(Vector3 s) => new Vector3(1f / s.x, 1f / s.y, 1f / s.z);

    // Yukarıdan inen, gölge düşüren spot ışık ve tozda görünen huzmesi
    static void Lamp(Transform root, float x, float z, Color color, float power, bool broken, bool shadows = true)
    {
        Light l = NewLight(root, "Lamba", new Vector3(x, LampHeight, z), LightType.Spot, color, 140f * power, 13f);
        l.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        l.spotAngle = ConeAngle;
        l.innerSpotAngle = ConeAngle * 0.45f;
        if (shadows) l.shadows = LightShadows.Hard;      // yumuşatmayı koninin kenarı zaten yapıyor

        MeshRenderer view = ShaftView(l.transform, color, 0.09f);
        view.transform.rotation = Quaternion.identity;

        if (!broken)                                    // sabit lamba: duran yüzeylere pişirilir, karakterleri canlı aydınlatır
        {
            l.lightmapBakeType = LightmapBakeType.Mixed;
            return;
        }
        Flicker f = l.gameObject.AddComponent<Flicker>();
        f.pulse = 0.06f;
        f.dropChance = 0.7f;
        f.shaft = view;
    }

    // pulse 0 ise ışık değişmez ve pişirilir; değilse canlıdır ve nefes alır
    static void Glow(Transform parent, Vector3 position, Color color, float power, float range, float pulse = 0f)
    {
        Light l = NewLight(parent, "Parilti", position, LightType.Point, color, power, range);
        if (pulse > 0f) l.gameObject.AddComponent<Flicker>().pulse = pulse;
        else l.lightmapBakeType = LightmapBakeType.Baked;
    }

    static void Beacon(Transform root, Vector3 position)
    {
        Light l = NewLight(root, "Alarm", position, LightType.Spot, Red, 120f, 16f);
        l.transform.rotation = Quaternion.Euler(28f, 0f, 0f);
        l.spotAngle = 55f;
        l.shadows = LightShadows.Hard;                  // duvardan komşu odaya geçmesin
        Transform pivot = new GameObject("AlarmDonen").transform;       // eğik ışık dik eksende döner
        pivot.SetParent(root, false);
        pivot.position = position;
        l.transform.SetParent(pivot, true);
        Spinner spinner = pivot.gameObject.AddComponent<Spinner>();
        spinner.parts = new[] { pivot };
        spinner.speed = 110f;
    }

    static Light NewLight(Transform parent, string name, Vector3 position, LightType type, Color color, float intensity, float range)
    {
        Light l = new GameObject(name).AddComponent<Light>();
        l.transform.SetParent(parent, false);
        l.transform.position = position;
        l.type = type; l.color = color; l.intensity = intensity; l.range = range;
        return l;
    }

    static Transform Spawn(string effect, Transform parent, Vector3 position)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EffectSetup.AmbientFolder}/{effect}.prefab");
        Transform t = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
        t.position = position;
        return t;
    }

    static Material ShaftMaterial(Color color, float strength)
    {
        string path = $"Assets/Materials/Shaft_{ColorUtility.ToHtmlStringRGB(color)}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("LastShift/LightShaft"));
        m.SetColor("_Color", new Color(color.r, color.g, color.b, strength));
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // Tepesi lambada, tabanı yerde olan açık koni. uv.y: 1 tepe, 0 taban.
    static Mesh ShaftCone()
    {
        if (File.Exists(ShaftMesh)) return AssetDatabase.LoadAssetAtPath<Mesh>(ShaftMesh);
        const int sides = 40;
        float radius = LampHeight * Mathf.Tan(ConeAngle * 0.36f * Mathf.Deg2Rad);
        var v = new Vector3[(sides + 1) * 2]; var n = new Vector3[v.Length]; var uv = new Vector2[v.Length]; var tri = new int[sides * 6];
        for (int i = 0; i <= sides; i++)
        {
            float a = 2f * Mathf.PI * i / sides;
            Vector3 outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            v[i * 2] = outward * 0.3f;
            v[i * 2 + 1] = outward * radius + Vector3.down * LampHeight;
            n[i * 2] = n[i * 2 + 1] = (outward * LampHeight + Vector3.up * radius).normalized;
            uv[i * 2] = Vector2.up;
            if (i == sides) break;
            int k = i * 2, t = i * 6;
            tri[t] = k; tri[t + 1] = k + 1; tri[t + 2] = k + 2; tri[t + 3] = k + 2; tri[t + 4] = k + 1; tri[t + 5] = k + 3;
        }
        var mesh = new Mesh { vertices = v, normals = n, uv = uv, triangles = tri };
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, ShaftMesh);
        return mesh;
    }
}
