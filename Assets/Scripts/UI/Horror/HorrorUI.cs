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
    static Sprite _needle;
    static Sprite _arrow;

    public static Vector2 PointerScreen()
    {
        if (UnityEngine.InputSystem.Mouse.current != null)
            return UnityEngine.InputSystem.Mouse.current.position.ReadValue();
        if (UnityEngine.InputSystem.Pointer.current != null)
            return UnityEngine.InputSystem.Pointer.current.position.ReadValue();
        return Input.mousePosition;
    }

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

    public static Sprite NeedleSprite
    {
        get
        {
            if (_needle != null) return _needle;
            const int w = 256;
            const int h = 32;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs(x - cx) / cx;
                    float ny = Mathf.Abs(y - cy) / cy;
                    float edge = 1f - nx;
                    float a = Mathf.Clamp01((edge - ny) * cy + 0.5f);
                    pixels[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            _needle = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return _needle;
        }
    }

    public static Sprite ArrowSprite
    {
        get
        {
            if (_arrow != null) return _arrow;
            const int size = 48;
            const float radius = 1.35f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            var pixels = new Color[size * size];
            var tip = new Vector2(23.5f, 37f);
            var bottom = new Vector2(23.5f, 10f);
            var left = new Vector2(15f, 28.5f);
            var right = new Vector2(32f, 28.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x, y);
                    float d = Mathf.Min(
                        DistToSegment(p, bottom, tip),
                        Mathf.Min(DistToSegment(p, tip, left), DistToSegment(p, tip, right)));
                    float a = Mathf.Clamp01(radius + 0.5f - d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            _arrow = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _arrow;
        }
    }

    static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        float t = lenSq > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
        return Vector2.Distance(p, a + t * ab);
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

    public static Image Sigil(Transform parent, float width, Sprite sprite = null)
    {
        var go = new GameObject("Sigil", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.sprite = sprite != null ? sprite : SigilSprite();
        img.preserveAspect = true;
        img.raycastTarget = false;
        float height = sprite != null ? width : width * 0.616f;
        var rt = Sized(go, parent, new Vector2(width, height));
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        return img;
    }

    public static MaskableGraphic Picture(Transform parent, float width, Texture texture)
    {
        var go = new GameObject("Logo", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        var img = go.GetComponent<RawImage>();
        img.texture = texture;
        img.color = Color.white;
        img.raycastTarget = false;

        var uv = ContentUv(texture);
        img.uvRect = uv;

        float srcW = texture != null ? texture.width * uv.width : width;
        float srcH = texture != null ? texture.height * uv.height : width;
        float height = srcW > 0.01f ? width * (srcH / srcW) : width;

        var rt = Sized(go, parent, new Vector2(width, height));
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        return img;
    }

    static Rect ContentUv(Texture texture)
    {
        var tex = texture as Texture2D;
        if (tex == null) return new Rect(0f, 0f, 1f, 1f);

        Color32[] pixels;
        try { pixels = tex.GetPixels32(); }
        catch { return new Rect(0.04f, 0.30f, 0.92f, 0.40f); }

        int w = tex.width;
        int h = tex.height;
        int minX = w;
        int minY = h;
        int maxX = -1;
        int maxY = -1;
        for (int i = 0; i < pixels.Length; i++)
        {
            var p = pixels[i];
            if (p.r < 20 && p.g < 20 && p.b < 20) continue;
            int x = i % w;
            int y = i / w;
            if (x < minX) minX = x;
            if (x > maxX) maxX = x;
            if (y < minY) minY = y;
            if (y > maxY) maxY = y;
        }

        if (maxX < minX) return new Rect(0f, 0f, 1f, 1f);

        int padX = Mathf.Max(8, (maxX - minX) / 30);
        int padY = Mathf.Max(8, (maxY - minY) / 20);
        minX = Mathf.Max(0, minX - padX);
        minY = Mathf.Max(0, minY - padY);
        maxX = Mathf.Min(w - 1, maxX + padX);
        maxY = Mathf.Min(h - 1, maxY + padY);

        return new Rect(
            minX / (float)w,
            minY / (float)h,
            (maxX - minX + 1) / (float)w,
            (maxY - minY + 1) / (float)h);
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

    public static void TweenPopupIn(GameObject target, float fromScale = 0.90f, float duration = 0.24f)
    {
        if (target == null) return;
        iTween.Stop(target);
        target.transform.localScale = Vector3.one;
        iTween.ScaleFrom(target, iTween.Hash(
            "scale", new Vector3(fromScale, fromScale, 1f),
            "time", duration,
            "easetype", iTween.EaseType.easeOutCubic,
            "ignoretimescale", true));
    }

    public static void TweenSlideUp(GameObject target, Vector2 restAnchoredPosition, float offsetY = -26f, float duration = 0.24f)
    {
        if (target == null) return;
        iTween.Stop(target);
        var rt = target.GetComponent<RectTransform>();
        if (rt != null)
            rt.anchoredPosition = restAnchoredPosition;
        iTween.MoveFrom(target, iTween.Hash(
            "position", target.transform.localPosition + new Vector3(0f, offsetY, 0f),
            "islocal", true,
            "time", duration,
            "easetype", iTween.EaseType.easeOutCubic,
            "ignoretimescale", true));
    }
}
