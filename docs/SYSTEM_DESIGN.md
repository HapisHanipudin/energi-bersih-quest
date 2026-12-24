# System Design & Designer Handoff — Energi Bersih Quest: Village Tycoon

Dokumen ini mendefinisikan **alur sistem lengkap** (awal masuk, posisi spawn, objektif, loop ekonomi, progresi 5 tahap, dan integrasi cuaca) serta **batas kerja antara Tim Sistem dan Tim Design** agar aset 3D/terrain bisa diganti dengan aman tanpa merusak script.

> Dokumen ini ditulis untuk prototipe awal dengan satu pulau. Di v2.8.0 lokasi cuaca mengikuti pemain dan datanya diperbarui tiap 3 menit. Aturan main terbaru ada di [Panduan Bermain](../PANDUAN_BERMAIN.md).

---

## 1. Alur Pemain Saat Masuk (Player Entry & Onboarding)

1. **Posisi Spawn Awal (`Player`):**
   - Koordinat default prototype: `(0, 0.1, -8)` menghadap utara (`+Z`) tepat ke arah **Pos Pusat**.
   - **Yang langsung terlihat di layar pertama:**
     - **Energy Collector Pad** tepat di depan `(0, 0, 0)`.
     - **Pad 1: Panel Surya #1** berwarna **HIJAU** di `(0, 0, 6)` — langsung bisa dibeli dengan modal awal `100 EcoCoin`.
     - **Energy Orb** bercahaya di sekitar jalan desa sebagai pemandu eksplorasi.
     - **PLTU Fosil** di sisi barat daya `(-20, 0, -22)` mengeluarkan asap gelap + kabut polusi & cahaya matahari redup.
   - **HUD Kiri Atas:** `EcoCoin: 100`, `Pendapatan: +0 / 2 dtk`, `Energi Bersih: 0% (0/5)`, dan teks objektif aktif.
   - **HUD Kanan Atas:** Data **Cuaca Realtime Depok** (Open-Meteo) beserta efisiensi Surya & Angin (`0.80x – 1.20x`). Jika offline/timeout `3 dtk`, otomatis fallback ke cache terakhir atau nilai default (`Mode Offline`).

2. **Keamanan Pemain (QA Safety):**
   - 4 *Invisible Wall* mengelilingi tepi pulau agar pemain tidak jatuh.
   - `PlayerController` memiliki `fallRespawnY = -10`: jika pemain terpeleset keluar terrain, otomatis kembali ke titik spawn dengan aman.

---

## 2. Core Gameplay Loop

```text
[Mulai: 100 EcoCoin]
        │
        ▼
[Injak Buy Pad Hijau] ──► Bangunan energi bersih muncul
        │                  + Tambah Income / 2 dtk
        │                  + Tambah % Energi Bersih (kabut & cahaya makin cerah)
        │                  + Lampu desa menyala (Pad 2–4) / Asap PLTU mati (Pad 5)
        │                  + Toast Edukasi SDG 7 & Unlock Pad berikutnya
        ▼
[Kumpulkan EcoCoin] ◄── Ambil 6 Energy Orb (+25/orb) & Injak Collector Pad
        │               (Collector otomatis klaim selama pemain berdiri di pad)
        ▼
[5/5 Selesai (100%)] ──► Panel Victory SDG 7 + Durasi + Tombol Restart
```

---

## 3. Tabel Progresi 5 Tahap & Balancing (~90–120 Detik)

| Tahap | Nama Buy Pad | Lokasi Prototype | EnergyType | Harga | Income (+/2 dtk) | Energi Bersih | Aksi Visual & Unlock |
| :---: | :--- | :--- | :---: | :---: | :---: | :---: | :--- |
| **1** | **Panel Surya #1** | `(0, 0, 6)` | `Solar` | 100 | +20 *(× Surya)* | +15% (15%) | Aktifkan `PanelSurya_Custom`, buka Pad 2 |
| **2** | **Menara Turbin Angin** | `(14, 0, 10)` | `Wind` | 140 | +30 *(× Angin)* | +20% (35%) | Aktifkan `TurbinAngin_Custom` (berputar sesuai angin), nyalakan `Village_Zone1`, buka Pad 3 |
| **3** | **Kincir Mikrohidro** | `(-10, 0, 8)` | `Hydro` | 220 | +40 | +20% (55%) | Aktifkan `Mikrohidro_Custom` (kincir berputar), nyalakan `Village_Zone2`, buka Pad 4 |
| **4** | **Gardu Pintar & Baterai** | `(10, 0, -3)` | `General` | 320 | +50 | +20% (75%) | Aktifkan `GarduPintar_Custom`, nyalakan `Village_Zone3`, buka Pad 5 |
| **5** | **Matikan PLTU Fosil (Final)** | `(-12, 0, -13)` | `General` | 420 | +60 | +25% (100%) | Matikan asap `PLTU_Fosil_Custom`, munculkan `Monumen_EnergiBersih`, langit cerah, **Victory Panel** |

### Integrasi Cuaca Realtime (`WeatherService.cs`)
- Endpoint: Open-Meteo (`Depok: -6.4025, 106.7942`), dipanggil **1 kali saat Start** (`timeout = 3s`).
- Rumus multiplier dibatasi ketat di **`0.80x – 1.20x`** agar durasi demo 2 menit tetap konsisten:
  - `solarMultiplier`: kombinasi `shortwave_radiation` (70%) + `clearSky = 1 - cloud_cover` (30%).
  - `windMultiplier`: berdasarkan `wind_speed_10m` (`0..8 m/s`), juga memengaruhi kecepatan putar baling-baling `TurbinAngin_Custom` (`Rotate.scaleWithWindSpeed = true`).
- `incomePerTick = Round(solarBase * solarMultiplier + windBase * windMultiplier + otherBase)`.

---

## 4. Kontrak Handoff: Sistem ↔ Design

Agar **Hanif & Raya** bebas mempercantik pulau, terrain, rumah, dan model 3D **tanpa merusak referensi script**, ikuti aturan berikut:

### Bebas Diganti / Dihias Tim Design
1. **`Environment_DesignSlot`**
   - Seluruh blockout `Island_Base`, `WindHill_Blockout`, `River_Blockout`, dan `Path_*` boleh diganti dengan **Unity Terrain + sungai + jembatan + pohon/batu low-poly**.
   - **Catatan:** Setelah ganti Terrain, pastikan ketinggian (`Y`) `Player`, `EnergyCollectorPad`, `Pad_1..5`, `EnergyOrbs`, dan `Tycoon_Structures` disesuaikan agar menempel di permukaan tanah.
2. **Child `Visuals` di dalam setiap struktur**
   - `PanelSurya_Custom/Visuals`
   - `TurbinAngin_Custom/Visuals` *(pertahankan komponen `Rotate` pada pivot baling-baling dengan `scaleWithWindSpeed = true`!)*
   - `Mikrohidro_Custom/Visuals` *(pertahankan komponen `Rotate` pada pivot kincir air!)*
   - `GarduPintar_Custom/Visuals`
   - `PLTU_Fosil_Custom/Visuals` *(jangan hapus `CoalSmoke_1` & `CoalSmoke_2`, hanya geser posisinya ke atas cerobong baru!)*
   - `Village_Zone1..3/House_*/Visuals` *(pertahankan `Point Light` di lampu jalan agar tetap menyala otomatis saat Pad 2–4 dibeli!)*
3. **Audio (SFX)**
   - Drag file `.wav`/`.mp3` CC0 ke slot `AudioClip` yang sudah tersedia di:
     - `TycoonManager.victoryClip`
     - `EnergyCollectorPad.collectClip`
     - `TycoonBuyPad.purchaseClip` & `denyClip`
     - `EnergyOrbPickup.pickupClip`

### Jangan Diubah / Dihapus Tanpa Koordinasi
- Tag **`Player`** pada GameObject `Player` (dipakai semua trigger `CompareTag("Player")`).
- `BoxCollider` dengan **`Is Trigger = true`** pada `EnergyCollectorPad` dan `Pad_1..5`.
- Status awal **`inactive` (unchecked)** pada `Pad_2..5` dan semua `objectToUnlock` (`PanelSurya_Custom`, `TurbinAngin_Custom`, `Mikrohidro_Custom`, `GarduPintar_Custom`, `Monumen_EnergiBersih`).
- Setelah selesai edit scene, selalu jalankan **`Tools > Energi Bersih Quest > Validate Current Scene Wiring`** untuk cek cepat sebelum commit.
