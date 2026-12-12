# Progress — Barudak Bogor

Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios.

Roadmap ada di [PLAN.md](PLAN.md). Entri terbaru di atas.

## 2026-12-12 — Installer Android (AAB + APK bertanda tangan) dan paket publikasi Google Play

Diverifikasi dengan **93 tes Core (lulus semua)**, build Release desktop, `build-android.sh` yang menghasilkan AAB dan APK bertanda tangan kunci unggah (diperiksa `jarsigner`/`apksigner`, 86 pustaka ELF rata 16 KB, tanpa izin INTERNET), serta uji langsung di tablet Huawei MatePad SE 11" (AGS6-W09, Kirin 710, Mali-G51, Android 10): pasang otomatis, layar muat, menu judul, sentuhan, jalan kaki, kamera, dan tur tangkapan layar.

- **Build & tanda tangan (`BarudakBogor.Android.csproj`, `packaging/android/build-android.sh`)**: Release membuat `aab;apk` sekaligus; tanda tangan kunci unggah lewat `AndroidKeyStorePath` dengan kata sandi dari `BB_KEYSTORE_PASSWORD`/`BB_KEY_PASSWORD`. Kunci unggah RSA 4096 dibuat di `~/.barudakbogor-signing` (di luar repo). versionCode 8, versionName dari `Directory.Build.props` (kini 0.5.1, sebelumnya tertinggal di 0.4.0), minSdk 26. Manifest mewajibkan Vulkan 1.1, menandai `isGame`, ikon mipmap biasa/bulat/adaptif. Workflow rilis memakai skrip yang sama; AAB diunggah sebagai artefak terpisah dan tidak ikut rilis GitHub.
- **Pasang otomatis (`packaging/android/adb_install.py`)**: menyetujui dialog "pasang lewat USB" EMUI/MIUI/ColorOS. Tombol hanya ditekan bila semua yang tampil milik pemasang, toko seperti AppGallery menyebut nama aplikasi ini, dan id tombolnya unik (tombol PASANG di daftar rekomendasi berbagi satu id). Halaman sukses ditutup dengan Back, bukan ketukan.
- **Perbaikan Android (`MainActivity.cs`)**:
  - Model GLB tidak pernah terekstrak sejak port Android: jalur aset di paket adalah `Models/…`, bukan `Assets/Models/…`, sehingga pemain, kendaraan, dan landmark tidak tampil.
  - Ketukan dari adb/aksesibilitas (tool type Unknown) kini diteruskan sebagai jari.
  - `OnPause` menyimpan game (`MainView.Suspend`), tombol Keluar menutup aktivitas, layar tetap menyala, dan orientasi lanskap dua arah.
  - Stempel ekstraksi aset diambil dari versi paket, bukan string tetap.
  - Tur tangkapan layar bisa dijalankan lewat extra intent (`--ez capture true`) dan disimpan pada piksel layar penuh.
- **Antarmuka di layar kecil (`MainView.Touch.cs`)**: semua lapisan di atas gambar 3D diskalakan agar tata letak 1280 x 720 muat (1097 x 686 unit di tablet 1920 x 1200). Sebelumnya teks layar muat, baris simpanan di judul, dan kredit terpotong. Label versi diambil dari assembly (sebelumnya tertulis "V0.1").
- **Three.Net 0.12.3** (desktop dan Android): spesialisasi fitur shader dan daftar lampu per objek untuk GPU mobile; tanpa perubahan ABI.
- **Kualitas di Android dibatasi ke Hemat (`Settings.MaxQuality`)**: di tablet uji, renderer yang dibangun ulang untuk Sedang (bayangan + bloom) kehilangan perangkat GPU dalam ~13 detik dan engine menghentikan aplikasi (`Device::poll: Parent device is lost`, SIGABRT). Pengaturan lama yang lebih tinggi diturunkan saat dimuat.
- **Paket Play Store (`store/play`)**: README daftar periksa, listing id/en (deskripsi singkat 79 karakter, lengkap ±2.450), kebijakan privasi dwibahasa, jawaban konten aplikasi (Data safety: tidak ada data; IARC; target 13+), `icon-512.png`, feature graphic 1024 x 500, dan screenshot 1920 x 1200 dari tablet. Grafis dibuat ulang dengan `packaging/android/make_store_graphics.py`; `check_16k.py` dan `frame_times.py` ditambahkan.

Catatan jujur:

- **Kinerja belum layak.** Di tablet uji game berjalan sekitar **5 fps** di Hemat tanpa model (median 200 ms per frame dari SurfaceFlinger) dan **3,3 fps** setelah model GLB ikut tergambar (median 300 ms). GPU penuh, CPU tidak. GPU lain belum diuji. Rilis produksi sebaiknya menunggu uji tertutup di ponsel yang lebih kuat.
- **Crash sesekali.** Selain di Sedang, GPU juga "lost" sekali di Hemat setelah ~9 menit tur (adegan malam hujan) dan engine abort. Mengulang adegan itu saja tidak crash. Perbaikannya ada di Three.Net: pulihkan perangkat, jangan abort.
- **Screenshot Play** diambil di Hemat pada tablet: menu utama (dari `screencap`), Tugu Kujang, jalur lingkar, becak/delman/ojek, pemberi misi, Pasar Anyar, ojol malam hujan, dan peta. Tur yang disaring dengan `--es only` kehilangan urutan antar-shot (kolam, stasiun, karaoke, dan kabut Puncak memperlihatkan pemain di atas motor di tengah sungai), jadi shot itu tidak dipakai.
- **Kecelakaan saat uji: skrip pasang versi pertama ikut memasang empat aplikasi lain** (WPS Office, MetaTrader 5, TikTok Lite, DANA) dari daftar "Anda mungkin suka" di halaman pemasang EMUI, karena menekan setiap tombol berlabel "PASANG". Keempatnya langsung dicopot lagi dan skripnya diperketat seperti di atas. Delapan aplikasi lain yang terpasang 11 Desember pukul 23:11–23:15 WIB terjadi sebelum skrip ini pertama kali jalan, jadi tidak disentuh.
- Tablet uji masih memegang build bertanda tangan kunci debug. APK rilis (kunci unggah) tidak bisa menimpanya tanpa mencopot aplikasi lebih dulu, yang ikut menghapus simpanan, jadi itu tidak dilakukan.
- Tablet tidak punya layanan Google Play, jadi pemasangan dari Play belum bisa diuji. Audio Android tetap mati.

## 2026-12-04 — Perbaikan trotoar, ketinggian pijakan warga, & tabrakan OBB kendaraan (`v0.5.1`)

Diverifikasi dengan **93 tes Core (lulus semua)**, build Release, serta verifikasi visual `--capture` pada ruas jalan dan trotoar kota Bogor. Dirilis sebagai `v0.5.1`.

- **Penyatuan tinggi trotoar & pijakan warga (`Roads.cs`, `Terrain.cs`, `Population.cs`, `ChunkBuilder.cs`)**: `Roads.SurfaceAt` kini memakai uji poligon quad eksak (`PointInQuad`) terhadap geometri trotoar yang sama persis dengan `ChunkBuilder`, mengembalikan elevasi puncak trotoar (`RoadLift + SidewalkCurbHeight`) agar kaki pejalan kaki maupun pemain menapak rata tanpa pernah tenggelam. `Population.PlaceOnKerb` menggunakan `SampleSection` dan otomatis memilih sisi jalan yang bertrotoar.
- **Penempatan trotoar bebas tumpang tindih peta nyata (`Roads.cs`, `WorldGenerator.cs`, `ChunkBuilder.cs`)**: `RoadNetwork.BuildSidewalks` memvalidasi sisi kiri & kanan tiap setengah segmen jalan secara terpisah—menolak trotoar yang menabrak aspal ruas lain (seperti median jalur ganda Jl. Pajajaran dan cabang Y), cakram simpang, jembatan, air, bangunan OSM, atau tikungan melintir (`IsConvexQuad`), menghapus potongan tunggal yatim, serta menambahkan dinding luar (*skirt*) dan tutup ujung (*end-cap*) solid.
- **Deteksi tabrakan OBB pemain vs kendaraan (`Vehicle.cs`, `GameSession.cs`, `Population.cs`, `StoryMissions.cs`)**: menambahkan dimensi `HalfLength`/`HalfWidth` sesuai model 3D bumper-ke-bumper, mengganti tabrakan lingkaran di `ResolveTrafficContacts` menjadi **Circle-vs-OBB** saat berjalan kaki dan **OBB-vs-OBB (SAT)** saat mengemudi agar tidak lagi menembus bagian depan/belakang mobil, serta menyesuaikan jarak interaksi kendaraan, tabrakan KRL, lalu lintas, dan jalur salip pengejar prolog.

## 2026-12-04 — Rigging ulang Rodin 17-tulang, penyempurnaan model/rig/animasi Blender, musik Pop Sunda ala Doel Sumbang & penempatan NPC berbasis lokasi (sesi 13)

Diverifikasi dengan **90 tes Core (lulus semua)**, build Release Desktop & Android APK bertanda tangan (`arm64-v8a`, AOT, `v0.5.0`, `AssetVersion = 0.5.0-sunda-bogor3d`) tanpa galat, tur tangkapan layar penuh `--capture docs/images`, serta paket konten marketing & 6 karya 2D GPT Image Flare di `docs/marketing/`. Dirilis sebagai `v0.5.0`.

- **Rigging ulang 15 model Rodin HD & upgrade kerangka 17 tulang (`rig_rodin.py`, `rig_bones.py`)**:
  - Memperbaiki jalur 7 pemberi misi Rodin berpose A (`npc_mang_udin` s.d. `npc_mang_jagung`) dan menaikkan detail mesh menjadi `3000` segitiga halus. Seluruh 15 karakter Rodin kini memiliki potongan & sendi tersembunyi untuk lutut (`shin_l`/`shin_r`), siku (`forearm_l`/`forearm_r` untuk pose T), serta kepala/leher bersih (untuk pose A).
  - Kerangka `rig_bones.py` ditingkatkan dari 12 menjadi **17 tulang** (menambah klavikula `shoulder_l/r`, leher `neck`, dan telapak kaki `foot_l/r`) dengan penurunan bahu terpisah (tanpa kerut bahu) serta skinning rok/sarung (`hero_mumu`, `hero_aceng`, `npc_ibu`) agar kain tidak sobek saat berlari/duduk. Seluruh 10 klip animasi (`idle`, `walk`, `run`, `sit` berloop, `jump`, `swim`, `tread`, `fish`, `badminton`, `sing`) ditulis ulang dengan biomekanik halus (ayunan pinggul, rotasi bahu-panggul berlawanan, heel-strike/toe-off).
- **Penyempurnaan 45 model Blender, artikulasi & PBR baking (`characters.py`, `common.py`, `animals.py`, `water.py`, `vehicles.py`)**:
  - 12 NPC Blender (+ 5 fallback hero) ditambah sendi lutut & siku, bahu membulat, detail wajah (hidung, telinga, alis, mulut), dan kostum khas Bogor lebih kaya (sepatu besar/dasi kupu-kupu/pom-pom badut, gitar pengamen, HT & epolet polisi, keranjang penuh PKL, rompi reflektor ojol).
  - Kendaraan ditambah wiper kaca depan (`wiper_l`/`wiper_r`) yang aktif otomatis saat hujan, garpu setang motor (`steer_f`) yang ikut berbelok, pedal kayuh becak (`crank`) yang berputar, serta kepala & ekor kuda delman yang mengangguk dan mengibas.
  - Hewan & kehidupan air diperhalus dengan kaki berkaki-sendi & paha membulat pada quadruped, sayap berlapis merpati & sayap berartikulasi pada ayam/bebek, sirip dada pada ikan, tempurung kura-kura 12 segmen, kepala terpisah & sisik punggung buaya, serta daun teratai 16 sisi yang mulus. Seluruh 45 model dipanggang PBR ulang tanpa menimpa model Rodin.
- **Animasi prosedural menyeluruh (`EntityRenderer.cs`)**: memperluas `HumanParts`, `AnimalParts`, dan `WheelParts` untuk menggerakkan lutut/siku semua NPC & pengendara, kepala/lambaian pemberi misi saat didekati, perilaku spesies hewan (terbang & mematuk merpati, kepakan ayam kaget, lari kencang quadruped, goyangan S ikan, dayung kura-kura, buaya mengayun kepala & ekor), getaran idle mesin, serta wiper mobil saat hujan.
- **Musik dalam game diganti Pop Sunda ala Doel Sumbang (`Music.cs`, `GameAudio.cs`, `Minigames.cs`)**:
  - `Day()` (102 BPM, D minor/F mayor), `Night()` (76 BPM balada akustik malam/hujan), `PopSundaRadio()` (118 BPM joged Pop Sunda di radio angkot), dan `Fanfare` suling-akustik Pop Sunda—memadukan gitar akustik, kacapi Sunda, piano elektrik hangat, bass pop, kendang Sunda + drum pop, dan melodi suling bercengkok. Label mini-game diperbarui ke `Karaoke Pop Sunda`.
- **Penempatan NPC kontekstual lokasi, waktu, cuaca & peran (`Population.cs`, `LifeTests.cs`)**:
  - Menambahkan klasifikasi zona lokasi berbasis POI & distrik (`LocationZoneAt`, `LocationCrowdFactor`, `DrawRoleForLocation`): `Civic` (Balai Kota/Istana/Museum -> PNS/Pegawai/Polisi jam kerja), `Transit` (Stasiun/Terminal -> lonjakan jam sibuk Sopir/Ojol/Pegawai/PKL), `School` (Sekolah Bina Insani -> lonjakan jam masuk/pulang anak sekolah & ibu menunggu), `Campus` (IPB -> Mahasiswa), `Market` (Pasar Anyar/Bogor -> Pedagang/PKL/Ibu pagi), `Culinary` (Suryakencana -> puncak pagi & kuliner malam), `Mall` (Botani/BTM/dll -> ramai siang-malam), `ParkLandmark`, `Worship`, `Highland`, `Hangout`, dan `Kampung`.
  - **Pengecualian karakter warna-warni & hewan**: `IsColorfulNpc` (`Badut`, `Pengamen`, `AnakPunk`) dan hewan (`wantedStrays` & zona hewan) dikecualikan dari pengurangan cuaca ekstrem, jadwal sempit, dan paksa berteduh agar tetap memberi warna ceria pada game sementara warga realistis lainnya mengikuti jam, lokasi, dan cuaca Bogor.

## 2026-12-04 — Rekonstruksi 3D Bogor nyata: DEM elevasi SRTM, 46 ribu bangunan OSM, arsitektur distrik & 7 landmark baru (sesi 12)

Diverifikasi dengan **89 tes Core (lulus semua)**, build Release Desktop & Android APK bertanda tangan (`arm64-v8a`, AOT, 29,3 MB, `AssetVersion = 0.4.1-bogor3d`) tanpa galat, serta tangkapan layar `--capture` (`tugu-kujang`, `stasiun`, `botani-square`, `suryakencana`, `lawang-suryakencana`, `air-mancur`, `kampus-ipb`, `ramai-kota`, `jalan-raya-puncak`). Perangkat Android tidak sedang terpasang via USB saat verifikasi akhir sehingga APK terbaru siap langsung di-install saat perangkat tersambung.

- **Peta elevasi DEM nyata 40 km x 40 km (`bogor_dem.bin`)**: `tools/osm/build_dem.py` mengunduh ubin elevasi publik AWS Mapzen Terrarium (SRTM/NASADEM) untuk seluruh kawasan Bogor–Sentul–Dramaga–Salak–Puncak (`257 x 257` uint16, 129 KB, rentang `38,3 m .. 2.974,2 m`: Sentul ~153 m, Situ Gede ~188 m, Stasiun Bogor ~248 m, Tugu Kujang ~265 m, Ciawi ~464 m, Puncak Pass ~904 m). `Terrain.cs` memuat `bogor_dem.bin` sebagai sumber topografi utama dengan mikro-relief organik di luar kota.
- **46.705 tapak bangunan nyata dari OpenStreetMap (`bogor_buildings.txt`)**: `tools/osm/build_buildings.py` mengekstrak tapak, orientasi, tinggi, dan kategori bangunan nyata dari Overpass API (ODbL) untuk Pusat Kota Bogor (39.303), Dramaga (5.807), Sentul (126), dan Cisarua/Puncak (1.469). `WorldGenerator.PlaceRealBuildings` menempatkan bangunan nyata terlebih dulu sebelum pengisian prosedural, dengan reservasi bersih di sekitar sungai, rel, dan landmark.
- **Arsitektur distrik khas Bogor (`Pecinan` & `Kolonial`)**: menambah `BuildingStyle.Pecinan` (kawasan Suryakencana — plester krem/okre, lis merah-emas, jendela krepyak kayu jati, pintu lipat, dan kanopi 3D merah-emas) dan `BuildingStyle.Kolonial` (kawasan Taman Kencana / Jalak Harupat — dinding putih kapur, jendela tinggi berkrepyak hijau, lis plester, pondasi batu kali, dan atap genteng curam) di `WorldMap.cs`, `WorldGenerator.cs`, `Textures.cs` (atlas diperluas ke `2048 x 1024`), dan `ChunkBuilder.cs`.
- **7 landmark ikonik Bogor buatan Blender 5.2 (PBR-baked)**: memodelkan ulang secara manual (dipandu referensi visual Street View tanpa menyimpan/mendistribusikan data Google) dan memanggang palet PBR 1-draw-call di `assets/blender/landmarks.py` & `props.py`: `stasiun_bogor` (fasad Indische 1881 + jam dinding), `botani_square` (dinding tirai kaca & aksen hijau), `btm_bogor` (podium batu bertingkat + atrium kaca), `terminal_baranangsiang` (atap peron biru + gerbang), `air_mancur_bogor` (bundaran kanstin hitam-putih + air mancur bertingkat), `rektorat_ipb` (Gedung Andi Hakim Nasoetion + atap piramida), dan peningkatan `tugu_kujang` lengkap dengan koloni **Tepas Salapan** dan gundukan taman kanstin.
- **Perbaikan stabilitas jembatan & permukaan jalan di topografi curam**: menyelaraskan dek jembatan yang bertemu di tepi sungai (`WorldGenerator.BuildCrossings`) dan mengganti sampling titik `_raised` di `Roads.BuildSurfaces` dengan bounding-box sel grid agar tidak pernah melompati sudut sel pada jalan diagonal berlereng.

## 2026-11-24 — Peningkatan grafis PBR, kota Bogor realistis, fisika & animasi, serta keramaian dinamis (sesi 11)

Diverifikasi dengan 88 tes Core (lulus), build Release Desktop & Android (`arm64-v8a`, AOT) tanpa galat, tangkapan layar `--capture` (`ramai-kota`, `tugu-kujang`, `jalan`, `malam-hujan`, `warga-polisi`), serta uji jalan langsung di tablet Android (`AGS6-W09`, Vulkan). Dirilis sebagai 0.4.0.

- **Port Android & kontrol sentuh**: UI `MainWindow` direfaktor menjadi `MainView : UserControl` lintas platform (`App.axaml.cs`), proyek baru `src/BarudakBogor.Android` (`net10.0-android`, `arm64-v8a`) memaketkan aset GLB/art dan `libthreenet_core.so`, ditambah kontrol sentuh layar (`MainView.Touch.cs`: virtual thumbstick, geser kamera, tombol aksi/lari/gas/rem/klakson/menu). Audio native & desktop gamepad dinonaktifkan sementara di Android menghindari abort `ndk-context` pada Three.Net 0.12.2.

- **Aset 3D & PBR palet**: `bake_palette.py` kini memanggang peta **Base Color + Metallic-Roughness + Emissive** sekaligus (tetap 1 draw call per bagian), sehingga cat mobil mengilap, kaca memantul, krom berkilau, ban tetap matte, dan lampu menyala. 22 model kendaraan, pohon tropis Bogor (beringin berakar gantung, kelapa, pinus, pohon kecil), dan properti jalanan (`vehicles.py`, `props.py`, `common.py`) diperhalus dengan pelek palang 5, wiper, grille krom, sein amber, dan kanopi daun berlapis.
- **Kota Bogor lebih realistis**: jalan utama kini punya **trotoar 3D** lengkap dengan **kanstin hitam-putih** dan ubin pemandu kuning khas Bogor serta marka kuning/putih jalan arteri (`Textures.cs`, `ChunkBuilder.cs`). Atlas fasad bangunan ditingkatkan ke 128 px per ubin (1024x1024) dengan detail jendela bermullion, AC outdoor, noda hujan tropis, dan genteng berlapis; bangunan detail kini punya **kanopi ruko 3D**, **parapet atap**, **toren air biru**, dan unit AC atap. Resolusi tekstur tanah naik ke 128x128 dan `GroundShader.cs` ditambah retakan aspal halus serta roughness kering yang lebih natural.
- **Fisika & animasi lebih hidup**: kendaraan (`Vehicle.cs`) kini memiliki suspensi pegas-peredam (`SuspensionOffset`) serta transfer bobot (`BodyPitch` menukik saat mengerem / mendongak saat akselerasi, `BodyRoll` miring saat menikung) yang juga terasa di kokpit. Pemain (`Player.cs`) kini miring halus saat berbelok sambil lari (`Lean`), sedikit meredam pendaratan (`LandingDip`), dan dipengaruhi tanjakan. Animasi NPC (`EntityRenderer.cs`) kini memiliki ayunan langkah, tangan terangkat memegang payung saat hujan, serta gerakan khas peran: polisi mengatur lalu lintas, pengamen memetik gitar, badut melambai, PKL memanggul pikulan, dan warga berteduh.
- **Keramaian & NPC dinamis sesuai cuaca, waktu, dan kondisi**: `Population.cs` kini menyesuaikan keramaian berdasarkan kombinasi **jam + distrik** (`CrowdFactor(hours, landUse)` — pasar ramai pagi & kuliner malam, kampus ramai jam kuliah, pusat kota ramai jam berangkat/pulang kerja), **cuaca & mati lampu** (`WeatherCrowdFactor`, `WeatherRoleFactor` — badut/pengamen/anak sekolah menepi saat hujan deras/badai, ojol & polisi tetap aktif), perilaku **berteduh (`PedestrianState.Shelter`)** bagi warga tanpa payung saat hujan deras, serta lalu lintas yang memelankan laju dan otomatis menyalakan lampu saat hujan, kabut Puncak, atau malam. Guard anti-tembus lalu lintas diperketat untuk mencegah sudut kendaraan panjang bersinggungan saat berbelok.

## 2026-11-13 — Seluruh peta asli, bangunan khas, lalu lintas tertib, kehidupan jalanan dan air, animasi gerakan (sesi 10)

Diverifikasi dengan 86 tes Core (lulus), tur `--capture` penuh ke `docs/images`, dan `--bench`. Dirilis sebagai 0.3.0.

- **Dua butir Fase 2 yang tersisa selesai.** Dramaga, Sentul, dan Puncak (Cisarua) memakai jalan aslinya dari OpenStreetMap; Tol Jagorawi, Lingkar Luar Bogor, dan Bocimi, Sungai Cisadane, dan rel Bogor Paledang-Sukabumi (dengan jembatan di atas Cisadane) ada di alur aslinya. `bogor_streets.txt` kini memuat seluruh peta (8.442 ruas); alat pembuatnya ada di `tools/osm`. Istana Bogor, tiga museum, Balai Kota, Katedral, Masjid Raya, dan Lawang Suryakencana punya model Blender sendiri (`assets/blender/landmarks.py`).
- **Karakter tertanam di tanah** (laporan): jalan digambar rata dari tepi ke tepi setinggi sisi tertingginya, sehingga di lereng berada di atas tanah, sementara pijakan masih membaca tanah. Kini `RoadNetwork.BuildSurfaces` mencatat profil tiap ruas dan `Terrain.HeightAt` menjawab dengan permukaan jalan; `Terrain.GroundAt` membaca dua segitiga per sel persis seperti yang digambar. Diuji `NobodySinksIntoARoad`.
- **Kendaraan keluar jalur di tol** (laporan): arah kendaraan diambil dari 5 m di depan dan di belakangnya, dan pelunakan posisi hanya ke samping, jadi mobil cepat tidak lagi tertinggal ke luar tikungan.
- **Kendaraan tidak saling menembus** (permintaan). Pengemudi mengikuti yang di depan dengan jarak henti, menyalip yang berhenti atau lamban bila lajur lawan kosong, mengalah di persimpangan, dan menghindari kendaraan parkir serta kendaraan pemain. Aturan terakhir yang tidak pernah dilonggarkan: langkah yang memasukkan kotak kendaraan ke kotak lain dibatalkan. Diuji `TrafficNeverDrivesThroughItself` (pasar, bundaran, tol; 3 x 90 detik).
- **Lampu merah** di simpang jalan raya dalam kota: satu tiang per lengan, bergiliran hijau 9 detik dan kuning 2 detik, dipatuhi lalu lintas (`TrafficStopsAtARedLight`). Lampu yang menyala digambar game, jadi warnanya benar-benar berganti.
- **Warga jalanan baru** (permintaan): pedagang kaki lima berpikulan, polisi, PNS, badut, pengamen, anak punk, masing-masing dengan jam keluarnya. **Hewan**: merpati (burung baru, terbang saat didekati lalu hinggap lagi), monyet di Kebun Raya, ayam di kampung. **Properti**: lampu merah, tiang CCTV, spanduk dan light box toko dengan tulisan sungguhan, videotron dengan empat iklan bergantian. 12 model Blender baru (`assets/blender/street.py`, `characters.py`, `animals.py`).
- **Perbaikan gambar** (laporan): potret Masjid Raya ternyata tertimpa potret lama yang menghadap gedung lain (perhentian ganda di tur; dihapus). Kokpit kini punya lantai, pintu, kursi, konsol, dan dinding kaki, sehingga jalan tidak terlihat dari dalam. Lembar kabut tidak lagi memotong jalan setinggi pinggang: lembar hanya ada di atas kepala, di bawah kabutnya merata. Potret malam kini menghadap bulan.
- **Animasi gerakan pemain** (permintaan): `rig_bones.py` kini menulis sepuluh klip. Yang baru: lompat, berenang, mengapung, memancing, badminton, bernyanyi. `EntityRenderer.AnimateRig` memudarkan satu "gerakan" di atas klip jalan: lompat digeser menurut kecepatan naik-turun (`Player.VerticalSpeed`), berenang saat bergerak di air, mengapung saat diam, dan tiga sisanya saat mini game-nya berjalan. Kedelapan `<nama>_rig.glb` dibangun ulang.
- **Hewan air** (permintaan): ikan mas, kura-kura, bebek, dan buaya (`assets/blender/water.py`). Setiap kolam berisi ikan, kura-kura, dan bebek; di Ciliwung dan Cisadane ada wilayah tiap 400 m berisi ikan dan bergantian buaya, kura-kura, atau bebek. Mereka hanya bergerak di air yang cukup dalam (`Population.Swimmable`), menjauh bila didekati, dan tidak pernah naik ke darat (`WaterAnimalsLiveInTheWaterAndStayThere`, `FishAndCrocodilesKeepAwayFromASwimmer`). Buaya tidak menyerang siapa pun, sesuai nada game.
- **Tumbuhan air** (permintaan): teratai dan eceng gondok mengapung (`Prop.Afloat` menggambar di permukaan air), gelagah berdiri di air dangkal. Ditaruh `PlaceWaterPlants` di ketiga kolam dan sepanjang kedua sungai, tanpa tabrakan (`PondsAndRiversHaveWaterPlants`).
- Tindak lanjut catatan sesi 9: game memakai `ThreeNet` dan `ThreeNet.Native` 0.12.2 dari nuget.org (paket lokal dan `nuget.config` dihapus); pola garis pantulan SSR hilang (`SsrThickness` 1 m, lebih besar dari langkah penelusuran); awan terlihat di malam hari (cahaya bulan dan pendar kota).

### Performa (Intel UHD 620, 1280 x 720, hujan deras)

| Kualitas | fps | ms/frame | Resolusi render | Draw call | Segitiga |
| --- | --- | --- | --- | --- | --- |
| Hemat | 53,4 | 18,7 | 704 x 396 | 126 | 225 rb |
| Sedang | 29,0 | 34,5 | 691 x 389 | 265 | 392 rb |
| Tinggi | 19,6 | 51,0 | 768 x 432 | 352 | 491 rb |

Diukur setelah semua perubahan sesi ini. Pengukuran sebelum animasi dan kehidupan air ditambahkan (sesi yang sama) adalah 58,3 / 29,9 / 21,0 fps, dengan Hemat di resolusi render lebih rendah (576 x 324). Saya tidak mengulang pengukuran untuk memisahkan mana yang selisih antar-jalan dan mana yang biaya hewan dan tumbuhan air, jadi anggap ada penurunan sampai 5 fps di Hemat yang belum dijelaskan.

### Catatan jujur

- **Belum dimainkan manusia.** Lalu lintas, lampu merah, dan burung diverifikasi lewat tes dan tangkapan layar diam; rasa geraknya (menyalip, antre, kepakan sayap) belum pernah saya lihat bergerak.
- Lalu lintas: kemacetan yang tidak bisa terurai (dua becak berhadapan di gang) dibereskan dengan menghilangkan kendaraan yang menunggu lebih dari 10 detik di luar 45 m dari pemain, dan lebih dari 30 detik di mana pun. Menyalip hanya terjadi di ruas yang sama; kendaraan yang mulai menyalip lalu bertemu lawan akan berhenti berhadapan sampai yang disalip pergi.
- Kendaraan yang sudah melewati garis saat lampu berganti tetap jalan, dan kendaraan dari ruas pendek tanpa tiang lampu masuk simpang tanpa giliran. Pejalan kaki dan pemain tidak terikat lampu. Lampu di setiap simpang bergiliran per lengan (bukan per arah berlawanan seperti lampu sungguhan).
- Warga jalanan baru hanya berjalan dan berdiri: pengamen tidak bernyanyi, polisi tidak mengatur, PKL tidak berjualan. Merpati terbang lurus setinggi 7-11 m dan bisa menembus gedung tinggi. Burung dan warga baru adalah model balok Blender, bukan Rodin.
- Semua videotron menampilkan iklan yang sama pada saat yang sama. Nama toko dan isi spanduk adalah karangan. Spanduk tidak punya tabrakan (bisa ditembus).
- Di dalam kokpit, garis hujan masih terlihat jatuh di dalam kabin.
- Puncak Pass dan Telaga Warna yang asli berada di luar peta; keduanya ditempatkan di Cisarua. Simpang susun tol digambar sebidang. Belum ada kereta di rel selatan. Tiang Lawang Suryakencana tidak punya tabrakan. Lalu lintas dan pejalan kaki bisa masuk Sirkuit Sentul. Mal, terminal, dan stasiun masih balok bergaya. Model bangunan khas dibuat dari ingatan bentuk umumnya, bukan dari foto atau denah. Di luar empat kawasan (pusat kota, Dramaga, Sentul, Cisarua) hanya ada jalan utama.
- Animasi: klip dibuat dari rumus sudut sendi, bukan dari gerakan orang sungguhan, dan saya hanya melihatnya sebagai potret diam (lompat, berenang, mengapung, memancing, karaoke); badminton tidak dipotret sama sekali. Tidak ada joran, raket, atau mikrofon di tangan. Hanya pemain yang punya gerakan ini; warga masih diayun kode.
- Hewan air: ikan berenang tepat di permukaan supaya terlihat (air game ini hampir buram), jadi sirip punggungnya menyembul. Buaya di Ciliwung adalah karangan (di Bogor asli tidak ada). Hewan air tidak menghindari satu sama lain dan bisa saling tembus; bebek tidak pernah naik ke tepi; ikan yang terlihat tidak ada hubungannya dengan hasil mini game memancing. Di potret, hewan air terlihat kecil karena mereka menjaga jarak.
- Tumbuhan air tidak bergoyang, bisa ditembus, dan teratai memakai daun segi sembilan yang tampak bersudut dari dekat. Jumlahnya di sungai acak, tidak mengikuti arus atau kedalaman selain batas dangkal untuk gelagah.
- Belum dikerjakan dari catatan sesi 9: rig tulang untuk warga dan 7 NPC berpose A, baju Mumu yang meregang, bola sendi polos pada batik, bayangan awan. Perubahan `ThreeNetView.cs` di checkout Three.Net masih belum di-commit.
- Atas permintaan: model resolusi tinggi dan uji main manusia tetap ditunda.

## 2026-11-13 — Tepi air halus, rig tulang, bahu, awan ray marching (sesi 9)

Diverifikasi dengan 76 tes Core (lulus), 19 tes efek Three.Net (lulus), tur `--capture` penuh, dan `--bench`. **Belum ada yang di-commit**, di kedua repo.

- **Tepi sungai dan kolam halus.** Sel medan di sekitar air digambar dengan kisi 2 m (`Terrain.FineCell`) dari fungsi tinggi yang sama, dan `Terrain.HeightAt` ikut membaca bentuk itu (`WaterDetail`, `GroundAt`), jadi gambar dan gameplay tetap sepakat. Menjauh dari air bobotnya turun ke nol sehingga sel halus menyambung rapat dengan sel 8 m di sebelahnya.
- **Rig tulang untuk pemain.** `assets/blender/rig_bones.py` membuat `<nama>_rig.glb` untuk 8 karakter Rodin berpose T: satu mesh berkulit, 12 tulang (pinggul, punggung, dada, kepala, lengan atas/bawah, paha, betis), bobot kulit dilukis dengan aturan (bukan bobot otomatis Blender, yang gagal pada mesh bangkitan), dan empat klip: `idle`, `walk`, `run`, `sit`. Di game (`EntityRenderer.Rig`) keempat klip diputar sekaligus dan dicampur menurut kecepatan; fase langkah mengikuti jarak tempuh, jadi kaki tidak meluncur. Karakter pemain kini 1 draw call, bukan 6, dan bahunya menyatu.
- **Bola sendi bahu dinaikkan** (permintaan). Penyebab aslinya: lengan pose T hasil Rodin menurun ke arah tangan, sedangkan titik sendi diukur dari rata-rata tinggi seluruh lengan, jadi sendi dan bolanya berada di bawah bahu, dan irisan atas lengan ikut terpotong ke bagian kepala (terlihat sebagai "sayap" di bahu). `rig_rodin.py` kini mengukur sendi di bahu itu sendiri, bola diletakkan sejajar puncak bahu, dan irisan atas lengan kembali ke lengan. 8 karakter dibuat ulang.
- **Awan volumetrik ray marching** (permintaan: ditambahkan langsung ke Three.Net). `ThreeNet.Effects.CloudLayer` + `EffectShaders.Clouds`: lembar di dasar awan yang tiap pikselnya menelusuri lapisan udara di atasnya, dengan noise berlapis, bentuk dasar rata dan puncak bergumpal, cahaya matahari yang diredam awan di depannya (hukum Beer), dan tepi berkilau saat matahari di belakang. Game memakainya di kualitas Tinggi; tutupan dan gelapnya mengikuti cuaca.
- Tur tangkapan layar: perhentian baru `jalan`, `lari`, `naik-motor`.

### Performa (Intel UHD 620, 1280 x 720, hujan deras)

| Kualitas | FPS | Resolusi render |
|---|---|---|
| Hemat | 58,7 | 611 x 344 |
| Sedang | 29,9 | 829 x 467 |
| Tinggi | 20,1 | 768 x 432 |

Tinggi turun dari 22,7 ke 20,1 fps; satu-satunya tambahan di tingkat itu adalah awan ray marching. Hemat dan Sedang tidak memakainya.

### Catatan jujur

- **Three.Net 0.12.2 belum terbit di nuget.org.** Game memakai paket lokal `packages-local/ThreeNet.0.12.2-clouds.1.nupkg` (lihat `nuget.config`), dibangun dari checkout Three.Net yang belum di-commit, dengan pustaka native 0.12.1 yang sudah terbit (ABI tidak berubah). Setelah 0.12.2 terbit: ganti versi di csproj, hapus `packages-local`, `nuget.config`, dan pengecualian di `.gitignore`. Menerbitkan paket adalah keputusan pemilik; tidak saya lakukan.
- Rig tulang hanya untuk pemain. Warga, pengendara, dan pemberi misi masih potongan tubuh; 7 NPC berpose A tidak bisa dirig dengan skrip ini.
- Klip animasi dibuat dari rumus di skrip (ayunan sinus), bukan dianimasikan tangan atau motion capture: gerakannya rapi tetapi kaku. Tidak ada klip lompat, berenang, atau memancing; saat itu karakter memakai pose diam atau jalan.
- Baju panjang (Mumu) meregang di bagian bawah saat lari dan duduk, karena kain dibagi ke tulang paha kiri dan kanan.
- Warna bola sendi bahu diambil dari satu titik lengan baju; pada baju bermotif (batik) bolanya tampak polos.
- Awan: hanya terlihat dari bawah, tidak menjatuhkan bayangan ke tanah, dan sangat redup di malam hari. Agar tidak tersapu kabut jarak, shadernya menghitung balik kabut yang akan diterapkan mesin; ini bergantung pada rumus kabut mesin.
- Pola garis pantulan (SSR) di tanah lapang pada kualitas Tinggi masih ada dan belum ditelusuri.
- Atas permintaan: model resolusi tinggi dan uji main manusia tetap ditunda.

## 2026-11-13 — Air sungai dan kolam (sesi 8)

Diverifikasi dengan 76 tes dan tangkapan layar `ciliwung`, `ciliwung-hujan`, `kolam` (di `docs/images`). Belum di-commit.

- **Shader air** (`Rendering/WaterShader.cs`) untuk Ciliwung dan kolam: riak yang mengalir ke hilir, warna dalam lebih gelap dari tepian, buih di tepi sungai, permukaan yang makin memantul pada sudut landai (Fresnel), tepi yang menipis, dan cincin tetesan saat hujan. Ciliwung cokelat kehijauan, kolam lebih jernih dengan lumut di tepinya.
- **Dasar dan tepian**: dasar sungai berlumpur, tepian tanah basah dan kerikil, balas rel di kiri-kanan bantalan, serta batu-batu di sungai.
- **Empang dipindah** sekitar 150 m ke celah di antara jalan asli; sebelumnya kolam menimpa jalan dan warga berjalan di dalam air. Gang yang terendam di alur sungai tidak lagi dimuat.
- `--capture <folder> --only nama1,nama2` menjalankan sebagian tur saja, untuk memeriksa satu perubahan dengan cepat.

Catatan jujur: garis tepi air masih bergerigi karena medan memakai kisi 8 m; batu sungai tetap tumpukan balok pipih; tidak ada gelombang geometri, air terjun, atau bendung di Katulampa. FPS tidak diukur ulang setelah shader air. Atas permintaan: model resolusi tinggi dan uji main manusia ditunda.

## 2026-11-13 — Jalan asli, papan nama, interior, visual Fase 3 (sesi 7)

Diverifikasi dengan 76 tes (lulus semua) dan tur `--capture` 41 gambar; `docs/images` diperbarui. **Belum ada yang di-commit.**

### Yang dikerjakan

- **Jaringan jalan asli**: kisi jalan bangkitan di pusat kota diganti dengan jalan sebenarnya dari OpenStreetMap (sekitar 300 km: jalan raya, jalan lingkungan, gang), disimpan di `src/BarudakBogor.Core/World/bogor_streets.txt`. Nama jalan asli tampil di HUD.
- **Jalan terputus diperbaiki**: ruas `trunk` (sebagian Jalan Pajajaran) sebelumnya tidak ikut sehingga jalan terpotong; kini ikut. Ujung jalan utama di tepi area data disambung ke jalan luar kota, dan ujung jalur kembar yang berjarak beberapa meter dirapatkan. Tes baru `NoMainRoadJustStops` menjaganya.
- **Celah bahu karakter**: `rig_rodin.py` kini menambahkan bola sendi sewarna lengan baju di tiap bahu; 5 karakter utama dan 3 warga Rodin dibuat ulang.
- **Papan nama dan bentuk khas** untuk tempat nyata (lihat PLAN).
- **Interior**: warung bandrek dan kontrakan Ujang; kokpit kendaraan tertutup menggantikan kamera moncong.
- **Dangdut** di radio angkot.
- **Visual**: shader medan berlapis, genangan dengan riak hujan, SSR dan bayangan lebih halus di Tinggi, petir bercabang, lembar kabut berlapis, awan 3D low-poly.

### Performa (Intel UHD 620, 1280 x 720, hujan deras)

| Kualitas | FPS | Resolusi render |
|---|---|---|
| Hemat | 59,5 | 646 x 364 |
| Sedang | 30,0 | 876 x 492 |
| Tinggi | 22,7 | 768 x 432 |

Tinggi turun dari 29,5 ke 22,7 fps karena SSR, bayangan halus, dan shader medan; resolusi adaptif sudah di batas bawahnya. Hemat tidak memakai efek baru.

### Catatan jujur

- **Fase 2 dan 3 belum sepenuhnya selesai.** Belum: rig tulang dan animasi Blender, model kendaraan/karakter resolusi tinggi (butuh kredit Rodin), kabin penumpang angkot, awan volumetrik sungguhan.
- Bola sendi bahu menutup celah, tetapi lengan tetap potongan kaku; di beberapa karakter bolanya terlihat sebagai tonjolan bulat.
- Pantulan SSR menampilkan pola titik-titik di beberapa sudut (terlihat di tangkapan layar hujan). Belum saya telusuri.
- Kokpit satu bentuk untuk semua kendaraan tertutup (hanya warna dan posisi mata yang berbeda).
- Di dalam ruangan, kamera belakang berada di atas atap; kamera orang pertama yang benar.
- Survei API mesin lewat sub-agen gagal karena batas kuota; saya membacanya sendiri.
- Dangdut dan degung tetap belum pernah didengar manusia. Semua tetap belum diuji main oleh manusia.

## 2026-11-13 — Peta Bogor asli, sungai, rel, misi baru, performa (sesi 6)

Diverifikasi dengan 75 tes (semuanya lulus) dan tur `--capture` 34 gambar; gambar di `docs/images` diperbarui. **Belum ada yang di-commit.**

### Peta mengikuti Bogor asli

- Data diambil dari OpenStreetMap (Overpass) dan diubah ke meter timur/selatan dari Tugu Kujang. Kredit "© kontributor OpenStreetMap (ODbL)" ada di kredit game dan README.
- **Jalan utama memakai garis aslinya**: lingkar Kebun Raya (Pajajaran, Otista, Juanda, Jalak Harupat) dan Sudirman, Ahmad Yani, Pemuda, Pajajaran utara-selatan, Suryakencana, Siliwangi, Kapten Muslihat/Veteran, Merdeka, Empang, Pahlawan. Tol Jagorawi kini berawal di dekat Terminal Baranangsiang; Jalan Tajur menyambung dari ujung Pajajaran.
- **24 tempat nyata** di posisi sebenarnya (tes `RealBogorTests` memeriksa jaraknya dari koordinat asli dan bahwa semuanya bisa dicapai lewat jalan): Istana Bogor, Museum Zoologi, Museum Tanah dan Pertanian, Museum PETA, Balai Kota, Katedral, Masjid Raya, Botani Square, BTM, Yogya Bogor Junction, Plaza Jambu Dua, Ramayana, Ekalokasari, Lotte Mart, Bogor Great Mall, Pasar Bogor, Lawang Suryakencana, Air Mancur, Lapangan Sempur, GOR Pajajaran, Alun-alun, Taman Kencana, Terminal Baranangsiang, Bendung Katulampa. Ditambah area baru Suryakencana (Pecinan). Pasar Anyar dan Stasiun Bogor dipindah ke posisi aslinya.
- **Sungai Ciliwung** mengikuti alur asli dari atas Katulampa, membelah Kebun Raya, sampai tepi utara peta. Medan dipahat menjadi alur; setiap jalan yang melintas otomatis mendapat jembatan (dek, tembok pembatas, pilar).
- **Rel KRL** mengikuti alur asli dari Stasiun Bogor ke utara, dengan perlintasan sebidang. Stasiun punya gedung, peron, kanopi seng, dan sepur badug. **KRL** empat gerbong bolak-balik; ia mengerem dan membunyikan klakson kalau pemain ada di rel, dan lalu lintas menunggu di perlintasan.

### Hidup kota dan cerita

- Warga punya jadwal harian (anak sekolah hanya terlihat sebelum dan sesudah jam pelajaran, pegawai saat berangkat/makan siang/pulang, malam hampir sepi), payung saat hujan, dan celetukan untuk pemain yang berjalan kaki.
- Cerita flashdisk dilanjutkan sampai tamat: **Isi Flashdisk** (rencana "Bogor Mega Parkir" di Kebun Raya) dan **Rapat Warga** (tiga cara menyelesaikan, tanpa kekerasan). Tiga misi sampingan: Paket Nyasar, Rusa Kabur, Delman Istimewa.

### Kontrol dan kamera

- Gamepad untuk bermain dan untuk menu (sorotan d-pad, A, B, LB/RB ganti tab, Y memilih tempat di peta). Tur `--capture` menyetir dan menavigasi menu lewat pad virtual.
- Kamera belakang mendekat saat terhalang pohon atau kendaraan; kamera orang pertama (V).
- Pengejar prolog berpasangan: satu mengikuti, satu menyalip lalu memblokir.

### Performa (Intel UHD 620, jendela 1280 x 720, hujan deras, naik angkot)

| Kualitas | Sesi 5 | Sekarang | Resolusi render |
|---|---|---|---|
| Hemat | 30,3 fps | 59,7 fps | 634 x 356 |
| Sedang | 31,4 fps | 29,9 fps | 922 x 518 |
| Tinggi | 18,1 fps | 29,5 fps | 768 x 432 |

- Hemat terkunci di 30 fps karena resolusi timer Windows (15,6 ms): Avalonia menunggu garis kisi berikutnya. Kini game meminta resolusi 1 ms.
- Resolusi adaptif: menurunkan resolusi render agar frame masuk ke refresh layar. Tinggi mencapai 30 fps dengan cara itu (jadi gambarnya lebih lunak dari 1280 x 720 penuh).
- LOD: chunk jauh memakai dinding polos dan tanpa perabot jalan; radius pandang Sedang/Tinggi naik dari 3 ke 4 chunk.
- `GameViewport` menggantikan `ThreeNetView` di game, supaya resolusi bisa diubah tanpa membuat ulang renderer.
- Angka antar-run berfluktuasi beberapa fps; laptop uji memanas selama sesi.

### Bug yang ditemukan dan diperbaiki

- Pengejar kabur ke arah berlawanan di ruas jalan panjang (perencana rute menuju simpul di belakang pemain). Sudah ada sejak sesi 1.
- Tombol pad virtual tidak pernah terbaca sebagai "baru ditekan" kalau ditulis di antara dua polling; tepi tombol kini dihitung oleh game sendiri.
- **Tur `--capture` dan `--bench` menimpa simpanan dan pengaturan pemain.** Kini keduanya tidak menulis apa pun. Catatan: saat menguji, saya menghapus `save.json` di `%APPDATA%\BarudakBogor` yang baru saja dibuat oleh tur itu sendiri (sebelumnya tidak ada simpanan, terlihat dari tangkapan layar judul).
- Tabrakan bisa mendorong pemain dari satu dinding ke dalam dinding sebelahnya; kini diulang sampai bebas, dengan jalan terdekat sebagai jalan keluar terakhir.

### Catatan jujur

- **"Seperti Bogor asli" baru berlaku untuk kerangka kota**: jalan utama, sungai, rel, dan letak tempat. Jalan kecil tetap kisi bangkitan, dan bangunan tempat nyata adalah kotak generik bergaya mal/gedung tanpa papan nama; Istana, katedral, dan masjid tidak mirip aslinya. Air mancur hanya kolam dan tiang dari balok.
- Posisi tempat digeser ke tepi jalan terdekat, jadi bisa meleset sampai sekitar 200 m dari koordinat asli (lebih jauh untuk Lotte Mart dan Bogor Great Mall, yang jalan aslinya belum ada di peta).
- "Ramayana" memakai titik OpenStreetMap di dekat Plaza Jambu Dua. Gang Selot dan empang tetap fiksi.
- Jembatan muncul di setiap jalan arteri kisi yang memotong sungai, lebih banyak dari aslinya. KRL menembus pejalan kaki dan kendaraan lalu lintas yang kebetulan berhenti di atas rel; hanya pemain yang dijamin aman.
- Dunia berubah total dari v0.1.0: simpanan lama tetap bisa dimuat, tetapi posisi pemain bisa jatuh di tempat yang berbeda.
- Belum dicoba dengan gamepad fisik. Kesulitan misi baru dan kejar-kejaran hanya diuji oleh bot. Dialog Sunda di misi baru dan celetukan warga belum ditinjau penutur asli.
- "Mode kokpit" di kendaraan tertutup sebenarnya kamera moncong.
- Perbaikan `ThreeNetView` di checkout Three.Net (`C:\experiment\VibeCoding\Vibe_Graphics\ThreeNet`) belum di-commit dan belum diuji dengan tes repo itu. Saat diukur lewat game, hasilnya setara dengan pompa frame milik game.
- Belum dikerjakan dari roadmap: interior, rig tulang, dangdut radio, seluruh Fase 3 (visual), Android/iOS/konsol, tanda tangan kode. Uji main manusia dan uji perangkat Linux/macOS tidak bisa saya lakukan.

## 2026-11-12 — Performa (sesi 5)

Rilis pertama **v0.1.0** terbit di GitHub (installer Windows, zip, `.deb`, `.tar.gz`, dua `.dmg`); rilis itu belum memuat perubahan di bawah.

### Yang ditemukan

- **Angka FPS lama untuk Sedang dan Tinggi salah.** Alat ukur `--bench` memakai waktu simulasi yang dibatasi 50 ms per frame, sehingga tidak pernah melaporkan di bawah 20 fps. Dengan waktu nyata, sebelum perbaikan: Hemat 31,7 · Sedang 22,4 · Tinggi 15,1 fps.
- **Hambatannya penjadwal frame, bukan isi adegan.** Mematikan lampu, hujan, kabut, langit prosedural, atau memperkecil radius dunia tidak mengubah FPS. Kontrol `ThreeNetView` berdetak lewat `DispatcherTimer`, yang di Windows berjalan di kisi ±15,6 ms, sehingga setiap frame dibulatkan ke atas (31, 45, 66 ms).

### Yang diubah

- Frame kini dipompa dari refresh layar (`RequestAnimationFrame`) dan timer bawaan kontrol dimatikan.
- `assets/blender/bake_palette.py`: warna datar tiap model low-poly digabung ke satu tekstur palet, jadi satu bagian = satu draw call. Total 684 → 205 primitif di semua model; di adegan uji 570 → sekitar 210 draw call. Tampilan tidak berubah.
- `--bench` memakai waktu nyata dan melaporkan waktu kerja per frame.
- Perbaikan crash saat jendela ditutup dari dalam sebuah frame.

### Hasil (Intel UHD 620, jendela 1280 x 720, hujan deras, naik angkot)

| Kualitas | Sebelum | Sesudah | Waktu kerja per frame |
|---|---|---|---|
| Hemat | 31,7 fps | 30,3 fps | 13,9 ms |
| Sedang | 22,4 fps | 31,4 fps | 24,4 ms |
| Tinggi | 15,1 fps | 18,1 fps | 50,4 ms |

### Catatan jujur

- Penggabungan draw call sendiri tidak menaikkan FPS di mesin ini (GPU-nya terikat piksel); manfaatnya baru terasa di CPU yang lebih lemah atau adegan yang lebih padat.
- Hemat terkunci di 30 fps walau kerjanya hanya 13,9 ms: sisa waktu habis di komposisi Avalonia dan frame jatuh ke refresh berikutnya. Belum diselidiki.
- Tinggi memang berat untuk grafis terintegrasi (MSAA 4x, SSAO, bayangan 3 kaskade pada resolusi penuh).
- Bahan emisif (lampu depan, jendela villa) kini warna biasa di palet, tidak lagi berpendar sendiri.
- Perbaikan penjadwal sebaiknya juga masuk ke `ThreeNetView` di repo Three.Net; belum saya kerjakan.

## 2026-11-12 — Repo dan CI rilis (sesi 4)

- Proyek dipindahkan ke `C:\experiment\syubadubin\Barudak.Bogor` (repo GitHub `SyubadubinStudios/Barudak.Bogor`) dan folder asal dihapus.
- `ci.yml`: tes Core dan build game di setiap push dan pull request.
- `release.yml`: paket mandiri (tanpa perlu .NET) untuk Windows (installer Inno Setup + zip), Linux (`.deb` + `.tar.gz`), macOS Apple Silicon dan Intel (`.dmg`). Tag `vX.Y.Z` menerbitkan rilis GitHub.
- `dotnet publish` untuk keempat platform sudah dicoba di mesin ini dan berhasil.
- Belum: paket Linux dan macOS belum pernah dijalankan di perangkat sungguhan; macOS belum dinotarisasi; Android, iOS, dan konsol tidak dibuat.

## 2026-11-12 — Kota yang hidup (sesi 3)

### Selesai dan terverifikasi (37 tes lulus; tur `--capture` 21 gambar)

- **Karakter utama dari Rodin**: Ujang, Cecep, Mumu, Deden, Aceng dibuat ulang dengan Rodin dalam pose T, lalu `assets/blender/rig_rodin.py` memotongnya jadi badan, kepala, dua lengan, dua kaki supaya tetap bisa berjalan. Warga (`npc_bapak`, `npc_ibu`, `npc_anak_sd`) dan tujuh pemberi misi lewat skrip yang sama; pemberi misi yang berpose A hanya mendapat kaki.
- **Kota lebih ramai**: target pejalan kaki naik (Pasar 60, Kota 46) dan dikumpulkan dalam radius satu blok dari pemain. Terukur di Pasar Anyar: 54 orang, 18 kendaraan, 10 hewan dalam 6 detik.
- **Warga baru**: bapak, ibu, anak SD; tiap jenis punya beberapa wajah.
- **Hewan liar**: kucing, anjing, ayam muncul di mana pun ada permukiman (model `anjing`, `ayam` dari skrip Blender).
- **Kendaraan baru**: becak, bemo, truk, taksi sedan, di lalu lintas dan terparkir (bisa dikendarai).
- **Pengendara terlihat**: motor, delman, dan becak yang berjalan kini membawa pengendara, kusir, dan pengayuh.
- **Kabut saat hujan**: sekitar dua dari lima hujan membawa kabut di dataran rendah; HUD menulis "berkabut".
- **Rotasi waktu**: pagi, siang, sore, malam tampil di HUD dan diumumkan saat berganti.
- **Langit**: awan, bintang, dan bulan dari langit prosedural Three.Net. Sebelumnya tidak tampak karena arah matahari saat malam dikirim salah.
- **Musik latar**: dua gubahan laras degung yang disintesis kode, "Angkot Jalan" (siang) dan "Hujan Sore" (malam/hujan), saling memudar. Bisa dimatikan di pengaturan.

### Catatan jujur

- **Kredit Rodin habis di tengah jalan.** Yang sempat jadi: 5 karakter utama, bapak, ibu, anak SD. Pedagang, siswi, ojol, mahasiswa, dan pegawai masih model balok Blender; daftar di `rig_rodin.py` tinggal ditambah setelah kredit diisi.
- Lengan hasil potongan menggantung agak melebar (pose A), dan sambungan bahu terlihat dari dekat. Rig tulang sungguhan ada di Fase 2.
- **Musik belum pernah saya dengar.** Not, tempo, dan pencampurannya ditulis dari teori; perlu didengar manusia dan disetel.
- Performa tidak membaik: Hemat 27,9 fps, Sedang 20,4 fps, Tinggi 20,0 fps (Intel UHD 620, 1280 x 720, hujan deras), kini dengan 490–570 draw call.
- Tangan pemain saat mengemudi dan posisi duduk pengendara disetel lewat angka, belum dicek dari semua sudut.

## 2026-11-12 — Aset Rodin dan penyempurnaan UI (sesi 2)

### Selesai dan terverifikasi (lewat tur `--capture`, 16 tangkapan layar di `docs/images`)

- **Ilustrasi 2D Rodin (Nano Banana 2)** di `assets/art`: key art, latar kredit vertikal, 5 potret karakter, ikon, baliho bandrek.
- **Model 3D Rodin (Hyper3D)**: 7 NPC pemberi misi dan tas misterius. Mentahnya (±35 ribu segitiga, 7–8 MB) di `assets/models_hd`; `assets/blender/optimize_rodin.py` menurunkannya ke ±3.500 segitiga dan ±130 KB di `assets/models`.
- **Layar peluncuran** dengan key art, ikon, garis livery berjalan, lalu memudar ke menu utama.
- **Kredit bergulir** (tombol Kredit di menu utama): nama naik sementara lukisan turun dari Puncak ke kota.
- **Potret** di pemilihan karakter dan di dialog saat karakter pemain berbicara.
- **Pemberi misi** berdiri di titik mulai tiap misi sampai misinya selesai.
- Baliho bergambar, ikon jendela, lencana ikon di menu jeda.
- Perbaikan: penanda misi menipis saat didekati, titik mancing di tepi empang dengan saung di sampingnya, HUD disembunyikan saat jeda, variasi tanah di kota.
- Dokumentasi dua bahasa: `README.md`, `docs/en`, `docs/id`, dan `PLAN.md`.

### Catatan jujur

- **Tugu Kujang versi Rodin tidak dipakai.** Hasilnya pucat dan hiasan kujangnya terlalu kecil di dalam game; tugu buatan Blender tetap dipakai. File mentahnya masih ada di `assets/models_hd`.
- Key art memuat tulisan toko dan emblem mobil hasil generator gambar (bukan teks yang saya tulis); layak ditinjau sebelum rilis publik.
- Angka FPS di bawah diukur **sebelum** NPC Rodin ditambahkan dan belum diukur ulang.
- Belum pernah dimainkan langsung dengan keyboard/mouse oleh manusia; yang teruji adalah simulasi (34 tes) dan tur otomatis.
- Belum ada perubahan yang dikirim ke repo ThreeNet.

## 2026-11-12 — Fondasi game (sesi 1)

Stack yang dipilih: **.NET 10 + ThreeNet 0.12.1 (inti Rust/wgpu) + Avalonia 12**. Godot tidak terpasang di mesin ini; ThreeNet tersedia sebagai paket NuGet dan terbukti merender di sini.

### Selesai dan terverifikasi

- `src/BarudakBogor.Core` — seluruh simulasi tanpa ketergantungan render:
  - Dunia 40 km x 40 km dari seed: medan, 8 distrik, ±1.240 ruas jalan, ±32.000 bangunan, 21 tempat, 3 danau/empang.
  - Cuaca (cerah sampai badai petir, kabut Puncak, petir, mati lampu lokal) dan jam game.
  - 9 jenis kendaraan, pemain jalan kaki, lalu lintas, pejalan kaki, 7 jenis hewan.
  - 5 karakter, 8 misi cerita, aktivitas: mancing, badminton, karaoke, ojol, touring Puncak, fotografi, usaha bandrek.
  - 5 karier, simpan/muat JSON, teks dua bahasa.
- `tests/BarudakBogor.Core.Tests` — 34 tes, semuanya lulus.
- `assets/models` — 46 model GLB low-poly dari skrip Blender.
- `src/BarudakBogor.Game` — streaming chunk, bangunan/jalan prosedural, hujan, siang-malam, HUD, minimap, dialog, mini game, menu jeda, audio prosedural, `--capture`, `--bench`.

### Performa (Intel UHD 620, jendela 1280 x 720, hujan deras, naik angkot)

| Kualitas | FPS | Resolusi render |
|---|---|---|
| Hemat | 27,6 | 704 x 396 |
| Sedang | 21,4 | 922 x 518 |
| Tinggi | 20,0 | 1280 x 720 |

### Belum

- Performa di grafis terintegrasi (lihat Fase 1 di PLAN.md).
- Platform selain Windows belum dicoba.
- Sub-agen Blender sempat membuat Blender crash sekali saat build pertama (scene saat itu hanya berisi objek bawaan).
