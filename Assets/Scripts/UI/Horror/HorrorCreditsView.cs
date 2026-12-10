using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the Main Menu Credits screen and shares canonical credit entries + UMN logo card
/// with EndingScreenSequence (SRP / DRY).
/// </summary>
public static class HorrorCreditsView
{
    [Serializable]
    public struct CreditEntry
    {
        public string memberName;
        [TextArea(2, 6)]
        public string roles;
    }

    public static CreditEntry[] CreateDefaultEntries() => new[]
    {
        new CreditEntry
        {
            memberName = "Darren .",
            roles = "Project Manager,\nLogic Developer,\nStory Writer and Editor,\nBGM Composer"
        },
        new CreditEntry
        {
            memberName = "Andreas Rahardian",
            roles = "Lead Game Designer,\nBackend Developer,\nStory Writer"
        },
        new CreditEntry
        {
            memberName = "Louis Alexander Putra Andreas",
            roles = "Gameplay Programmer,\nUI Designer"
        },
        new CreditEntry
        {
            memberName = "Wilbert Lincoln",
            roles = "Assets General Manager,\nLead Asset Designer"
        }
    };

    public static Texture2D LoadUmnLogo(Texture2D overrideLogo = null)
    {
        return overrideLogo != null ? overrideLogo : Resources.Load<Texture2D>("HorrorUI/umn_logo");
    }

    public static GameObject CreateLogoCard(Transform parent, Texture2D logo, float maxLogoHeight, float padding)
    {
        if (logo == null) return null;

        float aspect = logo.height > 0 ? logo.width / (float)logo.height : 1f;
        Vector2 logoSize = new Vector2(maxLogoHeight * aspect, maxLogoHeight);
        Vector2 cardSize = logoSize + new Vector2(padding * 2f, padding * 2f);

        var rootGo = new GameObject("CreditsLogoCard", typeof(RectTransform), typeof(CanvasGroup));
        var rootRt = HorrorUI.Sized(rootGo, parent, cardSize);
        rootRt.anchorMin = rootRt.anchorMax = new Vector2(0.5f, 0.5f);
        rootRt.anchoredPosition = Vector2.zero;

        var cardBg = new GameObject("LogoBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var bgImg = cardBg.GetComponent<Image>();
        bgImg.sprite = HorrorUI.WhiteSprite;
        bgImg.color = new Color(0.95f, 0.96f, 0.98f, 1f);
        bgImg.raycastTarget = false;
        HorrorUI.Stretch(cardBg, rootRt);

        var outline = cardBg.AddComponent<Outline>();
        outline.effectColor = HorrorUI.Line;
        outline.effectDistance = new Vector2(2f, -2f);

        var logoGo = new GameObject("UMNLogo", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        var logoRt = HorrorUI.Sized(logoGo, rootRt, logoSize);
        logoRt.anchorMin = logoRt.anchorMax = new Vector2(0.5f, 0.5f);
        logoRt.anchoredPosition = Vector2.zero;

        var rawImg = logoGo.GetComponent<RawImage>();
        rawImg.texture = logo;
        rawImg.color = Color.white;
        rawImg.raycastTarget = false;

        return rootGo;
    }

    public static GameObject Build(Transform parent)
    {
        var creditsView = new GameObject("CreditsView", typeof(RectTransform));
        HorrorUI.Stretch(creditsView, parent);

        var topCenter = new Vector2(0.5f, 1f);
        var center = new Vector2(0.5f, 0.5f);

        CreateLabel(creditsView.transform, "Header", "CREDITS", 34f, HorrorUI.Active,
            TextAlignmentOptions.Center, 36f, topCenter, center, new Vector2(0f, -105f), new Vector2(1200f, 56f));

        BuildDivider(creditsView.transform, topCenter, center, new Vector2(0f, -152f));

        CreditEntry[] entries = CreateDefaultEntries();
        Vector2[] cardPositions =
        {
            new Vector2(-380f, -215f),
            new Vector2(380f, -215f),
            new Vector2(-380f, -455f),
            new Vector2(380f, -455f)
        };

        for (int i = 0; i < entries.Length && i < cardPositions.Length; i++)
            CreateCreditCard(creditsView.transform, i, entries[i], cardPositions[i]);

        Texture2D logo = LoadUmnLogo();
        GameObject logoCard = CreateLogoCard(creditsView.transform, logo, 152f, 22f);
        if (logoCard != null)
        {
            var logoRt = logoCard.GetComponent<RectTransform>();
            logoRt.anchorMin = logoRt.anchorMax = topCenter;
            logoRt.pivot = center;
            logoRt.anchoredPosition = new Vector2(0f, -765f);
        }

        creditsView.SetActive(false);
        return creditsView;
    }

    private static void BuildDivider(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos)
    {
        var divider = new GameObject("HeaderDivider", typeof(RectTransform));
        var divRt = divider.GetComponent<RectTransform>();
        divRt.SetParent(parent, false);
        divRt.anchorMin = divRt.anchorMax = anchor;
        divRt.pivot = pivot;
        divRt.anchoredPosition = pos;
        divRt.sizeDelta = new Vector2(600f, 12f);

        var center = new Vector2(0.5f, 0.5f);
        var dividerRule = new Color(1f, 1f, 1f, 0.16f);
        CreateBox(divRt, "RuleLeft", dividerRule, center, center, new Vector2(-148f, 0f), new Vector2(258f, 1f));
        var diamond = CreateBox(divRt, "Diamond", new Color(1f, 1f, 1f, 0.78f), center, center, Vector2.zero, new Vector2(5f, 5f));
        diamond.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
        CreateBox(divRt, "RuleRight", dividerRule, center, center, new Vector2(148f, 0f), new Vector2(258f, 1f));
    }

    private static void CreateCreditCard(Transform parent, int index, CreditEntry entry, Vector2 pos)
    {
        var cardGo = new GameObject($"CreditCard_{index}", typeof(RectTransform));
        var cardRt = cardGo.GetComponent<RectTransform>();
        cardRt.SetParent(parent, false);
        cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 1f);
        cardRt.pivot = new Vector2(0.5f, 1f);
        cardRt.anchoredPosition = pos;
        cardRt.sizeDelta = new Vector2(660f, 210f);

        var topCenter = new Vector2(0.5f, 1f);
        var nameTmp = CreateLabel(cardRt, "Name", entry.memberName, 24f, HorrorUI.Active,
            TextAlignmentOptions.Center, 4f, topCenter, topCenter, new Vector2(0f, 0f), new Vector2(640f, 36f));
        nameTmp.fontWeight = FontWeight.SemiBold;

        CreateBox(cardRt, "Rule", HorrorUI.Line, topCenter, topCenter, new Vector2(0f, -44f), new Vector2(360f, 1f));

        var rolesTmp = CreateLabel(cardRt, "Roles", entry.roles, 17f, HorrorUI.Muted,
            TextAlignmentOptions.Top, 1.5f, topCenter, topCenter, new Vector2(0f, -58f), new Vector2(640f, 140f));
        rolesTmp.textWrappingMode = TextWrappingModes.Normal;
        rolesTmp.lineSpacing = 8f;
    }

    private static TextMeshProUGUI CreateLabel(
        Transform parent,
        string name,
        string text,
        float size,
        Color color,
        TextAlignmentOptions align,
        float spacing,
        Vector2 anchor,
        Vector2 pivot,
        Vector2 pos,
        Vector2 boxSize)
    {
        var tmp = HorrorUI.Label(parent, name, text, size, color, align, spacing, stretch: false);
        var rt = tmp.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = boxSize;
        return tmp;
    }

    private static Image CreateBox(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var img = go.GetComponent<Image>();
        img.sprite = HorrorUI.WhiteSprite;
        img.color = color;
        img.raycastTarget = false;
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return img;
    }
}
