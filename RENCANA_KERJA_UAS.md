# Rencana Kerja UAS, 6–10 Desember 2026

Target internal **8 Desember malam** untuk mengunci scene dan hasil pengujian. Sisakan **9 Desember** untuk finalisasi PDF dan latihan. Tenggat pengumpulan **9 Desember, 23.59 WIB**. Demo langsung di Unity **10 Desember**, sekitar **3 menit**. Tanggal internal dan pembagian PIC di bawah adalah usulan tim.

Baseline **6 Desember** berdasarkan repo lokal, commit `2281f94`. Script gameplay, scene builder, dan validator sudah ada. Folder `Assets/Scenes` masih berisi `SampleScene.unity`. Pekerjaan anggota di luar repo belum tercatat di sini.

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

- [ ] `VillageTycoon.unity`, dependensinya, dan Build Settings tersedia di branch yang bisa ditarik tim.
- [ ] Dari checkout bersih, scene bisa dibuka di Unity `2022.3.62f1` dan masuk Play Mode tanpa error Console.
- [ ] Pemain spawn menghadap Pos Pusat. Collector dan Pad 1 terlihat. HUD mulai di 100 EcoCoin dan 0% energi bersih.

<a name="tugas-b"></a>

### B · Terrain dan jalur · Hanif

Buat terrain pulau, bukit turbin, sungai, dan jalur pemain. Serahkan aset terrain dan titik penempatan objek ke Hapis.

- [ ] Terrain punya collider. Jalur spawn, Collector, enam orb, dan lima pad bisa dilalui setelah integrasi.
- [ ] Tepi pulau dibatasi atau pemain yang jatuh bisa kembali ke spawn.
- [ ] Ada screenshot proses membentuk terrain, memberi tekstur, dan menata sungai.

<a name="tugas-c"></a>

### C · Model dan tata desa · Raya

Siapkan model panel surya, turbin, mikrohidro, gardu dan baterai, PLTU, serta visual pad. Tata rumah dan lampu desa. Ikuti [kontrak handoff](SYSTEM_DESIGN.md#4-kontrak-handoff-sistem--design) saat menyerahkan aset.

- [ ] Model punya pivot dan skala yang sesuai. Pivot rotor dan kincir bisa diputar, cerobong punya titik pemasangan asap, dan lampu desa bisa dihubungkan per zona.
- [ ] Ada screenshot pembuatan tiap elemen asli yang memperlihatkan Hierarchy atau Inspector. Aset dari luar punya catatan nama, pembuat, URL, dan lisensi.

<a name="tugas-d"></a>

### D · Draf laporan · Raya, input dari semua

Susun laporan sesuai [checklist blueprint](BLUEPRINT_UAS_SE1.md#5-struktur-laporan-uas--checklist-screenshot-wajib). Minta bukti proses saat A, B, dan C dikerjakan.

- [ ] Draf memuat cover, pembagian kerja, alat dan sumber aset, proses pembuatan scene, dan penjelasan script, termasuk `WeatherService`.
- [ ] Setiap screenshot yang sudah masuk punya keterangan. Bagian QA punya daftar bukti yang akan diambil di F.

<a name="tugas-e"></a>

### E · Integrasi scene · Hapis, Hanif, Raya

Gabungkan terrain ke `Environment_DesignSlot` dan model ke child `Visuals`. Sesuaikan posisi pemain, pad, orb, dan struktur dengan tinggi terrain. Pertahankan tag `Player`, trigger, dan referensi Inspector. Pakai scene yang sudah ada untuk integrasi karena builder dapat menimpa scene.

- [ ] Validator `Tools > Energi Bersih Quest > Validate Current Scene Wiring` melaporkan semua lolos. Ada lima pad dengan total 100% energi bersih.
- [ ] Spawn, Collector, semua pad, dan orb berada di posisi yang dapat dijangkau. Pad 2–5 dan struktur yang harus dibuka masih nonaktif saat awal.
- [ ] Rotor, kincir, lampu tiga zona, dan asap PLTU terhubung ke objek yang benar.

<a name="tugas-f"></a>

### F · QA dan bukti · Bertiga

Uji scene terintegrasi dari checkout yang akan dipakai demo. Catat commit, durasi, dan hasil pengujian. Setelah perbaikan, ulangi alur yang terdampak.

- [ ] Enam orb tersedia dan setiap orb memberi 25 EcoCoin. Collector membayar tiap dua detik setelah ada pendapatan. Pad menolak pembelian saat saldo kurang dan tidak memotong saldo.
- [ ] Pad terbuka berurutan. HUD menunjukkan progres 15%, 35%, 55%, 75%, lalu 100%. Bangunan muncul, rotor dan kincir berputar, lampu menyala pada tahap 2–4, dan asap berhenti pada tahap 5.
- [ ] Cuaca Depok tampil saat online. Saat offline, HUD menunjukkan `Mode Offline` dan permainan tetap bisa selesai.
- [ ] Satu putaran penuh selesai dalam target 90–120 detik tanpa error Console. Victory tampil dan tombol Restart mengembalikan kondisi awal ke 100 EcoCoin dan 0%.
- [ ] Screenshot menunjukkan tampilan awal, orb dan Collector, kondisi saldo cukup dan kurang, tiap tahap pembangunan, Victory, dan hasil Restart.

<a name="tugas-g"></a>

### G · PDF dan pengumpulan · Raya, review bertiga

- [ ] PDF memuat bukti proses dan pengujian. Isi, screenshot, dan penjelasan cocok dengan commit demo yang lolos F.
- [ ] PDF dikumpulkan sebelum **9 Desember 2026, 23.59 WIB** dan bukti pengumpulan disimpan.

<a name="tugas-h"></a>

### H · Latihan demo · Bertiga

- [ ] Tim mencoba alur demo dengan stopwatch. Gameplay dan penjelasan Hierarchy, aset asli, serta script masuk dalam jatah tiga menit. Pembagian bicara jelas.

<a name="tugas-i"></a>

### I · Demo langsung · Bertiga

- [ ] Pada 10 Desember, tim menjalankan demo langsung di Unity dari commit yang lolos F, memakai urutan yang sudah dilatih.
