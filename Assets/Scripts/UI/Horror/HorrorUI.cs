using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class HorrorUI
{
    public static readonly Color Bg = Color.black;
    public static readonly Color Idle = new(0.706f, 0.745f, 0.765f, 0.5f);
    public static readonly Color Active = new(0.957f, 0.965f, 0.957f, 0.98f);
    public static readonly Color Muted = new(0.855f, 0.886f, 0.894f, 0.68f);
    public static readonly Color Dim = new(1f, 1f, 1f, 0.44f);
    public static readonly Color Line = new(1f, 1f, 1f, 0.14f);
    public static readonly Color Panel = new(0f, 0f, 0f, 0.82f);

    public static TMP_FontAsset Font
    {
        get
        {
            if (_font == null)
                _font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            return _font;
        }
    }

    static TMP_FontAsset _font;
    static Sprite _sigil;
    static Sprite _white;

    public static Sprite WhiteSprite
    {
        get
        {
            if (_white != null) return _white;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            _white = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 100f);
            return _white;
        }
    }

    public static RectTransform Stretch(GameObject go, Transform parent)
    {
        var rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        return rt;
    }

    public static RectTransform Sized(GameObject go, Transform parent, Vector2 size)
    {
        var rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;
        return rt;
    }

    public static Image Image(Transform parent, string name, Color color, bool raycast = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.sprite = WhiteSprite;
        img.color = color;
        img.raycastTarget = raycast;
        Stretch(go, parent);
        return img;
    }

    public static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center, float spacing = 8f, bool stretch = true)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (Font != null) tmp.font = Font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontWeight = FontWeight.Light;
        tmp.color = color;
        tmp.alignment = align;
        tmp.characterSpacing = spacing;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        if (stretch) Stretch(go, parent);
        else go.transform.SetParent(parent, false);
        return tmp;
    }

    public static Canvas Overlay(string name, int sortOrder)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    public static void FitExistingCanvas(Canvas canvas)
    {
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) return;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    public static void HideChildren(Transform root)
    {
        for (int i = 0; i < root.childCount; i++)
            root.GetChild(i).gameObject.SetActive(false);
    }

    public static Sprite SigilSprite()
    {
        if (_sigil != null) return _sigil;
        const int w = 240;
        const int h = 148;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        var pixels = new Color[w * h];
        var white = new Color(0.91f, 0.925f, 0.922f, 0.92f);
        var dark = new Color(0.102f, 0.169f, 0.239f, 1f);

        Vector2[] figure =
        {
            new(60f, 22f), new(70f, 36f), new(63.5f, 45f), new(65.5f, 64f),
            new(54.5f, 64f), new(56.5f, 45f), new(50f, 36f)
        };

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float sx = x / (float)(w - 1) * 120f;
                float sy = (h - 1 - y) / (float)(h - 1) * 74f;
                float dx = (sx - 60f) / 52f;
                float dy = (sy - 36.5f) / 27.5f;
                bool inEye = dx * dx + dy * dy <= 1f;
                Color c = Color.clear;
                if (inEye)
                    c = Inside(figure, new Vector2(sx, sy)) ? dark : white;
                pixels[y * w + x] = c;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        _sigil = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return _sigil;
    }

    public static Image Sigil(Transform parent, float width)
    {
        var go = new GameObject("Sigil", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.sprite = SigilSprite();
        img.preserveAspect = true;
        img.raycastTarget = false;
        var rt = Sized(go, parent, new Vector2(width, width * 0.616f));
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        return img;
    }

    static bool Inside(Vector2[] poly, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            var a = poly[i];
            var b = poly[j];
            if (((a.y > p.y) != (b.y > p.y)) &&
                p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y + 0.0001f) + a.x)
                inside = !inside;
        }
        return inside;
    }
}
