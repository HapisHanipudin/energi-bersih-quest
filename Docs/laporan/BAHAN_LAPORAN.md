# Bahan Laporan UAS — Energi Bersih Quest: Village Tycoon (SDG 7)

Dokumen ini berisi bahan siap salin untuk laporan PDF. Strukturnya mengikuti [Bab 5 Blueprint](../../BLUEPRINT_UAS_SE1.md#5-struktur-laporan-uas--checklist-screenshot-wajib). Lengkapi tanda **[ISI]** dengan identitas, peran, sumber aset, dan bukti uji yang masih dibutuhkan.

---

## Cover

- **Judul:** Energi Bersih Quest: Village Tycoon (SDG 7)
- **Mata kuliah:** Realitas Virtual dan Realitas Augmentasi (SE.1)

**Anggota**

- Muhammad Hafizh Hanifuddin (2510511060)
- Hanif Naundra Arsantyo [ISI NIM]
- Raya [ISI Nama Lengkap & NIM]

**Dosen Pengampu SE.1**

- Muhammad Panji Muslim, S.Pd., M.Kom.
- Dr. Ridwan Raafi'udin, S.Kom., M.Kom.
- Galih Prakoso Rizky A, S.Kom., MMSI.

**Institusi:** UPN "Veteran" Jakarta, 2026

---

## Bab 1 — Pendahuluan

### 1.1 Latar belakang

Tujuan Pembangunan Berkelanjutan (SDG) nomor 7 menargetkan akses energi yang terjangkau, andal, berkelanjutan, dan modern bagi semua orang. Banyak desa di Indonesia masih bergantung pada pembangkit berbahan bakar fosil seperti PLTU batu bara. Pembangkit ini menghasilkan emisi karbon dan polusi udara. Energi terbarukan skala desa, seperti panel surya, turbin angin, dan mikrohidro, dapat menggantikan ketergantungan tersebut.

Pemain dapat melihat dampak transisi energi di desa ketika asap PLTU berhenti, langit menjadi cerah, dan lampu desa menyala.

### 1.2 Tujuan aplikasi

1. Mengedukasi pemain tentang jenis-jenis pembangkit energi bersih dan perannya.
2. Menunjukkan perbedaan visual antara desa berpolusi dan desa berenergi bersih.
3. Menghubungkan simulasi dengan data dunia nyata melalui cuaca realtime Depok (Open-Meteo API).

### 1.3 Konsep permainan

Dari beranda, pemain memasuki desa dengan kamera orang ketiga. EcoCoin membiayai lima tahap transisi, dari panel surya hingga penutupan PLTU. Cuaca Depok memengaruhi produksi energi. Tornado dan gempa dapat menghentikan produksi sampai pemain memperbaiki pembangkit. Mode Demo dirancang untuk presentasi 2–3 menit. Fase A menambahkan level, XP, dan syarat akses zona. Fase B menyediakan perakitan PLTS Silikon dan Codex Energi.

### 1.4 Pembagian peran

| Anggota | Peran |
| :--- | :--- |
| Hafizh | [ISI] |
| Hanif | [ISI] |
| Raya | [ISI] |

---

## Bab 2 — Alat, Bahan, dan Sumber Aset

### 2.1 Perangkat lunak

| Perangkat lunak | Versi | Kegunaan |
| :--- | :--- | :--- |
| Unity | 2022.3.62f1 (Built-in Render Pipeline) | Game engine, scene, build Windows |
| TextMeshPro | 3.0.7 | Teks HUD dan label 3D |
| Blender | 5.x | Pemodelan bangunan, rumah, vegetasi, batu, dan model ekspansi milik tim |
| Visual Studio / VS Code | — | Penulisan script C# |
| Python + NumPy | 3.x | Sintesis efek suara dan musik dari kode |
| Git + GitHub | — | Kolaborasi dan version control |

### 2.2 Elemen buatan sendiri

| Elemen | Cara pembuatan | Lokasi di repo |
| :--- | :--- | :--- |
| Terrain pulau, bukit, dan sungai | Unity Terrain yang dibentuk lewat editor script (heightmap superellipse, plateau bukit, kanal sungai) dan diberi 4 lapisan tekstur buatan sendiri | `Assets/Editor/IslandTerrainBuilder.cs`, `Assets/Art/Terrain/` |
| Panel Surya, Turbin Angin, Mikrohidro, Gardu Pintar, PLTU, Monumen | Dimodelkan di Blender lalu diekspor FBX | `BlenderSources/EnergiBersih_Models.blend`, `Assets/Models/` |
| Rumah desa, 2 jenis pohon, batu | Dimodelkan di Blender | `Assets/Models/` |
| Asap PLTU | Particle System Unity | `PLTU_Fosil_Custom` di scene |
| HUD, menu jeda, pengaturan, layar Victory | Dibangun lewat editor script | `Assets/Editor/HudStyler.cs` |
| 27 script runtime C# | Ditulis tim | `Assets/Scripts/` |
| 13 efek suara, suara ambien, dan musik latar | Disintesis dari kode (tanpa sampel rekaman) | `Tools/make_sfx.py`, `Assets/Audio/` |

Tim menyimpan kelima model ekspansi dalam [berkas kerja Blender](../../BlenderSources/EnergiBersih_Expansion.blend) (`BlenderSources/EnergiBersih_Expansion.blend`). Model FBX tersedia di `Assets/Models/Expansion/`. Setiap nama pada tabel membuka render modelnya.

| Model ekspansi | Jumlah segitiga (tris) |
| --- | ---: |
| [PerovskiteTandemPanel](../screenshots/blender/expansion/PerovskiteTandemPanel.png) | 364 |
| [InverterBox](../screenshots/blender/expansion/InverterBox.png) | 516 |
| [BatteryPack](../screenshots/blender/expansion/BatteryPack.png) | 576 |
| [WaveBuoy](../screenshots/blender/expansion/WaveBuoy.png) | 704 |
| [GeothermalPlant](../screenshots/blender/expansion/GeothermalPlant.png) | 1.086 |

### 2.3 Aset dan layanan pihak ketiga

| Aset / layanan | Pembuat | Sumber | Lisensi |
| :--- | :--- | :--- | :--- |
| Font Plus Jakarta Sans | Tokotype | https://fonts.google.com/specimen/Plus+Jakarta+Sans | SIL Open Font License 1.1 (`Assets/Art/Fonts/PlusJakartaSans-OFL.txt`) |
| Data cuaca realtime | Open-Meteo | https://open-meteo.com | CC BY 4.0 (wajib mencantumkan atribusi) |
| TextMeshPro | Unity Technologies | Unity Package Manager | Unity Companion License |
| `stylized-tree` (pohon) | [ISI] | [ISI] | [ISI] |
| `street-lamp` (lampu jalan) | [ISI] | [ISI] | [ISI] |
| `button-round-flat` (tombol pad) | [ISI] | [ISI] | [ISI] |

Tidak ada demo scene atau paket scene jadi yang dipakai.

---

## Bab 3 — Perancangan dan Pembuatan Scene

### 3.1 Tata letak pulau

| Objek | Posisi (x, y, z) |
| :--- | :--- |
| Titik awal pemain | (0, 0.1, −8) |
| Collector Energi | (0, 0, 0) |
| Pad 1 Panel Surya → bangunan | (0, 0, 6) → (0, 0, 13) |
| Pad 2 Turbin Angin → bangunan di bukit | (14, 0, 10) → (22, 2.5, 16) |
| Pad 3 Mikrohidro → bangunan di sungai | (−10, 0, 8) → (−16, 0, 10) |
| Pad 4 Gardu Pintar → bangunan | (10, 0, −3) → (16, 0, −6) |
| Pad 5 Matikan PLTU | (−12, 0, −13) |
| PLTU batu bara | (−27, 0, −22) |
| Monumen energi bersih | (−9.5, 0, −19) |

### 3.2 Pencahayaan dan atmosfer

Pada awal permainan, asap PLTU dan kabut kecokelatan menandai desa yang masih memakai batu bara. Saat persentase energi bersih naik, `TycoonManager.UpdateAtmosphere()` mengubah warna cahaya, langit, dan kepadatan kabut. Waktu lokal dan tutupan awan ikut memengaruhi pencahayaan. Pada tahap terakhir, asap PLTU berhenti.

### 3.3 Screenshot Editor yang perlu diambil manual [ISI]

Dua tampilan Scene sudah tersedia di Bab 5. Untuk bukti proses dan pengaturan rinci, ambil gambar dari Unity Editor dengan scene `Assets/Scenes/VillageTycoon.unity` terbuka:

- [ ] Window Hierarchy keseluruhan scene (bentangkan `Tycoon_Structures`, `Tycoon_Gameplay`, `HUD_Canvas`).
- [ ] Inspector `Island_Terrain` (tab Paint Texture memperlihatkan 4 Terrain Layer).
- [ ] Inspector tiap bangunan (Transform + child `Visuals` + material).
- [ ] Blender: tampilan modelling tiap model (sudah tersedia render di `Docs/screenshots/blender/`).
- [ ] Inspector `PLTU_Fosil_Custom/CoalSmoke_1` (Particle System).
- [ ] Inspector `Player` (CharacterController, PlayerController, tag `Player`).
- [ ] Inspector `GameManager` (TycoonManager, WeatherService).
- [ ] Lighting window (fog aktif) dan Inspector `Directional Light`.
- [ ] Menu `Tools > Energi Bersih Quest` untuk menunjukkan editor tool buatan sendiri.

---

## Bab 4 — Implementasi Script C#

### 4.1 Script runtime (27)

Nama file dihitung dari `Assets/Scripts/`, termasuk subfolder `Assembly/` dan `Codex/`.

| Kelompok | File | Fungsi |
| --- | --- | --- |
| Inti | [PlayerController.cs](../../Assets/Scripts/PlayerController.cs) | Gerak, kamera orang ketiga, zoom, respawn, dan interaksi perbaikan |
| Inti | [TycoonManager.cs](../../Assets/Scripts/TycoonManager.cs) | Saldo, pendapatan, progres energi bersih, atmosfer, dan kemenangan |
| Inti | [WeatherService.cs](../../Assets/Scripts/WeatherService.cs) | Mengambil cuaca Depok, menghitung tiga pengali, dan menyimpan nilai cadangan |
| Inti | [EnergyCollectorPad.cs](../../Assets/Scripts/EnergyCollectorPad.cs) | Menampung pendapatan per dua detik dan membayarnya saat pemain menginjak pad |
| Inti | [EnergyOrbPickup.cs](../../Assets/Scripts/EnergyOrbPickup.cs) | Memberi EcoCoin dan XP saat orb diambil |
| Inti | [TycoonBuyPad.cs](../../Assets/Scripts/TycoonBuyPad.cs) | Memeriksa saldo, membeli tahap pembangunan, dan mengaktifkan pad berikutnya |
| Inti | [HUDManager.cs](../../Assets/Scripts/HUDManager.cs) | Menampilkan misi, ekonomi, cuaca, XP, peringatan kerusakan, dan layar kemenangan |
| Inti | [PauseMenu.cs](../../Assets/Scripts/PauseMenu.cs) | Mengatur jeda, pengaturan, dan pilihan Mode Demo |
| Inti | [GameSettings.cs](../../Assets/Scripts/GameSettings.cs) | Menerapkan preferensi pemain dan menyimpannya di PlayerPrefs |
| Inti | [Rotate.cs](../../Assets/Scripts/Rotate.cs) | Memutar rotor turbin dan kincir air |
| Inti | [BillboardText.cs](../../Assets/Scripts/BillboardText.cs) | Menghadapkan label 3D ke kamera |
| Beranda | [HomeScreenManager.cs](../../Assets/Scripts/HomeScreenManager.cs) | Menampilkan menu utama dan mengalihkan kamera serta kontrol saat permainan dimulai |
| Peristiwa desa | [DisasterEventManager.cs](../../Assets/Scripts/DisasterEventManager.cs) | Menjadwalkan tornado dan gempa serta memilih pembangkit terdampak |
| Peristiwa desa | [PowerPlantController.cs](../../Assets/Scripts/PowerPlantController.cs) | Menandai kerusakan, mengurangi produksi, dan memulihkan pembangkit saat diperbaiki |
| Peristiwa desa | [StreetLampController.cs](../../Assets/Scripts/StreetLampController.cs) | Menyalakan lampu jalan sesuai pasokan daya dan waktu malam |
| Peristiwa desa | [ConfettiCelebration.cs](../../Assets/Scripts/ConfettiCelebration.cs) | Menampilkan animasi konfeti saat perayaan |
| Fase A | [PlayerProgressionManager.cs](../../Assets/Scripts/PlayerProgressionManager.cs) | Menghitung XP, ambang level berikutnya, dan kenaikan level |
| Fase A | [ZoneManager.cs](../../Assets/Scripts/ZoneManager.cs) | Memeriksa syarat level, saldo, dan energi bersih untuk lima zona |
| Fase A | [ZoneGate.cs](../../Assets/Scripts/ZoneGate.cs) | Menampilkan syarat dan mengaktifkan pembatas zona yang terkunci |
| Fase B | [Assembly/GeneratorRecipe.cs](../../Assets/Scripts/Assembly/GeneratorRecipe.cs) | Menyimpan resep, urutan komponen, dan hasil perakitan sebagai ScriptableObject |
| Fase B | [Assembly/BuildSiteController.cs](../../Assets/Scripts/Assembly/BuildSiteController.cs) | Mengatur langkah perakitan, Uji Nyala, bintang, dan hadiah XP |
| Fase B | [Assembly/AssemblyComponentItem.cs](../../Assets/Scripts/Assembly/AssemblyComponentItem.cs) | Menangani komponen yang diambil, dibawa, dan dilepaskan pemain |
| Fase B | [Assembly/AssemblySocket.cs](../../Assets/Scripts/Assembly/AssemblySocket.cs) | Memeriksa apakah komponen sesuai dengan soket dan urutan pemasangan |
| Fase B | [Assembly/AssemblyMiniPuzzleUI.cs](../../Assets/Scripts/Assembly/AssemblyMiniPuzzleUI.cs) | Menampilkan teka-teki sudut panel dan warna kabel |
| Fase B | [Assembly/AssemblyVisualBuilder.cs](../../Assets/Scripts/Assembly/AssemblyVisualBuilder.cs) | Membentuk visual komponen dan hologram pemasangan |
| Codex Energi | [Codex/EnergyCodexData.cs](../../Assets/Scripts/Codex/EnergyCodexData.cs) | Menyediakan entri teknologi dan kategori kematangannya |
| Codex Energi | [Codex/EnergyCodexUI.cs](../../Assets/Scripts/Codex/EnergyCodexUI.cs) | Menampilkan Panduan Rakit dan ensiklopedia dengan filter komersial, pilot, atau riset |

### 4.2 Script Editor (8)

| File di `Assets/Editor/` | Fungsi |
| --- | --- |
| [VillageTycoonSceneBuilder.cs](../../Assets/Editor/VillageTycoonSceneBuilder.cs) | Membuat scene prototipe dan memvalidasi referensi komponen |
| [IslandTerrainBuilder.cs](../../Assets/Editor/IslandTerrainBuilder.cs) | Membentuk pulau, bukit, dan sungai serta menerapkan lapisan terrain |
| [ModelIntegrator.cs](../../Assets/Editor/ModelIntegrator.cs) | Menempatkan model bangunan, vegetasi, dan lampu desa |
| [HudStyler.cs](../../Assets/Editor/HudStyler.cs) | Menyusun HUD, beranda, menu jeda, pengaturan, dan panel kemenangan |
| [AudioWiring.cs](../../Assets/Editor/AudioWiring.cs) | Menghubungkan musik, suara lingkungan, dan efek suara |
| [SceneAutoUpgrader.cs](../../Assets/Editor/SceneAutoUpgrader.cs) | Menerapkan pembaruan aset dan fitur v2 ke scene VillageTycoon |
| [ZoneFrameworkSetup.cs](../../Assets/Editor/ZoneFrameworkSetup.cs) | Menempatkan gerbang dan memasang pengelola zona untuk pengujian Fase A |
| [AssemblyCodexSetup.cs](../../Assets/Editor/AssemblyCodexSetup.cs) | Membuat aset resep dan menempatkan lokasi perakitan PLTS Silikon |

### 4.3 Pengali cuaca dan pendapatan

`WeatherService` membaca radiasi (W/m²), tutupan awan (%), kecepatan angin (m/s), dan presipitasi per interval (mm). Ketiga pengali berada pada rentang 0,8–1,2×.

| Pengali | Perhitungan |
| --- | --- |
| Surya | Batasi `radiasi / 850` dan `awan / 100` ke rentang 0–1. Fraksi cerah = 1 − fraksi awan. Skor siang = 0,7 × fraksi radiasi + 0,3 × fraksi cerah. Skor malam = 0,15 × fraksi cerah. Pengali = 0,8 + 0,4 × skor. |
| Angin | Pengali = 0,8 + 0,4 × fraksi angin. Fraksi angin = kecepatan / 8, dibatasi pada 0–1. |
| Hujan | Laju hujan (mm/jam) = presipitasi × 3.600 / durasi interval dalam detik. Pengali = 0,8 + 0,08 × laju hujan, dibatasi pada 0,8–1,2. Mode Demo memakai 1× untuk pendapatan mikrohidro. |

Setiap dua detik, Collector menerima hasil pembulatan **(surya aktif × pengali surya) + (angin aktif × pengali angin) + (hidro aktif × pengali hidro) + pendapatan aktif lainnya**. Nilai aktif sudah memperhitungkan pembangkit rusak. Dalam kondisi offline, permainan memakai cuaca tersimpan atau nilai bawaan.

---

## Bab 5 — Pengujian dan Hasil

### 5.1 Screenshot hasil (sudah tersedia)

| Kondisi | File |
| :--- | :--- |
| Awal: desa berpolusi, energi 0% | `Docs/laporan/screenshots/01_awal_polusi.png` |
| Pad merah (saldo kurang) | `Docs/laporan/screenshots/02_pad_merah.png` |
| Panel Surya terbangun | `Docs/laporan/screenshots/03_panel_surya.png` |
| Turbin angin berputar di bukit | `Docs/laporan/screenshots/04_turbin_angin.png` |
| Mikrohidro di sungai | `Docs/laporan/screenshots/05_mikrohidro.png` |
| Gardu pintar dan lampu desa | `Docs/laporan/screenshots/06_gardu_lampu.png` |
| PLTU sebelum dimatikan (asap aktif) | `Docs/laporan/screenshots/07_pltu_asap.png` |
| PLTU sesudah dimatikan (asap berhenti, langit cerah) | `Docs/laporan/screenshots/07b_pltu_padam.png` |
| Layar Victory | `Docs/laporan/screenshots/08_victory.png` |
| Mode Jelajahi Desa | `Docs/laporan/screenshots/09_jelajahi_desa.png` |
| Menu jeda | `Docs/laporan/screenshots/10_menu_jeda.png` |
| Menu pengaturan | `Docs/laporan/screenshots/11_pengaturan.png` |
| Pulau dari atas, semua terbangun | `Docs/screenshots/unity/island_overview_all_built.png` |

**Bukti Wave 1** di `Docs/laporan/screenshots/v2/`

| Tampilan | Berkas |
| --- | --- |
| Beranda sebelum memulai permainan | [v2_01_homescreen.png](screenshots/v2/v2_01_homescreen.png) |
| Kamera orang ketiga saat menjelajah desa | [v2_02_thirdperson_gameplay.png](screenshots/v2/v2_02_thirdperson_gameplay.png) |
| Konfeti pada layar kemenangan | [v2_03_victory_confetti.png](screenshots/v2/v2_03_victory_confetti.png) |
| Peringatan bencana saat permainan berlangsung | [v2_04_disaster_event.png](screenshots/v2/v2_04_disaster_event.png) |
| Tata letak pulau di Unity Editor | [editor_scene_overview.png](screenshots/v2/editor_scene_overview.png) |
| Penempatan aset desa di Unity Editor | [editor_scene_village_assets.png](screenshots/v2/editor_scene_village_assets.png) |

### 5.2 Tabel uji fungsional

Status **Lulus** pada skenario 1–15 berasal dari pengujian versi awal. Untuk build penyerahan, catat commit, mode, dan hasil uji ulang. Skenario gerbang dan perakitan memakai scene yang sudah disiapkan sesuai [petunjuk Editor](../../README.md#penyiapan-gerbang-dan-lokasi-rakit).

| No | Skenario | Langkah | Hasil yang diharapkan | Status |
| :---: | :--- | :--- | :--- | :---: |
| 1 | Ambil Energy Orb | Jalan menembus orb | Saldo bertambah, orb hilang, suara pickup | Lulus |
| 2 | Klaim Collector | Injak Collector setelah ada pembangkit | Saldo bertambah sesuai isi collector | Lulus |
| 3 | Saldo kurang | Injak pad dengan saldo di bawah biaya | Pad merah, suara tolak, bangunan tidak muncul | Lulus |
| 4 | Beli pembangkit | Injak pad dengan saldo cukup | Saldo berkurang, bangunan muncul, toast edukasi, progres kumulatif menjadi 15%, 35%, 55%, 75%, lalu 100% sesuai tahap | Lulus |
| 5 | Turbin dan kincir berputar | Bangun Pad 2 dan Pad 3 | Rotor dan kincir berputar | Lulus |
| 6 | Lampu desa | Bangun Pad 2–4 | Lampu jalan zona terkait menyala | Lulus |
| 7 | Matikan PLTU | Bangun Pad 5 | Asap berhenti, atmosfer cerah, energi 100% | Lulus |
| 8 | Victory tertunda | Selesaikan Pad 5 | Layar Victory muncul ±3 detik kemudian | Lulus |
| 9 | Jelajahi Desa | Klik **Jelajahi Desa** | Layar tertutup, pemain bisa bergerak, badge SDG 7 muncul | Lulus |
| 10 | Main Lagi | Klik **Main Lagi** | Scene dimuat ulang dari 0% | Lulus |
| 11 | Menu jeda | Tekan Esc | Game berhenti, menu muncul, kursor bebas | Lulus |
| 12 | Pengaturan tersimpan | Ubah volume/FOV, tutup dan buka game | Nilai pengaturan tetap | Lulus |
| 13 | Cuaca offline | Matikan internet lalu jalankan | Panel cuaca OFFLINE, game tetap jalan | [ISI] |
| 14 | Jatuh dari pulau | Turun hingga melewati batas respawn | Pemain kembali ke titik awal | [ISI] |
| 15 | Build Windows | Jalankan `EnergiBersihQuest.exe` | Game berjalan tanpa Unity Editor | Lulus |
| 16 | Beranda | Buka permainan, pilih Mulai Bermain, lalu Keluar dari menu jeda | Kontrol berpindah ke pemain lalu kembali ke beranda | Beranda terdokumentasi, uji transisi [ISI] |
| 17 | Bencana dan perbaikan | Capai 55%, tunggu tornado, tahan E di dekat pembangkit merah, lalu ulangi saat gempa | Pembangkit berhenti menghasilkan pendapatan saat rusak. Setelah diperbaiki, produksi pulih dan pemain mendapat 60 XP | Bencana terdokumentasi, uji pemulihan [ISI] |
| 18 | Level dan XP | Dari sesi baru, beli pad pertama lalu ambil lima orb | 100 XP dari pad dan 50 XP dari orb membawa pemain ke level 2 dengan sisa 0 XP | [ISI] |
| 19 | Mode Demo dan zona | Sebelum memenuhi syarat Zona 2, matikan Mode Demo di Pengaturan. Periksa gerbang, aktifkan lagi, lalu buka kembali game | Gerbang tertutup saat syarat berlaku, terbuka dalam Mode Demo, dan pilihan tersimpan | [ISI] |
| 20 | Codex Energi | Tekan Tab saat bermain, pilih Codex Energi, coba filter, lalu tutup dengan B | Entri mengikuti filter dan kontrol kembali ke pemain | [ISI] |
| 21 | Perakitan PLTS | Buka Panduan Rakit, pasang tujuh komponen dengan E, selesaikan dua teka-teki, lalu jalankan Uji Nyala | Ringkasan menampilkan bintang dan produksi. Pemain mendapat XP perakitan | [ISI] |

---

## Bab 6 — Kesimpulan (draf)

Energi Bersih Quest berhasil menyajikan simulasi transisi desa dari PLTU batu bara menuju 100% energi bersih dengan kamera orang ketiga. Lima tahap pembangunan memperkenalkan panel surya, turbin angin, mikrohidro, dan jaringan pintar, masing-masing disertai pesan edukasi SDG 7. Integrasi cuaca realtime Depok membuat pendapatan energi terbarukan bergantung pada kondisi alam nyata. Perubahan atmosfer yang bertahap memperlihatkan dampak transisi energi secara langsung.

Pengembangan lanjutan yang dapat dilakukan: mode VR dan tingkat kesulitan berbasis kebutuhan listrik penduduk.

---

## Lampiran

- Repository: https://github.com/HapisHanipudin/energi-bersih-quest
- File siap main: halaman Releases repository (`EnergiBersihQuest-Windows.zip`)
- Panduan bermain: [`PANDUAN_BERMAIN.md`](../../PANDUAN_BERMAIN.md)
