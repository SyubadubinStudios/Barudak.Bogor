# PLAN — Roadmap Barudak Bogor

Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios.

Status per fase: ✅ selesai · 🟡 sebagian · ⬜ belum. Catatan harian ada di [Progress.md](Progress.md).

## Fase 0 — Fondasi (v0.1) ✅

- ✅ Stack: .NET 10 + Three.Net (inti Rust/wgpu) + Avalonia UI.
- ✅ Simulasi inti tanpa render (`BarudakBogor.Core`) dengan 86 tes.
- ✅ Dunia 40 km x 40 km dari seed, 9 area, streaming chunk.
- ✅ Cuaca, jam, kendaraan, lalu lintas, pejalan kaki, hewan.
- ✅ 5 karakter, 10 misi cerita + 3 sampingan, 7 aktivitas, 5 karier, simpan/muat, dua bahasa.
- ✅ UI: layar peluncuran, menu, HUD, peta, dialog berpotret, mini game, kredit bergulir.
- ✅ 71 model Blender + 8 model Rodin, 10 ilustrasi Rodin.

## Fase 1 — Layak dimainkan dengan nyaman 🟡

- ✅ **Performa** (Intel UHD 620, 1280 x 720, hujan deras): Hemat 55-60 fps, Sedang 30 fps, Tinggi sekitar 20 fps setelah efek Fase 3 (SSR, bayangan halus, awan ray marching) ditambahkan. 60 fps di GPU khusus belum diukur (tidak ada perangkatnya).
  - ✅ Frame dipompa dari refresh layar, bukan timer 15,6 ms.
  - ✅ Primitif per model digabung lewat tekstur palet (`bake_palette.py`).
  - ✅ Hemat tidak lagi terkunci di 30 fps: penyebabnya resolusi timer Windows, kini 1 ms selama game berjalan.
  - ✅ Resolusi adaptif (bisa dimatikan di pengaturan).
  - ✅ LOD bangunan: chunk jauh memakai cangkang polos, tanpa perabot jalan.
  - 🟡 Perbaikan penjadwal `ThreeNetView` sudah ditulis di checkout Three.Net lokal (`src/ThreeNet.Avalonia/ThreeNetView.cs`) dan ter-build, tetapi belum di-commit, belum diuji dengan tes Three.Net, dan belum dirilis. Game sendiri kini memakai `GameViewport` miliknya.
- ⬜ Uji main oleh manusia dari awal sampai akhir untuk semua misi; setel kesulitan dan durasi. (Tidak bisa dikerjakan oleh AI.)
- 🟡 Gamepad: bermain dan menu sudah bisa, teruji lewat pad virtual; belum dicoba dengan pad fisik.
- 🟡 Kamera: tabrakan dengan bangunan, pohon, dan kendaraan ✅; orang pertama (V) ✅; kokpit sungguhan menunggu interior kendaraan.
- ✅ Mobil pengejar lebih pintar (satu mendorong, satu menyalip dan memblokir). Kesulitannya belum disetel manusia.

## Fase 2 — Dunia yang lebih hidup 🟡

- ✅ **Peta & topografi mengikuti Bogor asli, dari tepi ke tepi**: sekitar 900 km jalan dari OpenStreetMap (`bogor_streets.txt`), **46.705 tapak bangunan nyata OSM** (`bogor_buildings.txt`, ODbL) dengan orientasi, ukuran, serta gaya arsitektur distrik (`Pecinan` Suryakencana & `Kolonial` Taman Kencana), dan **peta elevasi DEM nyata 40 km x 40 km** (`bogor_dem.bin`, SRTM/NASADEM publik) dari dataran Sentul hingga Puncak dan Gunung Salak. Tidak ada lagi jalan buatan tangan selain labirin Gang Selot.
  - ✅ Papan nama di tiap tempat nyata.
  - ✅ Tidak ada jalan utama yang terputus selain di tepi peta (diuji `NoMainRoadJustStops`), dan elevasi/bangunan/landmark nyata dijaga oleh `RealElevationBuildingsAndLandmarksArePresent`.
  - ✅ Model khusus buatan Blender (`assets/blender/landmarks.py`, `props.py`) untuk Istana Bogor, tiga museum (Zoologi, PETA, Tanah), Balai Kota, Katedral, Masjid Raya, Lawang Suryakencana, **Tugu Kujang + koloni Tepas Salapan**, **Stasiun Bogor (fasad Indische 1881)**, **Botani Square**, **Bogor Trade Mall (BTM)**, **Terminal Baranangsiang**, **Bundaran Air Mancur Bogor**, dan **Rektorat IPB Dramaga**. Dramaga, Sentul, dan Puncak (Cisarua) memakai jalan dan bangunan aslinya di posisi aslinya.
  - ✅ Rel ke selatan (Bogor Paledang sampai tepi peta arah Sukabumi, dengan jembatan di atas Cisadane dan peron Paledang), Sungai Cisadane (59 km, dari kaki Salak sampai sudut barat laut), Tol Jagorawi, Tol Lingkar Luar Bogor, dan Tol Bocimi di alur aslinya. Belum ada kereta di rel selatan, dan simpang susun digambar sebidang (jalan saling menumpang, tanpa jalan layang).
- ✅ Sungai Ciliwung, jembatan, rel KRL, perlintasan sebidang, Stasiun Bogor, dan KRL yang berjalan.
- ✅ Air sungai dan kolam lebih realistis: shader riak mengalir, kedalaman, buih, Fresnel, cincin hujan; tepian berlumpur dan batu sungai. Tepi air halus: medan di sekitar sungai dan kolam digambar dengan kisi 2 m, dan `Terrain.HeightAt` membaca bentuk yang sama.
- 🟡 Interior: warung bandrek dan kontrakan Ujang bisa dimasuki (dinding, pintu, perabot, tabrakan); kokpit untuk kendaraan tertutup (dasbor, setir, pilar). Kamera belakang belum menyesuaikan diri di dalam ruangan: pakai kamera orang pertama (V). Angkot belum punya kabin penumpang.
- ✅ Rig tulang dan animasi Blender: seluruh 8 karakter Rodin T-pose kini menggunakan rig **17 tulang** (`hips`, `spine`, `chest`, `neck`, `head`, `shoulder_l/r`, `arm_l/r`, `forearm_l/r`, `leg_l/r`, `shin_l/r`, `foot_l/r`) dengan penurunan klavikula halus, skinning aman untuk rok/sarung (`hero_mumu`, `hero_aceng`, `npc_ibu`), dan 10 klip biomekanik rapat (`idle`, `walk`, `run`, `sit` berloop, `jump`, `swim`, `tread`, `fish`, `badminton`, `sing`). Seluruh 15 karakter Rodin (termasuk 7 pemberi misi berpose A) dan seluruh 12 NPC Blender kini memiliki sendi lutut (`shin_l/r`), siku (`forearm_l/r`), dan kepala terartikulasi; kendaraan punya setang motor (`steer_f`), pedal becak (`crank`), kepala/ekor kuda delman, serta wiper hujan otomatis (`wiper_l/r`); hewan darat & air punya sayap/sirip/kepala/ekor terartikulasi. Belum ada prop joran, raket, atau mikrofon di tangan.
- ✅ NPC dengan penempatan berbasis lokasi POI/distrik (`LocationZoneAt`, `LocationCrowdFactor`), jadwal harian, cuaca & mati lampu, payung dan perilaku berteduh saat hujan deras, celetukan acak—dengan pengecualian khusus bagi hewan serta NPC warna-warni (`Badut`, `Pengamen`, `AnakPunk`) agar tetap meramaikan suasana game di segala cuaca dan waktu.
- ✅ Lalu lintas yang tertib: kendaraan mengantre di belakang yang lebih lambat, menyalip yang berhenti atau lamban bila lajur lawan kosong, bergantian di persimpangan, tidak pernah melangkah ke dalam kendaraan lain (diuji `TrafficNeverDrivesThroughItself`), melambat saat hujan/kabut, dan menyalakan lampu otomatis. Lampu merah di simpang jalan raya dalam kota bergiliran per lengan dan dipatuhi (`TrafficStopsAtARedLight`).
- ✅ Kehidupan jalanan: pedagang kaki lima berpikulan, polisi (mengatur lalu lintas), PNS, badut (melambai), pengamen (bermain gitar), dan anak punk di antara warga; kawanan merpati yang terbang saat didekati, monyet di Kebun Raya, ayam di kampung; lampu merah, tiang CCTV, spanduk dan light box toko bertulisan, videotron dengan iklan bergantian.
- ✅ Kehidupan air: ikan mas, kura-kura, dan bebek di setiap kolam; ikan, kura-kura, bebek, dan sesekali buaya pemalas di Ciliwung dan Cisadane. Semuanya menjauh bila didekati dan tidak pernah keluar dari air (`WaterAnimalsLiveInTheWaterAndStayThere`). Teratai dan eceng gondok mengapung di kolam dan tepi sungai, gelagah tumbuh di tepiannya (`PlaceWaterPlants`).
  - ⬜ Ikan yang berenang belum terhubung dengan mini game memancing, buaya hanya hanyut dan menjauh, dan tumbuhan air tidak bergoyang.
  - ⬜ Warga jalanan baru berjalan dan berdiri saja: pengamen belum bernyanyi, polisi belum mengatur lalu lintas, PKL belum bisa dibeli dagangannya. Pejalan kaki dan pemain tidak terikat lampu merah.
- ✅ Musik: **Pop Sunda ala Doel Sumbang** (tema siang 102 BPM, balada akustik malam/hujan 76 BPM, radio angkot joged Pop Sunda 118 BPM, dan fanfare suling-akustik Pop Sunda), lengkap dengan gitar akustik, kacapi, piano elektrik, bass pop, kendang Sunda + drum pop, dan suling cengkok—semuanya disintesis kode tanpa berkas audio eksternal.
- ✅ Misi sampingan dan lanjutan cerita flashdisk.

## Fase 3 — Visual 🟡

- ✅ Medan berlapis lewat shader kustom WGSL (detail ruang-dunia di atas warna chunk), genangan saat basah dengan riak hujan, pantulan basah (SSR, kualitas Tinggi).
- ✅ Pijakan mengikuti permukaan jalan: di lereng, jalan digambar rata dari tepi ke tepi sehingga berdiri di atas tanah; `Terrain.HeightAt` kini menjawab dengan permukaan jalan itu (karakter dan kendaraan tidak lagi tertanam), dan tinggi tanah dibaca dari dua segitiga yang sama dengan mesh.
- ✅ Pola garis pada pantulan (SSR) hilang: ketebalan uji lebih kecil dari satu langkah sinar; kini 1 m.
- 🟡 Bayangan lebih halus (filter 5x5 di Tinggi). Model kendaraan dan karakter resolusi tinggi belum: butuh kredit Rodin atau pemodelan manual.
- 🟡 Petir bercabang ✅; kabut berlapis (lembar kabut di ketinggian tetap) ✅; awan volumetrik ray marching ✅ di kualitas Tinggi (`CloudLayer`, Three.Net 0.12.2 dari nuget.org), kini juga terlihat di malam hari (cahaya bulan dan pendar kota); Sedang tetap memakai gumpalan low-poly.

## Fase 4 — Platform ⬜

- 🟡 Linux dan macOS: paket dibuat oleh CI, belum diuji di perangkat sungguhan.
- 🟡 Android: proyek `BarudakBogor.Android` (`arm64-v8a`, Vulkan 1.1, kontrol sentuh, antarmuka diskalakan ke layar) berjalan di perangkat nyata. AAB + APK bertanda tangan kunci unggah (`packaging/android/build-android.sh`) dan paket Play Store (`store/play`: listing id/en, ikon, feature graphic, screenshot dari tablet, kebijakan privasi, jawaban konten aplikasi) ✅. Belum: kinerja (sekitar 3–5 fps di Mali-G51) dan GPU "lost" sesekali setelah 8–10 menit (engine abort), hanya kualitas Hemat, audio menunggu inisialisasi `ndk-context` di Three.Net, dan belum pernah diunggah ke Play. iOS belum.
- ⬜ Konsol (Xbox, PlayStation): membutuhkan SDK dan lisensi pihak pertama.
- ✅ CI rilis: installer Windows, `.deb`/`.tar.gz` Linux, `.dmg` macOS.
- ⬜ Tanda tangan kode Windows dan notarisasi macOS (butuh sertifikat berbayar milik studio).

## Di luar rencana saat ini

- Multiplayer.
- Kekerasan terhadap warga: sengaja tidak ada. Pejalan kaki selalu sempat loncat.
