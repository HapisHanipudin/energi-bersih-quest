using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Navigasi menu UI (Main Menu, Pause Menu, Settings, Modal) menggunakan Controller PS4/XInput
/// dengan kotak outline terang yang mengelilingi tombol terpilih, dan konfirmasi tombol X (Cross).
/// Otomatis aktif saat menggunakan controller dan otomatis tersembunyi saat beralih ke Keyboard/Mouse.
/// </summary>
public class GamepadUINavigator : MonoBehaviour
{
    private Canvas highlightCanvas;
    private RectTransform outlineBox;
    private readonly Image[] borderEdges = new Image[4];
    private Button currentButton;
    private readonly List<Button> candidates = new List<Button>();
    private float nextNavTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (FindObjectOfType<GamepadUINavigator>() != null) return;
        GameObject go = new GameObject("GamepadUINavigator");
        DontDestroyOnLoad(go);
        go.AddComponent<GamepadUINavigator>();
    }

    void Awake()
    {
        BuildHighlightOverlay();
    }

    void BuildHighlightOverlay()
    {
        highlightCanvas = gameObject.AddComponent<Canvas>();
        highlightCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        highlightCanvas.sortingOrder = 999;

        GameObject box = new GameObject("ButtonOutlineBox", typeof(RectTransform));
        outlineBox = box.GetComponent<RectTransform>();
        outlineBox.SetParent(transform, false);
        outlineBox.anchorMin = outlineBox.anchorMax = new Vector2(0f, 0f);
        outlineBox.pivot = new Vector2(0.5f, 0.5f);

        // 4 sisi bingkai kotak (atas, bawah, kiri, kanan) agar tidak menutupi teks tombol
        const float thick = 5f;
        borderEdges[0] = CreateEdge(outlineBox, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, thick));
        borderEdges[1] = CreateEdge(outlineBox, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, thick));
        borderEdges[2] = CreateEdge(outlineBox, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(thick, 0f));
        borderEdges[3] = CreateEdge(outlineBox, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(thick, 0f));

        outlineBox.gameObject.SetActive(false);
    }

    static Image CreateEdge(RectTransform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.GetComponent<Image>();
        img.color = new Color(1.0f, 0.88f, 0.18f, 1f);
        img.raycastTarget = false;
        return img;
    }

    bool IsVictoryPanelOpen()
    {
        return TycoonManager.Instance != null
            && TycoonManager.Instance.hudManager != null
            && TycoonManager.Instance.hudManager.IsVictoryOpen;
    }

    bool IsMenuUiActive()
    {
        if (AssemblyMiniPuzzleUI.IsOpen) return false; // Minigame punya navigasi sendiri
        return HomeScreenManager.IsAtHome
            || PauseMenu.IsPaused
            || IsVictoryPanelOpen()
            || FeatureUIManager.IsBlockingGameplay
            || EnergyCodexUI.IsOpen
            || TechTreeUI.IsOpen
            || PrestigeUI.IsOpen
            || EnergyQuizUI.IsOpen
            || PakKadesNPC.IsOpen
            || ExtendedDisasterManager.IsMitigationOpen;
    }

    void Update()
    {
        if (!GamepadInput.IsUsingController || !IsMenuUiActive())
        {
            if (outlineBox != null && outlineBox.gameObject.activeSelf)
                outlineBox.gameObject.SetActive(false);
            currentButton = null;
            return;
        }

        CollectVisibleButtons();
        if (candidates.Count == 0)
        {
            outlineBox.gameObject.SetActive(false);
            currentButton = null;
            return;
        }

        if (currentButton == null || !candidates.Contains(currentButton))
        {
            currentButton = candidates[0];
        }

        // Navigasi pakai Analog Kiri atau D-Pad
        Vector2 nav = GamepadInput.GetDPad();
        if (nav.sqrMagnitude < 0.09f) nav = GamepadInput.GetMoveStick();

        if (nav.sqrMagnitude > 0.25f && Time.unscaledTime >= nextNavTime)
        {
            nextNavTime = Time.unscaledTime + 0.20f;
            MoveSelection(nav);
        }

        // Konfirmasi / Klik tombol dengan X (Cross)
        if (GamepadInput.GetSubmitDown() && currentButton != null && currentButton.interactable)
        {
            currentButton.onClick.Invoke();
        }

        UpdateOutlineBoxVisual();
    }

    void CollectVisibleButtons()
    {
        candidates.Clear();

        // Jika layar LEVEL COMPLETE (Victory) aktif, fokuskan navigasi controller hanya pada tombol di panel Victory
        if (IsVictoryPanelOpen() && !PauseMenu.IsPaused && !FeatureUIManager.IsBlockingGameplay)
        {
            GameObject vp = TycoonManager.Instance.hudManager.victoryPanel;
            if (vp != null && vp.activeInHierarchy)
            {
                Button[] vBtns = vp.GetComponentsInChildren<Button>(false);
                for (int i = 0; i < vBtns.Length; i++)
                {
                    if (vBtns[i] != null && vBtns[i].isActiveAndEnabled && vBtns[i].interactable)
                        candidates.Add(vBtns[i]);
                }
                if (candidates.Count > 0)
                {
                    SortCandidates();
                    return;
                }
            }
        }

        Button[] all = FindObjectsOfType<Button>(false);
        int highestSortOrder = int.MinValue;

        // Cari canvas paling atas (modal aktif) agar tidak memilih tombol HUD di belakang modal
        for (int i = 0; i < all.Length; i++)
        {
            Button b = all[i];
            if (b == null || !b.isActiveAndEnabled || !b.interactable) continue;
            Canvas c = b.GetComponentInParent<Canvas>();
            if (c == null || c == highlightCanvas) continue;
            int order = c.sortingOrder;
            if (order > highestSortOrder) highestSortOrder = order;
        }

        for (int i = 0; i < all.Length; i++)
        {
            Button b = all[i];
            if (b == null || !b.isActiveAndEnabled || !b.interactable) continue;
            Canvas c = b.GetComponentInParent<Canvas>();
            if (c == null || c == highlightCanvas) continue;
            if (c.sortingOrder < highestSortOrder) continue;

            RectTransform rt = b.GetComponent<RectTransform>();
            if (rt == null || rt.rect.width < 20f || rt.rect.height < 20f) continue;
            candidates.Add(b);
        }

        SortCandidates();
    }

    void SortCandidates()
    {
        // Urutkan dari atas ke bawah, lalu kiri ke kanan
        candidates.Sort((a, b) =>
        {
            Vector3 pa = GetScreenCenter(a.GetComponent<RectTransform>());
            Vector3 pb = GetScreenCenter(b.GetComponent<RectTransform>());
            if (Mathf.Abs(pa.y - pb.y) > 22f) return pb.y.CompareTo(pa.y);
            return pa.x.CompareTo(pb.x);
        });
    }

    void MoveSelection(Vector2 dir)
    {
        int idx = candidates.IndexOf(currentButton);
        if (idx < 0)
        {
            currentButton = candidates[0];
            return;
        }

        Vector2 curPos = GetScreenCenter(currentButton.GetComponent<RectTransform>());
        Vector2 normDir = dir.normalized;

        Button best = null;
        float bestScore = float.MaxValue;

        for (int i = 0; i < candidates.Count; i++)
        {
            if (i == idx) continue;
            Vector2 p = GetScreenCenter(candidates[i].GetComponent<RectTransform>());
            Vector2 diff = p - curPos;
            float along = Vector2.Dot(diff, normDir);
            if (along <= 10f) continue;

            float perp = Mathf.Abs(diff.x * normDir.y - diff.y * normDir.x);
            float score = along + perp * 2.4f;
            if (score < bestScore)
            {
                bestScore = score;
                best = candidates[i];
            }
        }

        if (best != null)
        {
            currentButton = best;
        }
        else
        {
            // Wrap-around atas/bawah agar navigasi daftar tombol tidak mentok
            int step = (dir.y < -0.25f || dir.x > 0.25f) ? 1 : -1;
            int nextIdx = (idx + step + candidates.Count) % candidates.Count;
            currentButton = candidates[nextIdx];
        }
    }

    void UpdateOutlineBoxVisual()
    {
        if (currentButton == null)
        {
            outlineBox.gameObject.SetActive(false);
            return;
        }

        RectTransform targetRt = currentButton.GetComponent<RectTransform>();
        Vector3[] corners = new Vector3[4];
        targetRt.GetWorldCorners(corners);

        float minX = Mathf.Min(corners[0].x, corners[1].x, corners[2].x, corners[3].x);
        float maxX = Mathf.Max(corners[0].x, corners[1].x, corners[2].x, corners[3].x);
        float minY = Mathf.Min(corners[0].y, corners[1].y, corners[2].y, corners[3].y);
        float maxY = Mathf.Max(corners[0].y, corners[1].y, corners[2].y, corners[3].y);

        float pad = 7f + Mathf.Sin(Time.unscaledTime * 7f) * 2f;
        outlineBox.gameObject.SetActive(true);
        outlineBox.position = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, 0f);
        outlineBox.sizeDelta = new Vector2((maxX - minX) + pad * 2f, (maxY - minY) + pad * 2f);

        Color pulse = Color.Lerp(new Color(1.0f, 0.85f, 0.15f), new Color(0.22f, 0.96f, 0.96f),
            0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f));
        for (int i = 0; i < borderEdges.Length; i++)
        {
            if (borderEdges[i] != null) borderEdges[i].color = pulse;
        }
    }

    static Vector2 GetScreenCenter(RectTransform rt)
    {
        Vector3[] c = new Vector3[4];
        rt.GetWorldCorners(c);
        return new Vector2((c[0].x + c[2].x) * 0.5f, (c[0].y + c[2].y) * 0.5f);
    }
}
