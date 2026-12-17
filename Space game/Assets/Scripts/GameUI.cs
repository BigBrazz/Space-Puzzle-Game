using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds and runs all of the game's screens: start menu, HUD, pause, controls, repair puzzles and the end screens.
// It also owns the game state, so time scale and the cursor are only ever changed here.
public class GameUI : MonoBehaviour
{
    private enum State
    {
        Menu,
        Playing,
        Paused,
        Puzzle,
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
    private GameObject optionsScreen;
    private GameObject endScreen;
    private GameObject openSubScreen;

    private TMP_Text objectiveText;
    private TMP_Text objectiveProgress;
    private TMP_Text oxygenValue;
    private RectTransform oxygenFill;
    private Image oxygenFillImage;
    private TMP_Text hudDifficulty;
    private CanvasGroup areaBanner;
    private TMP_Text areaHeader;
    private TMP_Text areaText;
    private Coroutine areaRoutine;

    private Button easyButton;
    private Button hardButton;
    private TMP_Text difficultyHint;
    private TMP_Text pauseDifficulty;

    private Button musicSwitch;
    private Slider musicSlider;
    private TMP_Text musicValue;
    private Button sfxSwitch;
    private Slider sfxSlider;
    private TMP_Text sfxValue;

    private TMP_Text endTitle;
    private TMP_Text endMessage;
    private TMP_Text endStats;

    private GameObject puzzleScreen;
    private Action pendingPuzzleReward;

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
        AudioManager.Play(Sfx.AreaEnter, 0.8f);
        ShowBanner("ENTERING", areaName);
    }

    // Short messages from the world, e.g. "Bridge repaired!", shown in the same banner without the "Entering" header.
    public void ShowNotice(string message, string header = "")
    {
        ShowBanner(header, message);
    }

    // Opens a repair puzzle over the game. onSolved runs once the puzzle is completed and closed.
    public void OpenPuzzle(PuzzleType type, string context, Action onSolved)
    {
        if (state != State.Playing)
            return;

        BuildPuzzleScreen(type, context, onSolved);
        SetState(State.Puzzle);
    }

    public void ShowGameOver(string reason)
    {
        AudioManager.Play(Sfx.GameOver);
        ShowEndScreen("GAME OVER", reason, UIFactory.DangerColor);
    }

    public void ShowWin()
    {
        AudioManager.Play(Sfx.Victory);
        ShowEndScreen("YOU ESCAPED!", "You repaired the ship and escaped the planet.", UIFactory.AccentColor);
    }

    private void ShowBanner(string header, string text)
    {
        areaHeader.text = header;
        areaText.text = text.ToUpperInvariant();
        if (areaRoutine != null)
            StopCoroutine(areaRoutine);
        areaRoutine = StartCoroutine(FadeAreaBanner());
    }

    // ---------------------------------------------------------------- State changes

    private void SetState(State next)
    {
        state = next;
        bool playing = next == State.Playing;

        Time.timeScale = playing ? 1f : 0f;
        Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !playing;

        hud.SetActive(next == State.Playing || next == State.Paused || next == State.Puzzle);
        startMenu.SetActive(next == State.Menu);
        pauseMenu.SetActive(next == State.Paused);
        endScreen.SetActive(next == State.Ended);
        CloseSubScreen();

        if (next != State.Puzzle && puzzleScreen != null)
        {
            Destroy(puzzleScreen);
            puzzleScreen = null;
        }

        AudioManager.SetMusicDucked(next == State.Paused);

        // Stops a clicked button staying selected and reacting to Space/Enter later.
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void OpenStartMenu()
    {
        menuCamera = MenuCamera.Create(crashSiteObjectName);
        RefreshDifficulty();
        SetState(State.Menu);
        AudioManager.PlayMusic(Music.Menu);
    }

    private void StartGame()
    {
        if (menuCamera != null)
            Destroy(menuCamera.gameObject);

        RefreshDifficulty();
        SetState(State.Playing);
        AudioManager.PlayMusic(Music.Gameplay);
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
        if (openSubScreen != null)
        {
            CloseSubScreen();
            return;
        }

        if (state == State.Playing)
            Pause();
        else if (state == State.Paused)
            Resume();
        else if (state == State.Puzzle)
            ClosePuzzle();
    }

    private void ClosePuzzle()
    {
        if (state != State.Puzzle)
            return;

        SetState(State.Playing);

        Action reward = pendingPuzzleReward;
        pendingPuzzleReward = null;
        reward?.Invoke();
    }

    private IEnumerator FinishPuzzle(GameObject screen, TMP_Text status)
    {
        AudioManager.Play(Sfx.TaskComplete);
        status.text = "TASK COMPLETE";
        status.color = UIFactory.AccentColor;

        yield return new WaitForSecondsRealtime(1f);

        // The player may have already closed it with Escape, which hands out the reward itself.
        if (puzzleScreen == screen)
            ClosePuzzle();
    }

    // Controls and Options open on top of the start or pause menu, which hides until they close.
    private void OpenSubScreen(GameObject screen)
    {
        CloseSubScreen();
        openSubScreen = screen;
        screen.SetActive(true);
        MenuBehindSubScreens.SetActive(false);

        if (screen == optionsScreen)
            RefreshAudioOptions();
    }

    private void CloseSubScreen()
    {
        if (openSubScreen == null)
            return;

        if (openSubScreen == optionsScreen)
            GameSettings.Save();

        openSubScreen.SetActive(false);
        openSubScreen = null;

        if (state == State.Menu || state == State.Paused)
            MenuBehindSubScreens.SetActive(true);
    }

    private GameObject MenuBehindSubScreens => state == State.Menu ? startMenu : pauseMenu;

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
        AudioManager.PlayMusic(Music.None);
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

    private void ToggleMusic()
    {
        GameSettings.MusicOn = !GameSettings.MusicOn;
        RefreshAudioOptions();
    }

    private void ToggleSfx()
    {
        GameSettings.SfxOn = !GameSettings.SfxOn;
        RefreshAudioOptions();
    }

    // Unity's Slider also reports its current value when it first draws in the Editor, so ignore non-changes.
    private void SetMusicVolume(float volume)
    {
        if (Mathf.Approximately(volume, GameSettings.MusicVolume))
            return;

        GameSettings.MusicVolume = volume;
        musicValue.text = Percent(volume);
    }

    private void SetSfxVolume(float volume)
    {
        if (Mathf.Approximately(volume, GameSettings.SfxVolume))
            return;

        GameSettings.SfxVolume = volume;
        sfxValue.text = Percent(volume);

        // Lets the player hear the new level while dragging.
        AudioManager.Play(Sfx.UIClick, 1f, 0.12f);
    }

    private void RefreshAudioOptions()
    {
        RefreshAudioRow(musicSwitch, musicSlider, musicValue, GameSettings.MusicOn, GameSettings.MusicVolume);
        RefreshAudioRow(sfxSwitch, sfxSlider, sfxValue, GameSettings.SfxOn, GameSettings.SfxVolume);
    }

    private static void RefreshAudioRow(Button toggle, Slider slider, TMP_Text value, bool on, float volume)
    {
        UIFactory.SetButtonStyle(toggle, on);
        toggle.GetComponentInChildren<TMP_Text>().text = on ? "ON" : "OFF";

        slider.interactable = on;
        slider.SetValueWithoutNotify(volume);
        slider.fillRect.GetComponent<Image>().color = on ? UIFactory.AccentColor : UIFactory.WithAlpha(UIFactory.MutedColor, 0.4f);

        value.text = Percent(volume);
        value.color = on ? UIFactory.TextColor : UIFactory.MutedColor;
    }

    private static string Percent(float volume)
    {
        return Mathf.RoundToInt(volume * 100f) + "%";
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

        ShipRepair ship = ShipRepair.Instance;
        if (ship != null)
        {
            bool readyToInstall = ship.PartsReadyToInstall > 0;
            objectiveText.text = ship.AllInstalled ? "Escape the planet"
                : readyToInstall ? "Repair the ship's systems"
                : "Collect the spaceship parts";
            objectiveProgress.text = "Found " + collected + " / " + total + "     Repaired " + ship.InstalledCount + " / " + ship.TotalSystems;
            return;
        }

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

        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        BuildHud();
        BuildStartMenu();
        BuildPauseMenu();
        BuildControlsScreen();
        BuildOptionsScreen();
        BuildEndScreen();
    }

    private void BuildPuzzleScreen(PuzzleType type, string context, Action onSolved)
    {
        puzzleScreen = CreateScreen("Puzzle", dimBackground: true);
        puzzleScreen.SetActive(true);
        RectTransform card = UIFactory.CreateCard("Card", puzzleScreen.transform, 800f, 36);

        UIFactory.CreateText("Context", card, context, 15f, UIFactory.AccentColor, TextAlignmentOptions.Center, FontStyles.Bold, 6f);
        TMP_Text title = UIFactory.CreateText("Title", card, "", 42f, UIFactory.TextColor, TextAlignmentOptions.Center, FontStyles.Bold, 12f);
        TMP_Text instructions = UIFactory.CreateText("Instructions", card, "", 19f, UIFactory.MutedColor, TextAlignmentOptions.Center);

        Image area = UIFactory.CreateImage("Play Area", card, new Color(0.01f, 0.02f, 0.035f, 0.95f));
        area.raycastTarget = true;
        UIFactory.SetHeight(area, 400f);
        area.gameObject.AddComponent<RectMask2D>();

        TMP_Text status = UIFactory.CreateText("Status", card, "", 20f, UIFactory.TextColor, TextAlignmentOptions.Center, FontStyles.Bold, 4f);
        UIFactory.CreateButton(card, "Close  (Esc)", ClosePuzzle);

        // The play area needs its final size before the puzzle lays itself out.
        LayoutRebuilder.ForceRebuildLayoutImmediate(card);

        ShipPuzzle puzzle = ShipPuzzle.Create(type, area.gameObject);
        title.text = puzzle.Title;
        instructions.text = puzzle.Instructions;
        puzzle.StatusChanged += text => status.text = text;
        puzzle.Solved += () =>
        {
            pendingPuzzleReward = onSolved;
            StartCoroutine(FinishPuzzle(puzzleScreen, status));
        };
        puzzle.Begin(area.rectTransform);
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

        // Objective with the inventory under it, top left
        RectTransform leftColumn = UIFactory.Place(UIFactory.CreateRect("Left Column", hud.transform), new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(420f, 0f));
        UIFactory.AddColumn(leftColumn.gameObject, 14f, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft);
        leftColumn.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Image objectiveCard = UIFactory.CreateImage("Objective", leftColumn, UIFactory.PanelColor);
        RectTransform objectiveRect = objectiveCard.rectTransform;
        UIFactory.AddColumn(objectiveCard.gameObject, 4f, new RectOffset(26, 22, 18, 18), TextAnchor.UpperLeft);
        UIFactory.AddAccentStrip(objectiveRect, top: false);

        UIFactory.CreateText("Header", objectiveRect, "OBJECTIVE", 16f, UIFactory.AccentColor, style: FontStyles.Bold, spacing: 8f);
        objectiveText = UIFactory.CreateText("Task", objectiveRect, "", 26f, UIFactory.TextColor);
        objectiveProgress = UIFactory.CreateText("Progress", objectiveRect, "", 19f, UIFactory.MutedColor);

        gameObject.AddComponent<InventoryHud>().Build(leftColumn, hud.transform);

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

        areaHeader = UIFactory.CreateText("Header", banner, "ENTERING", 18f, UIFactory.AccentColor, TextAlignmentOptions.Center, FontStyles.Bold, 12f);
        UIFactory.Place(areaHeader.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1000f, 28f));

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
        HorizontalLayoutGroup difficultyRow = UIFactory.CreateRow("Difficulty", column, 58f, 8f);
        easyButton = UIFactory.CreateButton(difficultyRow.transform, "Easy", () => SetDifficulty(Difficulty.Easy));
        hardButton = UIFactory.CreateButton(difficultyRow.transform, "Hard", () => SetDifficulty(Difficulty.Hard));
        difficultyHint = UIFactory.CreateText("Difficulty Hint", column, "", 18f, UIFactory.MutedColor);
        UIFactory.CreateSpacer(column, 24f);

        UIFactory.CreateButton(column, "Start Game", StartGame, primary: true);
        UIFactory.CreateButton(column, "Options", () => OpenSubScreen(optionsScreen));
        UIFactory.CreateButton(column, "Controls", () => OpenSubScreen(controlsScreen));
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
        UIFactory.CreateButton(card, "Options", () => OpenSubScreen(optionsScreen));
        UIFactory.CreateButton(card, "Controls", () => OpenSubScreen(controlsScreen));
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
        UIFactory.CreateButton(card, "Back", CloseSubScreen, primary: true);
    }

    private void BuildOptionsScreen()
    {
        optionsScreen = CreateScreen("Options", dimBackground: true);
        RectTransform card = UIFactory.CreateCard("Card", optionsScreen.transform, 680f);

        UIFactory.CreateText("Title", card, "OPTIONS", 48f, UIFactory.TextColor, TextAlignmentOptions.Center, FontStyles.Bold, 14f);
        UIFactory.CreateSpacer(card, 4f);
        UIFactory.CreateText("Audio", card, "AUDIO", 16f, UIFactory.AccentColor, style: FontStyles.Bold, spacing: 8f);

        BuildAudioRow(card, "Music", GameSettings.MusicVolume, ToggleMusic, SetMusicVolume, out musicSwitch, out musicSlider, out musicValue);
        BuildAudioRow(card, "Sound Effects", GameSettings.SfxVolume, ToggleSfx, SetSfxVolume, out sfxSwitch, out sfxSlider, out sfxValue);

        UIFactory.CreateSpacer(card, 10f);
        UIFactory.CreateButton(card, "Back", CloseSubScreen, primary: true);
    }

    private static void BuildAudioRow(Transform parent, string label, float volume, UnityEngine.Events.UnityAction onToggle,
        UnityEngine.Events.UnityAction<float> onVolume, out Button toggle, out Slider slider, out TMP_Text value)
    {
        HorizontalLayoutGroup row = UIFactory.CreateRow(label, parent, 68f, 20f);
        row.padding = new RectOffset(22, 22, 0, 0);
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        Image background = row.gameObject.AddComponent<Image>();
        background.color = new Color(1f, 1f, 1f, 0.05f);
        background.raycastTarget = false;

        TMP_Text labelText = UIFactory.CreateText("Label", row.transform, label, 22f, UIFactory.TextColor, TextAlignmentOptions.MidlineLeft);
        UIFactory.SetWidth(labelText, 170f);

        toggle = UIFactory.CreateSwitch(row.transform, onToggle);
        slider = UIFactory.CreateSlider(row.transform, volume, onVolume);

        value = UIFactory.CreateText("Value", row.transform, "", 20f, UIFactory.TextColor, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
        UIFactory.SetWidth(value, 62f);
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
