// Beş görevin adı ve amacı. Görev yazısı (TaskHud) ve bitiş ekranı (EndScreen) buradan okur.
public static class TaskList
{
    public static readonly string[] Names = { "Rehberlik", "Gizlilik", "Kovalamaca", "Sürü", "Hırsız" };

    public static readonly string[] Goals =
    {
        "Dronu izle, çıkış kapısını aç (E)",
        "Bekçilere yakalanmadan reaktörü çalıştır (E), sonra kapıdan çık",
        "Kaçak yaratığı köşeye sıkıştır ve yakala (E)",
        "Ateş böceklerini şarj alanına sür, iki şalteri aç (E)",
        "Hırsız kaçmadan çekirdeği konsoldan kilitle ya da onu yakala (E)"
    };
}
