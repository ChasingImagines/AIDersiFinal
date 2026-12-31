// Beş görevin adı ve amacı. Görev yazısı (TaskHud) ve bitiş ekranı (EndScreen) buradan okur.
public static class TaskList
{
    public static readonly string[] Names = { "Rehberlik", "Gizlilik", "Kovalamaca", "Sürü", "Hırsız" };

    public static readonly string[] Goals =
    {
        "Dronu izle, sızıntıdan uzak dur, kapıyı aç (E)",
        "Bozuk robotlara görünme, kapının gücünü aç (E) ve çık",
        "Üç kaçak yaratığı da köşeye sıkıştırıp yakala (E)",
        "Ateş böceklerini şarj alanına sür, iki şalteri aç (E)",
        "Nükleer çekirdeği konsoldan kapat ya da hırsızı yakala (E)"
    };
}
