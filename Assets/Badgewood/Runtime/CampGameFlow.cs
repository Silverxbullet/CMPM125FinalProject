using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Badgewood
{
    [DefaultExecutionOrder(-100)]
    public sealed partial class CampGameFlow : MonoBehaviour
    {
        public enum Page { Play, Main, Pause, Options, Help, Credits, DiveResult, Achievements, Progress, Complete, Loading }
        public static CampGameFlow Instance { get; private set; }
        public CampFirstPerson player;
        public CliffDiveActivity diving;
        public Camera scenicCamera;
        public Campground.CampfireBuildQuest campfire;
        public BirdWatchingQuest birds;
        public bool GameplayActive => started && page == Page.Play && !diving.ResultVisible && !Run.Completed;
        public bool GameplayInputAllowed => GameplayActive && InputFocused && Time.frameCount > inputAfterFrame;
        private bool InputFocused
        {
            get
            {
                if (!Application.isFocused) return false;
#if UNITY_EDITOR
                UnityEditor.EditorWindow focused = UnityEditor.EditorWindow.focusedWindow;
                return focused != null && focused.GetType().Name == "GameView";
#else
                return true;
#endif
            }
        }
        public static bool CanInteract => Instance == null || Instance.GameplayInputAllowed && !Instance.diving.IsDiving;
        public float Sensitivity { get; private set; }
        public bool InvertY { get; private set; }
        private float fieldOfView;
        private bool started;
        private int inputAfterFrame;
        private Page page = Page.Main;
        private Page backPage = Page.Main;
        private GameObject[] pages;
        private GameObject hud;
        private GameObject menuShade;
        private Text startLabel, status, objective, toast, resultTitle, resultBody, languageLabel;
        private readonly List<Action> localizationBindings = new List<Action>();
        private Button nextStage;
        private string notification;
        private object[] notificationArguments;
        private float notificationUntil;
        private Font font;
        private readonly HashSet<lb_Bird> observedBirds = new HashSet<lb_Bird>();
        private RectTransform design;
        private readonly Color forest = new Color(0.045f, 0.12f, 0.09f, 0.97f);
        private readonly Color cream = new Color(0.95f, 0.91f, 0.80f);
        private readonly Color gold = new Color(0.91f, 0.70f, 0.34f);
        private readonly Color sage = new Color(0.54f, 0.68f, 0.53f);

        private void Awake()
        {
            Instance = this;
            // The legacy tour camera may still be enabled in an older/local scene copy.
            // Only the first-person controller should own input in the campground game.
            AudioClip legacyFootstep = null;
            foreach (Campground.CampgroundFreeCamera tour in FindObjectsByType<Campground.CampgroundFreeCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tour.gameObject.scene != gameObject.scene) continue;
                if (tour.gameObject == player.view.gameObject) legacyFootstep = tour.FootstepClip;
                tour.enabled = false;
            }
            player.ConfigureFootsteps(legacyFootstep);
            CampLocalization.Initialize();
            Sensitivity = PlayerPrefs.GetFloat("badgewood.sensitivity", 0.10f);
            InvertY = PlayerPrefs.GetInt("badgewood.invertY", 0) != 0;
            fieldOfView = PlayerPrefs.GetFloat("badgewood.fov", 70f);
            AudioListener.volume = PlayerPrefs.GetFloat("badgewood.volume", 0.8f);
            player.view.fieldOfView = fieldOfView;
            BuildUI();
            InitializeProgress();
            CampLocalization.Changed += RefreshLocalization;
            RefreshLocalization();
            ShowPage(Page.Main);
            if (beginNextStay) { beginNextStay = false; StartGame(); }
        }

        private void Update()
        {
            Keyboard keys = InputFocused ? Keyboard.current : null;
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                if (page == Page.Play) Pause();
                else if (page == Page.Pause) ReturnToPlay();
                else if (page == Page.Options || page == Page.Help || page == Page.Credits || page == Page.Achievements || page == Page.Progress) CloseSubpage();
            }
            if (page == Page.DiveResult && keys != null)
            {
                if (keys.rKey.wasPressedThisFrame) diving.Retry();
                else if (keys.enterKey.wasPressedThisFrame)
                {
                    if (diving.LastSucceeded) diving.NextStage();
                    else diving.Retry();
                }
            }
            if (page == Page.Play && started) RefreshHUD();
            if (GameplayInputAllowed && Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                CaptureCursor();
            UpdateProgress();
        }

        private void RefreshLocalization()
        {
            foreach (Action refresh in localizationBindings) refresh();
            languageLabel.text = CampLocalization.IsFrench ? "Français" : "English";
            startLabel.text = CampLocalization.Text(Run.Completed ? "START A NEW STAY" : started ? "CONTINUE ADVENTURE" : "START ADVENTURE");
            RefreshHUD();
            if (diving.ResultVisible) RefreshDiveResult();
            RefreshProgressUI();
        }

        private void RefreshHUD()
        {
            status.text = CampLocalization.Text(diving.IsDiving ? "A / D: steer   •   R: retry   •   Esc: pause"
                : InScavenger ? "WASD: walk   •   E: dig / find   •   B: return to camp   •   Esc: pause"
                : "WASD: walk   •   Space: jump   •   Shift: run   •   Esc: pause");
            objective.text = "";
            toast.text = Time.unscaledTime < notificationUntil ? CampLocalization.Text(notification, notificationArguments) : "";
        }

        private void RefreshDiveResult()
        {
            resultTitle.text = diving.LastSucceeded
                ? diving.BadgeEarned && diving.CourseIndex == 2 ? CampLocalization.Text("CLIFF DIVER BADGE EARNED")
                    : CampLocalization.Text("STAGE {0} COMPLETE", diving.CourseIndex + 1)
                : CampLocalization.Text("TAKE ANOTHER LEAP");
            resultBody.text = CampLocalization.Text(diving.Current.title) + "\n\n" + diving.ResultMessage + "\n\n"
                + CampLocalization.Text("Rings: {0} / {1}     Attempts: {2}", diving.RingsPassed, diving.Current.rings.Length, diving.Attempts);
            nextStage.gameObject.SetActive(diving.LastSucceeded);
            nextStage.GetComponentInChildren<Text>().text = CampLocalization.Text(diving.BadgeEarned && diving.CourseIndex == 2 ? "PLAY AGAIN" : "NEXT STAGE");
        }

        public void Notify(string text, params object[] arguments)
        {
            notification = text;
            notificationArguments = arguments;
            notificationUntil = Time.unscaledTime + 5f;
        }

        public void ObserveBird(lb_Bird bird)
        {
            if (!CanInteract || bird == null || birds == null || birds.Completed) return;
            if (!observedBirds.Add(bird)) { Notify("You've already observed that bird. Look for another one."); return; }
            birds.BirdClicked();
            if (!birds.Completed) Notify("Bird observed.");
        }

        public void StartGame()
        {
            if (Run.Completed) { NewStay(); return; }
            if (!started)
            {
                player.Teleport(player.spawnPoint);
                started = true;
                startLabel.text = CampLocalization.Text("CONTINUE ADVENTURE");
            }
            ReturnToPlay();
        }

        public void Pause() { if (GameplayActive) ShowPage(Page.Pause); }
        public void ReturnToPlay()
        {
            if (Run.Completed) { ShowPage(Page.Complete); return; }
            inputAfterFrame = Time.frameCount + 1;
            ShowPage(Page.Play);
        }

        private void CaptureCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void ShowPage(Page target)
        {
            page = target;
            if (target == Page.Main && startLabel != null) startLabel.text = CampLocalization.Text(Run.Completed ? "START A NEW STAY" : started ? "CONTINUE ADVENTURE" : "START ADVENTURE");
            for (int i = 1; i < pages.Length; i++) pages[i].SetActive(i == (int)target);
            hud.SetActive(target == Page.Play);
            bool playing = target == Page.Play;
            menuShade.SetActive(!playing);
            Time.timeScale = playing ? 1f : 0f;
            AudioListener.pause = !playing;
            scenicCamera.enabled = target == Page.Main || !started;
            player.view.enabled = !scenicCamera.enabled;
            if (playing) CaptureCursor();
            else { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void OpenSubpage(Page target)
        {
            backPage = page == Page.Main ? Page.Main : Page.Pause;
            ShowPage(target);
        }

        public void ShowDiveResult()
        {
            RefreshDiveResult();
            ShowPage(Page.DiveResult);
        }

        private void Quit()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
            Notify("You can close this browser tab to leave the game.");
#endif
        }

        private void OnDestroy()
        {
            CampLocalization.Changed -= RefreshLocalization;
            if (Instance != this) return;
            Instance = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private Image Fill(string name, Transform parent, float x, float y, float width, float height, Color color)
        {
            Image image = Rect(name, parent, x, y, width, height).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private Text Label(string name, string value, Transform parent, float x, float y, float width, float height, int size, Color color, FontStyle style = FontStyle.Normal)
        {
            Text text = Rect(name, parent, x, y, width, height).gameObject.AddComponent<Text>();
            text.font = font;
            text.text = CampLocalization.Text(value);
            localizationBindings.Add(() => { if (text != null) text.text = CampLocalization.Text(value); });
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(12, Mathf.FloorToInt(size * 0.75f));
            text.resizeTextMaxSize = size;
            return text;
        }

        private Button ActionButton(string name, string label, Transform parent, float x, float y, float width, Action action, bool primary = false)
        {
            Image image = Fill(name, parent, x, y, width, 48f, primary ? gold : new Color(0.11f, 0.23f, 0.17f));
            Button button = image.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(0.75f, 0.82f, 0.72f);
            button.colors = colors;
            button.targetGraphic = image;
            button.onClick.AddListener(() => action());
            Text text = Label("Label", label, image.transform, 16, 8, width - 32, 32, 18, primary ? forest : cream, FontStyle.Bold);
            text.alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private GameObject Panel(Page which, string heading, string subtitle)
        {
            Image image = Fill(which + " panel", design, 0, 0, 1280, 720, new Color(0.025f, 0.07f, 0.05f, 0.90f));
            pages[(int)which] = image.gameObject;
            Fill("Gold rule", image.transform, 80, 76, 54, 4, gold);
            Label("Heading", heading, image.transform, 80, 104, 1100, 70, 42, cream, FontStyle.Bold);
            Label("Subtitle", subtitle, image.transform, 80, 180, 1100, 55, 18, sage);
            return image.gameObject;
        }

        private void BackButton(Transform parent)
        {
            ActionButton("Back", "BACK", parent, 80, 614, 200, CloseSubpage);
        }

        private void SliderRow(Transform parent, string title, float y, float low, float high, float initial, Action<float> changed, string format)
        {
            Label(title + " title", title, parent, 100, y, 350, 34, 20, cream);
            Text value = Label(title + " value", initial.ToString(format, CampLocalization.Culture), parent, 1010, y, 140, 32, 19, gold);
            RectTransform rt = Rect(title + " slider", parent, 500, y + 4, 450, 28);
            Slider slider = rt.gameObject.AddComponent<Slider>();
            Image track = Fill("Track", rt, 0, 9, 450, 10, new Color(0.25f, 0.36f, 0.27f));
            RectTransform area = Rect("Handle area", rt, 8, 0, 434, 28);
            Image handle = Fill("Handle", area, 0, 0, 18, 28, gold);
            handle.rectTransform.sizeDelta = new Vector2(18f, 0f);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = low;
            slider.maxValue = high;
            slider.SetValueWithoutNotify(initial);
            localizationBindings.Add(() => value.text = slider.value.ToString(format, CampLocalization.Culture));
            slider.onValueChanged.AddListener(v => { value.text = v.ToString(format, CampLocalization.Culture); changed(v); PlayerPrefs.Save(); });
        }

        private void ToggleRow(Transform parent, string title, float y, bool initial, Action<bool> changed)
        {
            Label(title + " title", title, parent, 100, y, 620, 34, 20, cream);
            Image background = Fill(title + " toggle", parent, 940, y, 32, 32, new Color(0.20f, 0.32f, 0.24f));
            Toggle toggle = background.gameObject.AddComponent<Toggle>();
            Image mark = Fill("Check", background.transform, 7, 7, 18, 18, gold);
            toggle.targetGraphic = background;
            toggle.graphic = mark;
            toggle.SetIsOnWithoutNotify(initial);
            toggle.onValueChanged.AddListener(v => { changed(v); PlayerPrefs.Save(); });
        }

        private void BuildUI()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            GameObject canvasObject = new GameObject("Badgewood UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scale = canvasObject.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1280, 720);
            scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            RectTransform backdrop = new GameObject("Full screen shade", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            backdrop.SetParent(canvasObject.transform, false);
            backdrop.anchorMin = Vector2.zero; backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color(0.025f, 0.07f, 0.05f, 0.25f);
            backdrop.GetComponent<Image>().raycastTarget = false;
            menuShade = backdrop.gameObject;
            design = new GameObject("1280 x 720 layout", typeof(RectTransform)).GetComponent<RectTransform>();
            design.SetParent(canvasObject.transform, false);
            design.anchorMin = design.anchorMax = new Vector2(0.5f, 0.5f);
            design.sizeDelta = new Vector2(1280, 720);
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            pages = new GameObject[Enum.GetValues(typeof(Page)).Length];

            GameObject main = Panel(Page.Main, "CAMP BADGEWOOD", "");
            Fill("Menu card", main.transform, 66, 248, 364, 400, forest);
            startLabel = ActionButton("Start", "START ADVENTURE", main.transform, 88, 270, 320, StartGame, true).GetComponentInChildren<Text>();
            ActionButton("Options", "OPTIONS", main.transform, 88, 328, 320, () => OpenSubpage(Page.Options));
            ActionButton("Achievements", "ACHIEVEMENTS", main.transform, 88, 386, 320, OpenAchievements);
            ActionButton("Help", "HELP & CONTROLS", main.transform, 88, 444, 320, () => OpenSubpage(Page.Help));
            ActionButton("Credits", "CREDITS", main.transform, 88, 502, 320, () => OpenSubpage(Page.Credits));
            ActionButton("Quit", "QUIT GAME", main.transform, 88, 578, 320, Quit);
            Label("Hero", "Welcome Campers, enjoy your Stay!", main.transform, 530, 278, 660, 180, 52, cream, FontStyle.Bold);
            Label("Edition", "EXPLORE  /  CREATE  /  COLLECT", main.transform, 534, 622, 620, 30, 15, gold);

            GameObject pause = Panel(Page.Pause, "TAKE A BREATHER", "");
            ActionButton("Resume", "RESUME", pause.transform, 90, 252, 350, ReturnToPlay, true);
            ActionButton("Achievements", "ACHIEVEMENTS", pause.transform, 90, 306, 350, OpenAchievements);
            ActionButton("Return to camp", "RETURN TO CAMP", pause.transform, 90, 522, 350, () => { if (InScavenger) scavengerVisit.ReturnToCamp(); else { if (diving.IsDiving) diving.ReturnToCamp(); else { player.Teleport(player.spawnPoint); ReturnToPlay(); } } });
            ActionButton("Options", "OPTIONS", pause.transform, 90, 360, 350, () => OpenSubpage(Page.Options));
            ActionButton("Help", "HELP & CONTROLS", pause.transform, 90, 414, 350, () => OpenSubpage(Page.Help));
            ActionButton("Main menu", "MAIN MENU", pause.transform, 90, 468, 350, () => ShowPage(Page.Main));
            ActionButton("Quit", "QUIT GAME", pause.transform, 90, 586, 350, Quit);
            Label("Pause note", "The camp will be here\nwhen you're ready.", pause.transform, 550, 320, 600, 200, 46, cream, FontStyle.Bold);

            GameObject options = Panel(Page.Options, "MAKE YOURSELF COMFORTABLE", "");
            Label("Language title", "Language", options.transform, 100, 250, 350, 34, 20, cream);
            languageLabel = ActionButton("Language", "English", options.transform, 720, 240, 350,
                () => CampLocalization.SetFrench(!CampLocalization.IsFrench), true).GetComponentInChildren<Text>();
            SliderRow(options.transform, "Mouse sensitivity", 310, 0.04f, 0.25f, Sensitivity, v => { Sensitivity = v; PlayerPrefs.SetFloat("badgewood.sensitivity", v); }, "0.00");
            SliderRow(options.transform, "Master volume", 370, 0f, 1f, AudioListener.volume, v => { AudioListener.volume = v; PlayerPrefs.SetFloat("badgewood.volume", v); }, "0%");
            SliderRow(options.transform, "Field of view", 430, 60f, 90f, fieldOfView, v => { fieldOfView = v; player.view.fieldOfView = v; PlayerPrefs.SetFloat("badgewood.fov", v); }, "0");
            ToggleRow(options.transform, "Invert vertical mouse look", 490, InvertY, v => { InvertY = v; PlayerPrefs.SetInt("badgewood.invertY", v ? 1 : 0); });
            ToggleRow(options.transform, "Fullscreen (desktop build)", 545, Screen.fullScreen, v => Screen.fullScreen = v);
            BackButton(options.transform);

            GameObject help = Panel(Page.Help, "YOUR FIELD GUIDE", "");
            Label("Walking", "CAMPGROUND CONTROLS\n\nWASD / arrows    Walk\nMouse    Look around\nSpace    Jump\nShift    Run\nF / left click    Collect campfire supplies\nLeft click    Observe a bird under the crosshair\nEscape    Pause / release the mouse\nF    Read a board or inspect a discovery", help.transform, 270, 258, 850, 330, 22, cream);
            BackButton(help.transform);

            GameObject credits = Panel(Page.Credits, "MADE AROUND THE CAMPFIRE", "");
            Label("Credits","Team Cow Xploders\nFlorian Ionescu - Common Area, UI, and CliffDiver Badge Minigame\nJason Garabedian - Campfire Badge, Skybox, Common Area Fencing\nJose Baeza - Bird Watching Badge, Bird Model, Walking Audio\nNayanika Bhattacharya - Player Avatar Assets and Scenery\nRichie Nimnual - Scavenger Hunt Badge Gameplay and Scene Design\nTHIRD-PARTY ART\nLow-Poly Simple Nature Pack — JustCreate\nLow Poly: Woods Lifestyle — Rad-Coders\nLiving Birds — included bird asset pack\nSkybox Extended Shader — BOXOPHOBIC\nFence Models - GuruGames Unity Assets\nAudio effects — supplied project sound files\n\nBuilt with Unity. Asset attribution is also included in the project README.", credits.transform, 92, 248, 1090, 355, 21, cream);
            BackButton(credits.transform);

            GameObject result = Panel(Page.DiveResult, "THE CLIFF DIVER'S TRAIL", "");
            resultTitle = Label("Result title", "", result.transform, 92, 250, 1080, 60, 34, gold, FontStyle.Bold);
            resultBody = Label("Result body", "", result.transform, 94, 330, 1060, 170, 23, cream);
            nextStage = ActionButton("Next stage", "NEXT STAGE", result.transform, 92, 554, 330, () => diving.NextStage(), true);
            ActionButton("Retry", "RETRY STAGE", result.transform, 472, 554, 330, () => diving.Retry());
            ActionButton("Return to camp", "RETURN TO CAMP", result.transform, 852, 554, 330, () => diving.ReturnToCamp());
            Label("Keyboard", "Enter: continue / retry     R: retry", result.transform, 94, 632, 1000, 32, 17, sage);

            hud = Rect("Gameplay HUD", design, 0, 0, 1280, 720).gameObject;
            status = Label("Movement controls", "", hud.transform, 30, 677, 1220, 27, 15, sage);
            objective = Label("Interaction prompt", "", hud.transform, 280, 580, 720, 34, 19, cream);
            objective.alignment = TextAnchor.MiddleCenter;
            Fill("Crosshair", hud.transform, 638, 358, 4, 4, cream).raycastTarget = false;
            toast = Label("Notification", "", hud.transform, 270, 620, 740, 74, 20, cream);
            toast.alignment = TextAnchor.MiddleCenter;

        }
    }
}
