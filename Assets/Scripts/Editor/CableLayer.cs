using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Birbirine bağlı nesnelerin arasına zeminden kablo ya da boru döşer. RoomDresser çağırır.
// Her bağlantı ara noktalarıyla yazılır; kablo noktaların arasından kıvrılarak, boru düz gidip dirsekle döner.
// Çarpıştırıcıları yoktur: üstlerinden yürünür, NavMesh değişmez.
public static class CableLayer
{
    const string MeshPath = "Assets/Models/Links.asset";
    const float RoomSpacing = 36f;

    enum Kind { Cable, Pipe }

    // Noktalar odanın ortasına göre (x, z), metre
    static readonly (int room, string name, Kind kind, float[] points)[] Links =
    {
        (0, "Patlak boru - sızıntı", Kind.Pipe, new[] { -13.9f, -9.5f, -9f, -9.5f, -9f, -7.6f, -6.6f, -7.6f }),
        (0, "Pano - pres", Kind.Cable, new[] { -12f, 7f, -11f, 10.8f, -5f, 12.9f, 4f, 12.7f, 10f, 12.9f, 12.6f, 9f, 12.5f, 4f, 13.6f, 1.6f }),

        (1, "Konsollar - sunucu 1", Kind.Cable, new[] { -8.5f, 12.9f, -8f, 9.6f, -6.2f, 8f, -5f, 6.5f }),
        (1, "Batı konsolu - sunucu 1", Kind.Cable, new[] { -12.9f, 6f, -10.5f, 4.4f, -8f, 5.4f, -5.5f, 4.8f }),
        (1, "Sunucu 1 - sunucu 3", Kind.Cable, new[] { -2.6f, 4.4f, -1.4f, 3.4f, -0.9f, 1.8f, -0.2f, 0.4f }),
        (1, "Sunucu 3 - sunucu 2", Kind.Cable, new[] { 1.5f, -1.5f, 3f, -1.8f, 4.4f, -3f, 4.8f, -4.5f }),
        (1, "Sunucu 2 - güç konsolu", Kind.Cable, new[] { 6.5f, -6.2f, 7.8f, -6.2f, 8.6f, -7.4f, 9.4f, -8.3f }),
        (1, "Dolaplar - sunucu 4", Kind.Cable, new[] { 0.5f, 12.9f, 2.5f, 11.2f, 5f, 11.8f, 7.4f, 9.1f }),
        (1, "Güç konsolu - çıkış kapısı", Kind.Cable, new[] { 10.8f, -8.4f, 12.6f, -6.6f, 12.2f, -4f, 13.8f, -2.2f }),

        (2, "Tank 1 - tank 3", Kind.Pipe, new[] { -4.2f, 6.2f, 1f, 6.2f, 1f, 8f, 6.2f, 8f }),
        (2, "Tank 1 - kuzey duvarı", Kind.Pipe, new[] { -5f, 6.9f, -5f, 13.8f }),
        (2, "Tank 3 - doğu duvarı", Kind.Pipe, new[] { 7.9f, 7f, 13.8f, 7f }),
        (2, "Tank 2 - güney duvarı", Kind.Pipe, new[] { 4f, -6.9f, 4f, -13.8f }),
        (2, "Tank 2 - doğu duvarı", Kind.Pipe, new[] { 4.9f, -6f, 9f, -6f, 9f, -7.4f, 13.8f, -7.4f }),
        (2, "Tank 1 - tank 2", Kind.Cable, new[] { -4.7f, 5.2f, -5.4f, 1f, -2.4f, -2.4f, 0.6f, -3.6f, 3.3f, -5.4f }),

        (3, "Jeneratör - şalter 1", Kind.Cable, new[] { -12f, -8.4f, -12.9f, -4f, -12.6f, 1f, -13f, 6f, -11f, 8.6f, -8.5f, 9.8f }),
        (3, "Jeneratör - şalter 2", Kind.Cable, new[] { -10f, -10.6f, -6f, -12.4f, -1f, -11.6f, 4f, -12.4f, 7.6f, -10.4f }),
        (3, "Şalter 2 - çıkış kapısı", Kind.Cable, new[] { 8.5f, -9.8f, 11.5f, -8.8f, 12.2f, -5f, 13.8f, -2.2f }),
        (3, "Şalter 1 - şarj alanı", Kind.Cable, new[] { -7.5f, 10.2f, -4.5f, 12f, 0.5f, 11.4f, 2.6f, 9.4f, 4f, 9f }),

        (4, "Elektrik panosu - çekirdek konsolu", Kind.Cable, new[] { -13f, -10.6f, -11f, -12.4f, -5f, -12.7f, 2f, -12.2f, 8f, -12.7f, 12f, -11f, 12.9f, -6f, 12.5f, 0f, 13f, 5f, 13.1f, 8f }),
        (4, "Çekirdek konsolu - kasa", Kind.Cable, new[] { 12.6f, 9f, 11.2f, 7.4f, 11.4f, 5f, 10.6f, 3.2f }),
    };

    const float CableRadius = 0.055f, PipeRadius = 0.2f, BendRadius = 0.7f;     // m
    static readonly float[] CableOffsets = { -0.15f, 0f, 0.15f };               // demetteki kabloların yana kayması (m)

    public static void Build(Transform parent)
    {
        AssetDatabase.DeleteAsset(MeshPath);
        Material cable = Surface("Cable", new Color(0.13f, 0.15f, 0.17f), 0f, 0.45f);
        Material accent = Surface("CableOrange", new Color(0.80f, 0.38f, 0.12f), 0f, 0.5f);
        Material pipe = Surface("Pipe", new Color(0.60f, 0.31f, 0.20f), 0.45f, 0.5f);
        Material collar = Surface("PipeCollar", new Color(0.17f, 0.20f, 0.23f), 0.5f, 0.45f);
        foreach (var link in Links)
        {
            List<Vector3> path = Points(link.points, link.room * RoomSpacing, link.kind);
            if (link.kind == Kind.Pipe) { LayPipe(parent, link.name, path, pipe, collar); continue; }
            var random = new System.Random(link.name.Length * 31 + link.points.Length);
            for (int i = 0; i < CableOffsets.Length; i++)
                Tube(parent, $"{link.name} {i + 1}", Curve(Shift(path, CableOffsets[i], random)), CableRadius, 6, i == 1 ? accent : cable);
        }
        AssetDatabase.SaveAssets();
    }

    static List<Vector3> Points(float[] xz, float roomX, Kind kind)
    {
        var points = new List<Vector3>();
        float y = kind == Kind.Pipe ? PipeRadius : CableRadius;
        for (int i = 0; i < xz.Length; i += 2) points.Add(new Vector3(roomX + xz[i], y, xz[i + 1]));
        return points;
    }

    // Demetin her kablosu biraz farklı kıvrılır
    static List<Vector3> Shift(List<Vector3> path, float offset, System.Random random)
    {
        var shifted = new List<Vector3>();
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 along = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            float wobble = i == 0 || i == path.Count - 1 ? 0f : (float)random.NextDouble() * 0.5f - 0.25f;
            shifted.Add(path[i] + Vector3.Cross(Vector3.up, along) * (offset + wobble));
        }
        return shifted;
    }

    // Catmull-Rom: eğri bütün noktalardan geçer
    static List<Vector3> Curve(List<Vector3> p)
    {
        const int steps = 8;
        var curve = new List<Vector3>();
        for (int i = 0; i < p.Count - 1; i++)
        {
            Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Count - 1)];
            for (int k = 0; k < steps; k++)
            {
                float t = k / (float)steps;
                curve.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
            }
        }
        curve.Add(p[p.Count - 1]);
        return curve;
    }

    static void LayPipe(Transform parent, string name, List<Vector3> p, Material pipe, Material collar)
    {
        var path = new List<Vector3> { p[0] };
        for (int i = 1; i < p.Count - 1; i++)                       // köşe yerine çeyrek daireye yakın dirsek
        {
            Vector3 from = Vector3.MoveTowards(p[i], p[i - 1], BendRadius), to = Vector3.MoveTowards(p[i], p[i + 1], BendRadius);
            for (int k = 0; k <= 6; k++)
                path.Add(Vector3.Lerp(Vector3.Lerp(from, p[i], k / 6f), Vector3.Lerp(p[i], to, k / 6f), k / 6f));
            Collar(parent, name, from, p[i] - p[i - 1], collar);
            Collar(parent, name, to, p[i + 1] - p[i], collar);
        }
        path.Add(p[p.Count - 1]);
        Tube(parent, name, path, PipeRadius, 12, pipe);
        Collar(parent, name, p[0], p[1] - p[0], collar);
        Collar(parent, name, p[p.Count - 1], p[p.Count - 1] - p[p.Count - 2], collar);
    }

    static void Collar(Transform parent, string name, Vector3 at, Vector3 direction, Material m)
    {
        Vector3 half = direction.normalized * 0.07f;
        Tube(parent, name + " bilezik", new List<Vector3> { at - half, at + half }, PipeRadius * 1.35f, 12, m);
    }

    static void Tube(Transform parent, string name, List<Vector3> path, float radius, int sides, Material m)
    {
        var vertices = new List<Vector3>(); var normals = new List<Vector3>(); var triangles = new List<int>();
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 along = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, along).normalized;
            for (int k = 0; k <= sides; k++)
            {
                float a = 2f * Mathf.PI * k / sides;
                Vector3 outward = side * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
                vertices.Add(path[i] + outward * radius);
                normals.Add(outward);
                if (i == path.Count - 1 || k == sides) continue;
                int v = i * (sides + 1) + k, up = v + sides + 1;
                triangles.AddRange(new[] { v, v + 1, up, up, v + 1, up + 1 });
            }
        }
        for (int end = 0; end < 2; end++) Cap(vertices, normals, triangles, path, end == 0, sides);
        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        if (AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath) == null) AssetDatabase.CreateAsset(mesh, MeshPath);
        else AssetDatabase.AddObjectToAsset(mesh, MeshPath);

        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);       // ışığı problardan alır, pişirilmez
    }

    // Borunun ucunu kapatır
    static void Cap(List<Vector3> v, List<Vector3> n, List<int> t, List<Vector3> path, bool first, int sides)
    {
        int ring = first ? 0 : (path.Count - 1) * (sides + 1), center = v.Count;
        Vector3 facing = (first ? path[0] - path[1] : path[path.Count - 1] - path[path.Count - 2]).normalized;
        v.Add(first ? path[0] : path[path.Count - 1]); n.Add(facing);
        for (int k = 0; k <= sides; k++) { v.Add(v[ring + k]); n.Add(facing); }
        for (int k = 0; k < sides; k++)
            t.AddRange(first ? new[] { center, center + k + 2, center + k + 1 } : new[] { center, center + k + 1, center + k + 2 });
    }

    static Material Surface(string name, Color color, float metallic, float smoothness)
    {
        string path = $"Assets/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
