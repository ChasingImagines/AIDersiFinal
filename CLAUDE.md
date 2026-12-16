# AIDersiFinal

Unity 6000.3.23f1, URP, Input System. Bu projede Unity CLI (`unity`) ve Graphify (`graphify`) kullanılır.

## Ekip çalışması

Projede iki kişi çalışır: Yasin ve Ece. Birleştirme ve çakışmalardan Yasin sorumludur. İki taraf da Claude Code kullanır; bu kurallar ikisi için de geçerlidir.

### Dallar
- Herkes yalnızca kendi dalında çalışır ve commit atar: `Yasin`, `Ece`. Dal yoksa `main`'den açılır.
- **`main`'e doğrudan commit atılmaz.** `main`'e yalnızca birleştirme (merge) girer ve bunu Yasin yapar.
- İşe başlamadan önce `git fetch` yap. `main` ilerlediyse kendi dalına al (`git merge origin/main`) ve sonra devam et.
- İş bitince kendi dalını push et ve Yasin'e haber ver.

### Birleştirme (Yasin)
- Birleştirmeden önce `git diff main..<dal>` ile diğer kişinin dosyalarına bak. Çakışmada iki tarafın işini de koru, birini sessizce ezme.
- Birleştirdikten sonra Unity'yi aç: derleme hatasız mı, sahne açılıyor mu, Play modunda temel akış çalışıyor mu kontrol et. Ondan sonra push et.

### Ortak dosyalar
- Sahne (`Assets/Scenes`), prefab, `ProjectSettings/`, `InputSystem_Actions.inputactions` en çok çakışan dosyalardır. Değiştirmeden önce Yasin'e danış; aynı sahneyi iki kişi aynı anda düzenlemesin.
- Başkasının scriptlerini değiştirmeden önce danış. Yasin çakışma çözerken her dosyayı düzenleyebilir.

### Dosya düzeni
- Klasörler işleve göre ayrılır: `Assets/Scripts/{AI,Characters,Core,UI}`, `Assets/Scenes`, `Assets/Materials`. Kişiye özel klasör yoktur.
- Her asset `.meta` dosyasıyla birlikte commit edilir, taşınır ve silinir.
- Unity'nin ürettiği ama depoda izlenen dosyalar (örn. `ProjectSettings/SceneTemplateSettings.json`) commit edilir. Çekerken "untracked files would be overwritten" hatası çıkarsa yerel kopyayı kenara taşı, sonra çek.
- Unity'nin şablon dosyalarını (`Assets/Readme.asset`, `Assets/TutorialInfo/`) kimse bilerek karar vermeden silmesin ve commit etmesin.

## Araçlar

- Unity CLI komutları için `unity --help`.
- `graphify-out/` yerelde üretilir, commit edilmez.
