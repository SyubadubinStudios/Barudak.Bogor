# Play Console · Konten aplikasi

Jawaban yang disarankan untuk **Kebijakan → Konten aplikasi**, semuanya berdasarkan kode di repo ini.
Periksa lagi sebelum mengirim: jawaban ini ikut dinilai Google.

## Kebijakan privasi

URL publik ke [privacy-policy.md](privacy-policy.md). Karena repo ini publik, halaman berkas di GitHub
sudah cukup, setelah di-push:
`https://github.com/SyubadubinStudios/Barudak.Bogor/blob/main/store/play/privacy-policy.md`.
Isi email kontak dulu (ganti `[EMAIL KONTAK PENGEMBANG]`).

## Iklan

**Tidak**, aplikasi tidak berisi iklan.

## Akses aplikasi

**Semua fungsi tersedia tanpa akses khusus** (tanpa login).

## Keamanan Data (Data safety)

| Pertanyaan | Jawaban |
|---|---|
| Apakah aplikasi mengumpulkan atau membagikan jenis data pengguna yang wajib dilaporkan? | **Tidak** |
| Apakah semua data pengguna dienkripsi saat dikirim? | Tidak berlaku: tidak ada data yang dikirim |
| Apakah pengguna bisa meminta data dihapus? | Tidak berlaku: data hanya ada di perangkat dan terhapus lewat *Hapus data* atau hapus instalasi |

Dasarnya: manifest tanpa `INTERNET` dan tanpa izin berbahaya. Satu-satunya izin adalah
`DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` bawaan AndroidX (diperiksa dengan `aapt2 dump permissions` pada
APK rilis). Tidak ada SDK analitik, iklan, atau pelaporan crash. Cadangan otomatis Android (`allowBackup`)
dijalankan Google, bukan pengembang, jadi tidak dilaporkan sebagai pengumpulan data.

## Rating konten (kuesioner IARC)

- Kategori: **Game**
- Kekerasan: **tidak ada**. Tidak ada pertarungan, senjata, darah, atau cedera. Warga selalu menghindari
  kendaraan dan tidak ada yang terluka. Kejar-kejaran di misi pembuka bersifat komedi (orang yang ingin
  merebut kembali tas yang tertinggal di angkot).
- Unsur menakutkan: **ringan**. Ada badai petir dan "Villa Misterius" berkabut di Puncak, tanpa gambar seram.
- Bahasa kasar: **tidak ada**. Ada celetukan Sunda yang jenaka, tanpa umpatan.
- Konten seksual, narkoba, alkohol, tembakau: **tidak ada**. Minuman di game adalah bandrek (jahe hangat).
- Perjudian (termasuk simulasi): **tidak ada**.
- Interaksi antarpengguna, berbagi lokasi, pembelian digital: **tidak ada**.
- Perkiraan hasil: Semua umur atau 7+. Hasil akhir ditentukan oleh IARC.

## Target audiens dan konten

- Kelompok usia yang disarankan: **13–15, 16–17, 18+**.
- Alasannya: game ini mengemudi kendaraan di kota terbuka dan berisi teks yang cukup panjang. Memilih
  kelompok di bawah 13 membuat aplikasi masuk **Kebijakan Keluarga** dengan syarat tambahan (peninjauan
  lebih ketat, materi grafis khusus anak). Kontennya sendiri aman untuk anak, jadi kelompok usia anak bisa
  ditambah nanti kalau memang diinginkan.
- "Apakah aplikasi bisa menarik perhatian anak secara tidak sengaja?": jawab jujur **Ya** (gaya visual
  kartun) dan pastikan listing tidak ditujukan untuk anak.

## Kategori dan detail toko

- Aplikasi atau game: **Game** · Kategori: **Petualangan**
- Gratis
- Email kontak: wajib, diisi pemilik akun. Situs web (opsional): halaman GitHub repo.

## Aplikasi berita, pelacakan kontak/COVID-19, aplikasi pemerintah, fitur keuangan, kesehatan

Semua **tidak**.

## Katalog perangkat (Rilis → Katalog perangkat)

Manifest sudah mewajibkan **Vulkan 1.1** dan **arm64-v8a**, jadi Play otomatis menyembunyikan game dari
perangkat tanpa keduanya. Sebaiknya tambahkan juga aturan **RAM minimal 3 GB** (lebih baik 4 GB).
Lihat catatan kinerja di [README.md](README.md).
