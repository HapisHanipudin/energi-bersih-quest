using System;
using System.Collections.Generic;

/// <summary>
/// Entri ensiklopedia teknologi energi bersih dengan fakta terverifikasi per Desember 2026.
/// </summary>
[Serializable]
public class EnergyCodexEntry
{
    public string id;
    public string title;
    public string category;
    public MaturityTier maturityTier;
    public bool isNonRenewableClean;
    public string summary;
    public string verifiedFacts;
    public string indonesiaContext;

    public string GetMaturityBadge()
    {
        switch (maturityTier)
        {
            case MaturityTier.Komersial:
                return "Komersial";
            case MaturityTier.Pilot:
                return "Pilot";
            default:
                return "Riset — Belum komersial";
        }
    }
}

/// <summary>
/// Kumpulan data statis Energy Codex dengan akurasi faktual per Desember 2026.
/// </summary>
public static class EnergyCodexData
{
    public const string FooterDisclaimer = "Data per Desember 2026, dapat berubah.";

    private static List<EnergyCodexEntry> cachedEntries;

    public static IReadOnlyList<EnergyCodexEntry> GetAllEntries()
    {
        if (cachedEntries != null) return cachedEntries;

        cachedEntries = new List<EnergyCodexEntry>
        {
            new EnergyCodexEntry
            {
                id = "plts_silikon",
                title = "PLTS Silikon",
                category = "Energi Surya",
                maturityTier = MaturityTier.Komersial,
                isNonRenewableClean = false,
                summary = "Panel surya silikon monokristalin mengubah radiasi matahari langsung menjadi listrik DC via efek fotovoltaik.",
                verifiedFacts = "Efisiensi modul silikon komersial umum berada di kisaran 22–24% dengan umur pakai 25+ tahun dan biaya per kWh yang paling kompetitif.",
                indonesiaContext = "Tulang punggung elektrifikasi surya atap, pulau terpencil, dan PLTS terapung seperti Waduk Cirata."
            },
            new EnergyCodexEntry
            {
                id = "perovskite_tandem",
                title = "Panel Tandem Perovskite",
                category = "Energi Surya Generasi Baru",
                maturityTier = MaturityTier.Pilot,
                isNonRenewableClean = false,
                summary = "Menumpuk sel perovskite (menyerap spektrum biru) di atas sel silikon (spektrum merah/inframerah) untuk menembus batas sel tunggal.",
                verifiedFacts = "Sel tandem perovskite-silikon mencapai efisiensi laboratorium hingga 35,5% (LONGi, 2026), jauh di atas panel silikon komersial 22–24%; tantangan utama masih pada stabilitas kelembapan jangka panjang.",
                indonesiaContext = "Berpotensi besar menghemat lahan pembangkit surya di wilayah kepulauan dengan iklim tropis lembap."
            },
            new EnergyCodexEntry
            {
                id = "pltb",
                title = "PLTB (Turbin Angin)",
                category = "Energi Angin",
                maturityTier = MaturityTier.Komersial,
                isNonRenewableClean = false,
                summary = "Bilah rotor aerodinamis menangkap energi kinetik angin untuk memutar generator listrik.",
                verifiedFacts = "Matang secara komersial di darat (onshore) maupun lepas pantai (offshore), dengan output sebanding pangkat tiga kecepatan angin.",
                indonesiaContext = "Beroperasi secara komersial di Indonesia antara lain di PLTB Sidrap dan PLTB Jeneponto (Sulawesi Selatan)."
            },
            new EnergyCodexEntry
            {
                id = "awe",
                title = "AWE (Airborne Wind Energy)",
                category = "Energi Angin Ketinggian",
                maturityTier = MaturityTier.Pilot,
                isNonRenewableClean = false,
                summary = "Memakai layang-layang atau sayap otonom tertambat kabel yang terbang ratusan meter di atas tanah untuk menarik generator di stasiun darat.",
                verifiedFacts = "Mengakses angin lebih kuat dan stabil di ketinggian dengan kebutuhan material menara minimal. Contoh demonstrasi nyata: SkySails di Mauritius (2021).",
                indonesiaContext = "Menarik untuk pulau-pulau kecil dengan keterbatasan lahan dan akses alat berat untuk menara turbin konvensional."
            },
            new EnergyCodexEntry
            {
                id = "pltmh",
                title = "PLTMH (Mikrohidro)",
                category = "Energi Air",
                maturityTier = MaturityTier.Komersial,
                isNonRenewableClean = false,
                summary = "Memanfaatkan aliran sungai kecil dan beda tinggi (head) lewat pipa pesat ke turbin tanpa perlu bendungan raksasa.",
                verifiedFacts = "Teknologi komersial berbiaya terukur yang mampu menyuplai listrik stabil 24 jam selama debit aliran sungai terjaga.",
                indonesiaContext = "Banyak dipakai untuk kemandirian listrik desa pegunungan di Jawa, Sumatra, Kalimantan, dan Sulawesi."
            },
            new EnergyCodexEntry
            {
                id = "wave_energy",
                title = "Gelombang Laut",
                category = "Energi Kelautan",
                maturityTier = MaturityTier.Pilot,
                isNonRenewableClean = false,
                summary = "Konverter energi gelombang menangkap gerak osilasi naik-turun atau tekanan air laut untuk menggerakkan turbin/generator.",
                verifiedFacts = "Proyek uji dan pra-komersial meliputi MARMOK-A-5 di BiMEP (2026), fasilitas uji PacWave South (Agustus 2026), serta proyek gelombang laut Mauritius 2 MW.",
                indonesiaContext = "Pantai selatan Jawa hingga Nusa Tenggara menghadap Samudra Hindia dengan energi gelombang tinggi."
            },
            new EnergyCodexEntry
            {
                id = "osmotik",
                title = "Osmotik (Gradien Salinitas)",
                category = "Energi Kelautan",
                maturityTier = MaturityTier.Pilot,
                isNonRenewableClean = false,
                summary = "Menghasilkan daya dari perbedaan kadar garam antara air tawar sungai dan air laut yang dipisahkan membran semi-permeabel.",
                verifiedFacts = "Instalasi nyata mencakup fasilitas demonstrasi di Denmark (2023) dan pembangkit osmotik di Fukuoka, Jepang (Agustus 2025) berkapasitas sekitar 880.000 kWh/tahun.",
                indonesiaContext = "Muara sungai besar seperti di Kalimantan dan Sumatra berpotensi untuk studi pemanfaatan gradien salinitas."
            },
            new EnergyCodexEntry
            {
                id = "otec",
                title = "OTEC (Energi Panas Laut)",
                category = "Energi Kelautan",
                maturityTier = MaturityTier.Pilot,
                isNonRenewableClean = false,
                summary = "Menggunakan perbedaan suhu (ΔT ≥ 20°C) antara air laut permukaan tropis yang hangat dan air laut dalam yang dingin untuk menjalankan siklus termodinamika.",
                verifiedFacts = "Potensi energi OTEC Indonesia diperkirakan sekitar 57 GW, dengan inisiatif proyek percontohan di Bali Utara berkapasitas 5 MW (2026).",
                indonesiaContext = "Perairan laut dalam di dekat pesisir tropis Indonesia (seperti Bali Utara & Sulawesi Utara) ideal untuk OTEC baseload 24 jam."
            },
            new EnergyCodexEntry
            {
                id = "pltp",
                title = "PLTP Konvensional",
                category = "Panas Bumi",
                maturityTier = MaturityTier.Komersial,
                isNonRenewableClean = false,
                summary = "Menyedot uap/fluida hidrotermal alami dari reservoir panas bumi di zona vulkanik untuk memutar turbin uap.",
                verifiedFacts = "Pembangkit komersial berkeandalan tinggi (faktor kapasitas >85%) yang memasok beban dasar (baseload) 24/7 tanpa bergantung cuaca.",
                indonesiaContext = "Indonesia berada di Ring of Fire dengan cadangan panas bumi terbesar di dunia dan PLTP komersial di Kamojang, Sarulla, hingga Ulubelu."
            },
            new EnergyCodexEntry
            {
                id = "egs",
                title = "EGS (Enhanced Geothermal System)",
                category = "Panas Bumi Lanjut",
                maturityTier = MaturityTier.Pilot,
                isNonRenewableClean = false,
                summary = "Mengebor batuan panas kering dalam, membuat rekahan hidrolik terkontrol, dan mensirkulasikan fluida untuk mengekstrak panas di luar zona hidrotermal alami.",
                verifiedFacts = "Fervo Energy Cape Station di Utah (September 2026) memulai operasi fase awal 100 MW sebagai bagian dari ekspansi menuju 500 MW.",
                indonesiaContext = "Membuka potensi panas bumi di wilayah non-vulkanik Indonesia yang tidak memiliki reservoir uap alami."
            },
            new EnergyCodexEntry
            {
                id = "sbsp",
                title = "SBSP (Space-Based Solar Power)",
                category = "Energi Surya Orbital",
                maturityTier = MaturityTier.Riset,
                isNonRenewableClean = false,
                summary = "Satelit panel surya di orbit menangkap radiasi matahari hampir tanpa jeda malam/awan lalu memancarkannya via gelombang mikro ke stasiun penerima Bumi.",
                verifiedFacts = "Masih tahap riset eksperimental: demonstrator Caltech MAPLE menguji transmisi daya di orbit, sementara uji di China mencatat efisiensi transmisi 20,8% pada jarak 100 m.",
                indonesiaContext = "Belum komersial; membutuhkan penurunan drastis biaya peluncuran roket serta regulasi spektrum dan keamanan pancaran."
            },
            new EnergyCodexEntry
            {
                id = "fusi_smr",
                title = "Fusi Nuklir / SMR",
                category = "Nuklir Rendah Karbon",
                maturityTier = MaturityTier.Riset,
                isNonRenewableClean = true,
                summary = "Fusi menggabungkan inti ringan (deuterium-tritium/helium-3), sedangkan SMR (Small Modular Reactor) memakai fisi modular kompak untuk listrik rendah karbon.",
                verifiedFacts = "Helion menargetkan demonstrasi pembangkit fusi komersial pada 2028; di sisi fisi modular, SMR Linglong One (ACP100) di China menuju operasi penuh pada akhir 2026.",
                indonesiaContext = "Bersih dari emisi karbon langsung, tetapi memakai bahan bakar nuklir terbatas sehingga berstatus \"Bersih, bukan terbarukan\"."
            }
        };

        return cachedEntries;
    }
}
