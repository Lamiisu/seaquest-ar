using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Pembantu membuat UI bergaya web (warna, kartu membulat berbingkai, tombol pil).</summary>
public static class UiKit
{
    public static readonly Color Navy = Hex("0A2A4A");
    public static readonly Color Coral = Hex("FF6B4A");
    public static readonly Color CoralDark = Hex("C24A36");
    public static readonly Color Cream = Hex("F6EFE2");
    public static readonly Color Cream2 = Hex("EFE1CB");
    public static readonly Color Sun = Hex("FFD08A");
    public static readonly Color Ok = Hex("2E9E6B");
    public static readonly Color OkBg = Hex("D8F5E6");
    public static readonly Color Bad = Hex("D64545");
    public static readonly Color BadBg = Hex("FBE0E0");

    private static Sprite _round, _circle, _sea;

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out Color c);
        return c;
    }

    // dari aset supaya tersimpan di scene; dibuat dari kode kalau asetnya belum ada
    public static Sprite Round => _round != null ? _round : _round = Book.Sprite("bundar") ?? MakeRounded(96, 40);
    public static Sprite Circle => _circle != null ? _circle : _circle = Book.Sprite("lingkaran") ?? MakeRounded(128, 64);

    /// <summary>Gradasi laut seperti latar web.</summary>
    public static Sprite Sea
    {
        get
        {
            if (_sea != null) return _sea;
            var tex = new Texture2D(1, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color[] stops = { Hex("173F73"), Hex("1F6FB0"), Hex("3AA3D8"), Hex("7FD3F0") };
            float[] at = { 0f, 0.25f, 0.65f, 1f };
            for (int y = 0; y < 256; y++)
            {
                float t = y / 255f;
                int k = t < at[1] ? 0 : t < at[2] ? 1 : 2;
                tex.SetPixel(0, y, Color.Lerp(stops[k], stops[k + 1], Mathf.InverseLerp(at[k], at[k + 1], t)));
            }
            tex.Apply();
            return _sea = Sprite.Create(tex, new Rect(0, 0, 1, 256), new Vector2(0.5f, 0.5f));
        }
    }

    private static Sprite MakeRounded(int size, int radius)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius), 0f);
            float dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius), 0f);
            float a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply();
        float b = Mathf.Min(radius, size / 2 - 1);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(b, b, b, b));
    }

    public static RectTransform Node(string name, Transform parent, params Type[] extra)
    {
        var go = new GameObject(name, typeof(RectTransform));
        foreach (Type t in extra) go.AddComponent(t);
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    public static RectTransform Fill(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
        return rt;
    }

    public static Image Img(RectTransform rt, Sprite sprite, Color color)
    {
        Image img = rt.gameObject.GetComponent<Image>();
        if (img == null) img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = sprite == Round ? Image.Type.Sliced : Image.Type.Simple;
        return img;
    }

    public static VerticalLayoutGroup Column(RectTransform rt, float spacing, int padX = 0, int padY = 0,
        TextAnchor align = TextAnchor.UpperCenter)
    {
        var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.padding = new RectOffset(padX, padX, padY, padY);
        v.childAlignment = align;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        return v;
    }

    public static HorizontalLayoutGroup Row(RectTransform rt, float spacing, int pad = 0)
    {
        var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.padding = new RectOffset(pad, pad, pad, pad);
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = true;
        h.childForceExpandHeight = false;
        return h;
    }

    public static LayoutElement Size(Component c, float height, float width = -1)
    {
        LayoutElement le = c.gameObject.GetComponent<LayoutElement>();
        if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
        if (height >= 0) le.minHeight = le.preferredHeight = height;
        if (width >= 0) { le.minWidth = le.preferredWidth = width; le.flexibleWidth = 0; }
        return le;
    }

    public static TMP_Text Label(Transform parent, string text, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = false)
    {
        RectTransform rt = Node("Text", parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        Book.Font(t, bold ? Book.Strong : Book.Body);
        t.raycastTarget = false;
        return t;
    }

    /// <summary>Kartu membulat seperti kartu di halaman buku. Mengembalikan tempat isinya.</summary>
    public static RectTransform Card(Transform parent, string name, Color fill, float spacing, int pad,
        float border = 6f, TextAnchor align = TextAnchor.UpperCenter)
    {
        RectTransform card = Node(name, parent);
        Book.Shape(card.gameObject.AddComponent<Image>(), "kartu", fill);
        Column(card, spacing, pad, pad + 6, align);
        return card;
    }

    public static Button Pill(Transform parent, string text, Color fill, Color textColor, Action onClick,
        float height = 110f, float fontSize = 42f)
    {
        RectTransform pill = Node("Btn", parent);
        var face = pill.gameObject.AddComponent<Image>();
        Book.Shape(face, "tombol", fill);
        Size(pill, height);
        TMP_Text t = Label(pill, text, fontSize, textColor, TextAlignmentOptions.Center, true);
        Fill(t.rectTransform, 20, 10, 20, 4);
        t.enableAutoSizing = true;
        t.fontSizeMax = fontSize;
        t.fontSizeMin = 22f;
        var b = pill.gameObject.AddComponent<Button>();
        b.targetGraphic = face;
        ColorBlock colors = b.colors;
        colors.highlightedColor = colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.86f, 0.86f, 0.86f);
        colors.disabledColor = new Color(1f, 1f, 1f, 0.75f);
        b.colors = colors;
        if (onClick != null) b.onClick.AddListener(() => onClick());
        pill.gameObject.AddComponent<ButtonScaleFeedback>();
        return b;
    }

    /// <summary>Ganti warna muka tombol.</summary>
    public static void Recolor(Button b, Color fill, Color border)
    {
        b.GetComponent<Image>().color = fill;
    }
}
