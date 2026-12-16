using System.Collections.Generic;
using UnityEngine;

// Uzamsal bölümleme: XZ düzleminde 2B ızgara (Hafta 9, Buckland Bölüm 3).
// Her araç bulunduğu hücreye yazılır. Komşu ararken yalnızca kendi hücresine ve çevresindeki
// hücrelere bakılır; tüm sürüyü taramaya gerek kalmaz. Hücre boyu komşu yarıçapına yakın seçilmelidir.
public class SpatialGrid
{
    readonly float cellSize;
    readonly Dictionary<Vector2Int, List<Vehicle>> cells = new Dictionary<Vector2Int, List<Vehicle>>();

    public SpatialGrid(float cellSize) => this.cellSize = cellSize;

    Vector2Int CellOf(Vector3 position) =>
        new Vector2Int(Mathf.FloorToInt(position.x / cellSize), Mathf.FloorToInt(position.z / cellSize));

    // Tüm hücreleri boşaltır (listeler korunur, her adımda yeniden bellek ayrılmaz)
    public void Clear()
    {
        foreach (List<Vehicle> list in cells.Values) list.Clear();
    }

    public void Add(Vehicle v)
    {
        Vector2Int cell = CellOf(v.Position);
        if (!cells.TryGetValue(cell, out List<Vehicle> list))
        {
            list = new List<Vehicle>();
            cells.Add(cell, list);
        }
        list.Add(v);
    }

    // position'a radius'tan yakın araçları results'a ekler (self hariç).
    // Bakılan hücre aralığı yarıçapa göre hesaplanır: yarıçap ≤ hücre boyu ise 3 × 3 hücre.
    public void Query(Vehicle self, float radius, List<Vehicle> results)
    {
        Vector2Int center = CellOf(self.Position);
        int range = Mathf.CeilToInt(radius / cellSize);
        float radiusSqr = radius * radius;
        for (int x = center.x - range; x <= center.x + range; x++)
        {
            for (int z = center.y - range; z <= center.y + range; z++)
            {
                if (!cells.TryGetValue(new Vector2Int(x, z), out List<Vehicle> list)) continue;
                foreach (Vehicle other in list)
                {
                    if (other == self) continue;
                    if (SteeringBehaviors.Flat(other.Position - self.Position).sqrMagnitude < radiusSqr)
                        results.Add(other);
                }
            }
        }
    }
}
