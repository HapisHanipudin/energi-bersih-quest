using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Titik pemasangan (socket) hologram untuk satu langkah resep perakitan.
/// Berubah Hijau jika pemain membawa komponen & urutan yang tepat, atau Merah jika salah.
/// Tidak pernah mengunci progres jika pemain mencoba komponen yang keliru.
/// </summary>
public class AssemblySocket : MonoBehaviour
{
    [Header("Konfigurasi Socket")]
    public int stepIndex;
    public string expectedComponentId;
    public string expectedComponentName;
    public float snapRange = 3.8f;

    [HideInInspector] public BuildSiteController ownerSite;
    [HideInInspector] public AssemblyStepData stepData;

    public bool IsCompleted { get; private set; }

    private Transform hologramRoot;
    private readonly List<Renderer> hologramRenderers = new List<Renderer>();
    private Material hologramMat;
    private TMP_Text socketLabel;
    private float errorFlashTimer = 0f;
    private bool isAnimatingSnap = false;

    static readonly Color ColorIdleActive = new Color(0.20f, 0.72f, 0.98f, 0.42f);
    static readonly Color ColorIdlePending = new Color(0.50f, 0.58f, 0.65f, 0.20f);
    static readonly Color ColorValidGreen = new Color(0.16f, 0.95f, 0.48f, 0.62f);
    static readonly Color ColorInvalidRed = new Color(0.98f, 0.22f, 0.20f, 0.65f);

    public void Initialize(BuildSiteController site, AssemblyStepData data, GameObject prefabOverride = null)
    {
        ownerSite = site;
        stepData = data;
        stepIndex = data.stepIndex;
        expectedComponentId = data.componentId;
        expectedComponentName = data.componentName;
        IsCompleted = false;

        BuildHologram(prefabOverride);
    }

    void BuildHologram(GameObject prefabOverride)
    {
        if (hologramMat == null)
            hologramMat = AssemblyVisualBuilder.CreateHologramMaterial(ColorIdleActive);

        hologramRoot = AssemblyVisualBuilder.BuildComponentVisuals(
            transform, expectedComponentId, hologramMode: true, hologramMat: hologramMat, prefabOverride: prefabOverride);
        hologramRoot.gameObject.name = "HologramVisuals";

        hologramRenderers.Clear();
        foreach (Renderer r in hologramRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (r != null) hologramRenderers.Add(r);
        }

        if (socketLabel == null)
        {
            socketLabel = AssemblyVisualBuilder.CreateFloatingLabel(transform, "SocketLabel", new Vector3(0f, 1.55f, 0f), 2.8f);
        }
        UpdateSocketFeedback(null, false);
    }

    void Update()
    {
        if (IsCompleted || isAnimatingSnap) return;

        if (errorFlashTimer > 0f)
            errorFlashTimer -= Time.deltaTime;

        Transform player = FindPlayerTransform();
        AssemblyComponentItem carried = AssemblyComponentItem.CurrentlyCarried;
        bool near = player != null && Vector3.Distance(player.position, transform.position) <= snapRange;

        UpdateSocketFeedback(carried, near);
    }

    public bool IsPlayerWithinRange(Transform player)
    {
        return player != null && Vector3.Distance(player.position, transform.position) <= snapRange;
    }

    public bool IsMatch(AssemblyComponentItem item)
    {
        if (item == null || ownerSite == null || item.ownerSite != ownerSite || IsCompleted) return false;
        bool rightOrder = ownerSite.CurrentStepIndex == stepIndex;
        bool rightId = string.Equals(item.componentId, expectedComponentId, System.StringComparison.OrdinalIgnoreCase);
        return rightOrder && rightId;
    }

    public void TrySnapItem(AssemblyComponentItem item)
    {
        if (IsCompleted || isAnimatingSnap || item == null || !item.IsCarried || ownerSite == null
            || ownerSite.IsPausedByDisaster || ownerSite.HasPendingPuzzle) return;

        if (!IsMatch(item))
        {
            errorFlashTimer = 0.9f;
            bool wrongOrder = ownerSite.CurrentStepIndex != stepIndex;
            string dropHint = GamepadInput.IsUsingController ? "[O] lepas / [X] tukar di item benar" : "[Q] lepas / [E] langsung di item benar untuk tukar";
            string reason = wrongOrder
                ? $"Urutan salah! Selesaikan Langkah {ownerSite.CurrentStepIndex + 1} (<b>{ownerSite.GetCurrentExpectedName()}</b>) dahulu. Tekan {dropHint}."
                : $"Komponen tidak cocok! Socket butuh <b>{expectedComponentName}</b> (bawaan: {item.componentName}). Tekan {dropHint}.";
            ownerSite.ReportAssemblyError(reason);
            return;
        }

        StartCoroutine(SnapRoutine(item));
    }

    IEnumerator SnapRoutine(AssemblyComponentItem item)
    {
        isAnimatingSnap = true;
        item.MarkSnappingStart();

        Vector3 startPos = item.transform.position;
        Quaternion startRot = item.transform.rotation;
        Vector3 targetPos = transform.position;
        Quaternion targetRot = transform.rotation;

        const float duration = 0.32f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (!ownerSite.IsPausedByDisaster)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                item.transform.position = Vector3.Lerp(startPos, targetPos, k);
                item.transform.rotation = Quaternion.Slerp(startRot, targetRot, k);
                if (elapsed >= duration) break;
            }
            yield return null;
        }

        item.transform.SetParent(transform, true);
        item.transform.SetPositionAndRotation(targetPos, targetRot);
        item.MarkInstalled();

        IsCompleted = true;
        isAnimatingSnap = false;

        if (hologramRoot != null) hologramRoot.gameObject.SetActive(false);
        if (socketLabel != null) socketLabel.gameObject.SetActive(false);

        if (TycoonManager.Instance != null && TycoonManager.Instance.hudManager != null && stepData != null)
        {
            if (!string.IsNullOrEmpty(stepData.educationText))
                TycoonManager.Instance.hudManager.ShowEducationToast(stepData.educationText);
        }

        ownerSite.HandleSocketSnapped(this, stepData);
    }

    void UpdateSocketFeedback(AssemblyComponentItem carried, bool near)
    {
        if (hologramMat == null || ownerSite == null) return;

        bool isCurrentStep = ownerSite.CurrentStepIndex == stepIndex;
        Color targetTint;
        string statusText;

        if (ownerSite.IsPausedByDisaster)
        {
            targetTint = ColorInvalidRed;
            statusText = "<color=#FF8080>[!] Dijeda (Bencana)</color>";
        }
        else if (errorFlashTimer > 0f)
        {
            targetTint = ColorInvalidRed;
            statusText = $"<color=#FF6B6B>[X] Salah! Butuh {expectedComponentName}</color>";
        }
        else if (carried != null && near)
        {
            if (IsMatch(carried))
            {
                targetTint = ColorValidGreen;
                statusText = $"<color=#80FFAA>[OK] [E] Pasang {expectedComponentName}</color>";
            }
            else
            {
                targetTint = ColorInvalidRed;
                statusText = isCurrentStep
                    ? $"<color=#FF6B6B>[X] Butuh: {expectedComponentName}</color>"
                    : $"<color=#FF6B6B>[X] Urutan: Langkah {ownerSite.CurrentStepIndex + 1} dulu!</color>";
            }
        }
        else if (isCurrentStep)
        {
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 3.5f);
            targetTint = new Color(ColorIdleActive.r, ColorIdleActive.g, ColorIdleActive.b, ColorIdleActive.a * pulse);
            statusText = $"<color=#7CE8FF>Langkah {stepIndex + 1}: {expectedComponentName}</color>";
        }
        else
        {
            targetTint = ColorIdlePending;
            statusText = $"<color=#94A3B8>Langkah {stepIndex + 1}: {expectedComponentName}</color>";
        }

        hologramMat.color = targetTint;
        hologramMat.SetColor("_EmissionColor", new Color(targetTint.r, targetTint.g, targetTint.b, 1f) * (isCurrentStep || near ? 1.15f : 0.45f));

        if (socketLabel != null)
        {
            // Hanya tampilkan label socket untuk langkah yang sedang dibutuhkan agar layar tidak penuh teks
            socketLabel.gameObject.SetActive(isCurrentStep || errorFlashTimer > 0f);
            socketLabel.text = statusText;
        }
    }

    static Transform FindPlayerTransform()
    {
        if (TycoonManager.Instance != null && TycoonManager.Instance.playerController != null)
            return TycoonManager.Instance.playerController.transform;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        return p != null ? p.transform : null;
    }
}
