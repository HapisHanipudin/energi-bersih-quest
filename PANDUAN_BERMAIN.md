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
| `E` | Di lokasi rakit, ambil komponen, pasang pada soket, atau jalankan Uji Nyala. Dekati pembangkit rusak dan tahan untuk memperbaikinya |
| `Q` | Lepaskan komponen yang sedang dibawa |
| `Tab` atau `B` | Buka atau tutup Panduan Rakit & Codex Energi |
| `Esc` | Buka menu jeda |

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

Pada scene repositori per 9 Desember, tim perlu menempatkan gerbang dan lokasi rakit melalui Editor sebelum membuat build yang memuat keduanya. [Langkah penyiapan di README](README.md#penyiapan-gerbang-dan-lokasi-rakit)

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
