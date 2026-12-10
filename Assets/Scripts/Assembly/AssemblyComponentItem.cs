using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Komponen pembangkit di dunia 3D yang bisa diambil dengan [E], dibawa di depan pemain,
/// dipasang ke socket aktif dengan [E], atau dijatuhkan dengan [Q].
/// Jika jatuh ke luar pulau (Y < -8), otomatis respawn ke titik awal setelah 5 detik.
/// </summary>
public class AssemblyComponentItem : MonoBehaviour
{
    public static AssemblyComponentItem CurrentlyCarried { get; private set; }

    [Header("Identitas Komponen")]
    public string componentId = "pondasi";
    public string componentName = "Pondasi Beton";
    public int stepOrder = 0;
    public GameObject prefabOverride;

    [Header("Pengaturan Interaksi")]
    public float pickupRange = 3.6f;
    public float carryDistance = 1.9f;
    public float carryHeight = 1.35f;
    public float fallThresholdY = -8f;
    public float respawnDelaySeconds = 5f;

    [HideInInspector] public BuildSiteController ownerSite;

    public bool IsCarried { get; private set; }
    public bool IsInstalled { get; private set; }

    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private bool spawnCached = false;

    private TMP_Text floatingLabel;
    private Collider rootCollider;
    private Rigidbody body;
    private readonly List<Renderer> visualRenderers = new List<Renderer>();
    private MaterialPropertyBlock highlightBlock;
    private float fallRespawnTimer = -1f;
    private bool isSnapping = false;

    void Awake()
    {
        highlightBlock = new MaterialPropertyBlock();
        CacheSpawnTransform();
    }

    void Start()
    {
        if (rootCollider == null)
            EnsureComponentsSetup(forceRebuildVisuals: prefabOverride != null);
    }

    void OnEnable()
    {
        CacheSpawnTransform();
    }

    void OnDisable()
    {
        if (CurrentlyCarried == this)
        {
            CurrentlyCarried = null;
            IsCarried = false;
        }
    }

    void CacheSpawnTransform()
    {
        if (!spawnCached)
        {
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            spawnCached = true;
        }
    }

    public void Initialize(BuildSiteController site, AssemblyStepData stepData, Vector3 worldSpawnPos, GameObject model = null)
    {
        ownerSite = site;
        componentId = stepData.componentId;
        componentName = stepData.componentName;
        stepOrder = stepData.stepIndex;
        if (model != null) prefabOverride = model;

        bool hasTerrain = Terrain.activeTerrains != null && Terrain.activeTerrains.Length > 0;
        if (hasTerrain)
            worldSpawnPos.y = StageZoneSpawnController.SampleTerrainHeight(worldSpawnPos, worldSpawnPos.y) + 0.08f;
        transform.SetPositionAndRotation(worldSpawnPos, Quaternion.identity);
        EnsureComponentsSetup(forceRebuildVisuals: true);

        if (hasTerrain && prefabOverride != null && visualRenderers.Count > 0)
        {
            float bottom = float.PositiveInfinity;
            foreach (Renderer renderer in visualRenderers)
                bottom = Mathf.Min(bottom, renderer.bounds.min.y);
            transform.position += Vector3.up * (worldSpawnPos.y - bottom);
        }

        spawnPosition = transform.position;
        spawnRotation = Quaternion.identity;
        spawnCached = true;
        RefreshLabel(false);
    }

    void EnsureComponentsSetup(bool forceRebuildVisuals = false)
    {
        Transform visuals = transform.Find("Visuals");
        if (forceRebuildVisuals || visuals == null)
        {
            visuals = AssemblyVisualBuilder.BuildComponentVisuals(transform, componentId, hologramMode: false, prefabOverride: prefabOverride);
        }

        visualRenderers.Clear();
        if (visuals != null)
        {
            foreach (Renderer r in visuals.GetComponentsInChildren<Renderer>(true))
            {
                if (r != null && !(r is ParticleSystemRenderer))
                {
                    visualRenderers.Add(r);
                    if (r.sharedMaterial != null)
                        r.sharedMaterial.EnableKeyword("_EMISSION");
                }
            }
        }

        rootCollider = GetComponent<Collider>();
        if (rootCollider == null)
        {
            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.5f, 0f);
            box.size = new Vector3(1.2f, 1.0f, 1.2f);
            rootCollider = box;
        }

        body = GetComponent<Rigidbody>();
        if (body == null)
        {
            body = gameObject.AddComponent<Rigidbody>();
        }
        body.isKinematic = true;
        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        if (floatingLabel == null)
        {
            Transform lbl = transform.Find("ComponentLabel");
            if (lbl != null) floatingLabel = lbl.GetComponent<TMP_Text>();
            else floatingLabel = AssemblyVisualBuilder.CreateFloatingLabel(transform, "ComponentLabel", new Vector3(0f, 1.65f, 0f), 3.0f);
        }
    }

    void Update()
    {
        if (IsInstalled || isSnapping) return;

        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay ||
            EnergyCodexUI.IsOpen || AssemblyMiniPuzzleUI.IsOpen || TechTreeUI.IsOpen ||
            PrestigeUI.IsOpen || EnergyQuizUI.IsOpen || PakKadesNPC.IsOpen ||
            ExtendedDisasterManager.IsMitigationOpen || OnboardingUI.IsOpen)
        {
            return;
        }

        bool disasterPaused = ownerSite != null && ownerSite.IsPausedByDisaster;

        if (IsCarried)
        {
            UpdateCarriedTransform();

            // Tetap izinkan drop komponen (Q / Lingkaran) meskipun sedang terjadi bencana!
            if (Input.GetKeyDown(KeyCode.Q) || GamepadInput.GetCancelDown())
            {
                DropSafely();
                return;
            }

            if (disasterPaused && GamepadInput.GetInteractDown())
            {
                DropSafely();
                return;
            }

            if (!disasterPaused && (Input.GetKeyDown(KeyCode.E) || GamepadInput.GetInteractDown()))
            {
                bool installed = false;
                if (ownerSite != null)
                {
                    ownerSite.TryInteractWithCarried(this);
                    installed = CurrentlyCarried != this;
                }

                // Jika tidak terpasang ke socket: cek apakah pemain berdiri di dekat komponen lain -> AUTO-SWAP!
                if (!installed && ownerSite != null)
                {
                    Transform pl = FindPlayerTransform();
                    AssemblyComponentItem swapTarget = pl != null ? ownerSite.FindNearestPickup(pl.position) : null;
                    if (swapTarget != null && swapTarget != this)
                    {
                        bool wrongOrder = ownerSite.CurrentStepIndex != stepOrder;
                        if (wrongOrder) RespawnAtOrigin();
                        else DropSafely();
                        swapTarget.PickUp();
                        TycoonManager.Instance?.hudManager?.ShowEducationToast(
                            $"Komponen ditukar ke <b>{swapTarget.componentName}</b> (Langkah {swapTarget.stepOrder + 1}).");
                        return;
                    }
                }

                // Jika item yang dibawa memang salah urutan & jauh dari socket/item lain, lepas otomatis biar tidak macet!
                if (!installed && ownerSite != null && ownerSite.CurrentStepIndex != stepOrder)
                {
                    RespawnAtOrigin();
                    TycoonManager.Instance?.hudManager?.ShowEducationToast(
                        $"Item dikembalikan. Ambil Langkah {ownerSite.CurrentStepIndex + 1}: <b>{ownerSite.GetCurrentExpectedName()}</b>.");
                    return;
                }

                // Jika tombol X controller ditekan jauh dari socket, jatuhkan komponen dengan aman
                if (!installed && GamepadInput.GetInteractDown())
                {
                    DropSafely();
                }
            }
            return;
        }

        // Pengaman jika komponen jatuh keluar pulau (Y < -8f): respawn setelah 5 detik
        if (transform.position.y < fallThresholdY)
        {
            if (fallRespawnTimer < 0f)
            {
                fallRespawnTimer = respawnDelaySeconds;
            }
            fallRespawnTimer -= Time.deltaTime;
            if (fallRespawnTimer <= 0f)
            {
                RespawnAtOrigin();
            }
            return;
        }
        else
        {
            fallRespawnTimer = -1f;
        }

        if (disasterPaused)
        {
            ApplyEmissionHighlight(false);
            RefreshLabel(false);
            return;
        }

        Transform player = FindPlayerTransform();
        bool inRange = player != null && Vector3.Distance(player.position, transform.position) <= pickupRange;
        bool isNearestPickup = inRange && (ownerSite == null || (!ownerSite.HasPendingPuzzle && ownerSite.FindNearestPickup(player.position) == this))
            && PowerPlantController.FindNearestBroken(player.position, 6.5f) == null;
        bool canPick = isNearestPickup && CurrentlyCarried == null;
        bool canSwap = isNearestPickup && CurrentlyCarried != null && CurrentlyCarried != this;

        ApplyEmissionHighlight(canPick || canSwap || (ownerSite != null && ownerSite.CurrentStepIndex == stepOrder));
        RefreshLabel(canPick, canSwap);

        if (canPick && (Input.GetKeyDown(KeyCode.E) || GamepadInput.GetInteractDown()))
        {
            PickUp();
        }
    }

    public void PickUp()
    {
        if (IsInstalled || IsCarried || CurrentlyCarried != null) return;

        IsCarried = true;
        CurrentlyCarried = this;
        fallRespawnTimer = -1f;

        if (body != null)
        {
            body.isKinematic = true;
            body.useGravity = false;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        if (rootCollider != null) rootCollider.enabled = false;

        ApplyEmissionHighlight(true);
        RefreshLabel(false);
        if (floatingLabel != null) floatingLabel.gameObject.SetActive(false);

        if (ownerSite != null)
        {
            ownerSite.PlayAssemblyClip(true);
            if (ownerSite.CurrentStepIndex != stepOrder)
            {
                string keyHint = GamepadInput.IsUsingController ? "[O] lepas / [X] tukar" : "[Q] lepas / [E] di item benar untuk tukar";
                TycoonManager.Instance?.hudManager?.ShowEducationToast(
                    $"Ini Langkah {stepOrder + 1} ({componentName}), sedangkan urutan sekarang Langkah {ownerSite.CurrentStepIndex + 1} (<b>{ownerSite.GetCurrentExpectedName()}</b>). Tekan {keyHint}!");
            }
        }
    }

    public void DropSafely()
    {
        if (!IsCarried) return;

        IsCarried = false;
        if (CurrentlyCarried == this) CurrentlyCarried = null;

        Transform player = FindPlayerTransform();
        Vector3 dropPos = transform.position;
        if (player != null)
        {
            Vector3 forward = GetHorizontalCameraOrPlayerForward(player);
            dropPos = player.position + forward * 1.7f + Vector3.up * 0.65f;
        }

        transform.position = dropPos;
        if (rootCollider != null) rootCollider.enabled = true;

        if (body != null)
        {
            body.isKinematic = false;
            body.useGravity = true;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        ApplyEmissionHighlight(false);
        if (floatingLabel != null) floatingLabel.gameObject.SetActive(true);
        RefreshLabel(false);
    }

    public void MarkSnappingStart()
    {
        isSnapping = true;
        IsCarried = false;

        if (body != null)
        {
            body.isKinematic = true;
            body.useGravity = false;
        }
        if (rootCollider != null) rootCollider.enabled = false;
        if (floatingLabel != null) floatingLabel.gameObject.SetActive(false);
        ApplyEmissionHighlight(false);
    }

    public void MarkInstalled()
    {
        isSnapping = false;
        IsInstalled = true;
        IsCarried = false;
        if (CurrentlyCarried == this) CurrentlyCarried = null;
        if (floatingLabel != null) floatingLabel.gameObject.SetActive(false);
        ApplyEmissionHighlight(false);
    }

    public void RespawnAtOrigin()
    {
        fallRespawnTimer = -1f;
        IsCarried = false;
        if (CurrentlyCarried == this) CurrentlyCarried = null;

        if (body != null)
        {
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            body.useGravity = false;
        }
        if (rootCollider != null) rootCollider.enabled = true;

        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        if (floatingLabel != null) floatingLabel.gameObject.SetActive(true);
        RefreshLabel(false);
    }

    void UpdateCarriedTransform()
    {
        Transform player = FindPlayerTransform();
        if (player == null) return;

        Vector3 forward = GetHorizontalCameraOrPlayerForward(player);
        Vector3 targetPos = player.position + forward * carryDistance + Vector3.up * carryHeight;
        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 16f);

        Quaternion targetRot = Quaternion.LookRotation(forward, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 14f);
    }

    Vector3 GetHorizontalCameraOrPlayerForward(Transform player)
    {
        if (Camera.main != null)
        {
            Vector3 camFwd = Camera.main.transform.forward;
            camFwd.y = 0f;
            if (camFwd.sqrMagnitude > 0.001f)
                return camFwd.normalized;
        }
        return player.forward;
    }

    void ApplyEmissionHighlight(bool active)
    {
        if (highlightBlock == null) return;
        float pulse = active ? (0.45f + 0.55f * Mathf.Sin(Time.time * 5.5f)) : 0f;
        Color glow = active ? new Color(0.20f, 0.95f, 0.55f) * Mathf.Lerp(0.45f, 1.15f, pulse) : Color.black;

        for (int i = 0; i < visualRenderers.Count; i++)
        {
            Renderer r = visualRenderers[i];
            if (r == null) continue;
            r.GetPropertyBlock(highlightBlock);
            highlightBlock.SetColor("_EmissionColor", glow);
            r.SetPropertyBlock(highlightBlock);
        }
    }

    void RefreshLabel(bool showPickupPrompt, bool showSwapPrompt = false)
    {
        if (floatingLabel == null) return;
        bool isNeededNow = ownerSite == null || ownerSite.CurrentStepIndex == stepOrder;
        bool shouldShow = !IsInstalled && !IsCarried && (isNeededNow || showPickupPrompt || showSwapPrompt);
        if (floatingLabel.gameObject.activeSelf != shouldShow)
            floatingLabel.gameObject.SetActive(shouldShow);
        if (!shouldShow) return;

        string stepTag = isNeededNow
            ? $"<color=#FFE066>★ LANGKAH {stepOrder + 1} (GILIRAN INI)</color>"
            : $"<color=#A9BCC4>Langkah {stepOrder + 1} (Menunggu)</color>";
        string keyHint = GamepadInput.IsUsingController ? "[X]" : "[E]";

        if (showSwapPrompt)
        {
            floatingLabel.text = $"{stepTag}\n<b>{componentName}</b>\n<size=72%><color=#7CEBFF>Tekan {keyHint} Tukar Item</color></size>";
        }
        else if (showPickupPrompt)
        {
            string col = isNeededNow ? "#80FFAA" : "#FFD166";
            floatingLabel.text = $"{stepTag}\n<b>{componentName}</b>\n<size=72%><color={col}>Tekan {keyHint} Ambil</color></size>";
        }
        else
        {
            floatingLabel.text = $"{stepTag}\n<b>{componentName}</b>";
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
