# AIDersiFinal

Unity 6000.3.23f1, URP, Input System. Bu projede Unity CLI (`unity`) ve Graphify (`graphify`) kullanılır.

## Ekip çalışması

Projede iki kişi çalışır. Birleştirme ve çakışmalardan Yasin sorumludur.

- Herkes kendi branch'inde çalışır (ör. `Yasin`); `main`'e birleştirmeyi Yasin yapar.
- Klasörler işleve göre ayrılır: `Assets/Scripts/{AI,Characters,Core,UI}`, `Assets/Scenes`, `Assets/Materials`. Kişiye özel klasör yoktur.
- Başkasının klasöründeki dosyaları ve ortak sahne/prefab/ayarları değiştirmeden önce Yasin'e danış. Yasin çakışma çözerken her dosyayı düzenleyebilir.
- Her asset `.meta` dosyasıyla birlikte commit edilir, taşınır ve silinir.

## Araçlar

- Unity CLI komutları için `unity --help`.
- `graphify-out/` yerelde üretilir, commit edilmez.
