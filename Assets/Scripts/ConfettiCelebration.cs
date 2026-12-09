using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ConfettiCelebration : MonoBehaviour
{
    private class UiPiece
    {
        public RectTransform rt;
        public Vector2 pos;
        public Vector2 vel;
        public float rot;
        public float rotSpeed;
        public float flipPhase;
        public float flipSpeed;
    }

    [SerializeField] private float celebrationDurationSeconds = 10f;

    private readonly List<UiPiece> uiPieces = new List<UiPiece>();
    private GameObject uiConfettiRoot;
    private readonly List<GameObject> worldEmitters = new List<GameObject>();
    private readonly List<Material> worldMaterials = new List<Material>();
    private bool isCelebrating = false;
    private Coroutine stopCelebrationRoutine;
    private ParticleSystem levelUpBurst;
    private Material levelUpMaterial;

    static readonly Color[] ConfettiColors =
    {
        new Color(0.20f, 0.92f, 0.52f), // Emerald Green
        new Color(1.00f, 0.82f, 0.20f), // Gold
        new Color(0.25f, 0.78f, 1.00f), // Sky Blue
        new Color(1.00f, 0.42f, 0.58f), // Coral Pink
        new Color(1.00f, 0.58f, 0.20f), // Bright Orange
        new Color(0.68f, 0.46f, 1.00f), // Violet
    };

    public void PlayCelebration()
    {
        if (stopCelebrationRoutine != null)
        {
            StopCoroutine(stopCelebrationRoutine);
            stopCelebrationRoutine = null;
        }

        isCelebrating = true;
        SpawnWorldConfettiBursts();
        EnsureUiConfettiOverlay();
        ResetUiConfettiPositions();
        if (uiConfettiRoot != null)
            uiConfettiRoot.SetActive(true);

        stopCelebrationRoutine = StartCoroutine(StopCelebrationAfterDuration(celebrationDurationSeconds));
    }

    public void StopCelebration()
    {
        if (stopCelebrationRoutine != null)
        {
            StopCoroutine(stopCelebrationRoutine);
            stopCelebrationRoutine = null;
        }

        isCelebrating = false;
        ClearWorldEmitters();

        if (uiConfettiRoot != null)
            uiConfettiRoot.SetActive(false);
    }

    public void SetUiConfettiVisible(bool visible)
    {
        if (uiConfettiRoot != null)
            uiConfettiRoot.SetActive(visible && isCelebrating);
    }

    IEnumerator StopCelebrationAfterDuration(float durationSeconds)
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0.1f, durationSeconds));
        stopCelebrationRoutine = null;
        StopCelebration();
    }

    public void PlayLevelUpBurst(Transform player)
    {
        Vector3 position = player.position + player.forward * 2f + Vector3.up;
        if (levelUpBurst == null)
        {
            levelUpBurst = Create3DConfettiFountain(position, null, false).GetComponent<ParticleSystem>();
            levelUpBurst.transform.SetParent(transform, true);
        }
        else
        {
            levelUpBurst.transform.position = position;
            levelUpBurst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            levelUpBurst.Play();
        }
    }

    void OnDestroy()
    {
        ClearWorldEmitters();
        if (levelUpMaterial != null) Destroy(levelUpMaterial);
    }

    void Update()
    {
        if (!isCelebrating || uiConfettiRoot == null || !uiConfettiRoot.activeInHierarchy) return;

        float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
        for (int i = 0; i < uiPieces.Count; i++)
        {
            UiPiece p = uiPieces[i];
            if (p.rt == null) continue;

            p.pos.x += (p.vel.x + Mathf.Sin(Time.unscaledTime * 2.2f + i) * 38f) * dt;
            p.pos.y += p.vel.y * dt;
            p.rot += p.rotSpeed * dt;
            p.flipPhase += p.flipSpeed * dt;

            if (p.pos.y < -640f)
            {
                p.pos.y = Random.Range(580f, 820f);
                p.pos.x = Random.Range(-960f, 960f);
            }

            p.rt.anchoredPosition = p.pos;
            p.rt.localRotation = Quaternion.Euler(0f, 0f, p.rot);
            p.rt.localScale = new Vector3(1f, Mathf.Lerp(0.3f, 1f, Mathf.Abs(Mathf.Cos(p.flipPhase))), 1f);
        }
    }

    void ClearWorldEmitters()
    {
        for (int i = 0; i < worldEmitters.Count; i++)
        {
            if (worldEmitters[i] != null) Destroy(worldEmitters[i]);
        }
        worldEmitters.Clear();

        for (int i = 0; i < worldMaterials.Count; i++)
        {
            if (worldMaterials[i] != null) Destroy(worldMaterials[i]);
        }
        worldMaterials.Clear();
    }

    void ResetUiConfettiPositions()
    {
        for (int i = 0; i < uiPieces.Count; i++)
        {
            UiPiece p = uiPieces[i];
            if (p.rt == null) continue;
            p.pos = new Vector2(Random.Range(-960f, 960f), Random.Range(220f, 1150f));
            p.rt.anchoredPosition = p.pos;
        }
    }

    void SpawnWorldConfettiBursts()
    {
        ClearWorldEmitters();

        PlayerController player = FindObjectOfType<PlayerController>();
        if (player != null)
        {
            worldEmitters.Add(Create3DConfettiFountain(player.transform.position + Vector3.up * 0.5f, player.transform));
        }

        GameObject monument = GameObject.Find("Monumen_EnergiBersih");
        if (monument != null)
        {
            worldEmitters.Add(Create3DConfettiFountain(monument.transform.position + Vector3.up * 1.2f, null));
        }
    }

    GameObject Create3DConfettiFountain(Vector3 worldPos, Transform followTarget, bool loop = true)
    {
        GameObject go = new GameObject("WorldConfetti_VFX");
        if (followTarget != null)
        {
            go.transform.SetParent(followTarget, false);
            go.transform.localPosition = new Vector3(0f, 0.8f, 0f);
        }
        else
        {
            go.transform.position = worldPos;
        }
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = loop;
        main.startLifetime = loop ? new ParticleSystem.MinMaxCurve(3.0f, 4.8f) : new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startSpeed = loop ? new ParticleSystem.MinMaxCurve(5.5f, 11.5f) : new ParticleSystem.MinMaxCurve(1.5f, 4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
        main.gravityModifier = 0.55f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 350;

        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(ConfettiColors[0], 0.0f),
                new GradientColorKey(ConfettiColors[1], 0.22f),
                new GradientColorKey(ConfettiColors[2], 0.45f),
                new GradientColorKey(ConfettiColors[3], 0.68f),
                new GradientColorKey(ConfettiColors[4], 0.88f),
                new GradientColorKey(ConfettiColors[5], 1.0f),
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) }
        );
        var minMaxColor = new ParticleSystem.MinMaxGradient(grad);
        minMaxColor.mode = ParticleSystemGradientMode.RandomColor;
        main.startColor = minMaxColor;

        var em = ps.emission;
        em.rateOverTime = loop ? 48f : 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(loop ? 90 : 36)) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.radius = 0.8f;

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-240f * Mathf.Deg2Rad, 240f * Mathf.Deg2Rad);

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        Shader sh = Shader.Find("Particles/Standard Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh != null)
        {
            Material m = new Material(sh);
            m.color = Color.white;
            psr.sharedMaterial = m;
            if (!loop) levelUpMaterial = m;
            else worldMaterials.Add(m);
        }

        if (!loop) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.Play();
        return go;
    }

    void EnsureUiConfettiOverlay()
    {
        if (uiConfettiRoot != null) return;

        Canvas hudCanvas = null;
        HUDManager hud = FindObjectOfType<HUDManager>();
        if (hud != null) hudCanvas = hud.GetComponent<Canvas>();
        if (hudCanvas == null) hudCanvas = FindObjectOfType<Canvas>();
        if (hudCanvas == null) return;

        uiConfettiRoot = new GameObject("UI_ConfettiOverlay", typeof(RectTransform));
        RectTransform rootRt = uiConfettiRoot.GetComponent<RectTransform>();
        rootRt.SetParent(hudCanvas.transform, false);
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;
        rootRt.SetAsLastSibling();

        uiPieces.Clear();
        for (int i = 0; i < 95; i++)
        {
            GameObject pieceGo = new GameObject("Confetti_" + i, typeof(RectTransform), typeof(Image));
            RectTransform rt = pieceGo.GetComponent<RectTransform>();
            rt.SetParent(rootRt, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(Random.Range(12f, 22f), Random.Range(7f, 13f));

            Image img = pieceGo.GetComponent<Image>();
            img.color = ConfettiColors[i % ConfettiColors.Length];
            img.raycastTarget = false;

            UiPiece piece = new UiPiece
            {
                rt = rt,
                pos = new Vector2(Random.Range(-960f, 960f), Random.Range(220f, 1150f)),
                vel = new Vector2(Random.Range(-45f, 45f), -Random.Range(180f, 360f)),
                rot = Random.Range(0f, 360f),
                rotSpeed = Random.Range(-220f, 220f),
                flipPhase = Random.Range(0f, Mathf.PI * 2f),
                flipSpeed = Random.Range(4f, 9f)
            };
            rt.anchoredPosition = piece.pos;
            uiPieces.Add(piece);
        }
    }
}
