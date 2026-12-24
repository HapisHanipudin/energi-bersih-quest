<p align="center">
  <img src="./docs/images/banner.webp" alt="Energi Bersih Quest. Dari asap batu bara ke 100% energi bersih. Turbin angin low-poly berdiri di bukit hijau, dikelilingi rumah desa dan laut." width="100%">
</p>

<p align="center">
  <a href="#overview">Overview</a> ·
  <a href="#gameplay">Gameplay</a> ·
  <a href="#download">Download</a> ·
  <a href="#setup">Setup</a> ·
  <a href="#docs">Docs</a>
</p>

<p align="center">
  <a href="#setup"><img src="https://img.shields.io/badge/Unity-2022.3.62f1-2f6b2a?style=flat-square&labelColor=13251a" alt="Unity 2022.3.62f1"></a>
  <a href="./Assets/Scripts"><img src="https://img.shields.io/badge/language-C%23-2f6b2a?style=flat-square&labelColor=13251a" alt="Bahasa C#"></a>
  <a href="https://github.com/HapisHanipudin/energi-bersih-quest/releases/latest"><img src="https://img.shields.io/github/v/release/HapisHanipudin/energi-bersih-quest?label=release&style=flat-square&labelColor=13251a&color=2f6b2a" alt="Rilis terbaru"></a>
  <a href="./LICENSE"><img src="https://img.shields.io/badge/license-MIT-2f6b2a?style=flat-square&labelColor=13251a" alt="Lisensi MIT"></a>
</p>

Energi Bersih Quest: Village Tycoon adalah game simulasi 3D untuk Windows. Kamu memimpin desa pulau yang listriknya masih bergantung pada PLTU batu bara, lalu membangun panel surya, turbin angin, dan mikrohidro sampai cerobongnya bisa dipadamkan. Cuaca asli di lokasimu ikut memengaruhi hasil tiap pembangkit.

## Overview

<img src="./docs/images/sebelum-sesudah.webp" alt="PLTU yang sama dari sudut kamera yang sama. Kiri, cerobong berasap di bawah langit kusam. Kanan, cerobong padam di bawah langit biru." width="100%">

Game ini memperkenalkan [SDG 7](https://sdgs.un.org/goals/goal7), target PBB tentang energi bersih dan terjangkau untuk semua orang. Dampaknya langsung terlihat di desa. Setiap bangunan baru membuat langit lebih cerah dan lampu desa menyala bertahap, sampai PLTU akhirnya padam.

- **Lima pulau, 12 teknologi energi.** Mulai dari panel surya di Desa Pusat sampai panas bumi lanjut di Kawah Vulkanik.
- **Rakit sendiri pembangkitnya.** Angkat komponen, pasang di hologram, lalu kalibrasi lewat enam jenis minigame.
- **Cuaca sungguhan.** Radiasi matahari, angin, dan hujan dari Open-Meteo mengubah pendapatan pembangkit 0,8 sampai 1,2 kali.
- **Bencana yang harus ditangani.** Tornado dan gempa merusak pembangkit. Pendapatannya berhenti sampai kamu memperbaikinya.
- **Belajar sambil main.** Codex dan kuis menjelaskan cara kerja tiap teknologi, dari yang sudah komersial sampai yang masih riset.
- **Skill tree dan prestige.** Buka teknologi baru dengan Poin Riset, lalu ulangi dari awal dengan bonus permanen.
- **Bisa disesuaikan.** Keyboard atau controller, bahasa Indonesia atau Inggris, kamera orang ketiga atau pertama, mode buta warna, teks besar, dan kontras tinggi.

## Gameplay

<img src="./docs/images/hud.webp" alt="Pemain bertemu Pak Kades di plaza desa pada malam hari. HUD menampilkan saldo EcoCoin, 100% energi bersih, cuaca Depok, level, dan status jaringan listrik." width="100%">

1. **Kumpulkan modal.** Ambil Energy Orb kuning di sekitar desa. Satu orb bernilai 25 EcoCoin.
2. **Bangun pembangkit.** Injak pad hijau. Kalau padnya merah, saldomu belum cukup.
3. **Klaim pendapatan.** Pembangkit mengisi Collector Energi di plaza. Injak pad birunya untuk mengambil EcoCoin.
4. **Perbaiki kerusakan.** Dekati pembangkit yang rusak, lalu tahan `E`.
5. **Padamkan PLTU.** Langkah terakhir ini membawa desa ke 100% energi bersih.
6. **Buka pulau berikutnya.** Selesaikan pulau dengan minimal 2 bintang untuk memunculkan jembatannya.

Game dimulai dalam **Mode Demo**. Di mode ini bangunan langsung jadi saat pad diinjak, dan satu putaran selesai dalam 2–3 menit. Untuk merakit komponen, bermain minigame, dan membuka pembangkit lewat skill tree, matikan Mode Demo di **Pengaturan → Gameplay**.

### Lima pulau

| Pulau | Yang dibangun |
| :--- | :--- |
| 1. Desa Pusat | Panel surya, turbin angin, mikrohidro, gardu pintar, lalu PLTU dipadamkan |
| 2. Bukit Angin | Panel surya, turbin angin, panel tandem perovskite, panas bumi |
| 3. Sungai Hulu | Panel surya, turbin angin, mikrohidro, tandem perovskite, turbin layang-layang (AWE) |
| 4. Pesisir | Turbin angin, mikrohidro, gelombang laut, osmotik, panas laut (OTEC) |
| 5. Kawah Vulkanik | Turbin angin, mikrohidro, surya orbit (SBSP), fusi/SMR, panas bumi lanjut (EGS) |

Pulau yang sudah selesai tetap menghasilkan EcoCoin. Harga tiap pembangkit ada di [Panduan Bermain](./PANDUAN_BERMAIN.md#lima-pulau-dan-biayanya).

### Kontrol

| Tombol | Fungsi |
| :--- | :--- |
| `W` `A` `S` `D` | Jalan |
| `Shift` kiri · `Space` | Lari · lompat |
| Mouse · roda mouse | Putar kamera · atur jarak kamera |
| `E` | Ambil, pasang, atau bicara. Tahan untuk memperbaiki |
| `Q` | Lepas komponen |
| `U` | Upgrade pembangkit terdekat |
| `G` | Teleport antar pulau |
| `T` · `Tab` · `K` | Skill tree · Codex · kuis |
| `J` · `M` · `P` | Log misi · toko mitigasi bencana · prestige |
| `F5` · `F9` | Simpan cepat · muat cepat |
| `H` · `Esc` | Panduan cepat · jeda dan pengaturan |

Controller PlayStation dan Xbox juga didukung. Daftar tombolnya ada di [Panduan Bermain](./PANDUAN_BERMAIN.md#controller).

### Galeri

<table>
  <tr>
    <td width="50%"><img src="./docs/images/dunia-pulau.webp" alt="Desa Pusat dilihat dari atas dengan semua bangunan berdiri" width="100%"><br><sub>Desa Pusat setelah semua bangunan berdiri</sub></td>
    <td width="50%"><img src="./docs/images/dunia-panel-surya.webp" alt="Deretan panel surya di depan rumah desa saat langit masih kusam" width="100%"><br><sub>Panel surya pertama, langit masih kusam</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="./docs/images/dunia-mikrohidro.webp" alt="Rumah mikrohidro dengan kincir air di tepi kanal" width="100%"><br><sub>Mikrohidro dengan kincir yang berputar</sub></td>
    <td width="50%"><img src="./docs/images/dunia-gardu-pintar.webp" alt="Gardu pintar dan baterai di antara pepohonan, lampu desa menyala" width="100%"><br><sub>Gardu pintar dan lampu desa yang menyala</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="./docs/images/ui-misi.webp" alt="Panel Misi Pak Kades dengan lima misi desa" width="100%"><br><sub>Lima misi dari Pak Kades</sub></td>
    <td width="50%"><img src="./docs/images/ui-codex.webp" alt="Panel Codex dan Panduan Rakit menampilkan urutan perakitan PLTS" width="100%"><br><sub>Codex dan panduan rakit</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="./docs/images/ui-kuis.webp" alt="Soal kuis tentang pembangkit osmotik dengan empat pilihan jawaban" width="100%"><br><sub>Kuis energi, 10 soal</sub></td>
    <td width="50%"><img src="./docs/images/ui-prestige.webp" alt="Panel Rebirth dan Prestige dengan enam perk permanen" width="100%"><br><sub>Prestige dengan enam perk permanen</sub></td>
  </tr>
</table>

<img src="./docs/images/model-blender.webp" alt="Render Blender enam model: panel surya, turbin angin, mikrohidro, gardu pintar, rumah desa, dan PLTU" width="100%">

Enam dari 19 model low-poly yang kami buat sendiri di Blender. Terrain pulau dibentuk lewat editor script, sedangkan musik dan efek suaranya disintesis dengan Python.

<sub>Tangkapan layar berasal dari v1.0 dan v2.2. Sebagian tampilan sudah berubah di v2.8.0.</sub>

## Download

**[Unduh Energi Bersih Quest v2.8.0 untuk Windows](https://github.com/HapisHanipudin/energi-bersih-quest/releases/download/v2.8.0/EnergiBersihQuest-Windows-v2.8.0.zip)** (ZIP, 49 MB, Windows 10/11 64-bit)

1. Ekstrak seluruh isi ZIP ke satu folder.
2. Jalankan `EnergiBersihQuest.exe`.
3. Kalau Windows SmartScreen muncul, pilih **More info → Run anyway**. Peringatan ini muncul karena file game belum ditandatangani secara digital.

Saat online, game memperkirakan lokasimu dari layanan lokasi perangkat atau alamat IP, lalu mengambil cuacanya dari Open-Meteo. Tanpa internet, game tetap jalan dengan data cuaca tersimpan atau nilai bawaan.

Versi lain dan catatan rilis ada di [halaman Releases](https://github.com/HapisHanipudin/energi-bersih-quest/releases). Aturan main lengkapnya ada di [Panduan Bermain](./PANDUAN_BERMAIN.md).

## Setup

Untuk membuka project ini, siapkan Git dan [Unity 2022.3.62f1](https://unity.com/releases/editor/whats-new/2022.3.62). Semua model, tekstur, font, dan audio sudah ada di repo, jadi Git LFS tidak diperlukan.

1. Clone repo.

   ```bash
   git clone https://github.com/HapisHanipudin/energi-bersih-quest.git
   ```

2. Di Unity Hub, pilih **Add → Add project from disk**, lalu buka foldernya dengan Unity `2022.3.62f1`. Tunggu sampai impor selesai.
3. Di panel Project, klik dua kali `Assets/Scenes/VillageTycoon.unity`, lalu tekan **Play**.

> [!WARNING]
> Jangan jalankan `Tools > Energi Bersih Quest > Build Playable System Scene` di project ini. Menu itu membuat ulang scene utama dari nol dengan model placeholder.

<details>
<summary><b>Struktur folder</b></summary>

```text
Assets/
├── Art/  Audio/  Materials/     # terrain, font, tekstur, suara, material
├── Models/                      # 19 model FBX buatan tim
├── Data/Recipes/                # 12 resep rakitan (ScriptableObject)
├── Editor/                      # 13 script untuk membangun dan mengecek scene
├── Scenes/VillageTycoon.unity   # scene utama
└── Scripts/                     # 56 script runtime
    ├── Assembly/                # perakitan 3D, minigame, uji nyala
    ├── Codex/                   # ensiklopedia dan panduan rakit
    ├── GridAndUpgrades/         # jaringan listrik, upgrade, pertumbuhan desa
    ├── Prestige/                # rebirth dan perk permanen
    ├── Retention/               # kuis, lencana, pelacak CO2, simpanan
    ├── TechTree/                # skill tree dan pendanaan riset
    └── WorldLife/               # Pak Kades, bencana lanjutan, lampu pulau, teleport
BlenderSources/                  # berkas kerja Blender
Tools/make_sfx.py                # sintesis musik dan efek suara
docs/                            # rancangan sistem, laporan, dokumen tim
```

</details>

<details>
<summary><b>Mengubah scene dan membuat build</b></summary>

- Setelah mengubah scene, jalankan `Tools > Energi Bersih Quest > Validate Current Scene Wiring`. Menu ini mengecek pemain, pad, collector, layanan cuaca, dan Build Settings.
- Untuk membuat build, buka **File → Build Settings**, pilih **Windows** dengan arsitektur **Intel 64-bit**, lalu klik **Build**. Scene utama sudah terdaftar di sana.
- Musik dan efek suara bisa dibuat ulang dengan `python Tools/make_sfx.py`. Script ini membutuhkan NumPy.

</details>

<details>
<summary><b>Aturan kolaborasi</b></summary>

- Tulis pesan commit dengan format [Conventional Commits](https://www.conventionalcommits.org/): `feat:`, `fix:`, `docs:`, `art:`, atau `chore:`.
- Kabari tim sebelum mengubah `VillageTycoon.unity`. File scene Unity rawan konflik kalau diubah dua orang sekaligus.
- Simpan aset baru di folder terpisah seperti `Assets/Models/` atau `Assets/Audio/`, lalu ganti isi `Visuals` di tiap bangunan. Bagian yang tidak boleh diubah tercatat di [System Design](./docs/SYSTEM_DESIGN.md#4-kontrak-handoff-sistem--design).

</details>

## Docs

| Dokumen | Isi |
| :--- | :--- |
| [Panduan Bermain](./PANDUAN_BERMAIN.md) | Kontrol, mode, harga pembangkit, sistem level, bencana, dan pengaturan |
| [System Design](./docs/SYSTEM_DESIGN.md) | Alur sistem, balancing Desa Pusat, dan kontrak kerja tim sistem dengan tim desain |
| [Bahan Laporan](./docs/laporan/BAHAN_LAPORAN.md) | Penjelasan script, tabel uji, sumber aset, dan bukti tangkapan layar |
| [Indeks dokumentasi](./docs/README.md) | Semua dokumen, termasuk rencana kerja tim dan render Blender |

## Tim

Proyek UAS mata kuliah Realitas Virtual dan Realitas Augmentasi (SE.1), UPN "Veteran" Jakarta, 2026.

| Anggota | Peran utama |
| :--- | :--- |
| [Hafizh](https://github.com/HapisHanipudin) | Sistem inti, ekonomi, cuaca, model Blender, audio, dan build Windows |
| [Hanif](https://github.com/hanifnaundraa-lang) | Lokasi dan siang-malam, karakter orang ketiga, bencana dan perbaikan, aset lingkungan |
| [Raya](https://github.com/araya-strina) | Beranda, tema UI kartun, pengujian UX, dan laporan |

## Lisensi

Kode dan aset buatan tim memakai [lisensi MIT](./LICENSE). Komponen berikut tetap mengikuti lisensi pemiliknya:

- **Plus Jakarta Sans:** [SIL Open Font License 1.1](./Assets/Art/Fonts/PlusJakartaSans-OFL.txt).
- **TextMesh Pro** beserta font dan emoji bawaannya: lisensi masing-masing, lihat `Assets/TextMesh Pro/`.
- **Data cuaca:** [Open-Meteo](https://open-meteo.com/), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
- **`Assets/stylized-tree`, `Assets/street-lamp`, `Assets/button-round-flat`:** aset pihak ketiga yang sumber dan lisensinya belum tercatat. Jangan pakai ulang sebelum lisensinya dipastikan.
