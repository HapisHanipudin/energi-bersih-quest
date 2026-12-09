# Panduan Bermain — Energi Bersih Quest: Village Tycoon

## Unduh dan jalankan (Windows 10/11, 64-bit)

1. Buka halaman [Releases](https://github.com/HapisHanipudin/energi-bersih-quest/releases/latest).
2. Unduh `EnergiBersihQuest-Windows.zip`.
3. Ekstrak seluruh isi zip ke satu folder. Jangan jalankan langsung dari dalam zip.
4. Klik dua kali `EnergiBersihQuest.exe`.
5. Jika Windows SmartScreen muncul, pilih **More info → Run anyway**. Game tidak ditandatangani digital, jadi peringatan ini normal.

## Halaman Beranda (Homescreen)

Beranda menampilkan pulau dan cuaca Depok. Pilih **Tentang & Cara Main** untuk membaca tujuan SDG 7 dan kontrol. Buka **Pengaturan** untuk memilih mode, lalu klik **Mulai Bermain**. Pilihan **Keluar** di menu jeda mengembalikanmu ke beranda. Untuk menutup aplikasi, pilih **Keluar** di beranda.

## Kontrol terbaru

| Tombol | Fungsi |
| :--- | :--- |
| `W A S D` | Jalan |
| `Shift` kiri | Lari |
| `Space` | Lompat |
| Mouse | Putar kamera orang ketiga |
| Roda mouse (scroll) | Dekatkan atau jauhkan kamera |
| `E` | Ambil/pasang komponen & Uji Nyala di lokasi rakit; tahan dekat pembangkit rusak untuk memperbaiki; bicara dengan **Pak Kades** untuk Misi Desa |
| `Q` | Lepaskan komponen yang sedang dibawa |
| `U` | Upgrade pembangkit terdekat (Lv 1 → Lv 2 → Lv 3) |
| `Tab` atau `B` | Buka atau tutup **Panduan Rakit & Codex Energi** |
| `T` | Buka atau tutup **Pohon Teknologi Energi Bersih** (`Tech Tree`) |
| `P` | Buka atau tutup **Panel Rebirth & Prestige Pulau** |
| `K` | Buka atau tutup **Kuis Energi SDG 7** (10 soal) |
| `M` | Buka atau tutup **Toko Mitigasi Bencana** |
| `F5` | Simpan progres cepat ke JSON |
| `Esc` | Tutup panel aktif atau buka menu jeda |

## Mode Demo (2–3 menit)

Di **Pengaturan**, aktifkan **Mode Demo (2–3 Menit)** untuk presentasi. Mode ini aktif secara bawaan. Semua gerbang zona dapat dilewati dan pengali hujan untuk pendapatan mikrohidro tetap 1×. Biaya kelima pad tetap berlaku. Matikan opsi ini untuk bermain dengan syarat zona dan pengaruh hujan. Pilihan tersimpan saat permainan dibuka kembali.

## Dari desa berpolusi ke 100% energi bersih

1. Kamu mulai dengan **100 EcoCoin**.
2. Ambil **Energy Orb** kuning yang melayang di sekitar desa. Setiap orb memberi 25 EcoCoin.
3. Pembangkit yang sudah dibangun menghasilkan EcoCoin tiap 2 detik ke **Collector Energi** di plaza. Injak collector untuk mengklaimnya.
4. Injak **pad pembangunan**. Pad hijau berarti saldo cukup. Pad merah berarti saldo belum cukup.
5. Ikuti teks **MISI** di bagian atas layar untuk menyelesaikan lima tahap berikut.

| Urutan | Pembangunan | Biaya | Efek |
| :---: | :--- | ---: | :--- |
| 1 | Panel Surya | 100 | Pendapatan pertama, dipengaruhi radiasi matahari realtime |
| 2 | Menara Turbin Angin | 140 | Rotor berputar mengikuti kecepatan angin realtime, lampu desa zona 1 menyala |
| 3 | Kincir Mikrohidro | 220 | Kincir air berputar, lampu desa zona 2 menyala |
| 4 | Gardu Pintar & Baterai | 320 | Lampu desa zona 3 menyala |
| 5 | Matikan PLTU Fosil | 420 | Asap berhenti, langit cerah, energi bersih 100% |

Setelah pad terakhir dan semua perbaikan selesai, layar kemenangan muncul dengan konfeti. Pilih **Jelajahi Desa** untuk tetap di pulau atau **Main Lagi** untuk mengulang.

## Sistem level, XP, dan 5 zona

Pemain mulai di level 1. Setiap orb memberi 10 XP, pembangunan lewat pad memberi 100 XP, dan perbaikan memberi 60 XP. Uji Nyala PLTS juga memberi XP sesuai resep dan hasil rakitan. Pantau bilah XP di HUD. Level 2 memerlukan 150 XP. Kelebihan XP masuk ke level berikutnya.

Saat Mode Demo mati, penuhi ketiga syarat pada baris yang sama. Saldo hanya diperiksa. Zona yang sudah terbuka tetap terbuka selama sesi berjalan.

| Zona | Level minimum | Saldo EcoCoin minimum | Energi bersih minimum |
| --- | ---: | ---: | ---: |
| 1 · Desa Pusat | 1 | 0 | 0% |
| 2 · Bukit Angin | 2 | 140 | 15% |
| 3 · Sungai Hulu | 3 | 220 | 35% |
| 4 · Pesisir | 5 | 600 | 60% |
| 5 · Kawah Vulkanik | 7 | 1.200 | 80% |

## Panduan Rakit & Codex Energi

Tekan `Tab` atau `B` saat bermain. Buka **Panduan Rakit** untuk melihat urutan komponen PLTS, atau **Codex Energi** untuk membaca tentang teknologi pembangkit.

Di lokasi rakit PLTS Silikon, ambil komponen dengan `E`, bawa ke soket hologram, lalu tekan `E` lagi. Pasang pondasi, rangka, panel, inverter, kabel, baterai, lalu saklar uji. Ikuti petunjuk untuk mengatur kemiringan panel dan mencocokkan warna kabel inverter. Setelah semua komponen terpasang, dekati lokasi rakit dan tekan `E` untuk Uji Nyala.

Pada rilis **`v2.1.0`**, seluruh sistem **Fase A–F** (gerbang 5 zona, 4 resep komersial, 5 tapak Pilot, 3 tapak Endgame, Tech Tree `[T]`, Prestige `[P]`, Kuis Energi `[K]`, Power Grid, Upgrade Pembangkit `[U]`, Pak Kades `[E]`, dan Mitigasi Bencana `[M]`) sudah terpasang langsung di scene utama.

## Tech Tree, Prestige, Kuis & Kehidupan Desa (Fase D–F)

- **Pohon Teknologi (`T`):** Lihat 12 node (`Komersial`, `Pilot`, `Riset — Belum komersial`), buka node memakai Level + Research Points, dan gunakan **Danai Riset** (3 tingkat) untuk menurunkan biaya bangun & risiko kerusakan.
- **Rebirth / Prestige (`P`):** Setelah mencapai 100% energi bersih, lakukan Rebirth ke pulau baru untuk memperoleh **Kredit Karbon** & **Poin Riset** dan beli 6 perk permanen.
- **Kuis Energi (`K`):** Jawab 10 soal pilihan ganda berbasis fakta Des 2026 untuk meraih +20 XP & +10 Poin Riset tiap jawaban benar.
- **Pak Kades (`E`) & Mitigasi (`M`):** Temui Pak Kades di plaza desa untuk 5 misi berhadiah EcoCoin/XP/RP, dan beli item mitigasi (`Penangkal Petir`, `Tanggul Banjir`, `Tangki Cadangan Air`) untuk menahan bencana iklim tambahan di Mode Penuh.
- **Upgrade Pembangkit (`U`) & Power Grid:** Dekati pembangkit aktif lalu tekan `U` untuk naik ke Lv 2–3 (+25% daya & pendapatan), pantau indikator **Grid** di kanan atas dan pelacak **CO2 / Rumah / Lencana** di kanan bawah, serta tekan `F5` untuk simpan cepat JSON.

## Event bencana dan perbaikan

Setelah progres energi bersih mencapai minimal 50%, **Tornado** dan **Gempa Bumi** dapat merusak pembangkit aktif secara bergantian. Baca nama pembangkit pada peringatan HUD. Cari bangunan dengan cincin merah, dekati, lalu tahan `E` sekitar 1,8 detik hingga perbaikan selesai. Pendapatan pembangkit pulih dan perakitan dapat dilanjutkan. Selesaikan perbaikan terakhir agar layar kemenangan muncul.

## Cuaca realtime Depok

Panel cuaca menampilkan tiga pengali produksi dari data Open-Meteo. Masing-masing berada pada rentang 0,8–1,2×.

| Pengali | Pengaruh di desa |
| --- | --- |
| Surya | Radiasi matahari, tutupan awan, dan waktu siang/malam memengaruhi pendapatan panel surya. |
| Angin | Kecepatan angin memengaruhi pendapatan turbin dan kecepatan rotornya. |
| Hujan | Curah hujan memengaruhi pendapatan mikrohidro saat Mode Demo mati. |

Jika koneksi terputus, HUD menampilkan **CACHE/OFFLINE**. Permainan memakai data cuaca tersimpan atau nilai bawaan jika belum ada data.

## Pengaturan (Esc → Pengaturan)

- Volume utama, musik, suasana alam, dan efek suara.
- Sensitivitas mouse dan bidang pandang (FOV).
- Balik sumbu Y dan layar penuh.
- Kualitas grafis (Rendah, Sedang, Tinggi).

Pengaturan tersimpan otomatis dan tetap berlaku saat game dibuka lagi.

## Masalah umum

| Gejala | Solusi |
| :--- | :--- |
| Kursor tidak terkunci | Klik sekali di jendela game |
| Panel cuaca menampilkan OFFLINE | Periksa koneksi internet. Game tetap bisa dimainkan |
| Game terasa berat | Turunkan **Kualitas grafis** di menu Pengaturan |
| Terjatuh dari pulau | Pemain otomatis dikembalikan ke titik awal |
