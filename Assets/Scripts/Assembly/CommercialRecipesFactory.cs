using UnityEngine;

public static class CommercialRecipesFactory
{
    // Setiap pemanggil memiliki salinan resep sendiri.
    public static GeneratorRecipe GetRecipeForEnergyType(EnergyType type)
    {
        switch (type)
        {
            case EnergyType.Solar: return CreatePltsSilikonRecipe();
            case EnergyType.Wind: return CreatePltbAnginRecipe();
            case EnergyType.Hydro: return CreatePltmhMikrohidroRecipe();
            case EnergyType.Geothermal: return CreatePltpKonvensionalRecipe();
            default: return null;
        }
    }

    public static GeneratorRecipe CreatePltsSilikonRecipe()
    {
        var r = Recipe("PLTS_Silikon", "PLTS Silikon", EnergyType.Solar, 1, 500, 20, 15, 120);
        Add(r, "pondasi", "Pondasi beton", new Vector3(0, .05f, 0),
            "Pasang pondasi di tengah tapak.", "Pondasi menyalurkan beban panel dan gaya angin ke tanah.");
        Add(r, "rangka", "Rangka panel", new Vector3(0, .28f, 0),
            "Pasang rangka pada angkur pondasi.", "Rangka menahan panel dan memberi ruang bagi udara pendingin.");
        Add(r, "panel_surya", "Panel surya silikon", new Vector3(0, .95f, 0),
            "Pasang modul dan atur sudut terhadap bidang datar.", "Sudut panel memengaruhi banyaknya cahaya yang mencapai permukaan sel.", MiniPuzzleType.TiltAngle);
        Add(r, "inverter", "Inverter", new Vector3(-1.35f, .08f, -.3f),
            "Cocokkan terminal masukan DC pada inverter.", "Inverter mengubah listrik DC dari panel menjadi listrik AC.", MiniPuzzleType.WireColor);
        Add(r, "kabel", "Kabel distribusi", new Vector3(-.65f, .08f, -.75f),
            "Cocokkan penanda kabel pada sisi DC.", "Polaritas yang benar melindungi masukan inverter dari arus balik.", MiniPuzzleType.WireColor);
        Add(r, "baterai", "Baterai LFP", new Vector3(1.35f, .08f, -.3f),
            "Hubungkan baterai ke pengatur pengisian.", "Baterai menyimpan surplus energi siang hari untuk digunakan setelah matahari terbenam.");
        Add(r, "saklar_uji", "Saklar uji", new Vector3(0, .08f, -1.45f),
            "Pasang saklar dan tekan [E] di lokasi uji.", "Uji nyala memeriksa kesiapan sistem sebelum desa menerima listrik.");
        return r;
    }

    public static GeneratorRecipe CreatePltbAnginRecipe()
    {
        var r = Recipe("PLTB_Angin", "PLTB Turbin Angin", EnergyType.Wind, 2, 1200, 30, 20, 220);
        Add(r, "pondasi_turbin", "Pondasi turbin", new Vector3(0, .05f, 0),
            "Pilih titik berangin dari hasil survei lalu pasang pondasi.", "Angin yang stabil dan minim turbulensi mengurangi beban berulang pada turbin.", MiniPuzzleType.TiltAngle);
        Add(r, "menara_1", "Segmen menara 1", new Vector3(0, .35f, 0),
            "Ikat segmen bawah ke angkur pondasi.", "Angkur meneruskan gaya guling dari menara ke pondasi.");
        Add(r, "menara_2", "Segmen menara 2", new Vector3(0, .95f, 0),
            "Sambungkan segmen atas dan periksa ketegakannya.", "Menara tegak membantu menjaga distribusi beban sesuai rancangan.", MiniPuzzleType.PipeSlope);
        Add(r, "nacelle", "Nacelle", new Vector3(0, 1.55f, 0),
            "Dudukkan nacelle di atas menara.", "Nacelle melindungi penggerak dan dapat berputar mengikuti arah angin.");
        Add(r, "generator", "Generator", new Vector3(0, 1.65f, .3f),
            "Sejajarkan poros generator dengan penggerak.", "Generator mengubah daya mekanis pada poros menjadi daya listrik.");
        Add(r, "hub", "Hub rotor", new Vector3(0, 1.65f, -.45f),
            "Pasang hub pada poros utama.", "Hub meneruskan torsi ketiga bilah ke poros utama.");
        Add(r, "bilah_1", "Bilah 1", new Vector3(0, 2.15f, -.48f),
            "Pasang pangkal bilah pertama pada hub.", "Gaya angkat pada profil bilah menghasilkan torsi.");
        Add(r, "bilah_2", "Bilah 2", new Vector3(-.55f, 1.35f, -.48f),
            "Pasang bilah kedua pada dudukan berikutnya.", "Dudukan rotor tiga bilah berjarak 120 derajat satu sama lain.");
        Add(r, "bilah_3", "Bilah 3", new Vector3(.55f, 1.35f, -.48f),
            "Pasang bilah terakhir dan samakan sudut pitch.", "Pitch yang seragam mengurangi ketidakseimbangan gaya aerodinamis.", MiniPuzzleType.BladeBalance);
        Add(r, "kabel_gardu", "Kabel ke gardu", new Vector3(-1.35f, .08f, -.4f),
            "Cocokkan ketiga fasa pada sambungan gardu.", "Urutan fasa diperiksa sebelum generator dihubungkan ke jaringan.", MiniPuzzleType.WireColor);
        return r;
    }

    public static GeneratorRecipe CreatePltmhMikrohidroRecipe()
    {
        var r = Recipe("PLTMH_Mikrohidro", "PLTMH Mikrohidro", EnergyType.Hydro, 3, 1800, 40, 20, 260);
        Add(r, "intake", "Intake / bendungan kecil", new Vector3(-1.7f, .65f, .7f),
            "Atur bukaan pintu pengambilan air.", "Intake mengalihkan sebagian debit sungai sambil mempertahankan aliran di hilir.", MiniPuzzleType.PressureControl);
        Add(r, "bak_penenang", "Bak penenang", new Vector3(-1.05f, .60f, .7f),
            "Hubungkan saluran masuk ke bak penenang.", "Bak penenang menyediakan pasokan air yang stabil ke mulut pipa pesat.");
        Add(r, "pipa_pesat_1", "Pipa pesat 1", new Vector3(-.55f, .55f, .65f),
            "Pasang segmen hulu pada keluaran bak.", "Pipa pesat membawa air bertekanan menuju turbin.");
        Add(r, "pipa_pesat_2", "Pipa pesat 2", new Vector3(0, .40f, .5f),
            "Ikuti kemiringan jalur pipa pada gambar tapak.", "Sambungan yang selaras menghindari belokan tajam dan mengurangi rugi energi.", MiniPuzzleType.PipeSlope);
        Add(r, "pipa_pesat_3", "Pipa pesat 3", new Vector3(.55f, .25f, .35f),
            "Sejajarkan segmen hilir dengan saluran masuk turbin.", "Beda tinggi muka air menyediakan energi, sedangkan gesekan pipa mengurangi tinggi jatuh efektif.", MiniPuzzleType.PipeSlope);
        Add(r, "rumah_turbin", "Rumah turbin", new Vector3(1.05f, .08f, .1f),
            "Pasang rumah turbin pada ujung pipa.", "Rumah turbin melindungi peralatan dan menyediakan ruang perawatan.");
        Add(r, "turbin_air", "Turbin air", new Vector3(.95f, .35f, .05f),
            "Tempatkan roda turbin pada saluran masuk.", "Aliran air memberikan torsi pada roda turbin.");
        Add(r, "generator", "Generator", new Vector3(1.45f, .32f, .05f),
            "Kopel poros dan cocokkan terminal generator.", "Generator mengubah putaran turbin menjadi daya listrik AC.", MiniPuzzleType.WireColor);
        Add(r, "saluran_buang", "Saluran buang", new Vector3(.95f, .05f, -.65f),
            "Hubungkan keluaran turbin ke sungai hilir.", "Saluran buang mengembalikan air yang telah melalui turbin ke sungai.");
        Add(r, "kabel_desa", "Kabel ke desa", new Vector3(1.6f, .08f, -.9f),
            "Cocokkan fasa kabel daya ke desa.", "Proteksi dan sambungan yang benar memungkinkan penyaluran daya ke desa.", MiniPuzzleType.WireColor);
        return r;
    }

    public static GeneratorRecipe CreatePltpKonvensionalRecipe()
    {
        var r = Recipe("PLTP_Konvensional", "PLTP Konvensional", EnergyType.Geothermal, 5, 3000, 60, 20, 300);
        Add(r, "sumur_produksi", "Sumur produksi", new Vector3(-1.65f, .08f, .7f),
            "Pasang kepala sumur produksi.", "Sumur produksi membawa fluida panas dari reservoir ke permukaan.");
        Add(r, "pipa_produksi", "Pipa produksi", new Vector3(-1.05f, .35f, .7f),
            "Hubungkan kepala sumur ke separator.", "Pipa berisolasi membatasi kehilangan panas sepanjang jalur produksi.");
        Add(r, "separator_uap", "Separator uap", new Vector3(-.4f, .40f, .65f),
            "Atur tekanan separator sesuai target tapak.", "Separator memisahkan uap dari cairan agar tetesan air tidak mengikis bilah turbin.", MiniPuzzleType.PressureControl);
        Add(r, "turbin_uap", "Turbin uap", new Vector3(.35f, .25f, .65f),
            "Hubungkan pipa uap kering ke turbin.", "Uap mengembang melalui turbin dan menggerakkan poros.");
        Add(r, "generator", "Generator", new Vector3(1.05f, .25f, .65f),
            "Sambungkan generator pada poros dan cocokkan fasanya.", "Gerak poros rotor menghasilkan listrik melalui induksi elektromagnetik.", MiniPuzzleType.WireColor);
        Add(r, "kondensor", "Kondensor", new Vector3(.45f, .12f, -.1f),
            "Pasang kondensor pada keluaran turbin.", "Kondensor mengembunkan uap bekas dan membantu menjaga tekanan buang turbin tetap rendah.");
        Add(r, "cooling_tower", "Menara pendingin", new Vector3(.4f, .20f, -.9f),
            "Atur tekanan pompa sirkulasi air pendingin.", "Menara membuang panas air pendingin ke udara sebelum air kembali ke kondensor.", MiniPuzzleType.PressureControl);
        Add(r, "sumur_injeksi", "Sumur injeksi ulang", new Vector3(-1.25f, .08f, -.85f),
            "Hubungkan jalur reinjeksi dari separator dan kondensor.", "Reinjeksi mengembalikan fluida ke bawah tanah dan membantu mempertahankan tekanan reservoir.");
        Add(r, "kabel_gardu", "Kabel ke gardu", new Vector3(1.45f, .08f, -.6f),
            "Cocokkan ketiga fasa pada terminal gardu.", "Gardu menyesuaikan tegangan dan menyediakan proteksi sebelum daya masuk jaringan.", MiniPuzzleType.WireColor);
        return r;
    }

    private static GeneratorRecipe Recipe(string id, string title, EnergyType type, int zone, int coins, int output, int percent, int xp)
    {
        var recipe = ScriptableObject.CreateInstance<GeneratorRecipe>();
        recipe.name = "Recipe_" + id;
        recipe.recipeId = id.ToLowerInvariant();
        recipe.displayName = title;
        recipe.energyType = type;
        recipe.zoneIndex = zone - 1;
        recipe.requiredLevel = ZoneManager.Zones[zone - 1].RequiredLevel;
        recipe.maturityTier = MaturityTier.Komersial;
        recipe.coinCost = coins;
        recipe.baseOutput = output;
        recipe.cleanEnergyPercent = percent;
        recipe.assemblyXP = xp;
        return recipe;
    }

    private static void Add(GeneratorRecipe recipe, string id, string name, Vector3 position,
        string instruction, string education, MiniPuzzleType puzzle = MiniPuzzleType.None)
    {
        recipe.steps.Add(new AssemblyStepData
        {
            stepIndex = recipe.steps.Count,
            componentId = id,
            componentName = name,
            instruction = instruction,
            educationText = education,
            miniPuzzle = puzzle,
            localOffset = position
        });
    }
}
