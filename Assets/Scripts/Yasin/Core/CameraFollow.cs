using UnityEngine;

namespace AIDersiFinal.Core
{
    /// <summary>Oyuncuyu yukarıdan, açılı bir kamerayla yumuşakça takip eder.</summary>
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] Vector3 offset = new Vector3(0f, 14f, -9f);
        [SerializeField] float smooth = 8f;

        void LateUpdate()
        {
            if (target == null) return;
            Vector3 desired = target.position + offset;
            transform.position = Vector3.Lerp(transform.position, desired, smooth * Time.deltaTime);
            transform.LookAt(target.position + Vector3.up);
        }
    }
}
