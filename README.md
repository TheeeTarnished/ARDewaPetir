# AR Guntara

Aplikasi AR berbasis marker. Saat kamera HP diarahkan ke kode QR, muncul **Guntara, Penjaga Badai**: karakter orisinal dengan rambut awan, kain bermotif kawung, dan hiasan punggung yang terinspirasi busana wayang. Sentuh dia, dan petir menyambar tombaknya.

| QR terdeteksi | Disentuh | QR tegak (di layar) |
|---|---|---|
| ![Guntara di atas QR](docs/muncul.png) | ![Petir menyambar](docs/petir.png) | ![QR tegak](docs/tegak.png) |

*Gambar di atas diambil dari XR Simulation di Unity Editor.*

## Teknologi
- Unity 6000.6.3f1, Built-In Render Pipeline
- AR Foundation 6.6.2 (`ARTrackedImageManager`), ARKit (iOS), ARCore (Android)
- Model 3D dibuat dengan Python di Blender (`Tools/buat_guntara.py`)

## Cara mencoba
1. Cetak `Assets/Marker/MarkerQR.png` dengan ukuran 10 × 10 cm, atau tampilkan di layar lain.
2. Pasang aplikasinya, buka, dan izinkan akses kamera.
3. Arahkan kamera ke QR dari jarak sekitar 30-50 cm, lalu sentuh Guntara.

QR dikenali sebagai gambar (image tracking), jadi QR lain tidak akan memunculkan Guntara.

## Struktur
- `Assets/Scenes/ARMarker.unity`: scene utama
- `Assets/Scripts/PengaturMarker.cs`: petunjuk, deteksi marker, dan sentuhan
- `Assets/Scripts/Guntara.cs`: animasi karakter dan petir
- `Assets/Scripts/BerdiriTegak.cs`: karakter tetap tegak walau marker di dinding atau layar
- `Assets/Editor/BuatProjek.cs`: menyusun ulang scene, prefab, dan pengaturan
- `Assets/Tests/UjiDeteksiMarker.cs`: uji otomatis di XR Simulation

## Build
- **Android**: menu **Build > Android (APK)** di Unity.
- **iOS**: menu **Build > iOS (project Xcode)**, lalu kompilasi dengan Xcode atau workflow `build-ipa.yml`.
