# Bahan Laporan UAS — Energi Bersih Quest: Village Tycoon (SDG 7)

Dokumen ini berisi bahan siap salin untuk laporan PDF. Strukturnya mengikuti [Bab 5 Blueprint](../../BLUEPRINT_UAS_SE1.md#5-struktur-laporan-uas--checklist-screenshot-wajib). Bagian bertanda **[ISI]** harus dilengkapi tim (nama, NIM, dosen, dan screenshot Editor yang perlu diambil manual).

---

## Cover

- **Judul:** Energi Bersih Quest: Village Tycoon (SDG 7)
- **Mata kuliah:** Realitas Virtual dan Realitas Augmentasi (SE.1)
- **Anggota:** [ISI] Hafizh (NIM), Hanif (NIM), Raya (NIM)
- **Dosen pengampu:** [ISI]
- **Institusi:** UPN "Veteran" Jakarta, 2026

---

## Bab 1 — Pendahuluan

### 1.1 Latar belakang

Tujuan Pembangunan Berkelanjutan (SDG) nomor 7 menargetkan akses energi yang terjangkau, andal, berkelanjutan, dan modern bagi semua orang. Banyak desa di Indonesia masih bergantung pada pembangkit berbahan bakar fosil seperti PLTU batu bara. Pembangkit ini menghasilkan emisi karbon dan polusi udara. Energi terbarukan skala desa, seperti panel surya, turbin angin, dan mikrohidro, dapat menggantikan ketergantungan tersebut.

Konsep transisi energi sering terasa abstrak bagi masyarakat umum. Simulasi 3D interaktif membuat pemain melihat langsung dampak setiap keputusan: asap PLTU berhenti, langit menjadi cerah, dan lampu desa menyala.

### 1.2 Tujuan aplikasi

1. Mengedukasi pemain tentang jenis-jenis pembangkit energi bersih dan perannya.
2. Menunjukkan perbedaan visual antara desa berpolusi dan desa berenergi bersih.
3. Menghubungkan simulasi dengan data dunia nyata melalui cuaca realtime Depok (Open-Meteo API).

### 1.3 Konsep permainan

Pemain menjelajahi pulau dari sudut pandang orang pertama. Pemain mengumpulkan EcoCoin, membangun lima pembangkit secara bertahap, lalu mematikan PLTU. Efisiensi panel surya dan turbin angin mengikuti radiasi matahari, kecepatan angin, dan tutupan awan di Depok saat game dimainkan. Satu sesi demo berlangsung sekitar 2–3 menit.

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
| Blender | 5.x | Pemodelan 3D low-poly semua bangunan, rumah, pohon, dan batu |
| Visual Studio / VS Code | — | Penulisan script C# |
| Python + NumPy | 3.x | Sintesis efek suara dan musik dari kode |
| Git + GitHub (Git LFS) | — | Kolaborasi dan version control |

### 2.2 Elemen buatan sendiri

| Elemen | Cara pembuatan | Lokasi di repo |
| :--- | :--- | :--- |
| Terrain pulau, bukit, dan sungai | Unity Terrain yang dibentuk lewat editor script (heightmap superellipse, plateau bukit, kanal sungai) dan diberi 4 lapisan tekstur buatan sendiri | `Assets/Editor/IslandTerrainBuilder.cs`, `Assets/Art/Terrain/` |
| Panel Surya, Turbin Angin, Mikrohidro, Gardu Pintar, PLTU, Monumen | Dimodelkan di Blender lalu diekspor FBX | `BlenderSources/EnergiBersih_Models.blend`, `Assets/Models/` |
| Rumah desa, 2 jenis pohon, batu | Dimodelkan di Blender | `Assets/Models/` |
| Asap PLTU | Particle System Unity | `PLTU_Fosil_Custom` di scene |
| HUD, menu jeda, pengaturan, layar Victory | Dibangun lewat editor script | `Assets/Editor/HudStyler.cs` |
| 11 script gameplay C# | Ditulis tim | `Assets/Scripts/` |
| 13 efek suara, suara ambien, dan musik latar | Disintesis dari kode (tanpa sampel rekaman) | `Tools/make_sfx.py`, `Assets/Audio/` |

### 2.3 Aset dan layanan pihak ketiga

| Aset / layanan | Pembuat | Sumber | Lisensi |
| :--- | :--- | :--- | :--- |
| Font Plus Jakarta Sans | Tokotype | https://fonts.google.com/specimen/Plus+Jakarta+Sans | SIL Open Font License 1.1 (`Assets/Art/Fonts/PlusJakartaSans-OFL.txt`) |
| Data cuaca realtime | Open-Meteo | https://open-meteo.com | CC BY 4.0 (wajib mencantumkan atribusi) |
| TextMeshPro | Unity Technologies | Unity Package Manager | Unity Companion License |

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

Kondisi awal (polusi): cahaya matahari abu-abu redup (intensitas 0.75), kabut kecokelatan tebal (density 0.02), langit kusam, dan ambient trilight gelap.

Kondisi akhir (100% bersih): cahaya hangat (intensitas 1.4), kabut biru tipis (density 0.0025), langit biru cerah, dan ambient trilight terang. `TycoonManager.UpdateAtmosphere()` menginterpolasi semua nilai ini sesuai persentase energi bersih.

### 3.3 Screenshot Editor yang perlu diambil manual [ISI]

Ambil dari Unity Editor dengan scene `Assets/Scenes/VillageTycoon.unity` terbuka:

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

| Script | Baris | Fungsi |
| :--- | ---: | :--- |
| `PlayerController.cs` | 164 | Gerak FPS (jalan, lari, lompat), kunci kursor, suara langkah, respawn bila jatuh, membaca sensitivitas/FOV dari pengaturan |
| `TycoonManager.cs` | 239 | Singleton ekonomi EcoCoin, tick pendapatan 2 detik, progres energi bersih, transisi atmosfer, pemicu Victory, sumber audio |
| `WeatherService.cs` | 160 | Mengambil cuaca Depok dari Open-Meteo, menghitung multiplier surya/angin (0.8x–1.2x), fallback offline |
| `EnergyCollectorPad.cs` | 92 | Menampung EcoCoin pasif, diklaim saat pemain menginjak pad |
| `TycoonBuyPad.cs` | 156 | Pad pembelian: warna hijau/merah sesuai saldo, membuka bangunan, menyalakan lampu desa, mematikan asap PLTU |
| `EnergyOrbPickup.cs` | 38 | Orb bonus EcoCoin yang melayang dan berputar |
| `HUDManager.cs` | 206 | HUD koin, progres, misi, cuaca, toast edukasi SDG 7, layar Victory tertunda, mode Jelajahi Desa |
| `PauseMenu.cs` | 140 | Menu jeda (Esc), pengaturan audio/kontrol/grafis, main ulang, keluar |
| `GameSettings.cs` | 40 | Menyimpan pengaturan pemain di PlayerPrefs dan menerapkannya saat game dibuka |
| `Rotate.cs` | 20 | Memutar rotor turbin dan kincir air, kecepatan turbin mengikuti angin realtime |
| `BillboardText.cs` | 17 | Label 3D selalu menghadap kamera |

Editor tool buatan sendiri (`Assets/Editor/`): `VillageTycoonSceneBuilder`, `IslandTerrainBuilder`, `ModelIntegrator`, `HudStyler`, `AudioWiring`. Semua bisa dijalankan dari menu `Tools > Energi Bersih Quest`.

### 4.1 Rumus multiplier cuaca

- Surya: berbasis radiasi matahari (W/m²) dan tutupan awan (%), dibatasi 0.8x–1.2x.
- Angin: berbasis kecepatan angin (m/s), dibatasi 0.8x–1.2x. Nilai ini juga mengatur kecepatan putar rotor turbin.
- Pendapatan per tick = jumlah pendapatan dasar pembangkit × multiplier jenisnya.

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

### 5.2 Tabel uji fungsional

| No | Skenario | Langkah | Hasil yang diharapkan | Status |
| :---: | :--- | :--- | :--- | :---: |
| 1 | Ambil Energy Orb | Jalan menembus orb | Saldo bertambah, orb hilang, suara pickup | Lulus |
| 2 | Klaim Collector | Injak Collector setelah ada pembangkit | Saldo bertambah sesuai isi collector | Lulus |
| 3 | Saldo kurang | Injak pad dengan saldo di bawah biaya | Pad merah, suara tolak, bangunan tidak muncul | Lulus |
| 4 | Beli pembangkit | Injak pad dengan saldo cukup | Saldo berkurang, bangunan muncul, toast edukasi, progres naik 20% | Lulus |
| 5 | Turbin dan kincir berputar | Bangun Pad 2 dan Pad 3 | Rotor dan kincir berputar | Lulus |
| 6 | Lampu desa | Bangun Pad 2–4 | Lampu jalan zona terkait menyala | Lulus |
| 7 | Matikan PLTU | Bangun Pad 5 | Asap berhenti, atmosfer cerah, energi 100% | Lulus |
| 8 | Victory tertunda | Selesaikan Pad 5 | Layar Victory muncul ±3 detik kemudian | Lulus |
| 9 | Jelajahi Desa | Klik **Jelajahi Desa** | Layar tertutup, pemain bisa bergerak, badge SDG 7 muncul | Lulus |
| 10 | Main Lagi | Klik **Main Lagi** | Scene dimuat ulang dari 0% | Lulus |
| 11 | Menu jeda | Tekan Esc | Game berhenti, menu muncul, kursor bebas | Lulus |
| 12 | Pengaturan tersimpan | Ubah volume/FOV, tutup dan buka game | Nilai pengaturan tetap | Lulus |
| 13 | Cuaca offline | Matikan internet lalu jalankan | Panel cuaca OFFLINE, game tetap jalan | [ISI] |
| 14 | Jatuh dari pulau | Lompat ke laut | Pemain kembali ke titik awal | [ISI] |
| 15 | Build Windows | Jalankan `EnergiBersihQuest.exe` | Game berjalan tanpa Unity Editor | Lulus |

---

## Bab 6 — Kesimpulan (draf)

Energi Bersih Quest berhasil menyajikan simulasi transisi desa dari PLTU batu bara menuju 100% energi bersih dalam format game first-person. Lima tahap pembangunan memperkenalkan panel surya, turbin angin, mikrohidro, dan jaringan pintar, masing-masing disertai pesan edukasi SDG 7. Integrasi cuaca realtime Depok membuat pendapatan energi terbarukan bergantung pada kondisi alam nyata. Perubahan atmosfer yang bertahap memperlihatkan dampak transisi energi secara langsung.

Pengembangan lanjutan yang dapat dilakukan: mode VR, siklus siang-malam, dan tingkat kesulitan berbasis kebutuhan listrik penduduk.

---

## Lampiran

- Repository: https://github.com/HapisHanipudin/energi-bersih-quest
- File siap main: halaman Releases repository (`EnergiBersihQuest-Windows.zip`)
- Panduan bermain: [`PANDUAN_BERMAIN.md`](../../PANDUAN_BERMAIN.md)
