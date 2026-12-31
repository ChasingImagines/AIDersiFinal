<div align="center">

# LAST SHIFT

**Kapatılmış bir laboratuvarda geçen, düşmanları ve yardımcısı kendi kararını veren kısa bir gizlilik ve bulmaca oyunu.**

Unity 6 · URP · C#

</div>

## Hikâye

Laboratuvar yıllar önce kapatıldı ama içerideki nükleer çekirdek açık unutuldu. Bakımsız kalan robotlar bozuldu ve artık kimseyi tanımıyor.

Sen gönderilen teknisyensin: beş odayı geç, çekirdeğe ulaş ve onu kapat. Yanında eski bir destek dronu var.

## Odalar

Her odanın görevi ve yapay zekâsı farklıdır. Yakalanırsan ya da canın biterse yalnızca bulunduğun odanın başına dönersin.

### 1. Rehberlik

![Oyuncu dronu izleyip presin altından geçiyor](Docs/gif/oda1.gif)

Dron çıkışa giden yolu bilir: önden uçar, geride kalırsan bekler. Dikenlere ve inip kalkan prese dikkat et, altında kalan ezilir.

Asit havuzu kestirme gibi görünür ama can götürür. Yol bulma asidi pahalı zemin saydığı için dron seni uzun ama kuru yoldan götürür.

![Asit havuzuna giren oyuncu ve onu uyaran dron](Docs/gif/asit.gif)

### 2. Gizlilik

![Bekçi robot oyuncuyu görüp ateş ediyor](Docs/gif/oda2.gif)

İki bozuk robot devriye geziyor. Kırmızı ışık, gördükleri alandır. Koşarsan sesini duyup bakmaya gelirler; görürlerse nişan alıp ateş ederler. Güç konsolunu aç ve çıkışa ulaş. Tehlike yaklaşınca dron saklanacak yer gösterir.

### 3. Kovalamaca

![Oyuncu kaçak yaratıkları kovalıyor](Docs/gif/oda3.gif)

Üç deney yaratığı kaçmış. Senden uzaklaşır, engellerin arkasına saklanırlar. Duvarda gezen lazerlere değmeden onları köşeye sıkıştırıp yakala. Dron kaçış yollarını kapatır.

### 4. Sürü

On iki ateş böceği senden kaçar ama birbirinden ayrılmak istemez. Arkalarına geçip onları şarj alanına it, sonra iki şalteri aç.

### 5. Hırsız

![Oyuncu hırsıza karşı çekirdeği korumaya çalışıyor](Docs/gif/oda5.gif)

Çekirdeğin peşinde bir hırsız var. Hırsız kasaya dokununca konsol hazır olur: **E**'ye basılı tutup çekirdeği kapat. Hırsız elektrik panosunu bozarsa önce panoyu onarman gerekir. Çekirdeği alıp kaçarsa kapıya varmadan yakala.

Dronu kart ile kasa kapısı arasında nöbete gönderebilirsin. Kapattığın yolun yerine hırsız yeni bir plan yapar.

## Destek dronu

![Dron, canı azalan oyuncuya mavi ışık tutarak can veriyor](Docs/gif/dron.gif)

Dron her odada yanındadır ve ne zaman yardım edeceğine kendisi karar verir. Canın azalınca sana mavi bir ışık tutup can basar. Bunun bir sınırı var: göstergedeki **İlk yardım**, o odada daha ne kadar can verebileceğini söyler. Bitince dron yol göstermeye devam eder ama can veremez.

## Kontroller

| Tuş | Gamepad | İş |
|---|---|---|
| `W` `A` `S` `D` | Sol çubuk | Yürü |
| `Shift` | Sol çubuğa bas | Koş (gürültülü) |
| `C` / `Ctrl` | Sağ tuş (B / ○) | Sessiz yürü |
| `E` | Üst tuş (Y / △) | Kullan, yakala, dronla konuş |
| `F1` | | Yapay zekâ görünümü |
| `Enter` / `R` | | Başla / bitince yeniden oyna |

## Yapay zekâ

Oyunda **F1**'e basınca karakterlerin ne düşündüğü görünür: bekçinin görüş konisi ve durumu, hırsızın planı, dronun kararı ve yardım ihtiyacı hesabı.

![F1 görünümünde bekçinin durumu ve görüş konisi](Docs/gif/f1_bekci.gif)

| Karakter | Teknik | Nasıl davranır? |
|---|---|---|
| Bekçi robot | Durum makinesi (FSM), görme ve işitme | Devriye → Şüphelen → Kovala → Ara. Kovalarken senin gideceğin yeri tahmin eder. |
| Kaçak yaratık | Yönlendirme kuvvetleri (steering) | Uzaktayken dolaşır, yaklaşınca saklanır, dibine gelince kaçar. |
| Ateş böcekleri | Sürü davranışı (flocking) | Lider yoktur. Her böcek yalnızca komşularına bakar; komşular uzamsal ızgarayla bulunur. |
| Hırsız | Hedefe yönelik planlama (GOAP) | En ucuz planı seçer. Yolu kapanınca kendisi yeni plan yapar. |
| Destek dronu | Davranış ağacı ve bulanık mantık | Canına, tehlikenin uzaklığına ve ne kadar süredir ilerleyemediğine bakar; uyarır, müdahale eder, can verir. |
| Yol bulma | Unity NavMesh | Zemin maliyetini ve kapanan geçitleri hesaba katar. |

![F1 görünümünde hırsızın planı](Docs/gif/f1_hirsiz.gif)

*F1 görüntülerindeki düşük FPS, kare kare kayıt almaktan kaynaklanır.*

Yol bulma dışındaki teknikler hazır paket kullanılmadan [`Assets/Scripts/AI`](Assets/Scripts/AI) altında yazıldı. Her tekniği neden seçtiğimizi [Teknik ve Gerekçe](Docs/Teknik_ve_Gerekce.pdf) belgesinde, bağlantıları aşağıdaki şemada anlattık.

<details>
<summary>Yapay zekâ mimarisi şeması</summary>

![Yapay zekâ mimarisi](Docs/YZ_Mimari_Diyagrami.png)

</details>

## Çalıştırma

1. Depoyu indir: `git clone https://github.com/ChasingImagines/AIDersiFinal.git`
2. Unity Hub'da **6000.3.23f1** sürümüyle aç.
3. `Assets/Scenes/Main.unity` sahnesini aç ve Play'e bas.

Linux'ta oyun Vulkan ile çalışır; ekran kartının Vulkan desteklemesi gerekir.

## Klasörler

| Klasör | İçerik |
|---|---|
| [`Assets/Scripts/AI`](Assets/Scripts/AI) | Genel yapay zekâ kodu: FSM, davranış ağacı, bulanık mantık, GOAP, steering, algı |
| [`Assets/Scripts/Characters`](Assets/Scripts/Characters) | Oyuncu, bekçi, kaçak, sürü, hırsız ve dron |
| [`Assets/Scripts/Core`](Assets/Scripts/Core) | Kapılar, tuzaklar, konsollar, kayıt noktası |
| [`Assets/Scripts/UI`](Assets/Scripts/UI) | Göstergeler ve F1 görünümü |
| [`Art`](Art) | Blender modelleri ve onları üreten Python betikleri |
| [`Docs`](Docs) | Teknik belge, mimari şeması, model listesi |

## Ekip

**Yasin Öztürk** ve **Ece Sena Çetin**, "Dijital Oyunlarda Yapay Zekâ" dersi final projesi, 2026.
