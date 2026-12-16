using System.Collections.Generic;
using UnityEngine;

// Hareket katmanı: steering davranışları (Hafta 8–9, Buckland Bölüm 3).
// Her metot bir kuvvet döndürür; karar bileşeni kuvvetleri ağırlıklarla toplayıp Vehicle.Force'a yazar.
// Hepsi XZ düzleminde çalışır.
public static class SteeringBehaviors
{
    // Vektörün yüksekliğini sıfırlar (yalnızca XZ düzlemi)
    public static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    // Seek: hedefe tam hızla git. İstenen hız - mevcut hız = direksiyon kuvveti
    public static Vector3 Seek(Vehicle v, Vector3 target)
    {
        Vector3 desired = Flat(target - v.Position).normalized * v.maxSpeed;
        return desired - v.Velocity;
    }

    // Flee: tehditten tam hızla uzaklaş (Seek'in tersi)
    public static Vector3 Flee(Vehicle v, Vector3 threat)
    {
        Vector3 desired = Flat(v.Position - threat).normalized * v.maxSpeed;
        return desired - v.Velocity;
    }

    // Arrive: hedefe git, slowingRadius içine girince yavaşlayarak dur
    public static Vector3 Arrive(Vehicle v, Vector3 target, float slowingRadius)
    {
        Vector3 toTarget = Flat(target - v.Position);
        float distance = toTarget.magnitude;
        float speed = v.maxSpeed * Mathf.Min(1f, distance / slowingRadius);     // yaklaştıkça yavaşla
        Vector3 desired = distance > 0f ? toTarget / distance * speed : Vector3.zero;
        return desired - v.Velocity;
    }

    // Takipçinin birkaç saniye sonra olacağı yer. Bakış süresi = uzaklık / (iki hızın toplamı)
    public static Vector3 PredictPosition(Vehicle v, Vector3 position, Vector3 velocity)
    {
        float distance = Flat(position - v.Position).magnitude;
        float lookAhead = distance / (v.maxSpeed + Flat(velocity).magnitude);
        return position + Flat(velocity) * lookAhead;
    }

    // Evade: takipçinin gideceği yerden kaç. Takipçi panik mesafesinden uzaksa kuvvet yok
    public static Vector3 Evade(Vehicle v, Vector3 pursuerPosition, Vector3 pursuerVelocity, float panicDistance)
    {
        if (Flat(pursuerPosition - v.Position).magnitude > panicDistance) return Vector3.zero;
        return Flee(v, PredictPosition(v, pursuerPosition, pursuerVelocity));
    }

    // Wander: aracın önündeki dairenin üstünde rastgele kayan bir noktaya doğru git
    public static Vector3 Wander(Vehicle v, ref Vector3 wanderTarget, float radius, float distance, float jitter)
    {
        float step = jitter * Time.fixedDeltaTime;
        wanderTarget += new Vector3(Random.Range(-1f, 1f) * step, 0f, Random.Range(-1f, 1f) * step);
        wanderTarget = wanderTarget.normalized * radius;                    // daireye geri it
        Vector3 local = wanderTarget + Vector3.forward * distance;          // daireyi aracın önüne taşı
        Vector3 world = v.Position + Quaternion.LookRotation(v.Heading) * local;
        return Flat(world - v.Position);
    }

    // Saklanma noktası: engelin, avcının tam ters tarafında, kenarından distanceFromBoundary kadar ötede
    public static Vector3 HidingSpot(Collider obstacle, Vector3 hunter, float distanceFromBoundary)
    {
        Vector3 center = obstacle.bounds.center;
        float radius = Mathf.Max(obstacle.bounds.extents.x, obstacle.bounds.extents.z);
        Vector3 awayFromHunter = Flat(center - hunter).normalized;
        return Flat(center) + awayFromHunter * (radius + distanceFromBoundary);
    }

    // Saklanma noktası kullanılabilir mi? Engelin merkezinden noktaya çekilen çizgi başka bir şeye
    // (duvar, başka engel) çarpıyorsa nokta duvarın arkasında ya da bir engelin içindedir.
    static bool SpotIsFree(Collider obstacle, Vector3 spot)
    {
        Vector3 from = Flat(obstacle.bounds.center) + Vector3.up * spot.y;
        if (!Physics.Linecast(from, spot, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return true;
        return hit.collider == obstacle || hit.collider is CharacterController;
    }

    // Hide: en yakın saklanma noktasına Arrive ile git.
    // - Avcının aracın kendisinden daha yakın olduğu noktalar elenir (avcının kucağına koşmasın).
    // - Duvarın arkasına ya da başka engelin içine düşen noktalar elenir.
    // - chosen: şu an saklandığı engel. Yenisi en az switchMargin kadar yakın değilse engel değiştirmez
    //   (iki engel arasında gidip gelmesin).
    // Uygun nokta yoksa avcıdan kaçar. spot: seçilen nokta (hata ayıklama için).
    public static Vector3 Hide(Vehicle v, Vector3 hunter, Collider[] obstacles, float distanceFromBoundary,
                               float slowingRadius, float switchMargin, ref Collider chosen, out Vector3 spot)
    {
        Collider best = null;
        float bestScore = float.MaxValue;
        spot = v.Position;
        foreach (Collider obstacle in obstacles)
        {
            if (obstacle == null) continue;
            Vector3 candidate = HidingSpot(obstacle, hunter, distanceFromBoundary);
            candidate.y = v.Position.y;
            float myDistance = Flat(candidate - v.Position).magnitude;
            float hunterDistance = Flat(candidate - hunter).magnitude;
            if (hunterDistance < myDistance) continue;          // avcı oraya benden önce varır
            if (!SpotIsFree(obstacle, candidate)) continue;     // duvarın arkasında ya da engelin içinde

            float score = obstacle == chosen ? myDistance - switchMargin : myDistance;
            if (score < bestScore)
            {
                bestScore = score;
                best = obstacle;
                spot = candidate;
            }
        }
        chosen = best;
        if (best == null) return Flee(v, hunter);
        return Arrive(v, spot, slowingRadius);
    }

    // ---- Sürü davranışları (Hafta 9). Komşu listesi uzamsal ızgaradan gelir. ----

    // Separation (ayrılma): komşulardan uzaklaş; yakın komşu daha güçlü iter (1 / uzaklık)
    public static Vector3 Separation(Vehicle v, List<Vehicle> neighbors)
    {
        Vector3 force = Vector3.zero;
        foreach (Vehicle n in neighbors)
        {
            Vector3 away = Flat(v.Position - n.Position);
            float distance = away.magnitude;
            if (distance > 0f) force += away / (distance * distance);   // yön / uzaklık
        }
        return force * v.maxSpeed;
    }

    // Alignment (hizalanma): komşuların ortalama hızına uy
    public static Vector3 Alignment(Vehicle v, List<Vehicle> neighbors)
    {
        if (neighbors.Count == 0) return Vector3.zero;
        Vector3 average = Vector3.zero;
        foreach (Vehicle n in neighbors) average += n.Velocity;
        average /= neighbors.Count;
        return Flat(average - v.Velocity);
    }

    // Cohesion (birleşme): komşuların ağırlık merkezine git
    public static Vector3 Cohesion(Vehicle v, List<Vehicle> neighbors)
    {
        if (neighbors.Count == 0) return Vector3.zero;
        Vector3 center = Vector3.zero;
        foreach (Vehicle n in neighbors) center += n.Position;
        center /= neighbors.Count;
        return Seek(v, center);
    }

    // Engelden ve duvardan kaçınma: önde üç bıyık (feeler) ışını. Bir ışın engele değerse
    // yüzeyin normali yönünde, ne kadar derine girdiyse o kadar güçlü bir itme kuvveti üretilir.
    // Bıyık boyu hızla orantılıdır (Buckland): hızlıyken uzağa bakar, dururken hiç bakmaz.
    // Böylece saklanma noktasında duran araç önündeki engel yüzünden itilmez.
    // Oyuncu ve diğer CharacterController'lar engel sayılmaz; tetikleyiciler yok sayılır.
    public static Vector3 ObstacleAvoidance(Vehicle v, float feelerLength, float feelerAngle, LayerMask mask)
    {
        Vector3 force = Vector3.zero;
        float speed = v.Velocity.magnitude;
        if (speed < v.minTurnSpeed) return force;               // duruyor: kaçınacak bir şey yok
        float length = feelerLength * speed / v.maxSpeed;

        for (int i = -1; i <= 1; i++)                           // sol, orta, sağ bıyık
        {
            Vector3 direction = Quaternion.Euler(0f, i * feelerAngle, 0f) * v.Heading;
            if (!Physics.Raycast(v.Position, direction, out RaycastHit hit, length, mask,
                                 QueryTriggerInteraction.Ignore)) continue;
            if (hit.collider is CharacterController || hit.transform.IsChildOf(v.transform)) continue;

            float penetration = (length - hit.distance) / length;                  // 0: ucu değdi, 1: dibinde
            force += Flat(hit.normal).normalized * penetration * v.maxForce;
        }
        return force;
    }
}
