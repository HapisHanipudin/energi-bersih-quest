using TMPro;
using UnityEngine;

public class ZoneGate : MonoBehaviour
{
    [SerializeField, Range(1, 5)] private int zoneId = 2;
    [SerializeField] private Collider barrierCollider;
    [SerializeField] private Renderer barrierRenderer;
    [SerializeField] private TMP_Text requirementsLabel;

    private ZoneManager zoneManager;

    public void Configure(int id, Collider barrier, Renderer surface, TMP_Text label)
    {
        zoneId = id;
        barrierCollider = barrier;
        barrierRenderer = surface;
        requirementsLabel = label;
        RefreshLabel();
        if (Application.isPlaying) RefreshAccess();
    }

    void OnEnable()
    {
        GameSettings.DemoModeChanged += RefreshAccess;
        BindZoneManager();
        RefreshLabel();
        RefreshAccess();
    }

    void Start()
    {
        BindZoneManager();
        RefreshAccess();
    }

    void OnDisable()
    {
        GameSettings.DemoModeChanged -= RefreshAccess;
        if (zoneManager != null) zoneManager.OnZoneUnlocked -= RefreshAccess;
        zoneManager = null;
    }

    void BindZoneManager()
    {
        if (zoneManager != null || ZoneManager.Instance == null) return;
        zoneManager = ZoneManager.Instance;
        zoneManager.OnZoneUnlocked += RefreshAccess;
    }

    void RefreshLabel()
    {
        if (requirementsLabel == null || zoneId < 1 || zoneId > ZoneManager.Zones.Count) return;
        requirementsLabel.text = ZoneManager.Zones[zoneId - 1].LockRequirements;
    }

    void RefreshAccess()
    {
        bool accessible = zoneManager != null ? zoneManager.IsAccessible(zoneId) : zoneId == 1 || GameSettings.DemoMode;
        bool locked = !accessible;
        // Jangan pernah memblokir jembatan dengan dinding transparan agar pemain bebas menyeberang antar pulau
        if (barrierCollider != null) barrierCollider.enabled = false;
        if (barrierRenderer != null) barrierRenderer.enabled = false;
        if (requirementsLabel != null) requirementsLabel.gameObject.SetActive(locked);
    }
}
