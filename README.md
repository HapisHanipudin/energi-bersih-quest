# Energi Bersih Quest: Village Tycoon (SDG 7)

Proyek UAS Mata Kuliah **Realitas Virtual dan Realitas Augmentasi (SE.1)** — UPN "Veteran" Jakarta (2026).

Dalam simulasi 3D dengan kamera orang ketiga ini, pemain mengubah desa pulau yang bergantung pada PLTU batu bara menjadi desa dengan **100% energi bersih (SDG 7)**.

- **Unity Version:** `2022.3.62f1` (3D Built-in Render Pipeline, PC Windows)
- **Tim:** Hafizh (`HapisHanipudin`), Hanif (`hanifnaundraa-lang`), Raya (`araya-strina`)
- **Dokumen Terkait:**
  - [BLUEPRINT_UAS_SE1.md](BLUEPRINT_UAS_SE1.md) — Konsep, jadwal 7 hari, checklist laporan & screenshot UAS
  - [SYSTEM_DESIGN.md](SYSTEM_DESIGN.md) — Alur sistem lengkap, posisi spawn, progresi, & panduan handoff tim Design
  - [Rencana kerja UAS](RENCANA_KERJA_UAS.md) — Gantt, dependensi, PIC, dan kriteria selesai tiap tugas

---

## Main Sekarang (Windows)

Unduh `EnergiBersihQuest-Windows.zip`, ekstrak seluruh isinya, lalu jalankan `EnergiBersihQuest.exe`. Periksa versi pada halaman unduhan untuk mengetahui fitur yang tersedia di build tersebut. [Rilis terbaru untuk Windows](https://github.com/HapisHanipudin/energi-bersih-quest/releases/latest) · [Panduan bermain](PANDUAN_BERMAIN.md)

Bahan laporan (draf per bab, tabel aset & lisensi, tabel uji, dan screenshot hasil): [Docs/laporan/BAHAN_LAPORAN.md](Docs/laporan/BAHAN_LAPORAN.md).

---

## Fitur di repositori

- Beranda menyediakan **Mulai Bermain**, petunjuk, pengaturan, dan cuaca Depok. Mode Demo aktif secara bawaan untuk presentasi 2–3 menit.
- Lima pad menuntun pemain dari panel surya hingga penutupan PLTU. Pemain mengumpulkan EcoCoin, memperbaiki pembangkit yang terkena tornado atau gempa, lalu merayakan kemenangan dengan konfeti.
- Data Open-Meteo mengatur produksi surya, angin, dan mikrohidro. Mode Demo memakai pengali 1× untuk mikrohidro. Saat offline, permainan memakai data tersimpan atau nilai bawaan.
- Pemain mendapat XP dari orb, pembangunan, perakitan, dan perbaikan. Kerangka lima zona memeriksa level, saldo EcoCoin, dan persentase energi bersih ketika Mode Demo mati.
- Lokasi rakit PLTS Silikon menyediakan tujuh langkah pemasangan, teka-teki kemiringan panel dan kabel, serta Uji Nyala. Panduan Rakit dan Codex Energi dapat dibuka saat bermain.

## Quick Start (Untuk Tim Design & Dev)

1. Clone repo (atau jalankan `git pull --ff-only` dari folder project jika sudah clone). Seluruh aset 3D, tekstur terrain, font, dan audio sudah tersimpan langsung di Git tanpa perlu install Git LFS.
2. Buka folder project di **Unity Hub** dengan **Unity `2022.3.62f1`**. Tunggu Unity selesai mengimpor aset. *(Jika sebelumnya pernah membuka project saat aset belum terunduh lengkap, klik kanan folder `Assets` → **Reimport All**.)*
3. **Klik dua kali** **`Assets/Scenes/VillageTycoon.unity`** dari panel Project (jangan di-drag ke Hierarchy agar scene `Untitled` tidak ikut terbuka ganda), lalu tekan **Play**. Scene utama, terrain, model 3D, audio, dan TMP Essentials sudah ada di repo.
4. Setelah mengubah scene, jalankan `Tools > Energi Bersih Quest > Validate Current Scene Wiring` untuk mengecek referensi script.

Menu `Build Playable System Scene` membuat ulang prototipe dengan model placeholder. Jangan jalankan builder untuk membuka atau menguji scene utama yang sudah ada.

### Penyiapan gerbang dan lokasi rakit

Pada scene `VillageTycoon` di commit `9d196c8`, XP dan Codex tersedia saat bermain. Untuk menguji gerbang fisik dan lokasi rakit, buka scene dalam Edit Mode. Dari menu `Tools > Energi Bersih Quest`, jalankan `Setup Fase A (Progression & Zone Gates)` dan `Spawn PLTS BuildSite Demo`. Simpan scene sebelum membuat build yang menyertakan keduanya.

---

## Kontrol

| Tombol | Fungsi |
| :--- | :--- |
| `W / A / S / D` | Jalan |
| `Left Shift` | Lari (*Sprint*) |
| `Space` | Lompat |
| Mouse / roda mouse | Putar kamera orang ketiga / atur jarak kamera |
| `E` | Ambil atau pasang komponen dan jalankan Uji Nyala di lokasi rakit. Tahan di dekat pembangkit rusak untuk memperbaikinya |
| `Q` | Lepaskan komponen yang dibawa |
| `Tab` atau `B` | Buka atau tutup Panduan Rakit & Codex Energi |
| `Esc` | Buka menu jeda untuk melanjutkan, mengubah pengaturan, mengulang permainan, atau kembali ke beranda |

---

## Struktur Folder Utama

```text
Assets/
├── Editor/
│   ├── VillageTycoonSceneBuilder.cs   # Generator scene prototype & validator wiring
│   ├── IslandTerrainBuilder.cs        # Terrain pulau, bukit, sungai + Terrain Layer
│   ├── ModelIntegrator.cs             # Pasang model FBX Blender, dekorasi alam, lampu desa
│   ├── HudStyler.cs                   # Bangun HUD, menu jeda, pengaturan, Victory
│   ├── AudioWiring.cs                 # Pasang SFX, ambien, dan musik ke gameplay
│   ├── ZoneFrameworkSetup.cs          # Pasang sistem progres dan gerbang zona
│   ├── AssemblyCodexSetup.cs          # Buat resep dan tempatkan lokasi rakit PLTS
│   └── SceneAutoUpgrader.cs           # Terapkan pembaruan v2 pada VillageTycoon
├── Audio/                             # SFX + musik hasil sintesis Tools/make_sfx.py
├── Models/                            # Model FBX dari BlenderSources/
│   └── Expansion/                     # Lima model tambahan dari EnergiBersih_Expansion.blend
├── Materials/
│   └── System/                        # Material dasar prototype
├── Scenes/
│   ├── SampleScene.unity              # Scene default Unity
│   └── VillageTycoon.unity            # Scene utama siap dibuka
└── Scripts/
    ├── Assembly/                      # Resep, komponen, soket, teka-teki, dan Uji Nyala
    ├── Codex/                         # Data teknologi energi dan panel Panduan Rakit
    ├── HomeScreenManager.cs           # Beranda dan transisi ke permainan
    ├── DisasterEventManager.cs        # Tornado dan gempa bumi
    ├── PowerPlantController.cs        # Kerusakan, perbaikan, dan status pembangkit
    ├── ConfettiCelebration.cs         # Konfeti saat perayaan
    ├── StreetLampController.cs        # Kendali lampu jalan
    ├── PlayerProgressionManager.cs    # Level dan perolehan XP
    ├── ZoneManager.cs                 # Syarat membuka lima zona
    ├── ZoneGate.cs                    # Pembatas fisik dan label syarat zona
    ├── PlayerController.cs            # Gerak, kamera orang ketiga, interaksi perbaikan
    ├── TycoonManager.cs               # Ekonomi EcoCoin, progres SDG 7, atmosfer, Victory
    ├── WeatherService.cs              # Open-Meteo API Depok + multiplier (0.8x–1.2x) + fallback offline
    ├── EnergyCollectorPad.cs          # Pad penampung EcoCoin pasif tiap 2 detik
    ├── TycoonBuyPad.cs                # Pad beli progresif (hijau/merah, unlock bangunan/lampu/asap)
    ├── EnergyOrbPickup.cs             # Orb bonus +25 EcoCoin untuk eksplorasi
    ├── HUDManager.cs                  # HUD, panel cuaca, Toast edukasi, Victory tertunda + Jelajahi Desa
    ├── PauseMenu.cs                   # Menu jeda Esc dan panel Pengaturan
    ├── GameSettings.cs                # Pengaturan pemain tersimpan di PlayerPrefs
    ├── Rotate.cs                      # Rotasi turbin angin (dinamis dgn angin) & kincir air
    └── BillboardText.cs               # Teks 3D melayang yang selalu menghadap kamera
```

---

## Aturan Git Kolaborasi

- Gunakan **Conventional Commits** (`feat:`, `fix:`, `docs:`, `art:`, `chore:`).
- **Jangan edit scene yang sama bersamaan** tanpa koordinasi di grup WA (`VillageTycoon.unity` adalah file YAML Unity yang rawan konflik merge).
- Untuk tim Design: masukkan aset custom ke folder terpisah seperti `Assets/Models/`, `Assets/Prefabs/`, dan `Assets/Audio/`, lalu ganti isi container `Visuals` di dalam setiap struktur (lihat [SYSTEM_DESIGN.md](SYSTEM_DESIGN.md#4-kontrak-handoff-sistem--design)).
