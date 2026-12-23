# AR Dewa Petir

Aplikasi AR berbasis marker. Saat kamera HP diarahkan ke kode QR, muncul **dewa petir** yang memegang palu dan kapak. Desain karakternya orisinal, terinspirasi mitologi Nordik: rambut dan janggut merah berkepang, mantel bulu, sarung tangan besi, dan sabuk lebar. Sentuh dia, dan petir menyambar palunya.

| QR terdeteksi | Disentuh | QR tegak (di layar) |
|---|---|---|
| ![Dewa petir di atas QR](docs/muncul.png) | ![Petir menyambar](docs/petir.png) | ![QR tegak](docs/tegak.png) |

*Gambar di atas diambil dari XR Simulation di Unity Editor.*

## Teknologi
- Unity 6000.6.3f1, Built-In Render Pipeline
- AR Foundation 6.6.2 (`ARTrackedImageManager`), ARKit (iOS), ARCore (Android)
- Model 3D dibuat dengan Python di Blender (`Tools/buat_dewa_petir.py`)

## Cara mencoba
1. Cetak `QR_cetak_A4.pdf` dengan skala 100% (QR harus 10 × 10 cm), atau tampilkan di layar lain.
2. Pasang aplikasinya, buka, dan izinkan akses kamera.
3. Arahkan kamera ke QR dari jarak sekitar 30-50 cm, lalu sentuh karakternya.

QR dikenali sebagai gambar (image tracking), jadi QR lain tidak akan memunculkan karakternya.

## Struktur
- `Assets/Scenes/ARMarker.unity`: scene utama
- `Assets/Scripts/PengaturMarker.cs`: petunjuk, deteksi marker, dan sentuhan
- `Assets/Scripts/DewaPetir.cs`: animasi karakter dan petir
- `Assets/Scripts/BerdiriTegak.cs`: karakter tetap tegak walau marker di dinding atau layar
- `Assets/Editor/BuatProjek.cs`: menyusun ulang scene, prefab, dan pengaturan
- `Assets/Tests/UjiDeteksiMarker.cs`: uji otomatis di XR Simulation

## Build
- **Android**: menu **Build > Android (APK)** di Unity.
- **iOS**: menu **Build > iOS (project Xcode)**, lalu kompilasi dengan Xcode atau workflow `build-ipa.yml`.
