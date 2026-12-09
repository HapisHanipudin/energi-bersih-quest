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

## Fitur di repositori (Fase A–F Lengkap)

- **Beranda & Mode Demo (`HomeScreenManager.cs`, `GameSettings.cs`):** Beranda dengan kamera orbit pulau, cuaca realtime, dan toggle **Mode Demo (2–3 Menit)** (aktif secara bawaan untuk presentasi UAS; seluruh gerbang zona, tapak rakit, 5 Pilot, 3 Endgame, dan bencana lanjutan otomatis aman/tersembunyi).
- **Gameplay Inti, Cuaca & Bencana:** Lima tahap transisi menuju 100% energi bersih, integrasi Open-Meteo (pengali surya, angin, dan hujan 0,8–1,2× dengan fallback `CACHE/OFFLINE`), event **Tornado & Gempa** + perbaikan tahan `E`, **HUD Kompas**, dan selebrasi konfeti.
- **Fase A — Level/XP & 5 Zona:** Kurva XP `150 × lv^1,35` dari orb, pembangunan, perakitan, upgrade, kuis, dan perbaikan; 5 zona berjenjang (`ZoneManager` + `ZoneGate`).
- **Fase B & C — Perakitan Interaktif 4 Komersial & Codex Energi (`Tab`/`B`):** Perakitan interaktif komponen (`E`/`Q`) + mini-puzzle + Uji Nyala 1–3 bintang untuk PLTS (7 langkah), PLTB (10), PLTMH (10), dan PLTP Konvensional Zona 5 (9), dilengkapi 14 model 3D FBX Blender (termasuk 4 prop rakitan) serta **Codex Energi** 12 teknologi fakta terverifikasi Des 2026.
- **Fase D — Interactive Tech Tree (`T`) & 5 Tapak Pilot:** 12 node (`Komersial 4`, `Pilot 5`, `Riset — Belum komersial 3`), dompet Research Points, kurva belajar **Danai Riset** 3 tingkat (`-8%` biaya & `-10%` risiko/tingkat), serta 5 tapak Pilot (Panel Tandem Perovskite, AWE SkyKite, Gelombang Laut, Osmotik, EGS).
- **Fase E — Rebirth/Prestige (`P`) & 3 Tapak Riset Endgame:** Rebirth saat 100% energi bersih untuk memperoleh Kredit Karbon & Poin Riset, 6 perk permanen, skala Pulau Baru, serta 3 tapak riset endgame (`OTEC`, `SBSP`, `Fusi Nuklir/SMR`).
- **Fase F — Retensi, Simulasi Jaringan & Kehidupan Desa:** Pelacak CO2 terhindar, 24 rumah teraliri, & 8 lencana; **Kuis Energi (`K`)** 10 soal fakta Des 2026; simpan/muat JSON (`F5`); **Power Grid** Supply vs Demand + Blackout (Mode Penuh); **Upgrade Pembangkit Lv 1–3 (`U`)**; **Village Growth** visual; **NPC Pak Kades (`E`)** dengan 5 misi desa; serta 4 bencana iklim tambahan (Banjir, Kekeringan, Petir, Badai) + **Toko Mitigasi (`M`)**.

## Quick Start (Untuk Tim Design & Dev)

1. Clone repo (atau jalankan `git pull --ff-only` dari folder project jika sudah clone). Seluruh aset 3D, tekstur terrain, font, dan audio sudah tersimpan langsung di Git tanpa perlu install Git LFS.
2. Buka folder project di **Unity Hub** dengan **Unity `2022.3.62f1`**. Tunggu Unity selesai mengimpor aset. *(Jika sebelumnya pernah membuka project saat aset belum terunduh lengkap, klik kanan folder `Assets` → **Reimport All**.)*
3. **Klik dua kali** **`Assets/Scenes/VillageTycoon.unity`** dari panel Project (jangan di-drag ke Hierarchy agar scene `Untitled` tidak ikut terbuka ganda), lalu tekan **Play**. Scene utama, terrain, model 3D, audio, dan TMP Essentials sudah ada di repo.
4. Setelah mengubah scene, jalankan `Tools > Energi Bersih Quest > Validate Current Scene Wiring` untuk mengecek referensi script.

Menu `Build Playable System Scene` membuat ulang prototipe dengan model placeholder. Jangan jalankan builder untuk membuka atau menguji scene utama yang sudah ada.

### Penyiapan scene lengkap

Scene `Assets/Scenes/VillageTycoon.unity` pada `main` sudah memuat penyiapan lengkap **Fase A–F** (gerbang 5 zona, 12 resep rakitan dengan prop Blender terpasang, 5 tapak Pilot, 3 tapak Endgame, Power Grid, NPC Pak Kades, dan Mitigasi Bencana). Jika ingin menjalankan ulang utilitas penyiapan secara manual di Edit Mode, gunakan submenu pada `Tools > Energi Bersih Quest` lalu simpan scene.

---

## Kontrol

| Tombol | Fungsi |
| :--- | :--- |
| `W / A / S / D` | Jalan |
| `Left Shift` | Lari (*Sprint*) |
| `Space` | Lompat |
| Mouse / roda mouse | Putar kamera orang ketiga / atur jarak kamera |
| `E` | Ambil/pasang komponen & Uji Nyala di lokasi rakit; tahan dekat pembangkit rusak untuk memperbaiki; bicara dengan **Pak Kades** untuk Misi Desa |
| `Q` | Lepaskan komponen yang dibawa |
| `U` | Upgrade pembangkit terdekat (Lv 1 → Lv 2 → Lv 3, +25% daya & pendapatan per level) |
| `Tab` atau `B` | Buka atau tutup **Panduan Rakit & Codex Energi** |
| `T` | Buka atau tutup **Pohon Teknologi Energi Bersih** (`Tech Tree` & `Danai Riset`) |
| `P` | Buka atau tutup **Panel Rebirth & Prestige Pulau** (Kredit Karbon & 6 Perk) |
| `K` | Buka atau tutup **Kuis Energi SDG 7** (10 soal fakta Des 2026) |
| `M` | Buka atau tutup **Toko Mitigasi Bencana** (Penangkal Petir, Tanggul Banjir, Tangki Air) |
| `F5` | Simpan progres cepat ke JSON (`energi_bersih_save.json`) |
| `Esc` | Tutup overlay aktif atau buka menu jeda |

---

## Struktur Folder Utama

```text
Assets/
├── Data/Recipes/                      # 12 aset ScriptableObject GeneratorRecipe (Komersial, Pilot, Riset)
├── Editor/                            # 12 Editor Tools (SceneBuilder, Terrain, ModelIntegrator, HudStyler, AudioWiring, ZoneSetup, AssemblyCodexSetup, TechTreeSetup, PrestigeSetup, FaseFGridSetup, FaseFWorldSetup, SceneAutoUpgrader)
├── Audio/                             # SFX + musik hasil sintesis Tools/make_sfx.py
├── Models/                            # 5 model FBX awal + 9 model di Expansion/ (total 14 model FBX Blender)
│   └── Expansion/                     # 5 model pembangkit ekspansi + 4 prop rakitan dari EnergiBersih_Expansion.blend
├── Materials/
│   └── System/                        # Material dasar & aset terintegrasi
├── Scenes/
│   ├── SampleScene.unity              # Scene default Unity
│   └── VillageTycoon.unity            # Scene utama siap main (Fase A–F terpasang)
└── Scripts/                           # 43 script runtime C#
    ├── Assembly/                      # Resep 4 komersial, komponen, soket, mini-puzzle, Uji Nyala, Zona 5 PLTP
    ├── Codex/                         # Data 12 teknologi Des 2026 & panel Panduan Rakit/Codex (Tab/B)
    ├── TechTree/                      # TechTreeManager, TechTreeUI (T), 5 PilotSiteController
    ├── Prestige/                      # PrestigeManager, PrestigeUI (P), 3 EndgameResearchSite
    ├── Retention/                     # ImpactAndAchievementsManager, EnergyQuizUI (K), GameSaveManager (F5)
    ├── GridAndUpgrades/               # PowerGridManager, PowerPlantUpgradeManager (U), VillageGrowthController
    ├── WorldLife/                     # PakKadesNPC (E), ExtendedDisasterManager & Toko Mitigasi (M)
    └── *.cs                           # Core Tycoon, PlayerController, WeatherService, HUD, HomeScreen, Pause, Zone, Progression, Disaster, Confetti
```

---

## Aturan Git Kolaborasi

- Gunakan **Conventional Commits** (`feat:`, `fix:`, `docs:`, `art:`, `chore:`).
- **Jangan edit scene yang sama bersamaan** tanpa koordinasi di grup WA (`VillageTycoon.unity` adalah file YAML Unity yang rawan konflik merge).
- Untuk tim Design: masukkan aset custom ke folder terpisah seperti `Assets/Models/`, `Assets/Prefabs/`, dan `Assets/Audio/`, lalu ganti isi container `Visuals` di dalam setiap struktur (lihat [SYSTEM_DESIGN.md](SYSTEM_DESIGN.md#4-kontrak-handoff-sistem--design)).
