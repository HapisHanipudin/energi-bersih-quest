# Blueprint Proyek UAS SE.1 — Energi Bersih Quest: Village Tycoon (SDG 7)

- **Mata Kuliah:** Realitas Virtual dan Realitas Augmentasi (SE.1)
- **Dosen Pengampu:** Dr. Ridwan Raafi'udin, M.Kom.
- **Engine:** Unity Editor `2022.3.62f1` (3D Built-in Render Pipeline, PC Windows — Keyboard & Mouse)
- **Deadline Pengumpulan:** Rabu, 9 Desember 2026 (23.59 WIB)
- **Jadwal Demo Offline:** Kamis, 10 Desember 2026 (~3 menit/kelompok, tanpa PPT, langsung run di Unity)

---

## 1. Konsep & Balancing Gameplay (Pas untuk Demo 2–3 Menit)

**Premis:** Sebuah desa pulau masih bergantung pada PLTU fosil yang gelap dan berasap. Pemain bertugas mengubah desa menjadi **100% Energi Bersih (SDG 7)** dengan mekanik **Tycoon ala Roblox**:
1. Pemain memulai dengan **100 EcoCoin** + tersedia **6 Energy Orb** (`+25 EcoCoin` per orb) tersebar di desa agar pemain aktif bergerak sambil menunggu pendapatan pasif.
2. Di **Pos Pusat**, terdapat **Energy Collector Pad** (kotak penampung EcoCoin otomatis tiap 2 detik — diinjak untuk klaim saldo).
3. Di peta terdapat **5 Tycoon Buy Pad** yang muncul bertahap (*progressive unlock*). Warna pad otomatis **Hijau** jika saldo cukup, **Merah** jika belum cukup.

| Urutan | Nama Buy Pad | Harga | Income (+/2 dtk) | Energi Bersih | Efek Visual di Scene |
| :---: | :--- | :---: | :---: | :---: | :--- |
| **1** | **Panel Surya #1** | 100 | +20 | +15% | 3 panel surya buatan sendiri muncul di lapangan + unlock Pad 2 |
| **2** | **Menara Turbin Angin** | 140 | +30 | +20% | Turbin angin di bukit muncul & baling-baling berputar (`Rotate.cs`), lampu desa Zona 1 menyala + unlock Pad 3 |
| **3** | **Kincir Mikrohidro** | 220 | +40 | +20% | Kincir air di sungai muncul & berputar (`Rotate.cs`), lampu desa Zona 2 menyala + unlock Pad 4 |
| **4** | **Gardu Pintar & Baterai** | 320 | +50 | +20% | Gardu distribusi + tiang/kabel aktif menyala, seluruh lampu jalan menyala + unlock Pad 5 |
| **5** | **Matikan PLTU Fosil (Final)** | 420 | +60 | +25% (100%) | Asap PLTU berhenti (`ParticleSystem.Stop()`), kabut polusi hilang, langit cerah, panel **Victory SDG 7** muncul! |

> **Estimasi durasi main dari 0% → 100%:** ±90–120 detik (pas banget untuk demo 3 menit di depan dosen, sisa 1 menit untuk tunjukkan Hierarchy, elemen buatan sendiri, dan penjelasan script!).

---

## 2. Daftar Elemen Buatan Sendiri vs Aset Open-Source

> **Aturan Dosen:** Boleh pakai aset open-source satuan, **DILARANG pakai demo scene jadi**. Wajib tunjukkan elemen buatan sendiri di laporan.

### A. Elemen 100% Dibuat Sendiri (Wajib Discreenshot Proses Buatnya!)
1. **Terrain Pulau & Sungai** — Dibentuk dari kosong dengan Unity Terrain Tools (*Raise/Lower Terrain*, *Paint Texture* tanah/rumput/pasir, alur sungai + Plane air).
2. **Prefab `PanelSurya_Custom`** — Tiang (Cylinder) + rangka & papan sel surya miring 30° (Cube pipih) + Material biru metallic buatan sendiri.
3. **Prefab `TurbinAngin_Custom`** — Tiang tinggi (Cylinder) + Nacelle (Cube/Capsule) + Hub & 3 Bilah (Cube pipih dalam child `RotorPivot` yang dipasang `Rotate.cs`).
4. **Prefab `Mikrohidro_Custom`** — Rumah turbin (Cube) + Roda Kincir (Cylinder + 6–8 bilah Cube dalam `WheelPivot` + `Rotate.cs`).
5. **Prefab `GarduPintar_Custom`** — Bangunan gardu (Cube) + 3 unit Baterai (Cylinder hijau/kuning + Emission) + Papan status `TextMeshPro`.
6. **Prefab `PLTU_Fosil_Custom`** — Gedung pabrik + 2 cerobong (Cylinder) + **Particle System** asap abu-abu gelap.
7. **Prefab `TycoonBuyPad` & `EnergyCollectorPad`** — Alas pad (Cube pipih + BoxCollider `IsTrigger = true`) + floating 3D `TextMeshPro` (`BillboardText.cs`).
8. **Sistem UI & Seluruh 8 Script C#** (`Assets/Scripts/`).

### B. Aset Open-Source Satuan (Catat URL & Pembuatnya di Laporan!)
- Pohon / rumput / batu low-poly (misal *Simple Low Poly Nature Pack* atau *Low-Poly Simple Nature Pack* di Unity Asset Store — **hanya ambil prefab pohon/batunya, JANGAN buka demo scene-nya**).
- Model rumah desa sederhana (Unity Asset Store / Poly Pizza / Kenney Nature & City Kit).
- Skybox gratis & SFX klik/koin/menang (Pixabay Sound Effects / Freesound.org — lisensi CC0).

---

## 3. Langkah Setup Cepat di Unity 2022.3.62f1

1. **Buat Project 3D Core** baru (Unity `2022.3.62f1`), pastikan `Project Settings > Player > Active Input Handling = Both` (atau `Input Manager (Old)`).
2. **Import TMP Essentials:** Klik kanan Hierarchy → `3D Object > Text - TextMeshPro` → klik **Import TMP Essentials** (lalu hapus objek tesnya).
3. **Copy seluruh 9 file `.cs`** dari folder `Scripts/` ke `Assets/Scripts/` di Unity:
   - `PlayerController.cs`
   - `TycoonManager.cs`
   - `WeatherService.cs` *(Integrasi API Open-Meteo realtime Depok — mirip materi JSON `UnityWebRequest`)*
   - `EnergyCollectorPad.cs`
   - `TycoonBuyPad.cs`
   - `Rotate.cs`
   - `EnergyOrbPickup.cs`
   - `HUDManager.cs`
   - `BillboardText.cs`
4. **Setup Cuaca Realtime (Open-Meteo):**
   - Pasang `WeatherService.cs` pada GameObject `GameManager` (bersama `TycoonManager`).
   - Pastikan pada tiap `TycoonBuyPad`, field **`Energy Type`** diisi sesuai jenisnya: `Solar` (Panel Surya), `Wind` (Turbin Angin), `Hydro` (Kincir Air), `General` (Gardu/PLTU).
   - Centang **`Scale With Wind Speed`** pada komponen `Rotate` milik bilah Turbin Angin agar putaran baling-baling ikut terpengaruh angin realtime Depok.
   - Tambahkan satu `TMP_Text` kecil di pojok kanan atas Canvas untuk menampilkan cuaca realtime (drag ke `HUDManager > Weather Text`).
   - **Aman saat demo offline:** Timeout diset `3 detik`; jika gagal/tanpa internet otomatis fallback ke cache terakhir (`PlayerPrefs`) atau nilai default dan HUD menampilkan `"Mode Offline"`.
5. **Setup Player:**
   - Buat Empty `Player`, **set Tag = `Player`** (WAJIB! Semua trigger pad & orb mengecek `CompareTag("Player")`).
   - Tambah `CharacterController` (`Height = 2`, `Radius = 0.5`, `Center = (0, 1, 0)`) dan script `PlayerController`.
   - Jadikan `Main Camera` sebagai child `Player` pada posisi lokal `(0, 1.6, 0)`, lalu drag ke slot `Camera Transform` di `PlayerController`.
5. **Setup Trigger Pad (Buy Pad & Collector Pad):**
   - Pastikan BoxCollider pada pad dicentang **`Is Trigger = true`** dan ukuran Y collider cukup tinggi (misal `Size Y = 2`, `Center Y = 1`) supaya langsung terdeteksi saat `CharacterController` melangkah ke atas pad!
   - Pasang `BillboardText.cs` pada objek `Text (TMP)` di atas tiap pad agar teks selalu menghadap kamera.
6. **Setup Progressive Unlock:**
   - Di awal scene: **Pad 1 aktif**, sedangkan **Pad 2–5** dan seluruh **bangunan pembangkit** dinonaktifkan (`unchecked` di Inspector).
   - Pada Pad 1 isi `Next Pads To Reveal` = `[Pad 2]`, Pad 2 = `[Pad 3]`, dst.
   - Matikan (`enabled = false`) semua `Light` desa di awal, lalu masukkan ke array `Village Lights To Turn On` pada Pad 2, 3, 4.
   - Masukkan `ParticleSystem` asap PLTU ke `Smoke To Disable` pada Pad 5.
7. **Setup HUD Canvas:**
   - Buat `Canvas` (Screen Space - Overlay, UI Scale Mode: Scale With Screen Size `1920x1080`) berisi:
     - Panel kiri atas: `CoinsText`, `IncomeText`, `EnergyPercentText`, `EnergySlider`, `ObjectiveText`.
     - Panel bawah tengah: `ToastPanel` + `ToastText` (edukasi SDG 7).
     - Panel tengah: `VictoryPanel` + `VictorySummaryText` + Button `Restart` (OnClick → `HUDManager.RestartGame()`).

---

## 4. Pembagian Tugas 3 Orang & Jadwal 7 Hari (2–9 Desember 2026)

| Peran | Tanggung Jawab Utama | Output & Dokumentasi |
| :--- | :--- | :--- |
| **Anggota 1 — World & Asset Lead** *(pegang Master Project Unity)* | Buat Terrain pulau/sungai, bangun 6 Prefab 3D buatan sendiri, tata rumah desa/pohon/lampu, setting lighting & fog. | Scene utama + folder Prefabs + screenshot pembuatan terrain & tiap model 3D buatan sendiri + daftar URL sumber aset. |
| **Anggota 2 — Gameplay & UI Programmer** | Pasang & konfigurasi 8 script C#, hubungkan semua Buy Pad (1→5), Collector, Orbs, HUD Canvas, SFX, dan balancing kecepatan 2 menit. | Semua mekanik jalan tanpa error Console + screenshot Inspector tiap komponen & cuplikan penjelasan kode. |
| **Anggota 3 — QA, Polish & Lead Laporan** | Bantu hias lingkungan/papan info, uji semua edge case (saldo kurang, collider/batas pulau biar nggak jatuh, tombol Restart), kumpulkan semua screenshot, susun laporan PDF akhir. | Laporan UAS super detail & terstruktur + latihan dry-run demo 3 menit. |

### Roadmap Harian
- **Hari 1 (2 Des):** Buat project Unity, bentuk Terrain dasar + sungai, bangun 3 model buatan sendiri pertama (Panel Surya, Turbin Angin, Buy Pad). **Mulai kumpulkan screenshot.**
- **Hari 2 (3 Des):** Selesaikan 3 model buatan sendiri sisanya (Mikrohidro, Gardu, PLTU + asap) + masukkan aset satuan open-source (pohon, rumah).
- **Hari 3 (4 Des):** Pasang seluruh 8 script C#, setup Player + Collector + 5 Buy Pad progressive unlock + 6 Energy Orbs.
- **Hari 4 (5 Des):** Bangun HUD Canvas, Toast Edukasi, Victory Panel + tombol Restart, sambungkan lampu desa & transisi fog/langit.
- **Hari 5 (6 Des):** Tambah SFX gratis, batas pulau (invisible wall supaya player tidak jatuh dari terrain), balancing harga/waktu agar pas ~2 menit.
- **Hari 6 (7 Des):** Full testing (Play Mode dari 0% sampai 100% + Restart), lengkapi screenshot yang kurang, mulai finalisasi Laporan.
- **Hari 7 (8–9 Des):** Review kesesuaian **Laporan vs Demo Unity** (100% sama!), export PDF & kumpul sebelum **9 Des 23.59**, latihan presentasi demo 3 menit bertiga untuk **Kamis 10 Des**.

---

## 5. Struktur Laporan UAS & Checklist Screenshot Wajib

Mengikuti format laporan `PRAKTIKUM SE1` sebelumnya + penekanan dosen di video briefing:
1. **Cover** (Judul: *Energi Bersih Quest: Village Tycoon (SDG 7)*, Nama & NIM 3 anggota, Dosen Pengampu, UPNVJ 2026).
2. **Bab 1 — Pendahuluan:** Latar belakang & tujuan aplikasi (edukasi SDG 7), konsep Tycoon, pembagian peran 3 anggota.
3. **Bab 2 — Alat, Bahan & Daftar Sumber Aset:** Unity `2022.3.62f1`, Visual Studio, tabel **Elemen Buatan Sendiri** vs **Aset Open-Source (nama aset, pembuat, URL sumber, lisensi)**.
4. **Bab 3 — Perancangan & Pembuatan Scene dari Dasar (Screenshot Terbanyak!):**
   - SS Create Project & Scene kosong
   - SS pembuatan Terrain (sculpting, tekstur, sungai)
   - SS pembuatan masing-masing **6 elemen 3D buatan sendiri** (perlihatkan Hierarchy anak-anak primitifnya + Inspector Material/Transform!)
   - SS penempatan aset open-source & konfigurasi Lighting/Fog awal (kondisi polusi)
   - SS setup Player (`CharacterController` + `Main Camera` + Tag `Player`)
   - SS setup Canvas UI & Hierarchy keseluruhan scene
5. **Bab 4 — Implementasi Script C#:**
   - Kode + penjelasan fungsi & SS Inspector untuk tiap script (`PlayerController`, `TycoonManager`, `EnergyCollectorPad`, `TycoonBuyPad`, `Rotate`, `EnergyOrbPickup`, `HUDManager`, `BillboardText`).
6. **Bab 5 — Pengujian & Hasil Aplikasi (Before → After):**
   - SS kondisi awal desa (gelap, asap PLTU aktif, Energi 0%)
   - SS ambil Energy Orb & klaim Collector Pad
   - SS pad warna merah (saldo kurang) vs hijau (saldo cukup)
   - SS tiap tahap pembangunan (Panel Surya → Turbin berputar → Mikrohidro berputar → Gardu + lampu menyala)
   - SS kondisi akhir (asap mati, langit cerah, Energi 100%, Victory Panel + uji tombol Restart)
7. **Bab 6 — Kesimpulan.**
