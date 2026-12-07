# Rencana Kerja UAS, 6–10 Desember 2026

Target internal **8 Desember malam** untuk mengunci scene dan hasil pengujian. Sisakan **9 Desember** untuk finalisasi PDF dan latihan. Tenggat pengumpulan **9 Desember, 23.59 WIB**. Demo langsung di Unity **10 Desember**, sekitar **3 menit**. Tanggal internal dan pembagian PIC di bawah adalah usulan tim.

Baseline **6 Desember** berdasarkan repo lokal, commit `2281f94`. Script gameplay, scene builder, dan validator sudah ada. Folder `Assets/Scenes` masih berisi `SampleScene.unity`. Pekerjaan anggota di luar repo belum tercatat di sini.

## Status per 7 Desember

Scene, terrain, model, integrasi, audio, menu, dan build Windows sudah selesai dan ada di `main`. Build siap main ada di [Release v1.0.0](https://github.com/HapisHanipudin/energi-bersih-quest/releases/tag/v1.0.0). Bahan laporan ada di [Docs/laporan/BAHAN_LAPORAN.md](Docs/laporan/BAHAN_LAPORAN.md).

| ID | Status | Sisa pekerjaan |
| --- | --- | --- |
| A | Selesai | — |
| B | Selesai | Terrain dibuat lewat editor script `IslandTerrainBuilder`. Ambil screenshot script dan Inspector terrain untuk laporan |
| C | Selesai | Model dibuat di Blender (`BlenderSources/`, render di `Docs/screenshots/blender/`). Ambil screenshot Hierarchy/Inspector di Unity |
| D | Berjalan | Lengkapi bagian **[ISI]** di bahan laporan: NIM, dosen, peran, screenshot Editor Bab 3 |
| E | Selesai | — |
| F | Sebagian | Sudah diuji: alur 0–100%, pad menolak saat saldo kurang, Victory, Jelajahi Desa, Main Lagi, menu jeda, pengaturan, build `.exe`. Belum: uji offline, uji jatuh dari pulau, satu putaran manual dengan stopwatch |
| G | Belum | Susun PDF dari bahan laporan |
| H | Belum | Latihan demo 3 menit |

Usulan PIC sisa: **Raya** menyusun PDF (D, G). **Hanif** mengambil screenshot Editor Bab 3 dan menjalankan uji offline serta uji jatuh (F). **Hapis** memperbaiki bug yang ditemukan dan memegang demo. Latihan H bertiga pada 9 Desember.

## Gantt dan dependensi

| ID | Pekerjaan | PIC | 6 Des | 7 Des | 8 Des | 9 Des | 10 Des | Menunggu |
| --- | --- | --- | :---: | :---: | :---: | :---: | :---: | --- |
| A | [Scene dasar](#tugas-a) | Hapis | ■ | | | | | — |
| B | [Terrain dan jalur](#tugas-b) | Hanif | ■ | ■ | | | | — |
| C | [Model dan tata desa](#tugas-c) | Raya | ■ | ■ | | | | — |
| D | [Siapkan draf laporan](#tugas-d) | Raya, input dari semua | ■ | ■ | ■ | | | — |
| E | [Integrasi scene](#tugas-e) | Hapis, Hanif, Raya | | ■ | ■ | | | A, B, C |
| F | [QA dan pengambilan bukti](#tugas-f) | Bertiga | | | ■ | | | E |
| G | [Finalisasi PDF dan pengumpulan](#tugas-g) | Raya, review bertiga | | | | ■ | | D, F |
| H | [Latihan demo](#tugas-h) | Bertiga | | | | ■ | | F |
| I | [Demo langsung](#tugas-i) | Bertiga | | | | | ◆ | H |

**■** Hari kerja terjadwal. **◆** Jadwal demo. Tanggal yang sama bisa memuat serah terima. Mulai E begitu A, B, dan C siap. Mulai F segera setelah E lolos validator.

**Urutan yang menentukan tenggat pengumpulan** dimulai dari keluaran terakhir di antara A, B, dan C. Setelah itu, E dan F harus selesai sebelum G. D bisa berjalan sambil menunggu scene, tetapi PDF baru bisa dikunci setelah bukti F masuk. G dan H bisa berjalan paralel karena punya PIC utama yang berbeda.

Hanif dan Raya bisa mulai B dan C dalam aset atau scene kerja terpisah. Hapis memegang perubahan pada `VillageTycoon.unity` saat E. Serahkan aset bersama file `.meta` dan bukti proses. Poles dekorasi dan SFX setelah alur utama lolos jika waktu mepet.

## Deskripsi tugas dan acceptance criteria

<a name="tugas-a"></a>

### A · Scene dasar · Hapis

Impor TMP Essentials, lalu jalankan `Tools > Energi Bersih Quest > Build Playable System Scene`. Bagikan baseline supaya tim punya scene yang sama.

- [x] `VillageTycoon.unity`, dependensinya, dan Build Settings tersedia di branch yang bisa ditarik tim.
- [x] Dari checkout bersih, scene bisa dibuka di Unity `2022.3.62f1` dan masuk Play Mode tanpa error Console.
- [x] Pemain spawn menghadap Pos Pusat. Collector dan Pad 1 terlihat. HUD mulai di 100 EcoCoin dan 0% energi bersih.

<a name="tugas-b"></a>

### B · Terrain dan jalur · Hanif

Buat terrain pulau, bukit turbin, sungai, dan jalur pemain. Serahkan aset terrain dan titik penempatan objek ke Hapis.

- [x] Terrain punya collider. Jalur spawn, Collector, enam orb, dan lima pad bisa dilalui setelah integrasi.
- [ ] Tepi pulau dibatasi atau pemain yang jatuh bisa kembali ke spawn.
- [ ] Ada screenshot proses membentuk terrain, memberi tekstur, dan menata sungai.

<a name="tugas-c"></a>

### C · Model dan tata desa · Raya

Siapkan model panel surya, turbin, mikrohidro, gardu dan baterai, PLTU, serta visual pad. Tata rumah dan lampu desa. Ikuti [kontrak handoff](SYSTEM_DESIGN.md#4-kontrak-handoff-sistem--design) saat menyerahkan aset.

- [x] Model punya pivot dan skala yang sesuai. Pivot rotor dan kincir bisa diputar, cerobong punya titik pemasangan asap, dan lampu desa bisa dihubungkan per zona.
- [ ] Ada screenshot pembuatan tiap elemen asli yang memperlihatkan Hierarchy atau Inspector. Aset dari luar punya catatan nama, pembuat, URL, dan lisensi.

<a name="tugas-d"></a>

### D · Draf laporan · Raya, input dari semua

Susun laporan sesuai [checklist blueprint](BLUEPRINT_UAS_SE1.md#5-struktur-laporan-uas--checklist-screenshot-wajib). Minta bukti proses saat A, B, dan C dikerjakan.

- [ ] Draf memuat cover, pembagian kerja, alat dan sumber aset, proses pembuatan scene, dan penjelasan script, termasuk `WeatherService`.
- [ ] Setiap screenshot yang sudah masuk punya keterangan. Bagian QA punya daftar bukti yang akan diambil di F.

<a name="tugas-e"></a>

### E · Integrasi scene · Hapis, Hanif, Raya

Gabungkan terrain ke `Environment_DesignSlot` dan model ke child `Visuals`. Sesuaikan posisi pemain, pad, orb, dan struktur dengan tinggi terrain. Pertahankan tag `Player`, trigger, dan referensi Inspector. Pakai scene yang sudah ada untuk integrasi karena builder dapat menimpa scene.

- [x] Validator `Tools > Energi Bersih Quest > Validate Current Scene Wiring` melaporkan semua lolos. Ada lima pad dengan total 100% energi bersih.
- [x] Spawn, Collector, semua pad, dan orb berada di posisi yang dapat dijangkau. Pad 2–5 dan struktur yang harus dibuka masih nonaktif saat awal.
- [x] Rotor, kincir, lampu tiga zona, dan asap PLTU terhubung ke objek yang benar.

<a name="tugas-f"></a>

### F · QA dan bukti · Bertiga

Uji scene terintegrasi dari checkout yang akan dipakai demo. Catat commit, durasi, dan hasil pengujian. Setelah perbaikan, ulangi alur yang terdampak.

- [ ] Enam orb tersedia dan setiap orb memberi 25 EcoCoin. Collector membayar tiap dua detik setelah ada pendapatan. Pad menolak pembelian saat saldo kurang dan tidak memotong saldo.
- [x] Pad terbuka berurutan. HUD menunjukkan progres 15%, 35%, 55%, 75%, lalu 100%. Bangunan muncul, rotor dan kincir berputar, lampu menyala pada tahap 2–4, dan asap berhenti pada tahap 5.
- [ ] Cuaca Depok tampil saat online. Saat offline, panel cuaca menunjukkan `OFFLINE` dan permainan tetap bisa selesai.
- [ ] Satu putaran penuh selesai dalam target 90–120 detik tanpa error Console. Layar Victory tampil beberapa detik setelah PLTU padam. **Jelajahi Desa** mengembalikan kontrol, dan **Main Lagi** mengembalikan kondisi awal ke 100 EcoCoin dan 0%.
- [ ] Screenshot menunjukkan tampilan awal, orb dan Collector, kondisi saldo cukup dan kurang, tiap tahap pembangunan, Victory, dan hasil Main Lagi. Sebagian sudah ada di `Docs/laporan/screenshots/`.

<a name="tugas-g"></a>

### G · PDF dan pengumpulan · Raya, review bertiga

- [ ] PDF memuat bukti proses dan pengujian. Isi, screenshot, dan penjelasan cocok dengan commit demo yang lolos F.
- [ ] PDF dikumpulkan sebelum **9 Desember 2026, 23.59 WIB** dan bukti pengumpulan disimpan.

<a name="tugas-h"></a>

### H · Latihan demo · Bertiga

- [ ] Tim mencoba alur demo dengan stopwatch. Gameplay dan penjelasan Hierarchy, aset asli, serta script masuk dalam jatah tiga menit. Pembagian bicara jelas.

<a name="tugas-i"></a>

### I · Demo langsung · Bertiga

- [ ] Pada 10 Desember, tim menjalankan demo langsung dari commit yang lolos F, di Unity Editor atau dengan `EnergiBersihQuest.exe` dari Release, memakai urutan yang sudah dilatih.
