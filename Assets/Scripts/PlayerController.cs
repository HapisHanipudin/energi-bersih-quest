using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Gerakan")]
    public float moveSpeed = 6f;
    public float sprintSpeed = 9.5f;
    public float jumpHeight = 1.4f;
    public float gravity = -20f;

    [Header("Mouse Look")]
    public float mouseSensitivity = 2f;
    public Transform cameraTransform; // Drag Main Camera ke sini di Inspector

    [Header("Suara Langkah")]
    public AudioClip[] footstepClips;
    private float stepTimer;

    [Header("Pengaman Jatuh")]
    public float fallRespawnY = -10f;

    private CharacterController controller;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private Vector3 camBaseLocalPos;
    private float verticalVelocity;
    private float xRotation = 0f;
    private float bobTimer = 0f;
    private bool inputEnabled = true;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;

        if (cameraTransform == null)
        {
            Camera childCam = GetComponentInChildren<Camera>();
            if (childCam != null)
            {
                cameraTransform = childCam.transform;
            }
            else
            {
                Debug.LogError("Isi Camera Transform dengan Main Camera di Inspector!", this);
            }
        }

        if (cameraTransform != null)
            camBaseLocalPos = cameraTransform.localPosition;
    }

    void Start()
    {
        if (HomeScreenManager.IsAtHome)
            SetInputEnabled(false);
        else
            SetCursorLocked(true);
    }

    void Update()
    {
        if (!inputEnabled || PauseMenu.IsPaused) return;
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
            LookAroundWithMouse();
            MoveWithKeyboard();
        }

        if (transform.position.y < fallRespawnY)
        {
            RespawnAtStart();
        }
    }

    void LookAroundWithMouse()
    {
        float sens = GameSettings.MouseSensitivity;
        float mouseX = Input.GetAxis("Mouse X") * sens;
        float mouseY = Input.GetAxis("Mouse Y") * sens * (GameSettings.InvertY ? -1f : 1f);

        transform.Rotate(Vector3.up * mouseX);

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -80f, 80f);

        if (cameraTransform != null)
        {
            cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        }
    }

    void MoveWithKeyboard()
    {
        bool grounded = controller.isGrounded;
        if (grounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        float jumpMult = GameProgressManager.Instance != null ? GameProgressManager.Instance.GetJumpMultiplier() : 1f;
        if (grounded && Input.GetKeyDown(GameSettings.KeyJump))
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * jumpMult * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;

        float moveX = 0f;
        float moveZ = 0f;
        if (Input.GetKey(GameSettings.KeyRight) || Input.GetKey(KeyCode.RightArrow)) moveX += 1f;
        if (Input.GetKey(GameSettings.KeyLeft) || Input.GetKey(KeyCode.LeftArrow)) moveX -= 1f;
        if (Input.GetKey(GameSettings.KeyForward) || Input.GetKey(KeyCode.UpArrow)) moveZ += 1f;
        if (Input.GetKey(GameSettings.KeyBack) || Input.GetKey(KeyCode.DownArrow)) moveZ -= 1f;

        float speedMult = GameProgressManager.Instance != null ? GameProgressManager.Instance.GetMoveSpeedMultiplier() : 1f;
        bool sprinting = Input.GetKey(GameSettings.KeySprint);
        float currentSpeed = (sprinting ? sprintSpeed : moveSpeed) * speedMult;

        Vector3 move = transform.right * moveX + transform.forward * moveZ;
        move = Vector3.ClampMagnitude(move, 1f) * currentSpeed;
        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);

        bool moving = new Vector2(moveX, moveZ).sqrMagnitude > 0.01f;
        Footsteps(grounded, moving, currentSpeed);
        UpdateCameraBob(grounded, moving, sprinting);
    }

    void UpdateCameraBob(bool grounded, bool moving, bool sprinting)
    {
        if (cameraTransform == null) return;
        if (!GameSettings.CameraShake || !grounded || !moving)
        {
            bobTimer = 0f;
            cameraTransform.localPosition = Vector3.Lerp(cameraTransform.localPosition, camBaseLocalPos, Time.deltaTime * 10f);
            return;
        }

        bobTimer += Time.deltaTime * (sprinting ? 13f : 9f);
        float amp = sprinting ? 0.045f : 0.025f;
        Vector3 target = camBaseLocalPos + new Vector3(Mathf.Cos(bobTimer * 0.5f) * amp * 0.5f, Mathf.Sin(bobTimer) * amp, 0f);
        cameraTransform.localPosition = target;
    }

    public void TeleportTo(Vector3 pos, float yawDeg)
    {
        if (controller != null) controller.enabled = false;
        transform.position = pos;
        transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
        verticalVelocity = 0f;
        xRotation = 0f;
        if (cameraTransform != null)
        {
            cameraTransform.localRotation = Quaternion.identity;
            cameraTransform.localPosition = camBaseLocalPos;
        }
        if (controller != null) controller.enabled = true;
    }

    void Footsteps(bool grounded, bool moving, float speed)
    {
        if (!grounded || !moving || footstepClips == null || footstepClips.Length == 0) { stepTimer = 0f; return; }
        stepTimer -= Time.deltaTime;
        if (stepTimer > 0f) return;
        stepTimer = 2.6f / speed; // ~0.43 s walking, ~0.27 s sprinting
        if (TycoonManager.Instance != null)
            TycoonManager.Instance.PlaySfx(footstepClips[Random.Range(0, footstepClips.Length)], 0.35f);
    }

    public void RespawnAtStart()
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        verticalVelocity = 0f;
        xRotation = 0f;
        if (cameraTransform != null)
            cameraTransform.localRotation = Quaternion.identity;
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
        SetCursorLocked(false);
    }
}
