using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds and runs all of the game's screens: start menu, HUD, pause, controls and the end screens.
// It also owns the game state, so time scale and the cursor are only ever changed here.
public class GameUI : MonoBehaviour
{
    private enum State
    {
        Menu,
        Playing,
        Paused,
        Ended
    }

    public static GameUI Instance { get; private set; }

    // True when there is no GameUI in the scene, so player scripts still work in test scenes.
    public static bool IsPlaying => Instance == null || Instance.state == State.Playing;

    // Set by Restart so the reloaded scene goes straight into the game instead of the start menu.
    private static bool skipMenuOnNextLoad;

    [Header("Start Menu")]
    [SerializeField] private string gameTitle = "STRANDED";
    [SerializeField] private string tagline = "Find the parts. Repair the ship. Escape.";
    [Tooltip("Object the start menu camera circles around.")]
    [SerializeField] private string crashSiteObjectName = "EscapePod";

    [Header("HUD")]
    [SerializeField] private float areaNameDuration = 3f;

    private static readonly (string action, string keys)[] Controls =
    {
        ("Move", "W  A  S  D"),
        ("Look around", "Mouse"),
        ("Jump", "Space"),
        ("Crouch", "Ctrl / C"),
        ("Interact", "E"),
        ("Pause", "Esc")
    };

    private State state;
    private MenuCamera menuCamera;
    private float oxygenFraction = 1f;

    private Transform root;
    private GameObject hud;
    private GameObject startMenu;
    private GameObject pauseMenu;
    private GameObject controlsScreen;
    private GameObject endScreen;

    private TMP_Text objectiveText;
    private TMP_Text objectiveProgress;
    private TMP_Text oxygenValue;
    private RectTransform oxygenFill;
    private Image oxygenFillImage;
    private TMP_Text hudDifficulty;
    private CanvasGroup areaBanner;
    private TMP_Text areaText;
    private Coroutine areaRoutine;

    private Button easyButton;
    private Button hardButton;
    private TMP_Text difficultyHint;
    private TMP_Text pauseDifficulty;

    private TMP_Text endTitle;
    private TMP_Text endMessage;
    private TMP_Text endStats;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        BuildUI();
    }

    private void Start()
    {
        if (skipMenuOnNextLoad)
        {
            skipMenuOnNextLoad = false;
            StartGame();
        }
        else
        {
            OpenStartMenu();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            HandleEscape();

        if (hud.activeSelf)
        {
            UpdateObjective();
            UpdateOxygenColour();
        }
    }

    // ---------------------------------------------------------------- Public API

    public void SetOxygen(float current, float max)
    {
        oxygenFraction = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        oxygenValue.text = Mathf.CeilToInt(oxygenFraction * 100f) + "%";
        oxygenFill.anchorMax = new Vector2(oxygenFraction, 1f);
    }

    public void ShowAreaName(string areaName)
    {
        areaText.text = areaName.ToUpperInvariant();
        if (areaRoutine != null)
            StopCoroutine(areaRoutine);
        areaRoutine = StartCoroutine(FadeAreaBanner());
    }

    public void ShowGameOver(string reason)
    {
        ShowEndScreen("GAME OVER", reason, UIFactory.DangerColor);
    }

    public void ShowWin()
    {
        ShowEndScreen("YOU ESCAPED!", "You repaired the ship and escaped the planet.", UIFactory.AccentColor);
    }

    // ---------------------------------------------------------------- State changes

    private void SetState(State next)
    {
        state = next;
        bool playing = next == State.Playing;

        Time.timeScale = playing ? 1f : 0f;
        Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !playing;

        hud.SetActive(next == State.Playing || next == State.Paused);
        startMenu.SetActive(next == State.Menu);
        pauseMenu.SetActive(next == State.Paused);
        endScreen.SetActive(next == State.Ended);
        controlsScreen.SetActive(false);

        // Stops a clicked button staying selected and reacting to Space/Enter later.
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void OpenStartMenu()
    {
        menuCamera = MenuCamera.Create(crashSiteObjectName);
        RefreshDifficulty();
        SetState(State.Menu);
    }

    private void StartGame()
    {
        if (menuCamera != null)
            Destroy(menuCamera.gameObject);

        RefreshDifficulty();
        SetState(State.Playing);
    }

    private void Pause()
    {
        SetState(State.Paused);
    }

    private void Resume()
    {
        SetState(State.Playing);
    }

    private void HandleEscape()
    {
        if (controlsScreen.activeSelf)
        {
            ShowControls(false);
            return;
        }

        if (state == State.Playing)
            Pause();
        else if (state == State.Paused)
            Resume();
    }

    private void ShowControls(bool show)
    {
        controlsScreen.SetActive(show);
        GameObject screenBehind = state == State.Menu ? startMenu : pauseMenu;
        screenBehind.SetActive(!show);
    }

    private void ShowEndScreen(string title, string message, Color titleColor)
    {
        if (state == State.Ended)
            return;

        endTitle.text = title;
        endTitle.color = titleColor;
        endMessage.text = message;
        endStats.text = "Difficulty: " + GameSettings.CurrentDifficulty
            + "     Oxygen left: " + Mathf.CeilToInt(oxygenFraction * 100f) + "%";
        SetState(State.Ended);
    }

    private void SetDifficulty(Difficulty difficulty)
    {
        GameSettings.CurrentDifficulty = difficulty;
        RefreshDifficulty();
    }

    private void RefreshDifficulty()
    {
        Difficulty difficulty = GameSettings.CurrentDifficulty;
        UIFactory.SetButtonStyle(easyButton, difficulty == Difficulty.Easy);
        UIFactory.SetButtonStyle(hardButton, difficulty == Difficulty.Hard);

        difficultyHint.text = difficulty == Difficulty.Easy
            ? "Oxygen drains slowly. More time to explore."
            : "Oxygen drains much faster. Every tank counts.";
        hudDifficulty.text = difficulty.ToString().ToUpperInvariant();
        pauseDifficulty.text = "Difficulty: " + difficulty;
    }

    private static void ReloadScene(bool skipMenu)
    {
        skipMenuOnNextLoad = skipMenu;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private static void QuitGame()
    {
#if UNITY_EDITOR
        // Application.Quit() does nothing in the Editor, so stop Play Mode instead.
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------------------------------------------------------------- HUD updates

    private void UpdateObjective()
    {
        int collected = SpaceShipParts.partsCollected;
        int total = SpaceShipParts.totalParts;

        if (collected < total)
        {
            objectiveText.text = "Collect the spaceship parts";
            objectiveProgress.text = collected + " / " + (total == int.MaxValue ? "?" : total.ToString()) + " parts found";
        }
        else
        {
            objectiveText.text = "Return to the ship";
            objectiveProgress.text = "All parts found";
        }
    }

    private void UpdateOxygenColour()
    {
        Color colour = oxygenFraction > 0.5f ? UIFactory.AccentColor
            : oxygenFraction > 0.25f ? UIFactory.WarningColor
            : UIFactory.DangerColor;

        // Pulse when oxygen is critically low.
        if (oxygenFraction <= 0.2f)
            colour = Color.Lerp(colour, Color.white, Mathf.PingPong(Time.unscaledTime * 2f, 1f) * 0.6f);

        oxygenFillImage.color = colour;
        oxygenValue.color = oxygenFraction > 0.5f ? UIFactory.TextColor : colour;
    }

    private IEnumerator FadeAreaBanner()
    {
        const float fadeTime = 0.4f;

        for (float t = areaBanner.alpha * fadeTime; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            areaBanner.alpha = t / fadeTime;
            yield return null;
        }
        areaBanner.alpha = 1f;

        yield return new WaitForSecondsRealtime(areaNameDuration);

        for (float t = fadeTime; t > 0f; t -= Time.unscaledDeltaTime)
        {
            areaBanner.alpha = t / fadeTime;
            yield return null;
        }
        areaBanner.alpha = 0f;
        areaRoutine = null;
    }

    // ---------------------------------------------------------------- Building

    private void BuildUI()
    {
        var canvasObject = new GameObject("Game UI", typeof(RectTransform));
        canvasObject.layer = LayerMask.NameToLayer("UI");
        canvasObject.transform.SetParent(transform, false);

        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();
        root = canvasObject.transform;

        if (FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        BuildHud();
        BuildStartMenu();
        BuildPauseMenu();
        BuildControlsScreen();
        BuildEndScreen();
    }

    private GameObject CreateScreen(string name, bool dimBackground)
    {
        RectTransform screen = UIFactory.Stretch(UIFactory.CreateRect(name, root));
        if (dimBackground)
        {
            Image overlay = UIFactory.CreateImage("Overlay", screen, UIFactory.OverlayColor);
            overlay.raycastTarget = true;
            UIFactory.Stretch(overlay.rectTransform);
        }
        screen.gameObject.SetActive(false);
        return screen.gameObject;
    }

    private void BuildHud()
    {
        hud = UIFactory.Stretch(UIFactory.CreateRect("HUD", root)).gameObject;

        // Objective, top left
        Image objectiveCard = UIFactory.CreateImage("Objective", hud.transform, UIFactory.PanelColor);
        RectTransform objectiveRect = UIFactory.Place(objectiveCard.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(420f, 0f));
        UIFactory.AddColumn(objectiveCard.gameObject, 4f, new RectOffset(26, 22, 18, 18), TextAnchor.UpperLeft);
        objectiveCard.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        UIFactory.AddAccentStrip(objectiveRect, top: false);

        UIFactory.CreateText("Header", objectiveRect, "OBJECTIVE", 16f, UIFactory.AccentColor, style: FontStyles.Bold, spacing: 8f);
        objectiveText = UIFactory.CreateText("Task", objectiveRect, "", 26f, UIFactory.TextColor);
        objectiveProgress = UIFactory.CreateText("Progress", objectiveRect, "", 19f, UIFactory.MutedColor);

        // Oxygen, top right
        Image oxygenCard = UIFactory.CreateImage("Oxygen", hud.transform, UIFactory.PanelColor);
        RectTransform oxygenRect = UIFactory.Place(oxygenCard.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(340f, 118f));
        UIFactory.AddAccentStrip(oxygenRect, top: false);

        TMP_Text oxygenLabel = UIFactory.CreateText("Label", oxygenRect, "OXYGEN", 16f, UIFactory.AccentColor, style: FontStyles.Bold, spacing: 8f);
        UIFactory.Place(oxygenLabel.rectTransform, new Vector2(0f, 1f), new Vector2(26f, -18f), new Vector2(150f, 22f));

        hudDifficulty = UIFactory.CreateText("Difficulty", oxygenRect, "", 14f, UIFactory.MutedColor, TextAlignmentOptions.Right, FontStyles.Bold, 6f);
        UIFactory.Place(hudDifficulty.rectTransform, new Vector2(1f, 1f), new Vector2(-22f, -19f), new Vector2(150f, 22f));

        oxygenValue = UIFactory.CreateText("Value", oxygenRect, "100%", 40f, UIFactory.TextColor, style: FontStyles.Bold);
        UIFactory.Place(oxygenValue.rectTransform, new Vector2(0f, 1f), new Vector2(26f, -40f), new Vector2(290f, 46f));

        Image barBackground = UIFactory.CreateImage("Bar", oxygenRect, new Color(1f, 1f, 1f, 0.1f));
        RectTransform barRect = barBackground.rectTransform;
        barRect.anchorMin = Vector2.zero;
        barRect.anchorMax = new Vector2(1f, 0f);
        barRect.pivot = new Vector2(0.5f, 0f);
        barRect.offsetMin = new Vector2(26f, 20f);
        barRect.offsetMax = new Vector2(-22f, 30f);

        oxygenFillImage = UIFactory.CreateImage("Fill", barRect, UIFactory.AccentColor);
        oxygenFill = UIFactory.Stretch(oxygenFillImage.rectTransform);

        // Area name, top centre
        RectTransform banner = UIFactory.Place(UIFactory.CreateRect("Area Banner", hud.transform), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(1000f, 110f));
        areaBanner = banner.gameObject.AddComponent<CanvasGroup>();
        areaBanner.alpha = 0f;
        areaBanner.blocksRaycasts = false;

        TMP_Text entering = UIFactory.CreateText("Entering", banner, "ENTERING", 18f, UIFactory.AccentColor, TextAlignmentOptions.Center, FontStyles.Bold, 12f);
        UIFactory.Place(entering.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1000f, 28f));

        areaText = UIFactory.CreateText("Name", banner, "", 52f, UIFactory.TextColor, TextAlignmentOptions.Center, FontStyles.Bold, 10f);
        UIFactory.Place(areaText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1000f, 66f));

        Image line = UIFactory.CreateImage("Line", banner, UIFactory.WithAlpha(UIFactory.AccentColor, 0.6f));
        UIFactory.Place(line.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(160f, 2f));
    }

    private void BuildStartMenu()
    {
        startMenu = CreateScreen("Start Menu", dimBackground: false);

        Image fade = UIFactory.CreateImage("Fade", startMenu.transform, Color.white);
        fade.sprite = UIFactory.CreateHorizontalFade(0.92f, 0f);
        fade.raycastTarget = true;
        UIFactory.Stretch(fade.rectTransform);

        RectTransform column = UIFactory.CreateRect("Menu", startMenu.transform);
        column.anchorMin = column.anchorMax = new Vector2(0f, 0.5f);
        column.pivot = new Vector2(0f, 0.5f);
        column.anchoredPosition = new Vector2(140f, 0f);
        column.sizeDelta = new Vector2(500f, 0f);
        UIFactory.AddColumn(column.gameObject, 14f, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleLeft);
        column.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        UIFactory.CreateText("Title", column, gameTitle, 96f, UIFactory.TextColor, style: FontStyles.Bold, spacing: 12f);
        UIFactory.CreateText("Tagline", column, tagline, 24f, UIFactory.MutedColor);
        UIFactory.CreateSpacer(column, 36f);

        UIFactory.CreateText("Difficulty Label", column, "DIFFICULTY", 16f, UIFactory.AccentColor, style: FontStyles.Bold, spacing: 8f);
        HorizontalLayoutGroup difficultyRow = UIFactory.CreateRow("Difficulty", column, 52f, 8f);
        easyButton = UIFactory.CreateButton(difficultyRow.transform, "Easy", () => SetDifficulty(Difficulty.Easy));
        hardButton = UIFactory.CreateButton(difficultyRow.transform, "Hard", () => SetDifficulty(Difficulty.Hard));
        difficultyHint = UIFactory.CreateText("Difficulty Hint", column, "", 18f, UIFactory.MutedColor);
        UIFactory.CreateSpacer(column, 24f);

        UIFactory.CreateButton(column, "Start Game", StartGame, primary: true);
        UIFactory.CreateButton(column, "Controls", () => ShowControls(true));
        UIFactory.CreateButton(column, "Quit", QuitGame);
    }

    private void BuildPauseMenu()
    {
        pauseMenu = CreateScreen("Pause Menu", dimBackground: true);
        RectTransform card = UIFactory.CreateCard("Card", pauseMenu.transform, 460f);

        UIFactory.CreateText("Title", card, "PAUSED", 56f, UIFactory.TextColor, TextAlignmentOptions.Center, FontStyles.Bold, 14f);
        pauseDifficulty = UIFactory.CreateText("Difficulty", card, "", 18f, UIFactory.MutedColor, TextAlignmentOptions.Center);
        UIFactory.CreateSpacer(card, 12f);

        UIFactory.CreateButton(card, "Resume", Resume, primary: true);
        UIFactory.CreateButton(card, "Controls", () => ShowControls(true));
        UIFactory.CreateButton(card, "Restart", () => ReloadScene(skipMenu: true));
        UIFactory.CreateButton(card, "Main Menu", () => ReloadScene(skipMenu: false));
        UIFactory.CreateButton(card, "Quit", QuitGame);
    }

    private void BuildControlsScreen()
    {
        controlsScreen = CreateScreen("Controls", dimBackground: true);
        RectTransform card = UIFactory.CreateCard("Card", controlsScreen.transform, 620f);

        UIFactory.CreateText("Title", card, "CONTROLS", 48f, UIFactory.TextColor, TextAlignmentOptions.Center, FontStyles.Bold, 14f);
        UIFactory.CreateSpacer(card, 6f);

        for (int i = 0; i < Controls.Length; i++)
        {
            HorizontalLayoutGroup row = UIFactory.CreateRow(Controls[i].action, card, 46f, 0f);
            row.padding = new RectOffset(18, 18, 0, 0);
            Image rowBackground = row.gameObject.AddComponent<Image>();
            rowBackground.color = new Color(1f, 1f, 1f, i % 2 == 0 ? 0.05f : 0.02f);
            rowBackground.raycastTarget = false;

            UIFactory.CreateText("Action", row.transform, Controls[i].action, 22f, UIFactory.MutedColor, TextAlignmentOptions.MidlineLeft);
            UIFactory.CreateText("Keys", row.transform, Controls[i].keys, 22f, UIFactory.TextColor, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
        }

        UIFactory.CreateSpacer(card, 6f);
        UIFactory.CreateText("Tips", card,
            "Your oxygen drains constantly. Pick up oxygen tanks to refill it, and keep away from the creatures.",
            18f, UIFactory.MutedColor, TextAlignmentOptions.Center);
        UIFactory.CreateSpacer(card, 6f);
        UIFactory.CreateButton(card, "Back", () => ShowControls(false), primary: true);
    }

    private void BuildEndScreen()
    {
        endScreen = CreateScreen("End Screen", dimBackground: true);
        RectTransform card = UIFactory.CreateCard("Card", endScreen.transform, 580f);

        endTitle = UIFactory.CreateText("Title", card, "", 64f, UIFactory.TextColor, TextAlignmentOptions.Center, FontStyles.Bold, 12f);
        endMessage = UIFactory.CreateText("Message", card, "", 24f, UIFactory.TextColor, TextAlignmentOptions.Center);
        endStats = UIFactory.CreateText("Stats", card, "", 18f, UIFactory.MutedColor, TextAlignmentOptions.Center);
        UIFactory.CreateSpacer(card, 12f);

        UIFactory.CreateButton(card, "Play Again", () => ReloadScene(skipMenu: true), primary: true);
        UIFactory.CreateButton(card, "Main Menu", () => ReloadScene(skipMenu: false));
    }
}
