# Energi Bersih Quest: Village Tycoon (SDG 7)

Proyek UAS Mata Kuliah **Realitas Virtual dan Realitas Augmentasi (SE.1)** — UPN "Veteran" Jakarta (2026).

Game simulasi 3D *first-person* bergaya **Village Tycoon** di mana pemain mengubah sebuah desa pulau berpolusi (bergantung pada PLTU batu bara) menjadi **100% Energi Bersih (SDG 7)** dalam durasi demo ±2 menit, lengkap dengan integrasi **data cuaca realtime Depok (Open-Meteo API)**.

- **Unity Version:** `2022.3.62f1` (3D Built-in Render Pipeline, PC Windows)
- **Tim:** Hafizh (`HapisHanipudin`), Hanif (`hanifnaundraa-lang`), Raya (`araya-strina`)
- **Dokumen Terkait:**
  - [BLUEPRINT_UAS_SE1.md](BLUEPRINT_UAS_SE1.md) — Konsep, jadwal 7 hari, checklist laporan & screenshot UAS
  - [SYSTEM_DESIGN.md](SYSTEM_DESIGN.md) — Alur sistem lengkap, posisi spawn, progresi, & panduan handoff tim Design
  - [Rencana kerja UAS](RENCANA_KERJA_UAS.md) — Gantt, dependensi, PIC, dan kriteria selesai tiap tugas

---

## Main Sekarang (Windows)

Unduh `EnergiBersihQuest-Windows.zip` dari [Releases](https://github.com/HapisHanipudin/energi-bersih-quest/releases/latest), ekstrak, lalu jalankan `EnergiBersihQuest.exe`. Panduan lengkap: [PANDUAN_BERMAIN.md](PANDUAN_BERMAIN.md).

Bahan laporan (draf per bab, tabel aset & lisensi, tabel uji, dan screenshot hasil): [Docs/laporan/BAHAN_LAPORAN.md](Docs/laporan/BAHAN_LAPORAN.md).

---

## Quick Start (Untuk Tim Design & Dev)

1. **Clone repo** dan buka folder project di **Unity Hub** dengan **Unity `2022.3.62f1`**.
2. **Import TMP Essential Resources** (sekali saja saat pertama buka):
   - Menu Unity: `Window > TextMeshPro > Import TMP Essential Resources`
3. **Generate Scene Prototype Sistem** (1 klik):
   - Menu Unity: `Tools > Energi Bersih Quest > Build Playable System Scene`
   - Ini akan membuat `Assets/Scenes/VillageTycoon.unity` lengkap dengan seluruh sistem gameplay, HUD, cuaca realtime, dan placeholder 3D, serta mendaftarkannya ke `Build Settings`.
4. **Tekan Play** untuk menguji alur penuh dari `0%` → `100%` Energi Bersih!
5. *(Opsional)* Setelah modifikasi scene, jalankan `Tools > Energi Bersih Quest > Validate Current Scene Wiring` untuk memastikan semua referensi script tetap aman.

---

## Kontrol

| Tombol | Fungsi |
| :--- | :--- |
| `W / A / S / D` | Jalan |
| `Left Shift` | Lari (*Sprint*) |
| `Space` | Lompat |
| `Mouse` | Lihat sekitar (*First-Person Look*) |
| `ESC` | Menu jeda: Lanjutkan, Pengaturan (audio, sensitivitas, FOV, grafis), Main Ulang, Keluar |

---

## Struktur Folder Utama

```text
Assets/
├── Editor/
│   ├── VillageTycoonSceneBuilder.cs   # Generator scene prototype & validator wiring
│   ├── IslandTerrainBuilder.cs        # Terrain pulau, bukit, sungai + Terrain Layer
│   ├── ModelIntegrator.cs             # Pasang model FBX Blender, dekorasi alam, lampu desa
│   ├── HudStyler.cs                   # Bangun HUD, menu jeda, pengaturan, Victory
│   └── AudioWiring.cs                 # Pasang SFX, ambien, dan musik ke gameplay
├── Audio/                             # SFX + musik hasil sintesis Tools/make_sfx.py
├── Models/                            # Model FBX dari BlenderSources/
├── Materials/
│   └── System/                        # Material dasar prototype
├── Scenes/
│   ├── SampleScene.unity              # Scene default Unity
│   └── VillageTycoon.unity            # Scene utama (dibuat via menu Tools)
└── Scripts/
    ├── PlayerController.cs            # Kontrol FPS, cursor lock, fall respawn safety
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
