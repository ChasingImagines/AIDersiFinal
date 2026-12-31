# Last Shift: Gerekli Modeller

Mekân: yıllar önce kapatılmış, terk edilmiş bir nükleer laboratuvar. Robotlar bozuk, çekirdek hâlâ açık.
Görünüm: low-poly bilim kurgu, soluk gri ve lacivert yüzeyler, pas ve kir. Parlak renk yalnızca oyuncuya bilgi veren yerlerde kullanılır (lamba, lazer, tehlike).

Ölçüler sahnedeki yer tutuculardan alındı: genişlik × yükseklik × derinlik, metre.

**Öncelik:** 1 = oyunun görünüşünü en çok değiştirenler, 2 = oda nesneleri, 3 = süs.

## 1. Karakterler

| Model | Adet | Ölçü | Öncelik | Animasyon | Not |
|---|---|---|---|---|---|
| ✅ Teknisyen (oyuncu) | 1 | 1 × 2 × 1 | 1 | Durma, yürüme, koşma, eğilerek yürüme | Tulum, kask, sırt çantası. Mavi ağırlıklı: kamera uzakta, hemen seçilmeli |
| ✅ Bozuk güvenlik robotu (bekçi) | 1 model, sahnede 2 | yaklaşık 1,5 × 1,7 × 1,8 | 1 | Kodla: `GuardVisual` | Yapıldı: dört bacaklı paslı robot, kollarında çift namlulu silah. `Art/scripts/guard_robot.py` |
| ✅ Destek dronu | 1 | 0,5 × 0,3 × 0,5 | 1 | Gerekmez, pervane kodla dönebilir | Eski ama dost görünüşlü, camgöbeği ışık. Ön tarafı belli olmalı |
| ✅ Kaçak yaratık | 1 model, sahnede 3 | 0,8 × 1 × 0,8 | 1 | Kodla: `RunawayVisual` | Yapıldı: erimiş, çığlık atan deney hamuru. `Art/scripts/lab_creature.py` |
| ✅ Hırsız | 1 | 1 × 2 × 1 | 1 | Durma, yürüme, iş yapma, sersemleme | Kapüşonlu ya da maskeli, mor ağırlıklı. Menfezden geçerken alçalıyor |
| ✅ Ateş böceği | 1 model, sahnede 12 | 0,4 × 0,4 × 0,4 | 2 | Gerekmez | Parlayan küçük küre ya da minik dron. Az poligon: sayı performans ölçümünde 100'e çıkabilir |

## 2. Yapı parçaları (bütün odalar)

| Model | Ölçü | Öncelik | Not |
|---|---|---|---|
| ✅ Duvar paneli | 5 × 4 × 1, yan yana dizilir | 1 | Düz, turuncu panelli, ızgaralı; iç bölmeler tamamen turuncu. Kamera yukarıdan baktığı için üst yüzü de düzgün olmalı |
| ✅ Oda zemini | 28 × 28, oda başına tek parça | 1 | Ortası sade, 7 m'lik soluk plakalar. Yosun ve pas köşelerde. Küçük karo kullanılmaz: göz yoruyor |
| ✅ Menteşeli kapı kanadı | 0,3 × 3 × 4 | 1 | 5 kapıda aynı model. Menteşeden döner: pivot kenarda olmalı |
| Kapı kasası | 4 m açıklık, 4 m yükseklik | 2 | Lambası olursa kilitli ya da açık olduğu görülür (ek kod ister) |

## 3. Oda nesneleri

| Oda | Model | Adet | Ölçü | Öncelik | Not |
|---|---|---|---|---|---|
| 1 | ✅ Hidrolik pres | 1 | 1,5 × 3 × 4 | 1 | Tavandan inip ezer. Altı ağır metal, sarı-siyah şerit |
| 1 | ✅ Sızıntı birikintisi | 1 | 12 × 8 zemin | 2 | Yeşil, parlak sıvı. Model yerine materyal yeter. Yanına sızdıran bir varil |
| 1, 2, 4, 5 | Diken tuzağı | hazır | değişken | gerekmez | Dikenleri kod üretiyor, her boya uyuyor. Yalnızca metal materyal ister |
| 2 | ✅ Kapı güç konsolu | 1 | 2 × 2 × 2 | 2 | Lambası ayrı parça: kapalıyken kırmızı, açıkken yeşil |
| 2 | ✅ Siper: büyük sandık ya da sunucu kabini | 4 | 3 × 2,5 × 3 ve 2 × 2,5 × 4 | 1 | Bekçinin görüşünü kesiyor: yüksekliği 2,5 m kalmalı, içinden görünmemeli |
| 3 | ✅ Kırık deney tüpü ya da sütun | 3 | 1,6 × 4 × 1,6 | 2 | Kaçaklar arkasına saklanıyor: dolu bir gövde olmalı |
| 3 | ✅ Kafes ya da sandık | 2 | 2,5 × 1,5 × 2,5 | 2 | Lazerden de korur |
| 3 | ✅ Lazer kafası | 2 | 0,9 × 0,9 × 0,6 | 2 | Duvarda kayar. Işını kod çiziyor |
| 4 | ✅ Şalter kolu | 2 | 1 × 2 × 1 | 2 | Kırmızıdan yeşile dönen ve parlayan parça ayrı olmalı |
| 4 | ✅ Şarj alanı | 1 | 8 × 8, düz | 3 | Zeminde işaretli platform, tamamlanınca yeşile döner |
| 5 | ✅ Nükleer çekirdek | 1 | 1,2 × 1,2 × 1,2 | 1 | Hikâyenin merkezi: cam ve metal kafes içinde parlayan küre. Hırsız taşıyabilir |
| 5 | ✅ Çekirdek konsolu | 1 | 1 × 2 × 2 | 1 | Ekranı ya da lambası ayrı parça: gri, sarı, koyu kırmızı, yeşil |
| 5 | ✅ Elektrik panosu | 1 | 0,6 × 2 × 1,4 | 2 | Lambası ayrı parça: sağlamken yeşil, bozukken kırmızı |
| 5 | ✅ Kasa duvarı ve kasa kapısı | 1 takım | yaklaşık 6 × 3 × 6, kapı 2 × 3 × 0,3 | 2 | Kalın çelik. Kapı menteşeden döner |
| 5 | ✅ Havalandırma kanalı ve kapağı | 1 takım | kanal 1,2 × 0,8 × 6, kapak 1,5 × 0,8 × 1,5 | 2 | Hırsız içinden geçiyor |
| 5 | ✅ Kart anahtar | 1 | 0,6 × 0,1 × 0,9 | 3 | Uzaktan seçilsin diye gerçeğinden büyük |
| 5 | ✅ Siper: sunucu kabini, laboratuvar dolabı | 6 | 2 × 2,5 × 3 ve 3 × 2,5 × 2 | 1 | 2. odanın siper modelleri burada da kullanılabilir |

## 4. Süs (öncelik 3)

Yapıldı: yosun yığını, sarmaşık, parlayan bitki, mor kristal, sızıntı, zemin ızgarası, varil, boru demeti, kırık masa, hurda yığını.

Eklenebilir: devrilmiş sandalye, radyasyon ve "GİRİLMEZ" tabelası, sönük tavan lambası, hurda robot, yere saçılmış kâğıt.

Süsler duvar diplerine konur. Yürünen yere konursa NavMesh'i, saklanma yerlerini ve bekçilerin görüşünü değiştirir.

## 5. Modeli koyarken

1. Yer tutucunun çarpıştırıcısı, scriptleri ve ölçüsü kalır; yalnızca görünen kısım değişir. Böylece yapay zekâ davranışı bozulmaz.
2. Rengi kodla değişen nesnelerde (güç konsolu, şalter, çekirdek konsolu, elektrik panosu, pres, şarj alanı) scriptteki görünüm alanına yalnızca lamba parçası bağlanır. Bütün model bağlanırsa hepsi boyanır.
3. Karakterlerde pivot ayakta, yüz +Z yönünde olmalı. Oyuncu ve hırsızın alçalması şu an görünen kısmı ezerek yapılıyor; animasyonlu model gelince bu kod değişmeli.
4. Materyal URP/Lit olmalı. Model pembe görünürse materyali URP'ye çevrilmemiştir.
5. İndirilen her paketin adı, sahibi, bağlantısı ve lisansı aynı gün `CREDITS.md` dosyasına yazılır (dosya henüz yok, ilk modelle açılır).
6. Sahneyi aynı anda iki kişi düzenlemez.

## 6. Önerilen sıra

1. **Karakterler:** oyuncu, bekçi, dron, kaçak, hırsız.
2. **Yapı seti:** duvar, zemin, kapı, siper. Tek bir bilim kurgu paketinden alınırsa odalar birbirine uyar.
3. **Hikâye nesneleri:** çekirdek, konsollar, pres, kasa.
4. **Süsler ve ışık.**

Kaynak ararken önce CC0 lisanslı low-poly setlere bakın (ör. Kenney, Quaternius). Kendi modellerimiz Blender'da `Art/scripts/modelkit.py` ile yapılır: paslı turkuaz metal, pas, yosun ve parlak camgöbeği renkleri ortak olduğu için hepsi birbirine uyar.

**Stil kuralı:** yüzeyler büyük ve sade, ayrıntı köşelerde ve duvar diplerinde. Her yüzeye aynı benek ya da küçük parça konmaz; göz nereye bakacağını bilmeli.

### Modeli değiştirmek

1. Blender'da üret: `MODELS=Barrel blender -b --python Art/scripts/props.py` (`MODELS` yazılmazsa dosyadaki hepsi). Dosyalar: `rooms.py` duvar, zemin, kapı; `props.py` nesne ve süs; `characters.py` teknisyen, hırsız, dron, ateş böceği; `guard_robot.py` bekçi; `lab_creature.py` kaçak.
2. Unity'de **Last Shift > Modelleri hazırla**: materyali ve prefab'ı kurar.
3. **Last Shift > Odaları giydir**: modelleri yer tutucuların üstüne dizer. Süslerin yeri `RoomDresser.cs` içindeki listededir. Araç "Gorsel" ve "Susler" nesnelerini her seferinde yeniden kurar; bunlara elle ekleme yapılmaz.
