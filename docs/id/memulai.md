# Memulai

Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios. · [English](../en/getting-started.md)

![Layar peluncuran](../images/launch.png)

## Kebutuhan

- Windows 10 atau 11 64-bit (satu-satunya platform yang sudah diuji)
- .NET SDK 10
- GPU dengan DirectX 12. Grafis terintegrasi bisa: di Intel UHD 620 sekitar 55-60 fps pada Hemat dan 30 fps pada Sedang atau Tinggi.

Rust **tidak** diperlukan untuk mem-build game: inti native Three.Net sudah tersedia di paket NuGet `ThreeNet.Native`.

## Build, jalankan, tes

```bash
dotnet build BarudakBogor.slnx -c Release
dotnet run --project src/BarudakBogor.Game -c Release
dotnet test tests/BarudakBogor.Core.Tests
dotnet test tests/BarudakBogor.Core.Tests --filter "FullyQualifiedName~PrologueCanBePlayedThrough"
```

## Opsi baris perintah

| Opsi | Fungsi |
|---|---|
| `--capture <folder>` | Menjalankan tur terskrip, menyimpan tangkapan layar di tiap pemberhentian, lalu keluar. Gambar di dokumentasi berasal dari sini. |
| `--bench <file>` | Menyetir rute yang sama di tiap tingkat kualitas dan menulis FPS ke file teks. |

## Menit-menit pertama

1. Pilih karakter di menu utama, lalu **Main baru**.
2. Jalan ke penanda emas di samping Tugu Kujang dan tekan **E** untuk memulai "Tas Misterius".
3. Tekan **M** untuk peta. Klik tempat mana pun dan naik ojek ke sana dengan ongkos.
4. Tekan **Esc** untuk misi, karier, pengaturan dan daftar kontrol.

![Menu utama](../images/title.png)

## Pengaturan

- **Bahasa**: Indonesia atau Inggris, bisa diganti kapan saja.
- **Kualitas grafis**: Hemat, Sedang, Tinggi. Hemat merender di resolusi lebih rendah tanpa bayangan.
- **Suara** dan **volume**.

Simpanan dan pengaturan ada di `%AppData%\BarudakBogor`. Game menyimpan saat misi selesai, saat keluar, dan saat menekan **F5**.

## Android

Aplikasi Android (`src/BarudakBogor.Android`) butuh perangkat 64-bit (arm64) dengan Vulkan 1.1; Android 8.0 atau lebih baru.

```bash
dotnet workload install android
bash packaging/android/build-android.sh     # dist/out/BarudakBogor-<versi>.aab (Google Play) dan -android-arm64.apk
python packaging/android/adb_install.py dist/out/BarudakBogor-<versi>-android-arm64.apk --launch com.syubadubin.barudakbogor
```

- Skrip build menandatangani dengan kunci unggah di `~/.barudakbogor-signing` bila ada, dan dengan kunci debug SDK bila tidak.
- `adb_install.py` menyetujui dialog "pasang lewat USB" di EMUI, MIUI, dan ColorOS. Ia hanya menekan tombol konfirmasi dari pemasang yang menyebut nama aplikasi ini, tidak pernah tombol pasang dari daftar aplikasi rekomendasi.
- Kontrol sentuh: joystick virtual di kiri bawah, geser di bagian lain layar untuk memutar kamera, tombol aksi, lari, lompat (jalan kaki) serta gas, rem, klakson (di kendaraan). Antarmuka diskalakan agar tata letak 1280 x 720 muat di layar apa pun.
- Android hanya menawarkan grafis Hemat dan belum bersuara. Di tablet uji (Kirin 710, Mali-G51) game berjalan sekitar 3–5 fps, dan sesekali (setelah 8–10 menit) perangkat GPU "lost" lalu aplikasi tertutup.
- Tur tangkapan layar juga bisa dijalankan di perangkat: `adb shell am start -S -n com.syubadubin.barudakbogor/.MainActivity --ez capture true [--es only a,b] [--es quality Hemat]`, lalu `adb pull /sdcard/Android/data/com.syubadubin.barudakbogor/files/capture`.
- `packaging/android/frame_times.py` membaca waktu frame game yang sebenarnya dari SurfaceFlinger; `check_16k.py` memeriksa perataan halaman memori 16 KB yang diwajibkan Google Play.

Semua bahan listing Play Store (teks, grafis, kebijakan privasi, jawaban kuesioner) ada di `store/play`.

## Membuat ulang aset

```bash
blender --background --python assets/blender/build_all.py        # 46 model low-poly
blender --background --python assets/blender/optimize_rodin.py   # versi siap-pakai model Rodin
```

## Pemecahan masalah

| Gejala | Yang dilakukan |
|---|---|
| FPS rendah | Setel kualitas grafis ke Hemat; perkecil jendela. |
| Tidak ada suara | Tab pengaturan menampilkan alasannya bila perangkat audio tidak ditemukan. Game tetap jalan tanpa suara. |
| `DllNotFoundException: threenet_core` | Pulihkan paket NuGet (`dotnet restore`). |
