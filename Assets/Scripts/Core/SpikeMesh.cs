using System.Collections.Generic;
using UnityEngine;

// Diken tuzağının modelini kodla üretir: alana eşit aralıkla dizilmiş dört yüzlü sivri piramitler.
public static class SpikeMesh
{
    const float BaseRatio = 0.35f;              // dikenin yarı taban genişliği / aralık

    public static Mesh Build(Vector2 size, float spacing, float height)
    {
        var vertices = new List<Vector3>();
        int columns = Mathf.FloorToInt(size.x / spacing), rows = Mathf.FloorToInt(size.y / spacing);
        for (int i = 0; i < columns; i++)
            for (int j = 0; j < rows; j++)
                AddSpike(vertices, new Vector3((i - (columns - 1) / 2f) * spacing, 0f, (j - (rows - 1) / 2f) * spacing),
                         spacing * BaseRatio, height);

        var triangles = new int[vertices.Count];        // köşeler paylaşılmaz: kenarlar keskin görünür
        for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
        var mesh = new Mesh { vertices = vertices.ToArray(), triangles = triangles };
        mesh.RecalculateNormals();
        return mesh;
    }

    // Dört yan yüz: iki taban köşesi + tepe
    static void AddSpike(List<Vector3> vertices, Vector3 center, float half, float height)
    {
        Vector3 top = center + Vector3.up * height;
        for (int side = 0; side < 4; side++)
        {
            Quaternion turn = Quaternion.Euler(0f, 90f * side, 0f);
            vertices.Add(center + turn * new Vector3(-half, 0f, -half));
            vertices.Add(top);
            vertices.Add(center + turn * new Vector3(half, 0f, -half));
        }
    }
}
