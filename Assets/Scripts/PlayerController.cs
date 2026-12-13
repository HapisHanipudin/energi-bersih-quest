using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Gerakan Karakter")]
    public float moveSpeed = 6.5f;
    public float sprintSpeed = 10f;
    public float rotationSmoothSpeed = 14f;
    public float jumpHeight = 1.45f;
    public float gravity = -20f;

    [Header("Kamera Third-Person (Dari Belakang)")]
    public Transform cameraTransform;
    public float cameraDistance = 4.2f;
    public float minCameraDistance = 2.2f;
    public float maxCameraDistance = 6.8f;
    public Vector3 lookTargetOffset = new Vector3(0f, 1.45f, 0f);
    public float mouseSensitivity = 2.2f;

    [Header("Kamera First-Person (POV)")]
    public Vector3 firstPersonEyeOffset = new Vector3(0f, 1.62f, 0.06f);

    [Header("Interaksi & Perbaikan Pembangkit")]
    public float repairRange = 6.5f;
    public float repairDuration = 1.8f;
    public KeyCode interactKey = KeyCode.E;

    [Header("Visual Karakter")]
    public Transform characterVisualRoot;
    private Transform leftArmPivot;
    private Transform rightArmPivot;
    private Transform leftLegPivot;
    private Transform rightLegPivot;
    private Transform wrenchProp;

    [Header("Suara Langkah")]
    public AudioClip[] footstepClips;
    private float stepTimer;

    [Header("Pengaman Jatuh")]
    public float fallRespawnY = -10f;

    private CharacterController controller;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private float bobTimer;
    private Vector3 cameraBob;
    private float verticalVelocity;
    private float camYaw = 0f;
    private float camPitch = 16f;
    private float currentCamDist = 4.2f;
    private bool inputEnabled = true;

    // Animasi & Repair state
    private float walkAnimPhase = 0f;
    private float repairProgress = 0f;
    private bool uiRepairButtonHeld = false;
    private PowerPlantController currentRepairTarget;

    // Camera Shake (Gempa Bumi / Tornado)
    private float shakeTimer = 0f;
    private float shakeMagnitude = 0f;

    // First-Person body visibility cache
    private Renderer[] characterRenderers;
    private bool bodyHiddenForFirstPerson = false;
    private float lastWaterRespawnToastTime = -5f;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
        camYaw = transform.eulerAngles.y;
        currentCamDist = cameraDistance;

        if (cameraTransform == null)
        {
            Camera childCam = GetComponentInChildren<Camera>();
            if (childCam != null)
                cameraTransform = childCam.transform;
            else if (Camera.main != null)
                cameraTransform = Camera.main.transform;
        }

        // Detach camera dari rotasi kaku kapsul atau kelola via LateUpdate orbit
        EnsureCharacterVisualModel();
        RefreshCharacterRenderers();
    }

    void OnEnable()
    {
        GameSettings.OnSettingsChanged += OnSettingsChanged;
    }

    void OnSettingsChanged()
    {
        bool fp = GameSettings.FirstPersonView;
        camPitch = fp ? Mathf.Clamp(camPitch, -75f, 75f) : Mathf.Clamp(camPitch, -8f, 58f);
        ApplyCharacterVisibility(fp && !HomeScreenManager.IsAtHome);
    }

    void RefreshCharacterRenderers()
    {
        characterRenderers = characterVisualRoot != null
            ? characterVisualRoot.GetComponentsInChildren<Renderer>(true)
            : null;
    }

    void ApplyCharacterVisibility(bool hideForFirstPerson)
    {
        if (characterVisualRoot == null) return;
        if (characterRenderers == null || characterRenderers.Length == 0)
            RefreshCharacterRenderers();
        if (characterRenderers == null) return;
        if (bodyHiddenForFirstPerson == hideForFirstPerson) return;

        bodyHiddenForFirstPerson = hideForFirstPerson;
        var mode = hideForFirstPerson
            ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly
            : UnityEngine.Rendering.ShadowCastingMode.On;
        for (int i = 0; i < characterRenderers.Length; i++)
        {
            if (characterRenderers[i] != null)
                characterRenderers[i].shadowCastingMode = mode;
        }
    }

    void Start()
    {
        if (cameraTransform != null)
        {
            Camera cam = cameraTransform.GetComponent<Camera>();
            if (cam != null) cam.fieldOfView = GameSettings.FieldOfView;
        }
        if (HomeScreenManager.IsAtHome)
            SetInputEnabled(false);
        else
            SetCursorLocked(true);
    }

    public void EnsureCharacterVisualModel()
    {
        Transform existing = transform.Find("CharacterModel");
        if (existing != null)
        {
            characterVisualRoot = existing;
            leftArmPivot = existing.Find("LeftArmPivot");
            rightArmPivot = existing.Find("RightArmPivot");
            leftLegPivot = existing.Find("LeftLegPivot");
            rightLegPivot = existing.Find("RightLegPivot");
            if (rightArmPivot != null) wrenchProp = rightArmPivot.Find("WrenchTool");
            return;
        }

        GameObject model = new GameObject("CharacterModel");
        model.transform.SetParent(transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        characterVisualRoot = model.transform;

        Material matJacket = MakeLitMat(new Color(0.14f, 0.68f, 0.42f), 0.1f, 0.25f);
        Material matStripe = MakeLitMat(new Color(0.98f, 0.84f, 0.22f), 0.1f, 0.4f, new Color(0.35f, 0.28f, 0.05f));
        Material matPants = MakeLitMat(new Color(0.16f, 0.22f, 0.28f), 0.05f, 0.15f);
        Material matBoots = MakeLitMat(new Color(0.12f, 0.12f, 0.14f), 0.1f, 0.2f);
        Material matSkin = MakeLitMat(new Color(0.92f, 0.74f, 0.58f), 0f, 0.2f);
        Material matHelmet = MakeLitMat(new Color(1.0f, 0.78f, 0.12f), 0.15f, 0.55f);
        Material matPack = MakeLitMat(new Color(0.20f, 0.26f, 0.30f), 0.35f, 0.4f);
        Material matGlow = MakeLitMat(new Color(0.22f, 0.96f, 0.65f), 0.2f, 0.8f, new Color(0.18f, 0.92f, 0.55f) * 1.6f);
        Material matMetal = MakeLitMat(new Color(0.78f, 0.82f, 0.86f), 0.75f, 0.65f);

        // Torso & Rompi Teknisi Energi Hijau
        MakePart(PrimitiveType.Cube, "Torso", model.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.50f, 0.62f, 0.30f), matJacket);
        MakePart(PrimitiveType.Cube, "SafetyStripe", model.transform, new Vector3(0f, 1.02f, 0f), new Vector3(0.52f, 0.10f, 0.32f), matStripe);

        // Ransel Baterai di Punggung (terlihat jelas dari kamera belakang!)
        MakePart(PrimitiveType.Cube, "EnergyBackpack", model.transform, new Vector3(0f, 1.08f, -0.21f), new Vector3(0.34f, 0.42f, 0.15f), matPack);
        MakePart(PrimitiveType.Cube, "BackpackCoreGlow", model.transform, new Vector3(0f, 1.08f, -0.29f), new Vector3(0.14f, 0.26f, 0.03f), matGlow);

        // Kepala & Helm Proyek Kuning
        MakePart(PrimitiveType.Sphere, "Head", model.transform, new Vector3(0f, 1.56f, 0f), new Vector3(0.36f, 0.38f, 0.36f), matSkin);
        MakePart(PrimitiveType.Sphere, "SafetyHelmet", model.transform, new Vector3(0f, 1.66f, -0.01f), new Vector3(0.42f, 0.28f, 0.44f), matHelmet);
        MakePart(PrimitiveType.Cube, "HelmetBrim", model.transform, new Vector3(0f, 1.61f, 0.16f), new Vector3(0.34f, 0.04f, 0.18f), matHelmet);

        // Kaki Kiri & Kanan
        leftLegPivot = MakePivot("LeftLegPivot", model.transform, new Vector3(-0.14f, 0.74f, 0f));
        MakePart(PrimitiveType.Cube, "LeftLeg", leftLegPivot, new Vector3(0f, -0.32f, 0f), new Vector3(0.18f, 0.60f, 0.20f), matPants);
        MakePart(PrimitiveType.Cube, "LeftBoot", leftLegPivot, new Vector3(0f, -0.66f, 0.04f), new Vector3(0.20f, 0.14f, 0.28f), matBoots);

        rightLegPivot = MakePivot("RightLegPivot", model.transform, new Vector3(0.14f, 0.74f, 0f));
        MakePart(PrimitiveType.Cube, "RightLeg", rightLegPivot, new Vector3(0f, -0.32f, 0f), new Vector3(0.18f, 0.60f, 0.20f), matPants);
        MakePart(PrimitiveType.Cube, "RightBoot", rightLegPivot, new Vector3(0f, -0.66f, 0.04f), new Vector3(0.20f, 0.14f, 0.28f), matBoots);

        // Lengan Kiri & Kanan + Kunci Pas (Wrench) untuk Repair
        leftArmPivot = MakePivot("LeftArmPivot", model.transform, new Vector3(-0.34f, 1.30f, 0f));
        MakePart(PrimitiveType.Cube, "LeftArm", leftArmPivot, new Vector3(0f, -0.25f, 0f), new Vector3(0.15f, 0.50f, 0.16f), matJacket);
        MakePart(PrimitiveType.Sphere, "LeftHand", leftArmPivot, new Vector3(0f, -0.52f, 0f), Vector3.one * 0.14f, matSkin);

        rightArmPivot = MakePivot("RightArmPivot", model.transform, new Vector3(0.34f, 1.30f, 0f));
        MakePart(PrimitiveType.Cube, "RightArm", rightArmPivot, new Vector3(0f, -0.25f, 0f), new Vector3(0.15f, 0.50f, 0.16f), matJacket);
        MakePart(PrimitiveType.Sphere, "RightHand", rightArmPivot, new Vector3(0f, -0.52f, 0f), Vector3.one * 0.14f, matSkin);

        GameObject wrench = new GameObject("WrenchTool");
        wrench.transform.SetParent(rightArmPivot, false);
        wrench.transform.localPosition = new Vector3(0f, -0.54f, 0.16f);
        MakePart(PrimitiveType.Cube, "Handle", wrench.transform, Vector3.zero, new Vector3(0.05f, 0.06f, 0.36f), matMetal);
        MakePart(PrimitiveType.Cube, "Jaw", wrench.transform, new Vector3(0f, 0f, 0.19f), new Vector3(0.14f, 0.06f, 0.10f), matMetal);
        wrenchProp = wrench.transform;
        wrenchProp.gameObject.SetActive(false);
    }

    static Transform MakePivot(string name, Transform parent, Vector3 localPos)
    {
        GameObject p = new GameObject(name);
        p.transform.SetParent(parent, false);
        p.transform.localPosition = localPos;
        return p.transform;
    }

    static GameObject MakePart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = localScale;
        Collider c = g.GetComponent<Collider>();
        if (c != null)
        {
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }
        Renderer r = g.GetComponent<Renderer>();
        if (r != null && mat != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        return g;
    }

    static Material MakeLitMat(Color albedo, float metallic, float smoothness, Color emission = default)
    {
        Shader sh = Shader.Find("Standard");
        Material m = new Material(sh != null ? sh : Shader.Find("Diffuse"));
        m.color = albedo;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (emission.maxColorComponent > 0.01f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
        }
        return m;
    }

    void Update()
    {
        if (shakeTimer > 0f)
            shakeTimer -= Time.deltaTime;

        if (!inputEnabled || PauseMenu.IsPaused || HomeScreenManager.IsAtHome) return;
        if (FeatureUIManager.IsBlockingGameplay) return;

        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            bool clickingUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!clickingUI)
            {
                SetCursorLocked(true);
            }
        }

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            HandleOrbitMouseInput();
        }
        HandleOrbitGamepadInput();

        HandleMovementAndCharacterAnimation();
        HandleRepairInteraction();

        if (transform.position.y < fallRespawnY || StageZoneSpawnController.IsTouchingOuterOcean(transform.position))
        {
            RespawnAtStart();
            if (Time.unscaledTime - lastWaterRespawnToastTime > 1.5f)
            {
                lastWaterRespawnToastTime = Time.unscaledTime;
                TycoonManager.Instance?.hudManager?.ShowEducationToast(
                    "Tidak boleh menyentuh air laut di luar pulau! Kembali ke titik spawn pulau.");
            }
        }
    }

    void LateUpdate()
    {
        if (HomeScreenManager.IsAtHome)
        {
            ApplyCharacterVisibility(false);
            return;
        }
        bool fp = GameSettings.FirstPersonView;
        ApplyCharacterVisibility(fp);
        if (fp)
            UpdateFirstPersonCamera();
        else
            UpdateThirdPersonCamera();
    }

    void HandleOrbitMouseInput()
    {
        float sens = GameSettings.MouseSensitivity;
        float mouseX = Input.GetAxis("Mouse X") * sens * 1.35f;
        float mouseY = Input.GetAxis("Mouse Y") * sens * 1.15f * (GameSettings.InvertY ? -1f : 1f);

        camYaw += mouseX;
        bool fp = GameSettings.FirstPersonView;
        camPitch = Mathf.Clamp(camPitch - mouseY, fp ? -75f : -8f, fp ? 75f : 58f);

        if (!fp)
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                cameraDistance = Mathf.Clamp(cameraDistance - scroll * 2.5f, minCameraDistance, maxCameraDistance);
            }
        }
    }

    void HandleOrbitGamepadInput()
    {
        bool fp = GameSettings.FirstPersonView;
        // R1 = Zoom Dekat, R2 = Zoom Jauh (hanya pada mode Third-Person)
        if (!fp)
        {
            if (GamepadInput.GetR1Held())
                cameraDistance = Mathf.Clamp(cameraDistance - 4.5f * Time.deltaTime, minCameraDistance, maxCameraDistance);
            if (GamepadInput.GetR2Held())
                cameraDistance = Mathf.Clamp(cameraDistance + 4.5f * Time.deltaTime, minCameraDistance, maxCameraDistance);
        }

        Vector2 look = GamepadInput.GetLookStick();
        if (look.sqrMagnitude <= 0.0001f) return;

        float sens = GameSettings.MouseSensitivity;
        float speed = 110f * Mathf.Clamp(sens * 0.55f, 0.5f, 2.5f);
        camYaw += look.x * speed * Time.deltaTime;
        float invert = GameSettings.InvertY ? -1f : 1f;
        camPitch = Mathf.Clamp(camPitch - look.y * speed * 0.8f * invert * Time.deltaTime, fp ? -75f : -8f, fp ? 75f : 58f);
    }

    void HandleMovementAndCharacterAnimation()
    {
        bool grounded = controller.isGrounded;
        if (grounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        float moveX = 0f;
        float moveZ = 0f;
        var progress = GameProgressManager.Instance;
        if (Cursor.lockState == CursorLockMode.Locked || uiRepairButtonHeld)
        {
            if (Input.GetKey(GameSettings.KeyRight) || Input.GetKey(KeyCode.RightArrow)) moveX += 1f;
            if (Input.GetKey(GameSettings.KeyLeft) || Input.GetKey(KeyCode.LeftArrow)) moveX -= 1f;
            if (Input.GetKey(GameSettings.KeyForward) || Input.GetKey(KeyCode.UpArrow)) moveZ += 1f;
            if (Input.GetKey(GameSettings.KeyBack) || Input.GetKey(KeyCode.DownArrow)) moveZ -= 1f;
        }

        // Dukungan analog kiri & tombol lompat controller PS4 / XInput
        Vector2 padMove = GamepadInput.GetMoveStick();
        if (padMove.sqrMagnitude > 0.01f)
        {
            moveX = Mathf.Clamp(moveX + padMove.x, -1f, 1f);
            moveZ = Mathf.Clamp(moveZ + padMove.y, -1f, 1f);
        }

        bool jumpPressed = ((Cursor.lockState == CursorLockMode.Locked || uiRepairButtonHeld) && Input.GetKeyDown(GameSettings.KeyJump))
            || GamepadInput.GetJumpDown();
        if (grounded && jumpPressed)
        {
            float jumpMultiplier = progress != null ? progress.GetJumpMultiplier() : 1f;
            verticalVelocity = Mathf.Sqrt(jumpHeight * jumpMultiplier * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;

        float speedMult = progress != null ? progress.GetMoveSpeedMultiplier() : 1f;
        bool sprinting = Input.GetKey(GameSettings.KeySprint) || GamepadInput.GetSprintHeld();
        float currentSpeed = (sprinting ? sprintSpeed : moveSpeed) * speedMult;

        // Arah gerak relatif terhadap arah pandang kamera dari belakang
        Quaternion camFlatRot = Quaternion.Euler(0f, camYaw, 0f);
        Vector3 camForward = camFlatRot * Vector3.forward;
        Vector3 camRight = camFlatRot * Vector3.right;

        Vector3 inputDir = Vector3.ClampMagnitude(camRight * moveX + camForward * moveZ, 1f);
        Vector3 velocity = inputDir * currentSpeed;
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);

        bool isMoving = inputDir.sqrMagnitude > 0.01f;
        if (characterVisualRoot != null)
        {
            if (GameSettings.FirstPersonView)
            {
                Quaternion targetRot = Quaternion.Euler(0f, camYaw, 0f);
                characterVisualRoot.rotation = Quaternion.Slerp(characterVisualRoot.rotation, targetRot, Time.deltaTime * rotationSmoothSpeed);
            }
            else if (isMoving)
            {
                Quaternion targetRot = Quaternion.LookRotation(inputDir.normalized, Vector3.up);
                characterVisualRoot.rotation = Quaternion.Slerp(characterVisualRoot.rotation, targetRot, Time.deltaTime * rotationSmoothSpeed);
            }
        }

        AnimateCharacterLimbs(grounded, isMoving, currentSpeed);
        Footsteps(grounded, isMoving, currentSpeed);
        UpdateCameraBob(grounded && isMoving, sprinting);
    }

    void AnimateCharacterLimbs(bool grounded, bool isMoving, float speed)
    {
        if (characterVisualRoot == null) return;

        bool isActivelyRepairing = currentRepairTarget != null && repairProgress > 0f;
        if (wrenchProp != null && wrenchProp.gameObject.activeSelf != isActivelyRepairing)
        {
            wrenchProp.gameObject.SetActive(isActivelyRepairing);
        }

        if (isActivelyRepairing)
        {
            // Hadapkan karakter ke pembangkit yang sedang diperbaiki & ayunkan kunci pas!
            Vector3 toPlant = currentRepairTarget.transform.position - transform.position;
            toPlant.y = 0f;
            if (toPlant.sqrMagnitude > 0.05f)
            {
                characterVisualRoot.rotation = Quaternion.Slerp(
                    characterVisualRoot.rotation,
                    Quaternion.LookRotation(toPlant.normalized, Vector3.up),
                    Time.deltaTime * 12f);
            }

            float swing = Mathf.Sin(Time.time * 18f) * 45f - 55f;
            if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (leftArmPivot != null) leftArmPivot.localRotation = Quaternion.Euler(-25f, 0f, 8f);
            if (leftLegPivot != null) leftLegPivot.localRotation = Quaternion.identity;
            if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.identity;
            return;
        }

        if (isMoving)
        {
            float freq = speed > 7.5f ? 13f : 9.5f;
            walkAnimPhase += Time.deltaTime * freq;
            float angle = Mathf.Sin(walkAnimPhase) * (speed > 7.5f ? 42f : 30f);

            if (leftLegPivot != null) leftLegPivot.localRotation = Quaternion.Euler(angle, 0f, 0f);
            if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.Euler(-angle, 0f, 0f);
            if (leftArmPivot != null) leftArmPivot.localRotation = Quaternion.Euler(-angle * 0.85f, 0f, 0f);
            if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Euler(angle * 0.85f, 0f, 0f);

            float bob = grounded ? Mathf.Abs(Mathf.Sin(walkAnimPhase)) * 0.045f : 0f;
            characterVisualRoot.localPosition = new Vector3(0f, bob, 0f);
        }
        else
        {
            walkAnimPhase = 0f;
            float idleBreath = Mathf.Sin(Time.time * 2.4f) * 3f;
            if (leftLegPivot != null) leftLegPivot.localRotation = Quaternion.Slerp(leftLegPivot.localRotation, Quaternion.identity, Time.deltaTime * 10f);
            if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.Slerp(rightLegPivot.localRotation, Quaternion.identity, Time.deltaTime * 10f);
            if (leftArmPivot != null) leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, Quaternion.Euler(idleBreath, 0f, 3f), Time.deltaTime * 10f);
            if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.Euler(-idleBreath, 0f, -3f), Time.deltaTime * 10f);
            characterVisualRoot.localPosition = Vector3.Lerp(characterVisualRoot.localPosition, Vector3.zero, Time.deltaTime * 10f);
        }
    }

    void HandleRepairInteraction()
    {
        PowerPlantController nearestBroken = PowerPlantController.FindNearestBroken(transform.position, repairRange);
        HUDManager hud = TycoonManager.Instance != null ? TycoonManager.Instance.hudManager : null;

        if (nearestBroken == null)
        {
            currentRepairTarget = null;
            repairProgress = 0f;
            uiRepairButtonHeld = false;
            if (hud != null) hud.UpdateRepairPrompt(false, "", 0f);
            return;
        }

        if (currentRepairTarget != nearestBroken)
        {
            currentRepairTarget = nearestBroken;
            repairProgress = 0f;
        }

        bool holdingRepair = Input.GetKey(interactKey) || GamepadInput.GetInteractHeld() || uiRepairButtonHeld;
        if (holdingRepair)
        {
            repairProgress += Time.deltaTime / Mathf.Max(0.4f, repairDuration);
            nearestBroken.EmitRepairSparks();

            if (repairProgress >= 1f)
            {
                repairProgress = 0f;
                uiRepairButtonHeld = false;
                nearestBroken.CompleteRepair();
                currentRepairTarget = null;
                if (hud != null) hud.UpdateRepairPrompt(false, "", 0f);
                return;
            }
        }
        else
        {
            repairProgress = Mathf.Max(0f, repairProgress - Time.deltaTime * 1.5f);
        }

        if (hud != null)
        {
            hud.UpdateRepairPrompt(true, nearestBroken.plantDisplayName, Mathf.Clamp01(repairProgress));
        }
    }

    public void SetUiRepairHeld(bool held)
    {
        uiRepairButtonHeld = held;
    }

    void UpdateFirstPersonCamera()
    {
        if (cameraTransform == null) return;

        Quaternion lookRot = Quaternion.Euler(camPitch, camYaw, 0f);
        Quaternion yawRot = Quaternion.Euler(0f, camYaw, 0f);
        Vector3 eyePos = transform.position + yawRot * firstPersonEyeOffset;

        if (GameSettings.CameraShake)
            eyePos += lookRot * cameraBob;

        if (shakeTimer > 0f && GameSettings.CameraShake)
            eyePos += Random.insideUnitSphere * shakeMagnitude;

        cameraTransform.position = eyePos;
        cameraTransform.rotation = lookRot;
    }

    void UpdateThirdPersonCamera()
    {
        if (cameraTransform == null) return;

        // Pastikan kamera tidak terikat rotasi lokal lama
        if (cameraTransform.parent == transform)
        {
            // Tetap boleh jadi child Player, tapi kita atur world position & rotation secara presisi dari belakang
        }

        Vector3 pivot = transform.position + lookTargetOffset;
        Quaternion orbitRot = Quaternion.Euler(camPitch, camYaw, 0f);
        Vector3 desiredDir = orbitRot * Vector3.back;

        float targetDist = cameraDistance;
        // SphereCast agar kamera tidak menembus tanah, bukit, rumah, atau pohon
        RaycastHit[] hits = Physics.SphereCastAll(pivot, 0.22f, desiredDir, cameraDistance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            Transform ht = hits[i].transform;
            if (ht == transform || ht.IsChildOf(transform)) continue;
            if (hits[i].distance < targetDist)
                targetDist = Mathf.Max(0.85f, hits[i].distance - 0.15f);
        }

        currentCamDist = Mathf.Lerp(currentCamDist, targetDist, Time.unscaledDeltaTime * 18f);
        Vector3 finalPos = pivot + desiredDir * currentCamDist;

        if (GameSettings.CameraShake)
            finalPos += orbitRot * cameraBob;

        if (shakeTimer > 0f && GameSettings.CameraShake)
        {
            finalPos += Random.insideUnitSphere * shakeMagnitude;
        }

        cameraTransform.position = finalPos;
        cameraTransform.rotation = Quaternion.LookRotation((pivot + Vector3.up * 0.15f) - finalPos, Vector3.up);
    }

    public void AddCameraShake(float duration, float magnitude)
    {
        shakeTimer = Mathf.Max(shakeTimer, duration);
        shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
        float intensity = Mathf.Clamp01(magnitude * 2.5f);
        GamepadInput.TriggerRumble(Mathf.Max(0.45f, intensity), Mathf.Max(0.30f, intensity * 0.8f), duration);
    }

    void UpdateCameraBob(bool movingOnGround, bool sprinting)
    {
        if (!GameSettings.CameraShake || !movingOnGround)
        {
            bobTimer = 0f;
            cameraBob = Vector3.Lerp(cameraBob, Vector3.zero, Time.deltaTime * 10f);
            return;
        }

        bobTimer += Time.deltaTime * (sprinting ? 13f : 9f);
        float amplitude = sprinting ? 0.045f : 0.025f;
        cameraBob = new Vector3(Mathf.Cos(bobTimer * 0.5f) * amplitude * 0.5f, Mathf.Sin(bobTimer) * amplitude, 0f);
    }

    public float CameraYaw => camYaw;

    public void TeleportTo(Vector3 position, float yaw)
    {
        bool controllerEnabled = controller != null && controller.enabled;
        if (controllerEnabled) controller.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        if (characterVisualRoot != null) characterVisualRoot.rotation = transform.rotation;
        camYaw = yaw;
        verticalVelocity = 0f;
        bobTimer = 0f;
        cameraBob = Vector3.zero;
        if (controllerEnabled) controller.enabled = true;
    }

    void Footsteps(bool grounded, bool moving, float speed)
    {
        if (!grounded || !moving || footstepClips == null || footstepClips.Length == 0) { stepTimer = 0f; return; }
        stepTimer -= Time.deltaTime;
        if (stepTimer > 0f) return;
        stepTimer = 2.6f / speed;
        if (TycoonManager.Instance != null)
            TycoonManager.Instance.PlaySfx(footstepClips[Random.Range(0, footstepClips.Length)], 0.35f);
    }

    public void SetSpawnPoint(Vector3 newPos, Quaternion newRot, bool teleportNow = true)
    {
        spawnPosition = newPos;
        spawnRotation = newRot;
        if (teleportNow)
        {
            RespawnAtStart();
        }
    }

    public void RespawnAtStart()
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        verticalVelocity = 0f;
        camYaw = spawnRotation.eulerAngles.y;
        camPitch = GameSettings.FirstPersonView ? 0f : 16f;
        controller.enabled = true;
    }

    public void SetInputEnabled(bool enabled)
    {
        inputEnabled = enabled;
        SetCursorLocked(enabled);
    }

    public void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void OnDisable()
    {
        GameSettings.OnSettingsChanged -= OnSettingsChanged;
        SetCursorLocked(false);
    }
}
