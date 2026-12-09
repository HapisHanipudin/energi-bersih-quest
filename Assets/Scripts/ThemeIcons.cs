using System.Collections.Generic;
using UnityEngine;

// Procedural anti-aliased 64x64 crisp white icons for the cartoon UI theme.
// Cached statically so each icon texture is generated at most once per session.
public static class ThemeIcons
{
    public enum IconKind
    {
        Star,
        Lock,
        Trophy,
        Coin,
        Sun,
        Wind,
        Drop,
        Bolt,
        Check,
        Cross,
        Gear,
        Home,
        Play,
        Save,
        Shop,
        User,
        Clock,
        Warning,
        List
    }

    private const int Size = 64;
    private static readonly Dictionary<IconKind, Sprite> Cache = new Dictionary<IconKind, Sprite>();

    public static Sprite Get(IconKind kind)
    {
        if (Cache.TryGetValue(kind, out var existing) && existing != null)
            return existing;

        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            name = "Icon_" + kind,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float half = Size * 0.5f;
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                // Normalized coords in [-1, 1]
                float nx = (x + 0.5f - half) / (half - 4f);
                float ny = (y + 0.5f - half) / (half - 4f);
                float d = EvalSdf(kind, nx, ny);
                float alpha = Mathf.Clamp01(0.5f - d * (half - 4f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        Cache[kind] = sprite;
        return sprite;
    }

    static float EvalSdf(IconKind kind, float x, float y)
    {
        switch (kind)
        {
            case IconKind.Star:
                return SdfStar5(x, y, 0.88f, 0.40f);

            case IconKind.Lock:
            {
                float body = SdfBox(x, y + 0.22f, 0.56f, 0.44f, 0.12f);
                float hole = SdfCircle(x, y + 0.18f, 0.11f);
                float keyhole = SdfBox(x, y + 0.30f, 0.055f, 0.14f, 0.03f);
                body = Mathf.Max(body, -Mathf.Min(hole, keyhole));
                float ring = Mathf.Abs(SdfCircle(x, y - 0.24f, 0.32f)) - 0.09f;
                float shackle = Mathf.Max(ring, -y + 0.18f);
                return Mathf.Min(body, shackle);
            }

            case IconKind.Trophy:
            {
                float cup = SdfBox(x, y - 0.22f, 0.42f * (0.72f + 0.28f * (y + 0.3f)), 0.42f, 0.12f);
                float handleL = Mathf.Max(Mathf.Abs(SdfCircle(x + 0.48f, y - 0.24f, 0.20f)) - 0.06f, x + 0.38f);
                float handleR = Mathf.Max(Mathf.Abs(SdfCircle(x - 0.48f, y - 0.24f, 0.20f)) - 0.06f, -x + 0.38f);
                float stem = SdfBox(x, y + 0.34f, 0.11f, 0.24f, 0.02f);
                float basePlate = SdfBox(x, y + 0.62f, 0.38f, 0.11f, 0.04f);
                return Mathf.Min(Mathf.Min(cup, stem), Mathf.Min(basePlate, Mathf.Min(handleL, handleR)));
            }

            case IconKind.Coin:
            {
                float outer = SdfCircle(x, y, 0.82f);
                float ring = Mathf.Abs(SdfCircle(x, y, 0.56f)) - 0.045f;
                float bar = SdfBox(x, y, 0.12f, 0.30f, 0.04f);
                float inner = Mathf.Min(ring, bar);
                return Mathf.Max(outer, -inner * 0.45f > 0f ? outer : outer); // solid coin with embossed ring cutout
            }

            case IconKind.Sun:
            {
                float core = SdfCircle(x, y, 0.42f);
                float rays = 10f;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * 0.25f;
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    float rx = x * ca + y * sa;
                    float ry = -x * sa + y * ca;
                    rays = Mathf.Min(rays, SdfBox(rx - 0.68f, ry, 0.14f, 0.06f, 0.04f));
                }
                return Mathf.Min(core, rays);
            }

            case IconKind.Wind:
            {
                float l1 = SdfSegment(x, y, -0.78f, 0.32f, 0.52f, 0.32f) - 0.08f;
                float c1 = Mathf.Max(Mathf.Abs(SdfCircle(x - 0.52f, y - 0.48f, 0.16f)) - 0.07f, -x + 0.42f);
                float l2 = SdfSegment(x, y, -0.82f, 0.00f, 0.72f, 0.00f) - 0.08f;
                float l3 = SdfSegment(x, y, -0.68f, -0.32f, 0.36f, -0.32f) - 0.08f;
                float c3 = Mathf.Max(Mathf.Abs(SdfCircle(x - 0.36f, y + 0.48f, 0.16f)) - 0.07f, -x + 0.26f);
                return Mathf.Min(Mathf.Min(l1, c1), Mathf.Min(l2, Mathf.Min(l3, c3)));
            }

            case IconKind.Drop:
            {
                float bulb = SdfCircle(x, y + 0.22f, 0.48f);
                float tip = SdfTriangle(x, y - 0.16f, new Vector2(-0.44f, -0.10f), new Vector2(0.44f, -0.10f), new Vector2(0f, 0.88f));
                return Mathf.Min(bulb, tip);
            }

            case IconKind.Bolt:
            {
                float top = SdfTriangle(x, y, new Vector2(-0.14f, 0.85f), new Vector2(0.44f, 0.85f), new Vector2(-0.36f, -0.08f));
                float mid = SdfBox(x, y + 0.02f, 0.32f, 0.10f, 0.02f);
                float bot = SdfTriangle(x, y, new Vector2(0.36f, 0.08f), new Vector2(-0.44f, -0.85f), new Vector2(0.14f, -0.85f));
                return Mathf.Min(top, Mathf.Min(mid, bot));
            }

            case IconKind.Check:
            {
                float s1 = SdfSegment(x, y, -0.62f, -0.02f, -0.16f, -0.48f) - 0.14f;
                float s2 = SdfSegment(x, y, -0.16f, -0.48f, 0.64f, 0.48f) - 0.14f;
                return Mathf.Min(s1, s2);
            }

            case IconKind.Cross:
            {
                float s1 = SdfSegment(x, y, -0.52f, -0.52f, 0.52f, 0.52f) - 0.14f;
                float s2 = SdfSegment(x, y, -0.52f, 0.52f, 0.52f, -0.52f) - 0.14f;
                return Mathf.Min(s1, s2);
            }

            case IconKind.Gear:
            {
                float ring = Mathf.Max(SdfCircle(x, y, 0.58f), -SdfCircle(x, y, 0.24f));
                float teeth = 10f;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * 0.25f;
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    float rx = x * ca + y * sa;
                    float ry = -x * sa + y * ca;
                    teeth = Mathf.Min(teeth, SdfBox(rx - 0.66f, ry, 0.14f, 0.11f, 0.03f));
                }
                return Mathf.Min(ring, teeth);
            }

            case IconKind.Home:
            {
                float roof = SdfTriangle(x, y, new Vector2(-0.82f, 0.08f), new Vector2(0.82f, 0.08f), new Vector2(0f, 0.78f));
                float body = SdfBox(x, y + 0.34f, 0.54f, 0.42f, 0.05f);
                float door = SdfBox(x, y + 0.52f, 0.16f, 0.24f, 0.03f);
                return Mathf.Max(Mathf.Min(roof, body), -door);
            }

            case IconKind.Play:
                return SdfTriangle(x, y, new Vector2(-0.46f, -0.64f), new Vector2(-0.46f, 0.64f), new Vector2(0.68f, 0f));

            case IconKind.Save:
            {
                float outer = SdfBox(x, y, 0.72f, 0.72f, 0.10f);
                float label = SdfBox(x, y + 0.34f, 0.44f, 0.26f, 0.04f);
                float slot = SdfBox(x, y - 0.42f, 0.34f, 0.22f, 0.04f);
                return Mathf.Max(outer, -Mathf.Min(label, slot));
            }

            case IconKind.Shop:
            {
                float bag = SdfBox(x, y + 0.16f, 0.58f, 0.52f, 0.10f);
                float handle = Mathf.Max(Mathf.Abs(SdfCircle(x, y - 0.34f, 0.28f)) - 0.08f, -y + 0.30f);
                float plusV = SdfBox(x, y + 0.16f, 0.08f, 0.24f, 0.02f);
                float plusH = SdfBox(x, y + 0.16f, 0.24f, 0.08f, 0.02f);
                return Mathf.Max(Mathf.Min(bag, handle), -Mathf.Min(plusV, plusH));
            }

            case IconKind.User:
            {
                float head = SdfCircle(x, y - 0.32f, 0.30f);
                float shoulders = Mathf.Max(SdfCircle(x, y + 0.72f, 0.68f), -y - 0.74f);
                return Mathf.Min(head, shoulders);
            }

            case IconKind.Clock:
            {
                float ring = Mathf.Abs(SdfCircle(x, y, 0.72f)) - 0.10f;
                float h1 = SdfSegment(x, y, 0f, 0f, 0f, 0.44f) - 0.08f;
                float h2 = SdfSegment(x, y, 0f, 0f, 0.36f, -0.14f) - 0.08f;
                return Mathf.Min(ring, Mathf.Min(h1, h2));
            }

            case IconKind.Warning:
            {
                float tri = SdfTriangle(x, y, new Vector2(-0.78f, -0.62f), new Vector2(0.78f, -0.62f), new Vector2(0f, 0.78f));
                float bar = SdfBox(x, y - 0.06f, 0.08f, 0.28f, 0.04f);
                float dot = SdfCircle(x, y + 0.40f, 0.09f);
                return Mathf.Max(tri, -Mathf.Min(bar, dot));
            }

            case IconKind.List:
            {
                float r1 = SdfBox(x - 0.14f, y - 0.44f, 0.56f, 0.11f, 0.05f);
                float r2 = SdfBox(x - 0.14f, y, 0.56f, 0.11f, 0.05f);
                float r3 = SdfBox(x - 0.14f, y + 0.44f, 0.56f, 0.11f, 0.05f);
                float d1 = SdfCircle(x + 0.60f, y - 0.44f, 0.11f);
                float d2 = SdfCircle(x + 0.60f, y, 0.11f);
                float d3 = SdfCircle(x + 0.60f, y + 0.44f, 0.11f);
                return Mathf.Min(Mathf.Min(r1, Mathf.Min(r2, r3)), Mathf.Min(d1, Mathf.Min(d2, d3)));
            }
        }
        return 1f;
    }

    static float SdfCircle(float x, float y, float r) => Mathf.Sqrt(x * x + y * y) - r;

    static float SdfBox(float x, float y, float bx, float by, float r)
    {
        float qx = Mathf.Abs(x) - (bx - r);
        float qy = Mathf.Abs(y) - (by - r);
        return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    static float SdfSegment(float px, float py, float ax, float ay, float bx, float by)
    {
        float pax = px - ax, pay = py - ay;
        float bax = bx - ax, bay = by - ay;
        float h = Mathf.Clamp01((pax * bax + pay * bay) / Mathf.Max(0.0001f, bax * bax + bay * bay));
        float dx = pax - bax * h, dy = pay - bay * h;
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    static float SdfTriangle(float px, float py, Vector2 p0, Vector2 p1, Vector2 p2)
    {
        Vector2 p = new Vector2(px, py);
        Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
        Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
        Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
        Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
        Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
        float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
        Vector2 d = Vector2.Min(
            Vector2.Min(new Vector2(pq0.sqrMagnitude, s * (v0.x * e0.y - v0.y * e0.x)),
                        new Vector2(pq1.sqrMagnitude, s * (v1.x * e1.y - v1.y * e1.x))),
            new Vector2(pq2.sqrMagnitude, s * (v2.x * e2.y - v2.y * e2.x)));
        return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
    }

    static float SdfStar5(float x, float y, float r, float rf)
    {
        // Inigo Quilez 5-point star SDF (upright)
        Vector2 k1 = new Vector2(0.809016994375f, -0.587785252292f);
        Vector2 k2 = new Vector2(-k1.x, k1.y);
        Vector2 p = new Vector2(Mathf.Abs(x), y);
        p -= 2f * Mathf.Max(Vector2.Dot(k1, p), 0f) * k1;
        p -= 2f * Mathf.Max(Vector2.Dot(k2, p), 0f) * k2;
        p.x = Mathf.Abs(p.x);
        p.y -= r;
        Vector2 ba = rf * new Vector2(-k1.y, k1.x) - new Vector2(0f, 1f);
        float h = Mathf.Clamp(Vector2.Dot(p, ba) / Vector2.Dot(ba, ba), 0f, r);
        return (p - ba * h).magnitude * Mathf.Sign(p.y * ba.x - p.x * ba.y);
    }
}
