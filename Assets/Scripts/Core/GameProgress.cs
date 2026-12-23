using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Oyunun ilerlemesi: her odada geçen süreyi toplar ve son görev kazanılınca oyunu bitirir.
// Yakalanma sayısını CheckpointManager tutar. Ekrana bir şey çizmez (EndScreen bunu okur).
public class GameProgress : MonoBehaviour
{
    public CoreConsole console;             // Oda 5'in birinci kazanma yolu: çekirdek kilitlendi
    public Thief thief;                     // ikinci yol: hırsız yakalandı

    public float[] RoomTimes { get; } = new float[TaskList.Names.Length];   // sn
    public float TotalTime => RoomTimes.Sum();
    public bool Finished { get; private set; }

    void Update()
    {
        if (Finished) return;
        RoomTimes[CheckpointManager.Instance.CurrentRoom] += Time.deltaTime;
        if (console.Locked || thief.Caught) Finish();
    }

    void Finish()
    {
        Finished = true;
        Time.timeScale = 0f;                // oyun durur, ekranda yalnızca sonuç kalır
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
