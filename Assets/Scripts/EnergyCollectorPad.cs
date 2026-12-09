using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class EnergyCollectorPad : MonoBehaviour
{
    [Header("Pengaturan Collector (Gaya Roblox Tycoon)")]
    public float tickInterval = 2f;      // Setiap 2 detik menambah saldo di kotak collector
    public int maxStorage = 1000;
    public TMP_Text collectorLabel;      // TextMeshPro 3D melayang di atas pad collector
    public Renderer padRenderer;         // Opsional: ubah warna pad saat ada saldo siap diambil
    public Color readyColor = new Color(1f, 0.82f, 0.2f);
    public Color emptyColor = new Color(0.45f, 0.55f, 0.65f);
    public AudioClip collectClip;

    public int StoredCoins => storedCoins;

    private int baseMaxStorage = 1000;
    private int storedCoins = 0;
    private float timer = 0f;
    private bool playerInside = false;
    private MaterialPropertyBlock propBlock;

    void Awake()
    {
        baseMaxStorage = maxStorage;
        propBlock = new MaterialPropertyBlock();
    }

    void Start()
    {
        if (GameProgressManager.Instance != null)
            ApplyCapacityBonus(GameProgressManager.Instance.GetCollectorBonusCapacity());
        UpdateVisuals();
    }

    public void ApplyCapacityBonus(int bonus)
    {
        maxStorage = baseMaxStorage + Mathf.Max(0, bonus);
        UpdateVisuals();
    }

    public void RestoreStoredCoins(int amount)
    {
        storedCoins = Mathf.Clamp(amount, 0, maxStorage);
        UpdateVisuals();
    }

    void Update()
    {
        if (HomeScreenManager.IsAtHome || TycoonManager.Instance == null || TycoonManager.Instance.IsCompleted) return;
        int rate = TycoonManager.Instance.incomePerTick;
        if (rate <= 0) return;

        timer += Time.deltaTime;
        if (timer >= tickInterval)
        {
            timer -= tickInterval;
            storedCoins = Mathf.Min(storedCoins + rate, maxStorage);

            if (playerInside)
            {
                ClaimStoredCoins();
            }
            else
            {
                UpdateVisuals();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = true;
        ClaimStoredCoins();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = false;
    }

    void ClaimStoredCoins()
    {
        if (storedCoins <= 0 || TycoonManager.Instance == null) return;

        int claimed = storedCoins;
        storedCoins = 0;
        TycoonManager.Instance.AddCoins(claimed);
        TycoonManager.Instance.PlaySfx(collectClip);
        UpdateVisuals();
    }

    void UpdateVisuals()
    {
        if (padRenderer != null)
        {
            padRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor("_Color", storedCoins > 0 ? readyColor : emptyColor);
            padRenderer.SetPropertyBlock(propBlock);
        }

        if (collectorLabel == null) return;
        string hint = storedCoins > 0 ? "Injak untuk ambil!" : "Bangun pembangkit untuk mulai menghasilkan";
        collectorLabel.text = $"<b>COLLECTOR ENERGI</b>\n<color=#FFE066>{storedCoins} EcoCoin</color>\n<size=65%>{hint}</size>";
    }
}
