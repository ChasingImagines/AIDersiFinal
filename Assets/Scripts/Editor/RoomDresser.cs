using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menü: Last Shift > Odaları giydir. Sahnedeki yer tutucu küplerin üstüne modelleri yerleştirir.
// Yer tutucunun çarpıştırıcısı, NavMesh'i ve scriptleri kalır; yalnızca MeshRenderer'ı kapanır ve altına "Gorsel" eklenir.
// Tekrar çalıştırılabilir: önce eski "Gorsel"leri siler. Rastgelelik sabit tohumludur, sonuç hep aynıdır.
public static class RoomDresser
{
    const string ChildName = "Gorsel";
    const string DecorName = "Susler";

    // Ortalık sade kalır, süsler köşelerde ve duvar diplerinde toplanır: oda, model, odanın ortasına göre x ve z, yön (derece)
    struct Decor
    {
        public int room; public string model; public float x, z, angle;
        public Decor(int room, string model, float x, float z, float angle)
        { this.room = room; this.model = model; this.x = x; this.z = z; this.angle = angle; }
    }

    // Köşe yönleri (MossPile): KB 180, KD 270, GB 90, GD 0. Duvar yönleri (Vines): kuzey 180, güney 0, batı 90, doğu 270.
    static readonly Decor[] Decors =
    {
        // 1. oda: sızıntı
        new(0, "MossPile", -14f, 14f, 180), new(0, "Vines", -10.5f, 14f, 180), new(0, "GlowPlant", -12.4f, 12.2f, 0), new(0, "PipeCluster", -7f, 13.7f, 180), new(0, "LeakSpot", -6.6f, 12.2f, 20),
        new(0, "MossPile", 14f, -14f, 0), new(0, "GlowPlant", 12.4f, -12.4f, 90), new(0, "Vines", 14f, -10f, 270), new(0, "Vines", 9f, 14f, 180), new(0, "Crystal", 12.6f, 12.4f, 0),
        new(0, "Barrel", -13.2f, -12.9f, 0), new(0, "Barrel", -12.3f, -13.2f, 60),
        // 2. oda: kontrol odası
        new(1, "BrokenDesk", -11f, 13.2f, 180), new(1, "BrokenDesk", -7.5f, 13.2f, 180), new(1, "BrokenDesk", 8f, 13.2f, 180), new(1, "FloorGrate", 1f, 4f, 0),
        new(1, "MossPile", 14f, 14f, 270), new(1, "GlowPlant", 12.4f, 12.4f, 0), new(1, "Vines", 11f, 14f, 180), new(1, "MossPile", -14f, -14f, 90), new(1, "GlowPlant", -12.2f, -12.6f, 70), new(1, "Vines", -14f, -9f, 90), new(1, "Vines", 6f, -14f, 0),
        // 3. oda: numune tankları
        new(2, "MossPile", -14f, 14f, 180), new(2, "GlowPlant", -12.3f, 12.4f, 0), new(2, "Vines", -9.5f, 14f, 180), new(2, "PipeCluster", 1f, 13.7f, 180), new(2, "PipeCluster", 5f, 13.7f, 180), new(2, "LeakSpot", 3f, 12.2f, 0),
        new(2, "MossPile", 14f, -14f, 0), new(2, "GlowPlant", 12.2f, -12.2f, 40), new(2, "Vines", 9f, -14f, 0), new(2, "Vines", 14f, 9f, 270),
        // 4. oda: ateş böcekleri
        new(3, "MossPile", -14f, 14f, 180), new(3, "Crystal", -12.4f, 12.4f, 0), new(3, "Vines", -9f, 14f, 180), new(3, "PipeCluster", 2f, 13.7f, 180), new(3, "Vines", 9f, 14f, 180),
        new(3, "MossPile", 14f, -14f, 0), new(3, "GlowPlant", 12.4f, -12.2f, 80), new(3, "Barrel", -13.3f, -8f, 0), new(3, "Barrel", -13.3f, -7f, 40), new(3, "MossPile", -14f, -14f, 90), new(3, "GlowPlant", -12.4f, -12.2f, 0),
        // 5. oda: kasa
        new(4, "MossPile", -14f, 14f, 180), new(4, "GlowPlant", -12.3f, 12.3f, 0), new(4, "Vines", -9f, 14f, 180), new(4, "PipeCluster", -5f, 13.7f, 180), new(4, "Vines", 7f, 14f, 180),
        new(4, "MossPile", 14f, -14f, 0), new(4, "Crystal", 12.4f, -12.4f, 60), new(4, "Barrel", 13.3f, 13.3f, 0), new(4, "FloorGrate", -9f, -9f, 0), new(4, "Vines", 5f, -14f, 0),
    };

    const float GlowScale = 1.6f;                   // köşedeki parlayan bitki ve kristallerin büyüklüğü
    const float RoomSpacing = 36f;                  // komşu odaların ortaları arası (m)

    [MenuItem("Last Shift/Odaları giydir")]
    public static void DressAll()
    {
        Transform level = GameObject.Find("Level").transform;
        Clear(level);
        foreach (MeshRenderer r in level.GetComponentsInChildren<MeshRenderer>(true)) Dress(r);
        AddDecor(level);
        EditorSceneManager.MarkSceneDirty(level.gameObject.scene);
    }

    static void Clear(Transform level)
    {
        foreach (Transform t in level.GetComponentsInChildren<Transform>(true))
            if (t != null && (t.name == ChildName || t.name == DecorName)) Object.DestroyImmediate(t.gameObject);
    }

    // Yer tutucunun adına göre modeli seçer. Listede olmayanlar (dikenler, lazer ışını, karakterler) olduğu gibi kalır.
    static void Dress(MeshRenderer r)
    {
        string name = r.name, parent = r.transform.parent != null ? r.transform.parent.name : "";
        if (name.StartsWith("Kasa")) TileWall(r, 3f, 1f, 3f, 0.5f, _ => "VaultWall");
        else if (name.StartsWith("Partition") || name.StartsWith("Maze")) TileWall(r, 5f, 5f, 4f, 1f, _ => "WallR");
        else if (name.StartsWith("Wall")) TileWall(r, 5f, 5f, 4f, 1f, RandomWall);
        else if (name == "Floor") Floor(r, parent);
        else if (parent == "Leaf") Fit(r, r.transform.lossyScale.z > 3f ? "DoorLeaf" : "VaultDoor", new Vector3(0.3f, 3f, r.transform.lossyScale.z > 3f ? 4f : 2f));
        else if (name.StartsWith("Cover")) Fit(r, name == "Cover4" ? "SupplyBlock" : "ServerBlock", name == "Cover4" ? new Vector3(2f, 2.5f, 3f) : new Vector3(3f, 2.5f, 3f));
        else if (name.StartsWith("Siper")) Fit(r, "SupplyBlock", new Vector3(2f, 2.5f, 3f));
        else if (name.StartsWith("Pillar")) Fit(r, "SpecimenTank", new Vector3(1.6f, 4f, 1.6f));
        else if (name.StartsWith("Crate")) Fit(r, "CageCrate", new Vector3(2.5f, 1.5f, 2.5f));
        else if (name == "LeakFloor") Place(r, "LeakPool", 0f);
        else if (name == "Head" && parent.StartsWith("SweepingLaser")) Place(r, "LaserHead", 0f, true);
        else if (name == "EnergyCore" || name == "KeyCard") Place(r, name, 0f, true);
        else if (name == "MenfezKanali") Place(r, "VentDuct", 0f);
        else if (name == "VentCover") Place(r, "VentCover", 0f);
        else if (parent == "SarjAlani") r.GetComponentInParent<HerdZone>().visual = Lamp(Place(r, "ChargePad", 0f));
        else if (name == "TimedBarrier") r.GetComponent<TimedBarrier>().lamp = Lamp(Place(r, "CrushPress", 0f));
        else if (name == "ReactorConsole") r.GetComponent<Reactor>().body = Lamp(Place(r, "PowerConsole", 180f));
        else if (r.TryGetComponent(out PowerSwitch lever)) lever.body = Lamp(Place(r, "LeverSwitch", 180f));
        else if (r.TryGetComponent(out CoreConsole console)) console.body = Lamp(Place(r, "CoreConsole", 180f));
        else if (r.TryGetComponent(out FusePanel panel)) panel.body = Lamp(Place(r, "FuseBox", 90f));
    }

    static string RandomWall(System.Random random)
    {
        double p = random.NextDouble();
        return p < 0.55 ? "WallA" : p < 0.8 ? "WallB" : "WallC";
    }

    // Duvarı uzun kenarı boyunca yaklaşık "step" metrelik büyük panellerle doldurur; paneller boşluk kalmayacak kadar esner
    static void TileWall(MeshRenderer r, float step, float width, float height, float depth, System.Func<System.Random, string> pick)
    {
        Transform holder = Holder(r, false);
        Vector3 size = Size(r);
        bool alongZ = size.z > size.x;
        float length = alongZ ? size.z : size.x;
        int count = Mathf.Max(1, Mathf.RoundToInt(length / step));
        var random = new System.Random((int)(r.transform.position.x * 7f + r.transform.position.z * 13f));
        for (int i = 0; i < count; i++)
        {
            float along = (i + 0.5f) * length / count - length / 2f;
            Transform module = Spawn(pick(random), holder);
            module.localPosition = alongZ ? new Vector3(0f, 0f, along) : new Vector3(along, 0f, 0f);
            module.localRotation = Quaternion.Euler(0f, alongZ ? 90f : 0f, 0f);
            module.localScale = new Vector3(length / count / width, size.y / height, (alongZ ? size.x : size.z) / depth);
        }
        MakeStatic(holder);
    }

    // Oda zemini tek parçadır ve her odanınki kendine özgüdür (FloorRoom1-5); koridorlar ortak modeli kullanır
    static void Floor(MeshRenderer r, string room)
    {
        Transform holder = Holder(r, false);
        Transform t = Spawn(room.StartsWith("Room") ? "FloorRoom" + room.Substring(4) : "FloorCorridor", holder);
        t.localPosition = Vector3.up * Size(r).y;
        MakeStatic(holder);
        foreach (Renderer part in holder.GetComponentsInChildren<Renderer>())
            part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // zemin kimseyi gölgelemez
    }

    // Hiç kıpırdamayan parçaları Unity tek seferde çizer (static batching); kare hızı için
    static void MakeStatic(Transform holder)
    {
        foreach (Transform t in holder.GetComponentsInChildren<Transform>())
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
    }

    // Modeli yer tutucunun ölçüsüne getirir; gerekirse uzun kenarı uysun diye 90 derece çevirir
    static void Fit(MeshRenderer r, string model, Vector3 modelSize)
    {
        Transform t = Place(r, model, 0f);
        Vector3 size = Size(r);
        bool turn = (size.x > size.z) != (modelSize.x > modelSize.z) && !Mathf.Approximately(size.x, size.z);
        if (turn) t.localRotation = Quaternion.Euler(0f, 90f, 0f);
        Vector3 target = turn ? new Vector3(size.z, size.y, size.x) : size;
        t.localScale = new Vector3(target.x / modelSize.x, target.y / modelSize.y, target.z / modelSize.z);
    }

    static Transform Place(MeshRenderer r, string model, float angle, bool centered = false)
    {
        Transform t = Spawn(model, Holder(r, centered));
        t.localRotation = Quaternion.Euler(0f, angle, 0f);
        return t;
    }

    // Yer tutucunun altında, ölçeği 1 olan boş nesne: tabanda ya da (centered) ortada
    static Transform Holder(MeshRenderer r, bool centered)
    {
        r.enabled = false;
        Transform holder = new GameObject(ChildName).transform;
        holder.SetParent(r.transform, false);
        Vector3 s = r.transform.localScale;
        holder.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
        if (!centered) holder.localPosition = Vector3.up * MeshBounds(r).min.y;
        return holder;
    }

    static Bounds MeshBounds(MeshRenderer r) => r.GetComponent<MeshFilter>().sharedMesh.bounds;
    static Vector3 Size(MeshRenderer r) => Vector3.Scale(MeshBounds(r).size, r.transform.lossyScale);

    static Transform Spawn(string model, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelSetup.PrefabFolder}/{model}.prefab");
        return ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
    }

    static Renderer Lamp(Transform model)
    {
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            if (r.name.StartsWith("Lamp")) return r;
        return null;
    }

    static void AddDecor(Transform level)
    {
        Transform holder = new GameObject(DecorName).transform;
        holder.SetParent(level, false);
        foreach (Decor d in Decors)
        {
            Transform t = Spawn(d.model, holder);
            t.position = new Vector3(d.room * RoomSpacing + d.x, 0f, d.z);
            t.rotation = Quaternion.Euler(0f, d.angle, 0f);
            if (d.model == "GlowPlant" || d.model == "Crystal") t.localScale = Vector3.one * GlowScale;
            MakeStatic(t);
            if (d.model == "GlowPlant") AddLight(t, new Color(0.3f, 0.95f, 0.85f));
            if (d.model == "Crystal") AddLight(t, new Color(0.65f, 0.35f, 1f));
        }
    }

    static void AddLight(Transform parent, Color color)
    {
        var light = new GameObject("Isik").AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = Vector3.up * 1.2f;
        light.type = LightType.Point;
        light.color = color;
        light.intensity = 6f;
        light.range = 7f;
    }
}
