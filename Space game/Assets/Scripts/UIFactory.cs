using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Small helpers for building the game's UI from code with one consistent style.
public static class UIFactory
{
    public static readonly Color PanelColor = new Color(0.04f, 0.06f, 0.09f, 0.82f);
    public static readonly Color OverlayColor = new Color(0.01f, 0.02f, 0.04f, 0.7f);
    public static readonly Color AccentColor = new Color(0.36f, 0.84f, 1f);
    public static readonly Color TextColor = new Color(0.93f, 0.96f, 1f);
    public static readonly Color MutedColor = new Color(0.6f, 0.68f, 0.76f);
    public static readonly Color WarningColor = new Color(1f, 0.7f, 0.25f);
    public static readonly Color DangerColor = new Color(1f, 0.32f, 0.3f);
    public static readonly Color DarkTextColor = new Color(0.03f, 0.06f, 0.1f);

    private static readonly Color ButtonColor = new Color(1f, 1f, 1f, 0.07f);

    private static Sprite circleSprite;

    public static RectTransform CreateRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    public static RectTransform Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    // Anchors and pivots the rect at the same point, e.g. (0, 1) for top-left.
    public static RectTransform Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    public static Image CreateImage(string name, Transform parent, Color color)
    {
        var image = CreateRect(name, parent).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Left, FontStyles style = FontStyles.Normal, float spacing = 0f)
    {
        var label = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.fontStyle = style;
        label.characterSpacing = spacing;
        label.raycastTarget = false;
        return label;
    }

    public static Button CreateButton(Transform parent, string text, UnityAction onClick, bool primary = false)
    {
        Image background = CreateImage(text + " Button", parent, Color.white);
        background.raycastTarget = true;
        SetHeight(background, 58f);

        var button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() =>
        {
            AudioManager.Play(Sfx.UIClick);
            // Don't keep the button selected, or Space/Enter would press it again.
            if (UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        });
        button.onClick.AddListener(onClick);
        background.gameObject.AddComponent<UIButtonSounds>();

        TextMeshProUGUI label = CreateText("Label", background.transform, text.ToUpperInvariant(), 22f, TextColor,
            TextAlignmentOptions.Center, FontStyles.Bold, 6f);
        Stretch(label.rectTransform);

        SetButtonStyle(button, primary);
        return button;
    }

    // Primary buttons are filled with the accent colour, the rest are subtle until hovered.
    public static void SetButtonStyle(Button button, bool primary)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = primary ? AccentColor : ButtonColor;
        colors.highlightedColor = primary ? Color.white : WithAlpha(AccentColor, 0.35f);
        colors.pressedColor = primary ? WithAlpha(AccentColor, 0.7f) : WithAlpha(AccentColor, 0.55f);
        colors.selectedColor = colors.normalColor;
        colors.disabledColor = WithAlpha(ButtonColor, 0.03f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        var label = button.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null)
            label.color = primary ? DarkTextColor : TextColor;
    }

    // A small ON/OFF button for settings rows.
    public static Button CreateSwitch(Transform parent, UnityAction onClick)
    {
        Button button = CreateButton(parent, "On", onClick);
        SetHeight(button, 40f);
        SetWidth(button, 92f);
        button.GetComponentInChildren<TextMeshProUGUI>().fontSize = 18f;
        return button;
    }

    public static Slider CreateSlider(Transform parent, float value, UnityAction<float> onChanged)
    {
        // Invisible background so the whole row height can be clicked, not just the thin track.
        Image hitArea = CreateImage("Slider", parent, Color.clear);
        hitArea.raycastTarget = true;
        RectTransform root = hitArea.rectTransform;
        SetHeight(root, 40f);
        root.GetComponent<LayoutElement>().flexibleWidth = 1f;

        RectTransform track = CreateImage("Track", root, new Color(1f, 1f, 1f, 0.12f)).rectTransform;
        CenterLine(track, 6f);

        RectTransform fillArea = CreateRect("Fill Area", root);
        CenterLine(fillArea, 6f);
        Image fill = CreateImage("Fill", fillArea, AccentColor);
        Stretch(fill.rectTransform);

        // Inset by half the handle width so the handle stays on the track at 0% and 100%.
        RectTransform handleArea = Stretch(CreateRect("Handle Area", root));
        handleArea.offsetMin = new Vector2(11f, 0f);
        handleArea.offsetMax = new Vector2(-11f, 0f);
        Image handle = CreateImage("Handle", handleArea, Color.white);
        handle.sprite = GetCircleSprite();
        handle.rectTransform.sizeDelta = new Vector2(22f, -18f);

        var slider = root.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };

        ColorBlock colors = slider.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = AccentColor;
        colors.pressedColor = AccentColor;
        colors.selectedColor = Color.white;
        colors.disabledColor = WithAlpha(MutedColor, 0.4f);
        colors.fadeDuration = 0.08f;
        slider.colors = colors;

        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(onChanged);
        root.gameObject.AddComponent<UIButtonSounds>();
        return slider;
    }

    private static void CenterLine(RectTransform rect, float thickness)
    {
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, thickness);
    }

    // A centred card that grows to fit its contents, with an accent strip along the top.
    public static RectTransform CreateCard(string name, Transform parent, float width, int padding = 40)
    {
        Image card = CreateImage(name, parent, PanelColor);
        RectTransform rect = Place(card.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 0f));

        AddColumn(card.gameObject, 14f, new RectOffset(padding, padding, padding, padding), TextAnchor.UpperCenter);
        card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        AddAccentStrip(rect, top: true);
        return rect;
    }

    public static void AddAccentStrip(RectTransform parent, bool top)
    {
        Image strip = CreateImage("Accent", parent, AccentColor);
        strip.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        RectTransform rect = strip.rectTransform;
        if (top)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0f, 4f);
        }
        else
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(4f, 0f);
        }
        rect.anchoredPosition = Vector2.zero;
    }

    public static VerticalLayoutGroup AddColumn(GameObject target, float spacing, RectOffset padding, TextAnchor alignment)
    {
        var column = target.AddComponent<VerticalLayoutGroup>();
        column.spacing = spacing;
        column.padding = padding;
        column.childAlignment = alignment;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;
        return column;
    }

    public static HorizontalLayoutGroup CreateRow(string name, Transform parent, float height, float spacing)
    {
        RectTransform rect = CreateRect(name, parent);
        SetHeight(rect, height);
        var row = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = spacing;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = true;
        row.childForceExpandHeight = true;
        return row;
    }

    public static void CreateSpacer(Transform parent, float height)
    {
        SetHeight(CreateRect("Spacer", parent), height);
    }

    public static void SetHeight(Component target, float height)
    {
        LayoutElement element = GetLayoutElement(target);
        element.minHeight = height;
        element.preferredHeight = height;
    }

    public static void SetWidth(Component target, float width)
    {
        LayoutElement element = GetLayoutElement(target);
        element.minWidth = width;
        element.preferredWidth = width;
        element.flexibleWidth = 0f;
    }

    private static LayoutElement GetLayoutElement(Component target)
    {
        var element = target.GetComponent<LayoutElement>();
        if (element == null)
            element = target.gameObject.AddComponent<LayoutElement>();
        return element;
    }

    // Anti-aliased white circle, generated once, used for slider handles.
    public static Sprite GetCircleSprite()
    {
        if (circleSprite != null)
            return circleSprite;

        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float radius = size / 2f - 1f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - distance + 0.5f)));
            }
        }
        texture.Apply();

        circleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return circleSprite;
    }

    // Dark on the left fading to clear on the right, so menu text stays readable over the scene.
    public static Sprite CreateHorizontalFade(float leftAlpha, float rightAlpha)
    {
        const int width = 256;
        var texture = new Texture2D(width, 1, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        for (int x = 0; x < width; x++)
        {
            float t = Mathf.SmoothStep(0f, 1f, x / (width - 1f));
            texture.SetPixel(x, 0, new Color(0.01f, 0.02f, 0.04f, Mathf.Lerp(leftAlpha, rightAlpha, t)));
        }
        texture.Apply();

        return Sprite.Create(texture, new Rect(0, 0, width, 1), new Vector2(0.5f, 0.5f));
    }

    public static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
