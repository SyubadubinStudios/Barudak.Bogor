# Paket Google Play · Barudak Bogor

Semua yang perlu diunggah ke Play Console untuk rilis pertama di Android.

| Bagian Play Console | Bahan | Catatan |
|---|---|---|
| Rilis → Pengujian tertutup / Produksi | `dist/out/BarudakBogor-<versi>.aab` | Dibuat oleh `packaging/android/build-android.sh`, ditandatangani kunci unggah |
| Listing toko utama (id-ID, default) | [listing-id.md](listing-id.md) | Nama, deskripsi singkat & lengkap, catatan rilis, kategori |
| Terjemahan (en-US) | [listing-en.md](listing-en.md) | |
| Ikon aplikasi 512 × 512 | `graphics/icon-512.png` | PNG penuh tanpa sudut membulat (Play membulatkannya sendiri) |
| Feature graphic 1024 × 500 | `graphics/feature-graphic-1024x500.png` | Dari key art dengan nama dan tagline |
| Screenshot tablet 7" & 10" (dan ponsel) | `graphics/screenshots/*.png` | 1920 × 1200, diambil dari game yang berjalan di tablet Android sungguhan |
| Kebijakan privasi | [privacy-policy.md](privacy-policy.md) | Isi email kontak dulu, lalu pakai URL GitHub-nya |
| Konten aplikasi (Data safety, rating, target audiens, iklan) | [app-content.md](app-content.md) | Jawaban kuesioner |
| Detail toko → kontak | (pemilik akun) | Email wajib |

## Langkah

1. **Akun pengembang** Google Play (sekali bayar USD 25) atas nama Syubadubin Studios. Akun pribadi yang
   baru wajib menjalankan **pengujian tertutup dengan minimal 12 penguji selama 14 hari** sebelum boleh
   rilis ke produksi.
2. **Buat aplikasi** di Play Console: nama *Barudak Bogor*, bahasa default Indonesia, Game, Gratis.
   ID paketnya `com.syubadubin.barudakbogor` dan tidak bisa diganti setelah unggahan pertama.
3. **Bangun AAB bertanda tangan:**

   ```bash
   bash packaging/android/build-android.sh            # versi diambil dari Directory.Build.props
   ```

   Skrip memakai kunci unggah di `~/.barudakbogor-signing/upload.jks` dan kata sandinya di
   `upload-password.txt` di folder yang sama (bisa diganti lewat `BB_KEYSTORE`, `BB_KEYSTORE_PASSWORD`,
   `BB_KEY_PASSWORD`). Hasilnya `dist/out/BarudakBogor-<versi>.aab` (untuk Play) dan
   `dist/out/BarudakBogor-<versi>-android-arm64.apk` (untuk dipasang langsung).
   **Naikkan `<ApplicationVersion>` (versionCode)** di
   `src/BarudakBogor.Android/BarudakBogor.Android.csproj` sebelum setiap unggahan; Play menolak versionCode
   yang pernah dipakai. Sekarang nilainya 8.
4. **Periksa paket** sebelum diunggah:

   ```bash
   python packaging/android/check_16k.py dist/out/BarudakBogor-<versi>.aab   # halaman memori 16 KB (wajib Play)
   ```

5. **Play App Signing:** biarkan Google membuat kunci penandatanganan aplikasi. `upload.jks` adalah
   **kunci unggah**. **Cadangkan `upload.jks` dan `upload-password.txt`** ke tempat aman di luar repo
   (pengelola kata sandi, drive terenkripsi). Kalau hilang, kunci unggah bisa di-reset lewat dukungan
   Play, tapi prosesnya beberapa hari. Jangan pernah commit keduanya.
6. Isi **listing**, **grafis**, dan **konten aplikasi**, lalu unggah AAB ke *Pengujian tertutup* dulu.
7. **Katalog perangkat:** manifest sudah mewajibkan Vulkan 1.1 dan arm64. Tambahkan aturan RAM minimal
   3 GB (lebih baik 4 GB).

## Memasang APK di perangkat uji

```bash
python packaging/android/adb_install.py dist/out/BarudakBogor-<versi>-android-arm64.apk --launch com.syubadubin.barudakbogor
```

Skrip ini menyetujui sendiri dialog "pasang lewat USB" di ROM seperti EMUI, MIUI, dan ColorOS. Ia hanya
menekan tombol konfirmasi dari pemasang yang menyebut nama aplikasi ini, dan tidak pernah menekan tombol
"pasang" yang berulang di daftar rekomendasi aplikasi (halaman sukses EMUI menawarkan aplikasi lain).
APK rilis ditandatangani kunci unggah, sedangkan build uji (`dotnet build`) memakai kunci debug. Android
menolak menimpa yang satu dengan yang lain; copot dulu aplikasinya (simpanannya ikut terhapus).

## Catatan jujur (baca sebelum rilis)

- **Kinerja.** Di tablet uji (Huawei MatePad SE 11", Kirin 710, Mali-G51, Android 10) game berjalan sekitar
  **3–5 fps** di kualitas Hemat (median 200–300 ms per frame), diukur dengan `packaging/android/frame_times.py`. Itu belum layak disebut
  nyaman dimainkan. Penyebabnya GPU (CPU tidak penuh); catatan Three.Net 0.12.3 menyebut sekitar 140 ms per
  frame di GPU ini bahkan pada 576 × 360. GPU yang lebih kuat (Adreno 6xx/7xx, Mali-G7x ke atas) belum
  diuji. Sebaiknya uji tertutup di beberapa ponsel kelas menengah ke atas dan batasi katalog perangkat
  sebelum produksi.
- **Crash sesekali.** Dua kali dalam sekitar 25 menit uji, GPU tablet "lost" setelah 8–10 menit berjalan
  (sekali di Sedang, sekali di Hemat saat malam hujan) dan engine menghentikan aplikasi
  (`Device::poll: Parent device is lost`). Pengulangan adegan yang sama tidak crash, jadi belum bisa
  direproduksi dengan pasti. Perlu perbaikan di Three.Net (memulihkan perangkat, bukan abort).
- **Hanya kualitas Hemat di Android.** Di tablet uji, Sedang (bayangan + bloom) membuat GPU "lost" dalam
  hitungan detik dan engine menghentikan aplikasi, jadi Android dibatasi ke Hemat (`Settings.MaxQuality`).
- **Tanpa suara.** Audio Android masih dimatikan (abort `ndk-context` di Three.Net).
- **Belum diuji di Google Play.** Tablet uji tidak punya layanan Google Play, jadi pemasangan dari Play,
  Play App Signing, dan laporan pra-peluncuran baru bisa dilihat setelah unggahan pertama.

## Membuat ulang grafis

```bash
python packaging/android/make_store_graphics.py
```

Membuat ikon peluncur Android (biasa, bulat, adaptif) dan `icon-512.png` dari `assets/art/icon.png`, serta
feature graphic dari `docs/marketing/art/key_art_landscape.png` dengan font game.

Screenshot berasal dari tur tangkapan layar yang berjalan di tablet:

```bash
adb shell am start -S -n com.syubadubin.barudakbogor/.MainActivity --ez capture true --es only tugu-kujang,ramai-kota,... --es quality Hemat
adb pull /sdcard/Android/data/com.syubadubin.barudakbogor/files/capture
```

Seperti di desktop, tur ini tidak pernah menyentuh simpanan atau pengaturan pemain.
