using UnityEngine;
using UnityEngine.InputSystem;

// YZ hata ayıklama görünümü (şartname §2.4): F1 ile açılır/kapanır.
// Durum yazısı, görüş konisi ve yol çizgisi bu bayrağa bakıp kendini gösterir veya gizler.
public class DebugView : MonoBehaviour
{
    public static bool Visible { get; private set; }

    void Update()
    {
        if (Keyboard.current.f1Key.wasPressedThisFrame) Visible = !Visible;
    }
}
