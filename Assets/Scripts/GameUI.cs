using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    public static GameUI Instance { get; private set; }

    // Palette tuned to the scene: dark green environment, neon green accents.
    static readonly Color Primary = new Color32(0x00, 0xFF, 0x66, 0xFF);
    static readonly Color Danger = new Color32(0xFF, 0x3B, 0x30, 0xFF);
    static readonly Color TextMain = new Color32(0xD8, 0xFF, 0xE5, 0xFF);
    static readonly Color TextMuted = new Color32(0x7F, 0xA8, 0x8F, 0xFF);
    static readonly Color Line = new Color32(0x1E, 0x3A, 0x2A, 0xFF);

    const int TypeLabel = 14;
    const int TypeSmall = 16;
    const int TypeMeta = 28;
    const int TypeValue = 36;
    const int TypeTitle = 88;
    const int TypeCommand = 20;
    const int TickCount = 12;

    const float PanelWidth = 0.37f;
    const float ContentX = 80f;
    const float ContentY = 0f;
    const float ContentRightPadding = 72f;
    const float ContentWidth = 1920f * PanelWidth - ContentX - ContentRightPadding;
    const float ContentHeight = 360f;

    TMP_FontAsset font;
    TMP_FontAsset fontBold;
    TMP_FontAsset createdFont;
    TMP_FontAsset createdFontBold;
    TextMeshProUGUI countValue;
    Image[] countTicks;
    Coroutine countPunch;

    TextMeshProUGUI statusLabel;
    TextMeshProUGUI promptLabel;

    GameObject outcomeRoot;
    CanvasGroup outcomeGroup;
    RectTransform outcomeContent;
    TextMeshProUGUI outcomeTitle;
    TextMeshProUGUI outcomeCores;
    TextMeshProUGUI outcomeStatus;
    Button restartButton;
    TextMeshProUGUI restartCaret;
    Coroutine outcomeFade;
    Coroutine caretBlink;
    Texture2D scanlineTexture;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        TMP_FontAsset fallback = TMP_Settings.defaultFontAsset;
        if (fallback == null)
            fallback = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        createdFont = CreateRuntimeFont("Fonts/ChakraPetch-Regular");
        createdFontBold = CreateRuntimeFont("Fonts/ChakraPetch-Bold");

        font = createdFont != null ? createdFont : fallback;
        fontBold = createdFontBold;

        if (createdFont == null)
            Debug.LogWarning("GameUI: Chakra Petch belum ter-import. Menggunakan font TMP default.");

        Build();
        HideLegacyUI();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (scanlineTexture != null)
            Destroy(scanlineTexture);

        DestroyRuntimeFont(createdFont);
        DestroyRuntimeFont(createdFontBold);
    }

    // Replaces the placeholder UI that ships with the tutorial scene.
    void HideLegacyUI()
    {
        DisableByName("CountText");
        DisableByName("WinText");
        DisableByName("Canvas");
    }

    static void DisableByName(string objectName)
    {
        GameObject go = GameObject.Find(objectName);
        if (go != null)
            go.SetActive(false);
    }

    void Build()
    {
        GameObject canvasObject = new GameObject(
            "GameUICanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform root = CreateRect("HUDRoot", canvasObject.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(root);

        BuildCount(root);
        BuildStatus(root);
        BuildPrompt(root);
        BuildOutcome(root);
    }

    void BuildCount(Transform parent)
    {
        RectTransform hud = CreateRect("CountHUD", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(340f, 96f));

        TextMeshProUGUI label = CreateText("Label", hud, "COUNT", TypeLabel, TextMuted, TextAlignmentOptions.TopLeft, FontStyles.Bold, 10f);
        SetTopLeft(label.rectTransform, 16f, -4f, 300f, 18f);

        countValue = CreateText("Value", hud, "00 / 12", TypeValue, Primary, TextAlignmentOptions.TopLeft, FontStyles.Bold, 2f);
        SetTopLeft(countValue.rectTransform, 16f, -24f, 300f, 46f);

        countTicks = new Image[TickCount];
        for (int i = 0; i < TickCount; i++)
        {
            Image tick = CreateImage("Tick" + i, hud, Line);
            SetTopLeft(tick.rectTransform, 16f + i * 20f, -74f, 16f, 2f);
            countTicks[i] = tick;
        }
    }

    void BuildStatus(Transform parent)
    {
        statusLabel = CreateText("Status", parent, "SYSTEM ONLINE", TypeLabel, TextMuted, TextAlignmentOptions.TopRight, FontStyles.Normal, 6f);
        RectTransform rt = statusLabel.rectTransform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-28f, -24f);
        rt.sizeDelta = new Vector2(320f, 18f);
    }

    void BuildPrompt(Transform parent)
    {
        promptLabel = CreateText(
            "Prompt",
            parent,
            "[ LMB ] MOVE     [ RMB ] DEPLOY WALL",
            TypeSmall,
            TextMuted,
            TextAlignmentOptions.BottomRight,
            FontStyles.Normal,
            4f);

        RectTransform rt = promptLabel.rectTransform;
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-28f, 22f);
        rt.sizeDelta = new Vector2(900f, 24f);
    }

    void BuildOutcome(Transform parent)
    {
        outcomeRoot = new GameObject("Outcome", typeof(RectTransform), typeof(CanvasGroup));
        RectTransform overlay = outcomeRoot.GetComponent<RectTransform>();
        overlay.SetParent(parent, false);
        Stretch(overlay);
        outcomeGroup = outcomeRoot.GetComponent<CanvasGroup>();

        Image dim = CreateImage("Dim", overlay, new Color(0.004f, 0.01f, 0.006f, 0.38f), true);
        Stretch(dim.rectTransform);

        // Asymmetric terminal panel: not a centered modal card.
        RectTransform scrim = CreateRect(
            "Scrim",
            overlay,
            new Vector2(0f, 0f),
            new Vector2(PanelWidth, 1f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero);
        scrim.offsetMin = Vector2.zero;
        scrim.offsetMax = Vector2.zero;

        Image scrimBackground = scrim.gameObject.AddComponent<Image>();
        scrimBackground.color = new Color32(0x06, 0x0E, 0x0A, 0xFF);
        scrimBackground.raycastTarget = true;

        AddScanlines(scrim);

        outcomeContent = CreateRect(
            "Content",
            scrim,
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(ContentX, ContentY),
            new Vector2(ContentWidth, ContentHeight));

        outcomeTitle = CreateText("Title", outcomeContent, "YOU LOSE", TypeTitle, Danger, TextAlignmentOptions.TopLeft, FontStyles.Bold, 2f);
        SetTopLeft(outcomeTitle.rectTransform, 0f, -26f, ContentWidth, 112f);

        Image divider = CreateImage("Divider", outcomeContent, Line);
        SetTopLeft(divider.rectTransform, 0f, -158f, ContentWidth, 1f);

        TextMeshProUGUI coresLabel = CreateText("CoresLabel", outcomeContent, "COUNT", TypeLabel, TextMuted, TextAlignmentOptions.TopLeft, FontStyles.Bold, 8f);
        SetTopLeft(coresLabel.rectTransform, 0f, -194f, 180f, 18f);

        outcomeCores = CreateText("CoresValue", outcomeContent, "00 / 12", TypeMeta, TextMain, TextAlignmentOptions.TopLeft, FontStyles.Normal, 2f);
        SetTopLeft(outcomeCores.rectTransform, 180f, -186f, ContentWidth - 180f, 34f);

        TextMeshProUGUI statusTag = CreateText("StatusLabel", outcomeContent, "STATUS", TypeLabel, TextMuted, TextAlignmentOptions.TopLeft, FontStyles.Bold, 8f);
        SetTopLeft(statusTag.rectTransform, 0f, -248f, 180f, 18f);

        outcomeStatus = CreateText("StatusValue", outcomeContent, "SIGNAL LOST", TypeMeta, Danger, TextAlignmentOptions.TopLeft, FontStyles.Bold, 2f);
        SetTopLeft(outcomeStatus.rectTransform, 180f, -240f, ContentWidth - 180f, 34f);

        restartButton = CreateCommandButton(outcomeContent, "REBOOT SYSTEM", Primary);

        outcomeRoot.SetActive(false);
    }

    void AddScanlines(RectTransform parent)
    {
        scanlineTexture = new Texture2D(1, 3, TextureFormat.RGBA32, false);
        scanlineTexture.name = "UIScanlines";
        scanlineTexture.wrapMode = TextureWrapMode.Repeat;
        scanlineTexture.filterMode = FilterMode.Point;
        scanlineTexture.SetPixel(0, 0, new Color(0f, 0f, 0f, 0f));
        scanlineTexture.SetPixel(0, 1, new Color(0f, 0f, 0f, 0f));
        scanlineTexture.SetPixel(0, 2, new Color(0f, 0f, 0f, 0.12f));
        scanlineTexture.Apply();

        RectTransform rt = CreateRect("Scanlines", parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(rt);

        RawImage scanlines = rt.gameObject.AddComponent<RawImage>();
        scanlines.texture = scanlineTexture;
        scanlines.color = Color.white;
        scanlines.raycastTarget = false;
        scanlines.uvRect = new Rect(0f, 0f, 1f, 360f);
    }

    Button CreateCommandButton(RectTransform parent, string label, Color accent)
    {
        GameObject go = new GameObject("RestartButton", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(0f, 0f);
        rt.sizeDelta = new Vector2(ContentWidth, 56f);

        Image background = go.GetComponent<Image>();
        background.color = Color.white;
        background.raycastTarget = true;

        Button button = go.GetComponent<Button>();
        button.targetGraphic = background;

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(1f, 1f, 1f, 0f);
        colors.highlightedColor = new Color(0.03f, 0.12f, 0.07f, 0.55f);
        colors.pressedColor = new Color(0.04f, 0.18f, 0.10f, 0.75f);
        colors.selectedColor = new Color(1f, 1f, 1f, 0f);
        colors.disabledColor = new Color(0.4f, 0.4f, 0.4f, 0.3f);
        button.colors = colors;

        Image bottomRule = CreateImage("Rule", rt, new Color(accent.r, accent.g, accent.b, 0.8f));
        bottomRule.rectTransform.anchorMin = new Vector2(0f, 0f);
        bottomRule.rectTransform.anchorMax = new Vector2(1f, 0f);
        bottomRule.rectTransform.pivot = new Vector2(0.5f, 0f);
        bottomRule.rectTransform.anchoredPosition = Vector2.zero;
        bottomRule.rectTransform.sizeDelta = new Vector2(0f, 1f);

        TextMeshProUGUI text = CreateText("Label", rt, "> " + label, TypeCommand, accent, TextAlignmentOptions.Left, FontStyles.Bold, 5f);
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(20f, 0f);
        textRect.offsetMax = new Vector2(-20f, 0f);

        restartCaret = CreateText("Caret", rt, "_", TypeCommand, accent, TextAlignmentOptions.Right, FontStyles.Bold, 0f);
        RectTransform caretRect = restartCaret.rectTransform;
        caretRect.anchorMin = new Vector2(0f, 0f);
        caretRect.anchorMax = new Vector2(1f, 1f);
        caretRect.offsetMin = new Vector2(20f, 0f);
        caretRect.offsetMax = new Vector2(-20f, 0f);

        button.onClick.AddListener(Restart);
        return button;
    }

    public void SetCount(int current, int total)
    {
        if (countValue != null)
        {
            countValue.text = current.ToString("00") + " / " + total.ToString("00");

            if (countPunch != null)
                StopCoroutine(countPunch);
            countPunch = StartCoroutine(Punch(countValue.rectTransform));
        }

        if (countTicks != null)
        {
            int activeTicks = Mathf.Clamp(total, 0, countTicks.Length);
            int filledTicks = Mathf.Clamp(current, 0, activeTicks);

            for (int i = 0; i < countTicks.Length; i++)
            {
                bool active = i < activeTicks;
                if (countTicks[i].gameObject.activeSelf != active)
                    countTicks[i].gameObject.SetActive(active);

                if (active)
                    countTicks[i].color = i < filledTicks ? Primary : Line;
            }
        }
    }

    public void ShowWin(int current, int total)
    {
        ShowOutcome(true, current, total);
    }

    public void ShowLose(int current, int total)
    {
        ShowOutcome(false, current, total);
    }

    void ShowOutcome(bool win, int current, int total)
    {
        if (outcomeRoot == null)
            return;

        Color accent = win ? Primary : Danger;

        outcomeRoot.SetActive(true);
        outcomeGroup.alpha = 0f;
        outcomeContent.anchoredPosition = new Vector2(56f, 0f);

        outcomeTitle.text = win ? "YOU WIN" : "YOU LOSE";
        outcomeTitle.color = accent;

        outcomeCores.text = current.ToString("00") + " / " + total.ToString("00");
        outcomeCores.color = TextMain;

        outcomeStatus.text = win ? "EXTRACTED" : "SIGNAL LOST";
        outcomeStatus.color = accent;

        if (statusLabel != null)
            statusLabel.gameObject.SetActive(false);
        if (promptLabel != null)
            promptLabel.gameObject.SetActive(false);

        if (EventSystem.current != null && restartButton != null)
            EventSystem.current.SetSelectedGameObject(restartButton.gameObject);

        if (outcomeFade != null)
            StopCoroutine(outcomeFade);
        outcomeFade = StartCoroutine(FadeOutcome());

        if (caretBlink != null)
            StopCoroutine(caretBlink);
        caretBlink = StartCoroutine(BlinkCaret());
    }

    IEnumerator FadeOutcome()
    {
        const float duration = 0.2f;
        Vector2 from = new Vector2(56f, 0f);
        Vector2 to = new Vector2(80f, 0f);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            outcomeGroup.alpha = eased;
            outcomeContent.anchoredPosition = Vector2.LerpUnclamped(from, to, eased);
            yield return null;
        }

        outcomeGroup.alpha = 1f;
        outcomeContent.anchoredPosition = to;
    }

    IEnumerator BlinkCaret()
    {
        if (restartCaret == null)
            yield break;

        restartCaret.enabled = true;

        while (true)
        {
            yield return new WaitForSecondsRealtime(0.55f);
            restartCaret.enabled = !restartCaret.enabled;
        }
    }

    IEnumerator Punch(RectTransform target)
    {
        const float duration = 0.12f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float strength = 1f - elapsed / duration;
            target.localScale = Vector3.one * (1f + 0.08f * strength);
            yield return null;
        }

        target.localScale = Vector3.one;
    }

    public void Restart()
    {
        Scene scene = SceneManager.GetActiveScene();

        if (!string.IsNullOrEmpty(scene.name))
            SceneManager.LoadScene(scene.name);
        else
            SceneManager.LoadScene(0);
    }

    static RectTransform CreateRect(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = size;
        return rt;
    }

    static Image CreateImage(string objectName, Transform parent, Color color, bool raycastTarget = false)
    {
        RectTransform rt = CreateRect(objectName, parent, Vector2.zero, Vector2.zero, new Vector2(0f, 0f), Vector2.zero, new Vector2(1f, 1f));
        Image image = rt.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        return image;
    }

    TextMeshProUGUI CreateText(string objectName, Transform parent, string text, float size, Color color, TextAlignmentOptions alignment, FontStyles style, float spacing)
    {
        RectTransform rt = CreateRect(objectName, parent, Vector2.zero, Vector2.zero, new Vector2(0f, 0f), Vector2.zero, new Vector2(100f, 20f));
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();

        bool bold = (style & FontStyles.Bold) == FontStyles.Bold;
        TMP_FontAsset selectedFont = bold && fontBold != null ? fontBold : font;

        if (selectedFont != null)
            tmp.font = selectedFont;

        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.fontStyle = bold && fontBold == null ? FontStyles.Bold : FontStyles.Normal;
        tmp.characterSpacing = spacing;
        tmp.raycastTarget = false;

        return tmp;
    }

    TMP_FontAsset CreateRuntimeFont(string resourcePath)
    {
        Font source = Resources.Load<Font>(resourcePath);
        if (source == null)
            return null;

        TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(source);
        if (asset == null)
            return null;

        asset.name = source.name + " SDF";
        return asset;
    }

    static void DestroyRuntimeFont(TMP_FontAsset asset)
    {
        if (asset != null)
            Destroy(asset);
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void SetTopLeft(RectTransform rt, float x, float y, float width, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(width, height);
    }
}
