using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the Key Controls reference screen for HorrorMenuController (SRP).
/// </summary>
public static class HorrorControlsView
{
    private struct KeyToken
    {
        public string Text;
        public bool IsArrow;
        public float ArrowRotation;

        public static KeyToken Key(string text) => new() { Text = text };
        public static KeyToken Arrow(float rotation) => new() { IsArrow = true, ArrowRotation = rotation };
    }

    private struct ControlRow
    {
        public string Label;
        public string Subtitle;
        public KeyToken[] Keys;

        public ControlRow(string label, params KeyToken[] keys)
        {
            Label = label;
            Subtitle = null;
            Keys = keys;
        }

        public ControlRow(string label, string subtitle, params KeyToken[] keys)
        {
            Label = label;
            Subtitle = subtitle;
            Keys = keys;
        }
    }

    public static GameObject Build(Transform parent)
    {
        var controlsView = new GameObject("ControlsView", typeof(RectTransform));
        HorrorUI.Stretch(controlsView, parent);

        var topCenter = new Vector2(0.5f, 1f);
        var center = new Vector2(0.5f, 0.5f);

        CreateUiLabel(controlsView.transform, "Header", "KEY  CONTROLS", 34f, HorrorUI.Active, TextAlignmentOptions.Center, 36f, topCenter, center, new Vector2(0f, -125f), new Vector2(1200f, 56f));

        var divider = new GameObject("HeaderDivider", typeof(RectTransform));
        var divRt = divider.GetComponent<RectTransform>();
        divRt.SetParent(controlsView.transform, false);
        divRt.anchorMin = divRt.anchorMax = topCenter;
        divRt.pivot = center;
        divRt.anchoredPosition = new Vector2(0f, -172f);
        divRt.sizeDelta = new Vector2(600f, 12f);

        var dividerRule = new Color(1f, 1f, 1f, 0.16f);
        CreateUiBox(divRt, "RuleLeft", dividerRule, center, center, new Vector2(-148f, 0f), new Vector2(258f, 1f));
        var diamond = CreateUiBox(divRt, "Diamond", new Color(1f, 1f, 1f, 0.78f), center, center, Vector2.zero, new Vector2(5f, 5f));
        diamond.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
        CreateUiBox(divRt, "RuleRight", dividerRule, center, center, new Vector2(148f, 0f), new Vector2(258f, 1f));

        CreateControlsSection(controlsView.transform, "01", "MOVEMENT", new Vector2(-860f, -280f), 810f, 220f, new[]
        {
            new ControlRow("WALK FORWARD", KeyToken.Key("W"), KeyToken.Arrow(0f)),
            new ControlRow("WALK BACKWARD", KeyToken.Key("S"), KeyToken.Arrow(180f)),
            new ControlRow("TURN LEFT", KeyToken.Key("A"), KeyToken.Arrow(90f)),
            new ControlRow("TURN RIGHT", KeyToken.Key("D"), KeyToken.Arrow(-90f))
        });

        CreateControlsSection(controlsView.transform, "02", "ENVIRONMENT INTERACTION", new Vector2(-860f, -616f), 810f, 220f, new[]
        {
            new ControlRow("INTERACT WHEN A UI POP UP APPEARS", "OPEN DOORS · COLLECT KEYS · READ NOTES · ACTIVATE ELEVATOR", KeyToken.Key("E"))
        });

        CreateControlsSection(controlsView.transform, "03", "PAUSE MENU", new Vector2(50f, -280f), 810f, 220f, new[]
        {
            new ControlRow("TOGGLE PAUSE MENU", KeyToken.Key("ESC"), KeyToken.Key("P")),
            new ControlRow("NAVIGATE MENU", KeyToken.Key("W"), KeyToken.Key("S")),
            new ControlRow("SELECT HIGHLIGHTED OPTION", KeyToken.Key("ENTER"), KeyToken.Key("LMB")),
            new ControlRow("RETURN TO PREVIOUS SCREEN", KeyToken.Key("ESC"))
        });

        CreateControlsSection(controlsView.transform, "04", "INVENTORY", new Vector2(50f, -616f), 480f, 132f, new[]
        {
            new ControlRow("TOGGLE INVENTORY", KeyToken.Key("I")),
            new ControlRow("USE SELECTED ITEM", KeyToken.Key("F")),
            new ControlRow("CLOSE INVENTORY", KeyToken.Key("ESC"))
        });

        controlsView.SetActive(false);
        return controlsView;
    }

    private static void CreateControlsSection(Transform root, string number, string title, Vector2 pos, float ruleWidth, float textOffset, ControlRow[] rows)
    {
        var sectionGo = new GameObject("Section_" + number, typeof(RectTransform));
        var secRt = sectionGo.GetComponent<RectTransform>();
        secRt.SetParent(root, false);
        secRt.anchorMin = secRt.anchorMax = new Vector2(0.5f, 1f);
        secRt.pivot = new Vector2(0f, 1f);
        secRt.anchoredPosition = pos;
        secRt.sizeDelta = new Vector2(ruleWidth, 340f);

        var topLeft = new Vector2(0f, 1f);
        var midLeft = new Vector2(0f, 0.5f);

        CreateUiLabel(secRt, "Number", number, 13f, HorrorUI.Dim, TextAlignmentOptions.Left, 2f, topLeft, midLeft, new Vector2(0f, -14f), new Vector2(44f, 24f));
        CreateUiLabel(secRt, "Title", title, 15.5f, HorrorUI.Active, TextAlignmentOptions.Left, 8f, topLeft, midLeft, new Vector2(56f, -14f), new Vector2(ruleWidth - 56f, 26f));
        CreateUiBox(secRt, "Rule", HorrorUI.Line, topLeft, midLeft, new Vector2(0f, -40f), new Vector2(ruleWidth, 1f));

        for (int i = 0; i < rows.Length; i++)
            CreateControlRow(secRt, -88f - i * 64f, ruleWidth, textOffset, rows[i]);
    }

    private static void CreateControlRow(Transform section, float y, float width, float textOffset, ControlRow row)
    {
        var rowGo = new GameObject("Row", typeof(RectTransform));
        var rowRt = rowGo.GetComponent<RectTransform>();
        rowRt.SetParent(section, false);
        rowRt.anchorMin = rowRt.anchorMax = new Vector2(0f, 1f);
        rowRt.pivot = new Vector2(0f, 0.5f);
        rowRt.anchoredPosition = new Vector2(0f, y);
        rowRt.sizeDelta = new Vector2(width, 48f);

        var midLeft = new Vector2(0f, 0.5f);
        var slashColor = new Color(1f, 1f, 1f, 0.35f);
        float x = 0f;

        for (int i = 0; i < row.Keys.Length; i++)
        {
            if (i > 0)
            {
                CreateUiLabel(rowRt, "Slash", "/", 13f, slashColor, TextAlignmentOptions.Center, 0f, midLeft, midLeft, new Vector2(x + 8f, 0f), new Vector2(16f, 42f));
                x += 32f;
            }
            CreateKeyBox(rowRt, row.Keys[i], midLeft, midLeft, new Vector2(x, 0f), out float boxW);
            x += boxW;
        }

        var descColor = new Color(0.855f, 0.886f, 0.894f, 0.78f);
        float descW = width - textOffset;
        if (string.IsNullOrEmpty(row.Subtitle))
        {
            CreateUiLabel(rowRt, "Desc", row.Label, 15f, descColor, TextAlignmentOptions.Left, 2.5f, midLeft, midLeft, new Vector2(textOffset, 0f), new Vector2(descW, 42f));
        }
        else
        {
            CreateUiLabel(rowRt, "Desc", row.Label, 15f, descColor, TextAlignmentOptions.Left, 2.5f, midLeft, midLeft, new Vector2(textOffset, 9f), new Vector2(descW, 24f));
            CreateUiLabel(rowRt, "Sub", row.Subtitle, 10.5f, HorrorUI.Dim, TextAlignmentOptions.Left, 1.5f, midLeft, midLeft, new Vector2(textOffset, -12f), new Vector2(descW, 20f));
        }
    }

    private static RectTransform CreateKeyBox(Transform parent, KeyToken token, Vector2 anchor, Vector2 pivot, Vector2 pos, out float width)
    {
        width = token.IsArrow || token.Text.Length <= 1
            ? 42f
            : token.Text == "ENTER" ? 90f : token.Text == "LMB" ? 64f : 62f;

        var outer = CreateUiBox(parent, "Key_" + (token.IsArrow ? "Arrow" : token.Text), new Color(1f, 1f, 1f, 0.28f), anchor, pivot, pos, new Vector2(width, 42f));
        var inner = CreateUiBox(outer.transform, "Fill", new Color(0.03f, 0.03f, 0.03f, 1f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        var innerRt = HorrorUI.Stretch(inner.gameObject, outer.transform);
        innerRt.offsetMin = new Vector2(1f, 1f);
        innerRt.offsetMax = new Vector2(-1f, -1f);

        var center = new Vector2(0.5f, 0.5f);
        if (token.IsArrow)
        {
            var arrow = CreateUiBox(inner.transform, "Arrow", HorrorUI.Active, center, center, Vector2.zero, new Vector2(16f, 16f), HorrorUI.ArrowSprite);
            arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, token.ArrowRotation);
        }
        else
        {
            HorrorUI.Label(inner.transform, "KeyLabel", token.Text, 13.5f, HorrorUI.Active, TextAlignmentOptions.Center, 4f, true);
        }

        return outer.rectTransform;
    }

    private static Image CreateUiBox(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Sprite sprite = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var img = go.GetComponent<Image>();
        img.sprite = sprite != null ? sprite : HorrorUI.WhiteSprite;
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

    private static TextMeshProUGUI CreateUiLabel(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align, float spacing, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
    {
        var tmp = HorrorUI.Label(parent, name, text, size, color, align, spacing, false);
        var rt = tmp.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        return tmp;
    }
}
