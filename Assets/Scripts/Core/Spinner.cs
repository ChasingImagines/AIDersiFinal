using UnityEngine;

// Verilen parçaları kendi eksenlerinde sürekli döndürür (dronun pervaneleri, çekirdek).
public class Spinner : MonoBehaviour
{
    public Transform[] parts;
    public float speed = 1400f;             // derece/sn

    void Update()
    {
        foreach (Transform part in parts) part.Rotate(0f, speed * Time.deltaTime, 0f, Space.Self);
    }
}
