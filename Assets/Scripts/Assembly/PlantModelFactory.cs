using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Menyediakan resep perakitan dan model 3D lengkap untuk ke-12 pembangkit energi bersih
/// serta konfigurasi roster pembangkit per pulau (Zona 2–5).
/// </summary>
public static class PlantModelFactory
{
    public struct IslandPlantSpec
    {
        public string plantKey;
        public string displayTitle;
        public string techNodeId;
        public EnergyType energyType;
        public int cost;
        public int incomeBonus;
        public float cleanEnergyBonus;
        public string educationFact;
        public string nextObjectiveHint;
    }

    public static int GetPlantCountForStage(int stageIdx)
    {
        if (stageIdx == 1) return 4; // Pulau 2: PLTS Silikon, PLTB, Panel Tandem Perovskite, PLTP Konvensional (tanpa PLTMH)
        return 5;
    }

    // Template prefab & recipe yang dipanen sekali dari scene sebelum situs legacy dinonaktifkan
    private static readonly Dictionary<string, GeneratorRecipe> cachedRecipes = new Dictionary<string, GeneratorRecipe>();
    private static readonly Dictionary<string, GameObject> cachedAssetPrefabs = new Dictionary<string, GameObject>();

    /// <summary>
    /// Memanen semua referensi aset Recipe & modelPrefab (FBX) dari scene sebelum objek situs legacy disembunyikan.
    /// </summary>
    public static void HarvestSceneAssets()
    {
        foreach (PilotSiteController p in Object.FindObjectsOfType<PilotSiteController>(true))
        {
            if (p == null) continue;
            string key = NormalizePlantKey(p.techNodeId);
            if (!string.IsNullOrEmpty(key))
            {
                if (p.recipe != null && !cachedRecipes.ContainsKey(key))
                    cachedRecipes[key] = p.recipe;
                if (p.modelPrefab != null && !cachedAssetPrefabs.ContainsKey(key))
                    cachedAssetPrefabs[key] = p.modelPrefab;
            }
        }

        foreach (Zone5GeothermalSite g in Object.FindObjectsOfType<Zone5GeothermalSite>(true))
        {
            if (g == null) continue;
            if (g.recipe != null && !cachedRecipes.ContainsKey("pltp_konvensional"))
                cachedRecipes["pltp_konvensional"] = g.recipe;
            if (g.geothermalModel != null && !cachedAssetPrefabs.ContainsKey("pltp_konvensional"))
                cachedAssetPrefabs["pltp_konvensional"] = g.geothermalModel;
        }

        foreach (EndgameResearchSite r in Object.FindObjectsOfType<EndgameResearchSite>(true))
        {
            if (r == null) continue;
            string key = r.kind == EndgameSiteKind.Otec ? "otec"
                       : (r.kind == EndgameSiteKind.Sbsp ? "sbsp" : "fusi_smr");
            if (r.recipe != null && !cachedRecipes.ContainsKey(key))
                cachedRecipes[key] = r.recipe;
        }

        foreach (TycoonBuyPad pad in Object.FindObjectsOfType<TycoonBuyPad>(true))
        {
            if (pad == null || pad.assemblyRecipe == null) continue;
            string key = NormalizePlantKey(pad.assemblyRecipe.recipeId + " " + pad.buildTitle);
            if (!string.IsNullOrEmpty(key) && !cachedRecipes.ContainsKey(key))
                cachedRecipes[key] = pad.assemblyRecipe;
        }
    }

    public static string NormalizePlantKey(string raw)
    {
        string s = (raw ?? "").ToLowerInvariant();
        if (s.Contains("perovskite") || s.Contains("tandem")) return "perovskite_tandem";
        if (s.Contains("egs")) return "egs_geothermal";
        if (s.Contains("pltp") || s.Contains("geothermal") || s.Contains("panas bumi")) return "pltp_konvensional";
        if (s.Contains("awe") || s.Contains("kite") || s.Contains("layang")) return "awe_skykite";
        if (s.Contains("gelombang") || s.Contains("wave")) return "gelombang_laut";
        if (s.Contains("osmotik") || s.Contains("osmotic") || s.Contains("blue")) return "osmotik";
        if (s.Contains("otec") || s.Contains("panas laut")) return "otec";
        if (s.Contains("sbsp") || s.Contains("orbital")) return "sbsp";
        if (s.Contains("fusi") || s.Contains("smr")) return "fusi_smr";
        if (s.Contains("pltmh") || s.Contains("mikrohidro") || s.Contains("hidro")) return "pltmh_mikrohidro";
        if (s.Contains("pltb") || s.Contains("turbin angin") || s.Contains("angin")) return "pltb_angin";
        if (s.Contains("plts") || s.Contains("surya") || s.Contains("silikon")) return "plts_silikon";
        return "";
    }

    /// <summary>
    /// Mengembalikan roster pembangkit yang tepat untuk Pulau 2–5 (stageIdx 1..4).
    /// Harga meningkat +45% dari pembangkit terakhir pulau sebelumnya, dan +20% antar pembangkit di pulau yang sama.
    /// (Pulau 1 terakhir = 420 -> Pulau 2 mulai 610, Pulau 3 mulai 1525, Pulau 4 mulai 4580, Pulau 5 mulai 13775).
    /// - Pulau 2 (stageIdx 1): 4 pembangkit (25% tiap unit): 2 dasar (PLTS, PLTB — tanpa PLTMH!) -> lalu Tandem Perovskite & PLTP Konvensional (wajib buka Skill Tree)
    /// - Pulau 3 (stageIdx 2): 5 pembangkit (20% tiap unit): 3 dasar (PLTS, PLTB, PLTMH) -> lalu Tandem Perovskite & AWE
    /// - Pulau 4 (stageIdx 3): 5 pembangkit (20% tiap unit): 2 dasar (PLTB, PLTMH) -> lalu Gelombang Laut, Osmotik, & OTEC
    /// - Pulau 5 (stageIdx 4): 5 pembangkit (20% tiap unit): 2 dasar (PLTB, PLTMH) -> lalu SBSP, Fusi Nuklir / SMR, & EGS
    /// </summary>
    public static IslandPlantSpec[] GetSpecsForStage(int stageIdx, out int basicPrerequisiteCount)
    {
        switch (stageIdx)
        {
            case 1: // Level 2 — Pulau 2: Bukit Angin (4 pembangkit, tanpa PLTMH!)
                basicPrerequisiteCount = 2;
                return new[]
                {
                    new IslandPlantSpec
                    {
                        plantKey = "plts_silikon",
                        displayTitle = "PLTS Silikon",
                        techNodeId = "",
                        energyType = EnergyType.Solar,
                        cost = 1200, incomeBonus = 240, cleanEnergyBonus = 25f,
                        educationFact = "PLTS Silikon mengubah cahaya matahari menjadi listrik bersih untuk pasokan awal Pulau 2.",
                        nextObjectiveHint = "Langkah 2: Bangun & rakit PLTB Turbin Angin di Pulau 2!"
                    },
                    new IslandPlantSpec
                    {
                        plantKey = "pltb_angin",
                        displayTitle = "PLTB Turbin Angin",
                        techNodeId = "",
                        energyType = EnergyType.Wind,
                        cost = 2400, incomeBonus = 420, cleanEnergyBonus = 25f,
                        educationFact = "PLTB memanfaatkan hembusan angin perbukitan Bukit Angin untuk memutar bilah dan generator listrik.",
                        nextObjectiveHint = "Pembangkit dasar Pulau 2 selesai! Buka Panel Tandem Perovskite & PLTP Konvensional di Skill Tree [T], lalu rakit keduanya!"
                    },
                    new IslandPlantSpec
                    {
                        plantKey = "perovskite_tandem",
                        displayTitle = "Panel Tandem Perovskite",
                        techNodeId = "perovskite_tandem",
                        energyType = EnergyType.Solar,
                        cost = 4800, incomeBonus = 780, cleanEnergyBonus = 25f,
                        educationFact = "Panel Tandem Perovskite menggabungkan lapisan perovskite & silikon untuk menangkap spektrum cahaya lebih luas dengan efisiensi >30%.",
                        nextObjectiveHint = "Lanjutkan merakit pembangkit lanjutan Pulau 2 yang tersisa hingga 100%!"
                    },
                    new IslandPlantSpec
                    {
                        plantKey = "pltp_konvensional",
                        displayTitle = "PLTP Konvensional",
                        techNodeId = "pltp_konvensional",
                        energyType = EnergyType.Geothermal,
                        cost = 8500, incomeBonus = 1350, cleanEnergyBonus = 25f,
                        educationFact = "PLTP Konvensional memanfaatkan uap panas bumi bawah tanah sebagai listrik baseload 24 jam tanpa terpengaruh cuaca.",
                        nextObjectiveHint = "Lanjutkan merakit pembangkit lanjutan Pulau 2 yang tersisa hingga 100%!"
                    }
                };

            case 2: // Level 3 — Pulau 3: Sungai Hulu (5 pembangkit)
                basicPrerequisiteCount = 3;
                return new[]
                {
                    new IslandPlantSpec
                    {
                        plantKey = "plts_silikon",
                        displayTitle = "PLTS Silikon",
                        techNodeId = "",
                        energyType = EnergyType.Solar,
                        cost = 18000, incomeBonus = 2200, cleanEnergyBonus = 20f,
                        educationFact = "PLTS Silikon menjadi pondasi awal listrik surya di lembah Sungai Hulu.",
                        nextObjectiveHint = "Langkah 2: Bangun & rakit PLTB Turbin Angin di Pulau 3!"
                    },
                    new IslandPlantSpec
                    {
                        plantKey = "pltb_angin",
                        displayTitle = "PLTB Turbin Angin",
                        techNodeId = "",
                        energyType = EnergyType.Wind,
                        cost = 32000, incomeBonus = 3600, cleanEnergyBonus = 20f,
                        educationFact = "PLTB menangkap angin lembah untuk mendukung jaringan listrik lokal.",
                        nextObjectiveHint = "Langkah 3: Bangun & rakit PLTMH Mikrohidro di Pulau 3!"
                    },
                    new IslandPlantSpec
                    {
                        plantKey = "pltmh_mikrohidro",
                        displayTitle = "PLTMH Mikrohidro",
                        techNodeId = "",
                        energyType = EnergyType.Hydro,
                        cost = 55000, incomeBonus = 5800, cleanEnergyBonus = 20f,
                        educationFact = "Debit sungai hulu yang deras membuat PLTMH bekerja optimal sepanjang hari.",
                        nextObjectiveHint = "Pembangkit dasar Pulau 3 selesai! Buka Panel Tandem Perovskite & AWE di Skill Tree [T], lalu rakit keduanya!"
                    },
                    new IslandPlantSpec
                    {
                        plantKey = "perovskite_tandem",
                        displayTitle = "Panel Tandem Perovskite",
                        techNodeId = "perovskite_tandem",
                        energyType = EnergyType.Solar,
                        cost = 90000, incomeBonus = 9200, cleanEnergyBonus = 20f,
                        educationFact = "Panel Tandem Perovskite tetap produktif meski kondisi lembah sering berawan.",
                        nextObjectiveHint = "Lanjutkan merakit pembangkit lanjutan Pulau 3 yang tersisa hingga 100%!"
                    },
                    new IslandPlantSpec
                    {
                        plantKey = "awe_skykite",
                        displayTitle = "AWE (Airborne Wind Energy)",
                        techNodeId = "awe_skykite",
                        energyType = EnergyType.Airborne,
                        cost = 145000, incomeBonus = 14500, cleanEnergyBonus = 20f,
                        educationFact = "AWE menerbangkan sayap layang-layang bertambat untuk memanen angin kencang di ketinggian tinggi dengan material jauh lebih hemat.",
                        nextObjectiveHint = "Lanjutkan merakit pembangkit lanjutan Pulau 3 yang tersisa hingga 100%!"
                    }
                };

            case 3: // Level 4 — Pulau 4: Pesisir (5 pembangkit)
                basicPrerequisiteCount = 2;
                return new[]
                {
                    new IslandPlantSpec
                    {
                        plantKey = "pltb_angin",
                        displayTitle = "PLTB Turbin Angin",
                        techNodeId = "",
                        energyType = EnergyType.Wind,
                        cost = 260000, incomeBonus = 22000, cleanEnergyBonus = 20f,
                        educationFact = "Angin laut pesisir bertiup konsisten dan cocok untuk pembangkit awal PLTB.",
                        nextObjectiveHint = "Langkah 2: Bangun & rakit PLTMH Mikrohidro di Pulau 4!"
                    },
                    new IslandPlantSpec
                    {
                        plantKey = "pltmh_mikrohidro",
                        displayTitle = "PLTMH Mikrohidro",
                        techNodeId = "",
                        energyType = EnergyType.Hydro,
                        cost = 420000, incomeBonus = 34000, cleanEnergyBonus = 20f,
                        educationFact = "Aliran muara ke pantai menstabilkan daya dasar sebelum infrastruktur laut dipasang.",
                        nextObjectiveHint = "Pembangkit dasar Pulau 4 selesai! Buka Gelombang Laut, Osmotik, & OTEC di Skill Tree [T], lalu rakit ketiganya!"
                    },
                    new IslandPlantSpec
                    {
                        plantKey = "gelombang_laut",
                        displayTitle = "PLT Gelombang Laut",
                        techNodeId = "gelombang_laut",
                        energyType = EnergyType.Wave,
                        cost = 650000, incomeBonus = 52000, cleanEnergyBonus = 20f,
                        educationFact = "Pelampung penyerap ombak mengubah gerak naik-turun gelombang laut menjadi energi listrik terbarukan.",
                        nextObjectiveHint = "Lanjutkan merakit pembangkit kelautan Pulau 4 yang tersisa hingga 100%!"
                    },
                    new IslandPlantSpec
                    {
                        plantKey = "osmotik",
                        displayTitle = "Pembangkit Osmotik",
                        techNodeId = "osmotik",
                        energyType = EnergyType.Osmotic,
                        cost = 950000, incomeBonus = 76000, cleanEnergyBonus = 20f,
                        educationFact = "Energi Osmotik (Blue Energy) memanfaatkan perbedaan kadar garam air sungai tawar dan air laut melalui membran khusus.",
                        nextObjectiveHint = "Lanjutkan merakit pembangkit kelautan Pulau 4 yang tersisa hingga 100%!"
                    },
                    new IslandPlantSpec
                    {
                        plantKey = "otec",
                        displayTitle = "OTEC (Energi Panas Laut)",
                        techNodeId = "otec",
                        energyType = EnergyType.Ocean,
                        cost = 1350000, incomeBonus = 110000, cleanEnergyBonus = 20f,
                        educationFact = "OTEC memanfaatkan perbedaan suhu air permukaan laut tropis yang hangat dan air laut dalam yang dingin untuk listrik baseload 24 jam.",
                        nextObjectiveHint = "Lanjutkan merakit pembangkit kelautan Pulau 4 yang tersisa hingga 100%!"
                    }
                };

            default: // Level 5 — Pulau 5: Kawah Vulkanik (5 pembangkit skala jutaan!)
                basicPrerequisiteCount = 2;
                return new[]
                {
                    new IslandPlantSpec
                    {
                        plantKey = "pltb_angin",
                        displayTitle = "PLTB Turbin Angin",
                        techNodeId = "",
                        energyType = EnergyType.Wind,
                        cost = 2000000, incomeBonus = 160000, cleanEnergyBonus = 20f,
                        educationFact = "PLTB memasok energi awal di punggungan Kawah Vulkanik sebelum fasilitas masa depan dibangun.",
                        nextObjectiveHint = "Langkah 2: Bangun & rakit PLTMH Mikrohidro di Pulau 5!"
                    },
                    new IslandPlantSpec
                    {
                        plantKey = "pltmh_mikrohidro",
                        displayTitle = "PLTMH Mikrohidro",
                        techNodeId = "",
                        energyType = EnergyType.Hydro,
                        cost = 2800000, incomeBonus = 230000, cleanEnergyBonus = 20f,
                        educationFact = "PLTMH menyediakan daya pendukung yang andal untuk laboratorium energi masa depan.",
                        nextObjectiveHint = "Pembangkit dasar Pulau 5 selesai! Buka SBSP, Fusi Nuklir / SMR, & EGS di Skill Tree [T], lalu rakit ketiganya!"
                    },
                    new IslandPlantSpec
                    {
                        plantKey = "sbsp",
                        displayTitle = "SBSP (Space-Based Solar Power)",
                        techNodeId = "sbsp_orbital",
                        energyType = EnergyType.Future,
                        cost = 3800000, incomeBonus = 320000, cleanEnergyBonus = 20f,
                        educationFact = "SBSP memanen sinar matahari di orbit luar angkasa tanpa gangguan awan maupun malam, lalu memancarkannya ke antena rectenna Bumi.",
                        nextObjectiveHint = "Lanjutkan merakit pembangkit masa depan Pulau 5 yang tersisa hingga 100%!"
                    },
                    new IslandPlantSpec
                    {
                        plantKey = "fusi_smr",
                        displayTitle = "Fusi Nuklir / SMR",
                        techNodeId = "fusi_smr",
                        energyType = EnergyType.Future,
                        cost = 5200000, incomeBonus = 450000, cleanEnergyBonus = 20f,
                        educationFact = "Reaktor Fusi / SMR menghasilkan daya sangat besar dengan emisi karbon mendekati nol dalam tapak yang kompak.",
                        nextObjectiveHint = "Lanjutkan merakit pembangkit masa depan Pulau 5 yang tersisa hingga 100%!"
                    },
                    new IslandPlantSpec
                    {
                        plantKey = "egs_geothermal",
                        displayTitle = "EGS (Enhanced Geothermal)",
                        techNodeId = "egs_geothermal",
                        energyType = EnergyType.Geothermal,
                        cost = 7000000, incomeBonus = 620000, cleanEnergyBonus = 20f,
                        educationFact = "EGS menciptakan rekahan buatan pada batuan panas dalam untuk memanen energi panas bumi di lokasi tanpa reservoir uap alami.",
                        nextObjectiveHint = "Lanjutkan merakit pembangkit masa depan Pulau 5 yang tersisa hingga 100%!"
                    }
                };
        }
    }

    /// <summary>
    /// Mengembalikan salinan GeneratorRecipe yang pasti memiliki langkah perakitan untuk kunci pembangkit tertentu.
    /// </summary>
    public static GeneratorRecipe CreateRecipeInstance(string plantKey, IslandPlantSpec spec)
    {
        if (cachedRecipes.TryGetValue(plantKey, out GeneratorRecipe cached) && cached != null && cached.steps != null && cached.steps.Count > 0)
        {
            GeneratorRecipe copy = Object.Instantiate(cached);
            copy.displayName = spec.displayTitle;
            copy.energyType = spec.energyType;
            copy.coinCost = spec.cost;
            copy.baseOutput = spec.incomeBonus;
            copy.cleanEnergyPercent = spec.cleanEnergyBonus;
            return copy;
        }

        GeneratorRecipe fallback;
        switch (plantKey)
        {
            case "plts_silikon": fallback = CommercialRecipesFactory.CreatePltsSilikonRecipe(); break;
            case "pltb_angin": fallback = CommercialRecipesFactory.CreatePltbAnginRecipe(); break;
            case "pltmh_mikrohidro": fallback = CommercialRecipesFactory.CreatePltmhMikrohidroRecipe(); break;
            case "pltp_konvensional": fallback = CommercialRecipesFactory.CreatePltpKonvensionalRecipe(); break;
            case "otec": fallback = EndgameResearchSite.CreateOtecRecipe(); break;
            case "sbsp": fallback = EndgameResearchSite.CreateSbspRecipe(); break;
            case "fusi_smr": fallback = EndgameResearchSite.CreateFusiRecipe(); break;
            default: fallback = CreateGenericMultiStepRecipe(plantKey, spec); break;
        }

        if (fallback != null)
        {
            fallback.displayName = spec.displayTitle;
            fallback.energyType = spec.energyType;
            fallback.coinCost = spec.cost;
            fallback.baseOutput = spec.incomeBonus;
            fallback.cleanEnergyPercent = spec.cleanEnergyBonus;
        }
        return fallback;
    }

    static GeneratorRecipe CreateGenericMultiStepRecipe(string plantKey, IslandPlantSpec spec)
    {
        GeneratorRecipe r = ScriptableObject.CreateInstance<GeneratorRecipe>();
        r.name = "Recipe_" + plantKey;
        r.recipeId = plantKey;
        r.displayName = spec.displayTitle;
        r.energyType = spec.energyType;
        r.coinCost = spec.cost;
        r.baseOutput = spec.incomeBonus;
        r.cleanEnergyPercent = spec.cleanEnergyBonus;
        r.assemblyXP = 160;
        r.steps = new List<AssemblyStepData>
        {
            new AssemblyStepData
            {
                stepIndex = 0, componentId = "pondasi", componentName = "Pondasi Tapak",
                instruction = $"Pasang pondasi utama untuk {spec.displayTitle}.",
                educationText = "Pondasi kokoh menjaga kestabilan struktur pembangkit.",
                localOffset = new Vector3(0f, 0.05f, 0f)
            },
            new AssemblyStepData
            {
                stepIndex = 1, componentId = plantKey.Contains("perovskite") ? "panel_perovskite" : "rangka",
                componentName = plantKey.Contains("perovskite") ? "Modul Tandem Perovskite" : "Struktur & Unit Utama",
                instruction = $"Pasang modul inti {spec.displayTitle}.",
                educationText = spec.educationFact,
                miniPuzzle = MiniPuzzleType.TiltAngle,
                localOffset = new Vector3(0f, 0.55f, 0f)
            },
            new AssemblyStepData
            {
                stepIndex = 2, componentId = "kabel", componentName = "Kabel & Gardu Koneksi",
                instruction = "Hubungkan kabel daya ke jaringan pulau.",
                educationText = "Sinkronisasi fasa memastikan suplai listrik stabil.",
                miniPuzzle = MiniPuzzleType.WireColor,
                localOffset = new Vector3(1.1f, 0.08f, -0.35f)
            },
            new AssemblyStepData
            {
                stepIndex = 3, componentId = "saklar_uji", componentName = "Saklar Uji Nyala",
                instruction = "Pasang saklar lalu tekan [E] untuk Uji Nyala.",
                educationText = "Uji nyala memvalidasi pembangkit sebelum menyuplai daya.",
                localOffset = new Vector3(0f, 0.08f, -1.4f)
            }
        };
        return r;
    }

    /// <summary>
    /// Membangun GameObject model 3D pembangkit yang siap diletakkan di worldPos (sudah menapak tanah).
    /// Jika staticCompletedVisual = true, tidak menambahkan PowerPlantController aktif (untuk visual pulau sebelumnya yang sudah tamat).
    /// </summary>
    public static GameObject CreatePlantObject(
        string plantKey,
        string displayTitle,
        EnergyType energyType,
        int incomeBonus,
        Vector3 worldPos,
        Transform parent,
        GameObject island1SolarTemplate,
        GameObject island1WindTemplate,
        GameObject island1HydroTemplate,
        bool completedFromPreviousIsland,
        int islandStageIndex,
        float yawDegrees = 0f)
    {
        GameObject root = new GameObject($"Plant_{plantKey}_{(completedFromPreviousIsland ? "Done" : "Active")}");
        if (parent != null) root.transform.SetParent(parent, false);
        root.transform.position = worldPos;
        root.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);

        GameObject visuals = new GameObject("Visuals");
        visuals.transform.SetParent(root.transform, false);

        GameObject clonedModel = null;
        if (plantKey == "plts_silikon" && island1SolarTemplate != null)
            clonedModel = CloneSceneTemplate(island1SolarTemplate, visuals.transform);
        else if (plantKey == "pltb_angin" && island1WindTemplate != null)
            clonedModel = CloneSceneTemplate(island1WindTemplate, visuals.transform);
        else if (plantKey == "pltmh_mikrohidro" && island1HydroTemplate != null)
            clonedModel = CloneSceneTemplate(island1HydroTemplate, visuals.transform);
        else if (cachedAssetPrefabs.TryGetValue(plantKey, out GameObject prefab) && prefab != null)
            clonedModel = InstantiateAssetPrefab(prefab, visuals.transform);

        if (clonedModel != null)
        {
            // EGS memakai GeothermalPlant.fbx + cincin injeksi cyan bercahaya agar mudah dibedakan dari PLTP Konvensional
            if (plantKey == "egs_geothermal")
                AddEgsAccent(visuals.transform);
            GroundToLocalZero(visuals.transform);
        }
        else
        {
            BuildProceduralPlantModel(visuals.transform, plantKey);
            GroundToLocalZero(visuals.transform);
        }

        // Semua pembangkit (termasuk di pulau sebelumnya yang sudah selesai) memiliki PowerPlantController
        // agar bencana alam bisa menimpa pulau manapun & lampu pulau ikut meredup saat rusak!
        PowerPlantController ctrl = root.AddComponent<PowerPlantController>();
        ctrl.plantDisplayName = displayTitle;
        ctrl.energyType = energyType;
        ctrl.incomeContribution = incomeBonus;
        ctrl.canBeDamaged = true;
        ctrl.isCoalPlant = false;
        ctrl.islandStageIndex = islandStageIndex;
        ctrl.isCompletedPreviousIslandPlant = completedFromPreviousIsland;

        root.SetActive(completedFromPreviousIsland);
        return root;
    }

    static GameObject CloneSceneTemplate(GameObject template, Transform parent)
    {
        bool wasActive = template.activeSelf;
        GameObject clone = Object.Instantiate(template, parent, false);
        clone.name = template.name + "_Model";
        clone.transform.localPosition = Vector3.zero;
        clone.transform.localRotation = template.transform.localRotation;
        foreach (PowerPlantController ppc in clone.GetComponentsInChildren<PowerPlantController>(true))
            Object.Destroy(ppc);
        foreach (Collider c in clone.GetComponentsInChildren<Collider>(true))
            c.enabled = false;
        // Hapus label billboard lama bila template memilikinya agar tidak dobel
        foreach (BillboardText bt in clone.GetComponentsInChildren<BillboardText>(true))
            Object.Destroy(bt.gameObject);
        clone.SetActive(true);
        if (!wasActive) template.SetActive(false);
        return clone;
    }

    static GameObject InstantiateAssetPrefab(GameObject prefab, Transform parent)
    {
        // Pertahankan rotasi asli prefab FBX (Blender Z-up -> Unity Y-up memakai localRotation -90 X)
        GameObject instance = Object.Instantiate(prefab, parent, false);
        instance.name = prefab.name + "_Model";
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = prefab.transform.localRotation;
        foreach (Collider c in instance.GetComponentsInChildren<Collider>(true))
            c.enabled = false;
        instance.SetActive(true);
        return instance;
    }

    static void AddEgsAccent(Transform visuals)
    {
        Material cyanGlow = AssemblyVisualBuilder.CreateLitMaterial(
            new Color(0.18f, 0.85f, 0.96f), 0.35f, 0.75f, new Color(0.10f, 0.65f, 0.85f) * 1.1f);
        AddPart(PrimitiveType.Cylinder, "EgsInjectionRing", visuals, new Vector3(0f, 0.25f, 0f), new Vector3(4.2f, 0.14f, 4.2f), Vector3.zero, cyanGlow);
        AddPart(PrimitiveType.Cylinder, "EgsWellPipeA", visuals, new Vector3(-1.5f, 1.4f, 0f), new Vector3(0.28f, 1.4f, 0.28f), Vector3.zero, cyanGlow);
        AddPart(PrimitiveType.Cylinder, "EgsWellPipeB", visuals, new Vector3(1.5f, 1.4f, 0f), new Vector3(0.28f, 1.4f, 0.28f), Vector3.zero, cyanGlow);
    }

    static void BuildProceduralPlantModel(Transform visuals, string plantKey)
    {
        switch (plantKey)
        {
            case "perovskite_tandem":
            {
                Material steel = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.76f, 0.80f, 0.86f), 0.7f, 0.65f);
                Material cell = AssemblyVisualBuilder.CreateLitMaterial(
                    new Color(0.18f, 0.12f, 0.48f), 0.8f, 0.9f, new Color(0.25f, 0.18f, 0.72f) * 0.6f);
                Material gold = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.95f, 0.72f, 0.18f), 0.5f, 0.7f);
                AddPart(PrimitiveType.Cube, "Base", visuals, new Vector3(0f, 0.14f, 0f), new Vector3(3.6f, 0.28f, 2.4f), Vector3.zero, steel);
                AddPart(PrimitiveType.Cylinder, "PostL", visuals, new Vector3(-1.1f, 0.9f, 0f), new Vector3(0.18f, 0.85f, 0.18f), Vector3.zero, steel);
                AddPart(PrimitiveType.Cylinder, "PostR", visuals, new Vector3(1.1f, 0.9f, 0f), new Vector3(0.18f, 0.85f, 0.18f), Vector3.zero, steel);
                AddPart(PrimitiveType.Cube, "TandemFrame", visuals, new Vector3(0f, 1.75f, 0f), new Vector3(3.4f, 0.12f, 2.0f), new Vector3(26f, 0f, 0f), gold);
                AddPart(PrimitiveType.Cube, "TandemCells", visuals, new Vector3(0f, 1.81f, 0f), new Vector3(3.15f, 0.06f, 1.82f), new Vector3(26f, 0f, 0f), cell);
                break;
            }

            case "awe_skykite":
            {
                Material baseMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.24f, 0.28f, 0.34f), 0.5f, 0.4f);
                Material drumMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.92f, 0.62f, 0.14f), 0.4f, 0.6f);
                Material wingMat = AssemblyVisualBuilder.CreateLitMaterial(
                    new Color(0.18f, 0.84f, 0.74f), 0.2f, 0.7f, new Color(0.06f, 0.38f, 0.34f));

                AddPart(PrimitiveType.Cube, "WinchBase", visuals, new Vector3(0f, 0.3f, 0f), new Vector3(2.2f, 0.6f, 1.8f), Vector3.zero, baseMat);
                AddPart(PrimitiveType.Cylinder, "WinchDrum", visuals, new Vector3(0f, 0.78f, 0f), new Vector3(0.75f, 0.65f, 0.75f), new Vector3(0f, 0f, 90f), drumMat);
                AddPart(PrimitiveType.Cylinder, "TetherLine", visuals, new Vector3(0f, 3.1f, 0.35f), new Vector3(0.07f, 2.4f, 0.07f), new Vector3(12f, 0f, 0f), baseMat);

                GameObject kitePivot = new GameObject("KitePivot");
                kitePivot.transform.SetParent(visuals, false);
                kitePivot.transform.localPosition = new Vector3(0f, 5.4f, 0.85f);
                AddPart(PrimitiveType.Cube, "MainWing", kitePivot.transform, Vector3.zero, new Vector3(3.6f, 0.14f, 1.15f), new Vector3(-18f, 0f, 0f), wingMat);
                AddPart(PrimitiveType.Cube, "TailFin", kitePivot.transform, new Vector3(0f, 0.25f, -0.72f), new Vector3(1.15f, 0.10f, 0.45f), new Vector3(-12f, 0f, 0f), drumMat);
                Rotate rot = kitePivot.AddComponent<Rotate>();
                rot.rotationAxis = Vector3.up;
                rot.rotationSpeed = 28f;
                break;
            }

            case "gelombang_laut":
            {
                Material concrete = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.42f, 0.46f, 0.50f), 0.2f, 0.3f);
                Material buoy = AssemblyVisualBuilder.CreateLitMaterial(
                    new Color(0.96f, 0.46f, 0.12f), 0.3f, 0.65f, new Color(0.32f, 0.12f, 0.02f));
                Material water = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.10f, 0.54f, 0.82f), 0.2f, 0.85f);
                AddPart(PrimitiveType.Cylinder, "Basin", visuals, new Vector3(0f, 0.18f, 0f), new Vector3(3.8f, 0.18f, 3.8f), Vector3.zero, water);
                AddPart(PrimitiveType.Cylinder, "Pylon", visuals, new Vector3(0f, 1.25f, 0f), new Vector3(0.45f, 1.25f, 0.45f), Vector3.zero, concrete);
                AddPart(PrimitiveType.Cylinder, "WaveFloat", visuals, new Vector3(0f, 1.15f, 0f), new Vector3(1.9f, 0.45f, 1.9f), Vector3.zero, buoy);
                AddPart(PrimitiveType.Sphere, "Beacon", visuals, new Vector3(0f, 2.65f, 0f), new Vector3(0.42f, 0.42f, 0.42f), Vector3.zero, buoy);
                break;
            }

            case "osmotik":
            {
                Material concrete = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.55f, 0.58f, 0.62f), 0.1f, 0.2f);
                Material freshTank = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.24f, 0.76f, 0.94f), 0.25f, 0.7f);
                Material seaTank = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.08f, 0.34f, 0.72f), 0.25f, 0.7f);
                Material membrane = AssemblyVisualBuilder.CreateLitMaterial(
                    new Color(0.20f, 0.88f, 0.56f), 0.4f, 0.75f, new Color(0.06f, 0.35f, 0.20f));

                AddPart(PrimitiveType.Cube, "Foundation", visuals, new Vector3(0f, 0.15f, 0f), new Vector3(3.8f, 0.3f, 2.2f), Vector3.zero, concrete);
                AddPart(PrimitiveType.Cylinder, "FreshWaterTank", visuals, new Vector3(-1.2f, 1.15f, 0f), new Vector3(1.1f, 0.95f, 1.1f), Vector3.zero, freshTank);
                AddPart(PrimitiveType.Cylinder, "SeaWaterTank", visuals, new Vector3(1.2f, 1.15f, 0f), new Vector3(1.1f, 0.95f, 1.1f), Vector3.zero, seaTank);
                AddPart(PrimitiveType.Cylinder, "MembranePRO", visuals, new Vector3(0f, 1.05f, 0f), new Vector3(0.65f, 0.95f, 0.65f), new Vector3(0f, 0f, 90f), membrane);
                AddPart(PrimitiveType.Cube, "HydroTurbineBox", visuals, new Vector3(0f, 0.65f, -0.75f), new Vector3(0.8f, 0.7f, 0.6f), Vector3.zero, concrete);
                break;
            }

            case "otec":
            {
                Material platMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.12f, 0.42f, 0.52f), 0.35f, 0.55f);
                Material coldMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.08f, 0.24f, 0.48f), 0.4f, 0.6f);
                Material warmMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.94f, 0.52f, 0.16f), 0.35f, 0.6f, new Color(0.28f, 0.14f, 0.03f));
                Material evapMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.76f, 0.84f, 0.88f), 0.65f, 0.65f);
                Material turbMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.18f, 0.86f, 0.70f), 0.4f, 0.75f, new Color(0.06f, 0.35f, 0.28f));

                AddPart(PrimitiveType.Cylinder, "Platform", visuals, new Vector3(0f, 0.16f, 0f), new Vector3(4.2f, 0.16f, 4.2f), Vector3.zero, platMat);
                AddPart(PrimitiveType.Cylinder, "PipaDingin", visuals, new Vector3(-0.35f, 1.75f, 0.1f), new Vector3(0.32f, 1.65f, 0.32f), Vector3.zero, coldMat);
                AddPart(PrimitiveType.Cylinder, "IntakeHangat", visuals, new Vector3(0f, 0.42f, 0f), new Vector3(2.4f, 0.08f, 2.4f), Vector3.zero, warmMat);
                AddPart(PrimitiveType.Cube, "Evaporator", visuals, new Vector3(1.1f, 0.78f, 0f), new Vector3(1.15f, 0.78f, 0.86f), Vector3.zero, evapMat);
                AddPart(PrimitiveType.Sphere, "Turbin", visuals, new Vector3(0.15f, 1.02f, -0.15f), new Vector3(0.82f, 0.82f, 0.82f), Vector3.zero, turbMat);
                break;
            }

            case "sbsp":
            {
                Material mastMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.82f, 0.86f, 0.92f), 0.7f, 0.65f);
                Material dishMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.18f, 0.38f, 0.82f), 0.55f, 0.8f, new Color(0.06f, 0.18f, 0.45f));
                Material orbMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.98f, 0.82f, 0.26f), 0.4f, 0.85f, new Color(0.85f, 0.65f, 0.14f) * 1.1f);
                Material gridMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.55f, 0.80f, 0.96f), 0.6f, 0.8f);

                AddPart(PrimitiveType.Cube, "Landasan", visuals, new Vector3(0f, 0.14f, 0f), new Vector3(3.4f, 0.28f, 3.4f), Vector3.zero, mastMat);
                AddPart(PrimitiveType.Cylinder, "Tiang", visuals, new Vector3(0f, 1.45f, 0f), new Vector3(0.28f, 1.35f, 0.28f), Vector3.zero, mastMat);
                AddPart(PrimitiveType.Cylinder, "Rectenna", visuals, new Vector3(0f, 2.75f, 0f), new Vector3(3.3f, 0.08f, 3.3f), Vector3.zero, dishMat);
                AddPart(PrimitiveType.Sphere, "NodeOrbital", visuals, new Vector3(0f, 3.45f, 0f), new Vector3(0.52f, 0.52f, 0.52f), Vector3.zero, orbMat);
                AddPart(PrimitiveType.Cube, "KisiA", visuals, new Vector3(-0.85f, 2.84f, 0f), new Vector3(0.62f, 0.05f, 1.95f), Vector3.zero, gridMat);
                AddPart(PrimitiveType.Cube, "KisiB", visuals, new Vector3(0.85f, 2.84f, 0f), new Vector3(0.62f, 0.05f, 1.95f), Vector3.zero, gridMat);
                break;
            }

            case "fusi_smr":
            {
                Material baseMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.28f, 0.30f, 0.35f), 0.55f, 0.5f);
                Material coreMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(1.0f, 0.72f, 0.20f), 0.3f, 0.9f, new Color(0.95f, 0.55f, 0.12f) * 1.4f);
                Material ringMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.62f, 0.74f, 0.82f), 0.75f, 0.7f);
                Material wallMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.45f, 0.52f, 0.60f), 0.6f, 0.55f);

                AddPart(PrimitiveType.Cube, "Landasan", visuals, new Vector3(0f, 0.16f, 0f), new Vector3(3.5f, 0.32f, 3.5f), Vector3.zero, baseMat);
                AddPart(PrimitiveType.Cylinder, "Kontainmen", visuals, new Vector3(0f, 0.95f, 0f), new Vector3(1.1f, 0.78f, 1.1f), Vector3.zero, wallMat);
                AddPart(PrimitiveType.Sphere, "IntiPlasma", visuals, new Vector3(0f, 1.35f, 0f), new Vector3(0.82f, 0.82f, 0.82f), Vector3.zero, coreMat);
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI * 2f / 8f;
                    Vector3 pos = new Vector3(Mathf.Cos(angle) * 1.25f, 1.28f, Mathf.Sin(angle) * 1.25f);
                    AddPart(PrimitiveType.Cube, "Cincin" + i, visuals, pos, new Vector3(0.42f, 0.34f, 0.42f), Vector3.zero, ringMat);
                }
                break;
            }

            default: // Fallback PLTP / Geothermal / lainnya
            {
                Material concrete = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.46f, 0.44f, 0.42f), 0.25f, 0.35f);
                Material accent = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.86f, 0.42f, 0.16f), 0.45f, 0.55f, new Color(0.28f, 0.10f, 0.02f));
                AddPart(PrimitiveType.Cube, "TurbineHall", visuals, new Vector3(0f, 0.9f, 0f), new Vector3(3.2f, 1.8f, 2.4f), Vector3.zero, concrete);
                AddPart(PrimitiveType.Cylinder, "CoolingTower", visuals, new Vector3(-1.1f, 1.9f, -0.8f), new Vector3(1.4f, 1.9f, 1.4f), Vector3.zero, accent);
                break;
            }
        }
    }

    static void AddPart(
        PrimitiveType type, string name, Transform parent,
        Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = localScale;
        Collider c = go.GetComponent<Collider>();
        if (c != null) Object.Destroy(c);
        Renderer r = go.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
    }

    static void GroundToLocalZero(Transform visuals)
    {
        Renderer[] renderers = visuals.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0) return;

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);

        float deltaY = visuals.position.y - b.min.y;
        visuals.position += Vector3.up * deltaY;
    }
}
