using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class TycoonBuyPad : MonoBehaviour
{
    [Header("Detail Bangunan")]
    public string buildTitle = "Panel Surya #1";
    public EnergyType energyType = EnergyType.Solar; // Solar / Wind / Hydro / General
    public int cost = 100;
    public int incomeBonus = 20;           // Tambahan EcoCoin per tick ke Collector
    public float cleanEnergyBonus = 20f;   // Persentase energi bersih yang bertambah (total 5 pad = 100%)

    [Header("Pesan Edukasi & Misi Berikutnya")]
    [TextArea(2, 3)]
    public string educationFact = "Panel Surya mengubah cahaya matahari menjadi listrik bersih tanpa emisi karbon.";
    public string nextObjectiveHint = "Kumpulkan EcoCoin di Collector lalu bangun Turbin Angin di bukit!";

    [Header("Objek yang Diaktifkan / Dimatikan")]
    public GameObject objectToUnlock;             // Bangunan pembangkit buatan sendiri (awal: nonaktif)
    public GameObject[] nextPadsToReveal;         // Pad berikutnya yang muncul setelah pad ini dibeli
    public Light[] villageLightsToTurnOn;         // Lampu rumah/jalan yang menyala
    public ParticleSystem[] smokeToDisable;       // Asap PLTU yang dimatikan (untuk pad tahap akhir)

    [Header("Visual & Audio Pad")]
    public Renderer padRenderer;
    public TMP_Text padLabel;                     // TextMeshPro 3D melayang di atas pad
    public Color affordableColor = new Color(0.18f, 0.85f, 0.42f);
    public Color lockedColor = new Color(0.9f, 0.3f, 0.25f);
    public AudioClip purchaseClip;
    public AudioClip denyClip;

    private bool isPurchased = false;
    private bool isSubscribed = false;
    private float lastDenyTime = -2f;
    private MaterialPropertyBlock propBlock;

    void Awake()
    {
        propBlock = new MaterialPropertyBlock();
    }

    void OnEnable()
    {
        SubscribeToManager();
        UpdatePadVisual();
    }

    void Start()
    {
        SubscribeToManager();

        if (!isPurchased && objectToUnlock != null)
            objectToUnlock.SetActive(false);

        UpdatePadVisual();
    }

    void OnDisable()
    {
        if (isSubscribed && TycoonManager.Instance != null)
        {
            TycoonManager.Instance.OnStateChanged -= UpdatePadVisual;
        }
        isSubscribed = false;
    }

    void SubscribeToManager()
    {
        if (isSubscribed || TycoonManager.Instance == null) return;
        TycoonManager.Instance.OnStateChanged += UpdatePadVisual;
        isSubscribed = true;
    }

    void UpdatePadVisual()
    {
        if (isPurchased || TycoonManager.Instance == null) return;
        bool canAfford = TycoonManager.Instance.ecoCoins >= cost;

        if (padRenderer != null)
        {
            padRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor("_Color", canAfford ? affordableColor : lockedColor);
            padRenderer.SetPropertyBlock(propBlock);
        }

        if (padLabel != null)
        {
            string statusHex = canAfford ? "#80FFAA" : "#FF9999";
            padLabel.text =
                $"<b>{buildTitle}</b>\n" +
                $"<color={statusHex}>{cost} EcoCoin</color>\n" +
                $"<size=65%>+{incomeBonus} Coin/2dtk • +{Mathf.RoundToInt(cleanEnergyBonus)}% Bersih</size>";
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isPurchased || !other.CompareTag("Player")) return;
        if (TycoonManager.Instance == null) return;

        if (TycoonManager.Instance.TrySpendCoins(cost))
        {
            CompletePurchase();
        }
        else if (Time.time - lastDenyTime > 1.2f)
        {
            lastDenyTime = Time.time;
            TycoonManager.Instance.PlaySfx(denyClip);
            if (TycoonManager.Instance.hudManager != null)
            {
                int kurang = cost - TycoonManager.Instance.ecoCoins;
                TycoonManager.Instance.hudManager.ShowEducationToast(
                    $"EcoCoin belum cukup! Kurang {kurang} EcoCoin. Injak Collector atau ambil Energy Orb.");
            }
        }
    }

    void CompletePurchase()
    {
        isPurchased = true;

        if (objectToUnlock != null)
            objectToUnlock.SetActive(true);

        if (nextPadsToReveal != null)
        {
            foreach (GameObject pad in nextPadsToReveal)
            {
                if (pad != null) pad.SetActive(true);
            }
        }

        if (villageLightsToTurnOn != null)
        {
            foreach (Light l in villageLightsToTurnOn)
            {
                if (l != null) l.enabled = true;
            }
        }

        if (smokeToDisable != null)
        {
            foreach (ParticleSystem ps in smokeToDisable)
            {
                if (ps != null) ps.Stop();
            }
        }

        TycoonManager.Instance.PlaySfx(purchaseClip);
        TycoonManager.Instance.RegisterBuildCompleted(energyType, incomeBonus, cleanEnergyBonus, nextObjectiveHint, educationFact);

        gameObject.SetActive(false);
    }
}
