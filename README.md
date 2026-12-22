# AR Tata Surya

Aplikasi AR berbasis marker. Saat kamera HP diarahkan ke marker, tata surya mini muncul di atasnya: 8 planet mengorbit Matahari, dan setiap planet bisa disentuh untuk melihat faktanya.

| Marker terdeteksi | Planet disentuh |
|---|---|
| ![Tata surya di atas marker](docs/muncul.png) | ![Info Jupiter](docs/info.png) |

*Gambar di atas diambil dari XR Simulation di Unity Editor.*

## Teknologi
- Unity 6000.6.3f1, Built-In Render Pipeline
- AR Foundation 6.6.2 (`ARTrackedImageManager`), ARKit (iOS), ARCore (Android)
- Tekstur planet dibuat secara prosedural dengan Python (`Tools/buat_tekstur.py`)

## Cara mencoba
1. Cetak [marker](docs/marker.jpg) dengan ukuran **20 × 20 cm** (garis skala di gambar harus tepat 40 mm).
2. Pasang aplikasinya, buka, dan izinkan akses kamera.
3. Arahkan kamera ke marker dari jarak sekitar 40–60 cm, lalu sentuh salah satu planet.

Kalau ukuran cetaknya lain, ubah *Physical Size* di `Assets/Marker/PustakaMarker.asset`.

## Struktur
- `Assets/Scenes/ARMarker.unity`: scene utama
- `Assets/Scripts/PengaturMarker.cs`: petunjuk, deteksi marker, dan sentuhan planet
- `Assets/Scripts/Orbit.cs`: revolusi dan rotasi planet
- `Assets/Editor/BuatProjek.cs`: menyusun ulang scene, prefab, dan pengaturan secara otomatis
- `Assets/Tests/UjiDeteksiMarker.cs`: uji otomatis di XR Simulation

## Build
- **Android**: menu **Build > Android (APK)** di Unity.
- **iOS**: menu **Build > iOS (project Xcode)**, lalu kompilasi dengan Xcode atau workflow `build-ipa.yml`.

Marker: `marker_aruco_optitrack_vuforia` dari materi kuliah. Jarak dan ukuran planet disederhanakan, tidak sesuai skala.
