using System;
using System.Collections.Generic;
using ProjectTroll.Audio;
using ProjectTroll.Levels;
using ProjectTroll.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;

namespace ProjectTroll.UI
{
    /// <summary>
    /// Menus, pause, HUD and results. Lives across scenes and draws with its own pixel-perfect
    /// camera on the UI layer, far away from the level (so camera shake never moves it).
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        public const int Layer = 5; // Unity's built-in "UI" layer
        private static readonly Vector3 Origin = new Vector3(5000f, 5000f, 0f);

        public static GameUI Instance { get; private set; }
        /// <summary>True while any screen is open (gameplay input is ignored).</summary>
        public static bool BlocksGameplayInput => Instance != null && Instance.stack.Count > 0;
        public static bool IsPaused => Instance != null && Instance.paused;

        public UiScreen Top => stack.Count > 0 ? stack[stack.Count - 1] : null;
        public int ScreenCount => stack.Count;
        public string HudLevelText => hudLevel != null ? hudLevel.Text : "";
        public string HudDeathsText => hudDeaths != null ? hudDeaths.Text : "";
        public string DeathTauntText => deathTaunt != null && deathTaunt.gameObject.activeSelf ? deathTaunt.Text : "";
        public string DeathPopText => deathPop != null && deathPop.gameObject.activeSelf ? deathPop.Text : "";

        private readonly List<UiScreen> stack = new List<UiScreen>();
        private Transform root;
        private Camera uiCamera;
        private bool paused;

        private GameObject hud;
        private PixelText hudLevel, hudDeaths, hudTime, banner, bannerSub, deathPop, deathTaunt, saveWarning;
        private float bannerUntil = -1f, deathPopUntil = -1f;
        private int shownDeaths = -1, shownTenths = -1;

        public static GameUI Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Game UI");
            DontDestroyOnLoad(go);
            return go.AddComponent<GameUI>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            gameObject.layer = Layer;
            transform.position = Origin;

            var camGo = new GameObject("UI Camera") { layer = Layer };
            camGo.transform.SetParent(transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0f, -10f);
            uiCamera = camGo.AddComponent<Camera>();
            uiCamera.orthographic = true;
            uiCamera.orthographicSize = 5.625f;
            uiCamera.clearFlags = CameraClearFlags.Depth;
            uiCamera.cullingMask = 1 << Layer;
            uiCamera.depth = 50;
            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 16;
            ppc.refResolutionX = 320;
            ppc.refResolutionY = 180;
            ppc.stretchFill = true;

            root = new GameObject("Screens") { layer = Layer }.transform;
            root.SetParent(transform, false);
            BuildHud();
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) { Instance = null; Time.timeScale = 1f; }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // A new scene starts clean: no screens, not paused, no HUD until a level says so.
            CloseAll();
            SetHud(false);
            bannerUntil = deathPopUntil = -1f;
            var main = Camera.main;
            if (main != null && main != uiCamera) main.cullingMask &= ~(1 << Layer);
        }

        // ------------------------------------------------------------ screen stack
        public void Push(UiScreen screen)
        {
            if (Top != null) Top.SetVisible(false);
            stack.Add(screen);
            screen.Open(this, root);
            UpdatePauseAndHud();
        }

        public void Pop()
        {
            if (stack.Count == 0) return;
            var top = Top;
            stack.RemoveAt(stack.Count - 1);
            top.Close();
            if (Top != null) Top.SetVisible(true);
            UpdatePauseAndHud();
        }

        public void CloseAll()
        {
            while (stack.Count > 0)
            {
                var top = Top;
                stack.RemoveAt(stack.Count - 1);
                top.Close();
            }
            UpdatePauseAndHud();
        }

        private void UpdatePauseAndHud()
        {
            bool wantPause = false, hideHud = false;
            foreach (var s in stack) { wantPause |= s.PausesGame; hideHud |= s.HidesHud; }
            if (wantPause != paused)
            {
                paused = wantPause;
                Time.timeScale = paused ? 0f : 1f;
                if (AudioManager.Instance != null) AudioManager.Instance.Ducked = paused;
            }
            SetHud(LevelRunner.Current != null && !hideHud);
        }

        // ------------------------------------------------------------ flow
        public void ShowMainMenu()
        {
            CloseAll();
            AudioManager.Ensure().PlayMusic("menu");
            Push(new MainMenuScreen());
        }

        public void GoToMainMenu()
        {
            CloseAll();
            SceneManager.LoadScene("Boot");
        }

        public void StartLevel(LevelDefinition level)
        {
            CloseAll();
            GameProgress.Load(level);
        }

        public void OpenPause()
        {
            if (stack.Count > 0) return;
            GameAudio.Play("menu_select");
            Push(new PauseScreen());
        }

        /// <summary>Called by LevelRunner when a level begins.</summary>
        public void OnLevelStarted(LevelDefinition level)
        {
            CloseAll();
            SetHud(true);
            shownDeaths = shownTenths = -1;
            if (level == null) return;
            hudLevel.Text = $"{level.levelId}  {level.displayName.ToUpperInvariant()}";
            banner.Text = level.displayName.ToUpperInvariant();
            bannerSub.Text = $"WORLD {level.world}  -  LEVEL {level.index}";
            bannerUntil = Time.unscaledTime + 2.4f;
        }

        public void OnDeath(int deaths, string cause = "other", int totalDeaths = 0)
        {
            deathPop.Text = $"DEATH {deaths}";
            deathTaunt.Text = DeathQuotes.Pick(cause, deaths, totalDeaths);
            deathPopUntil = Time.unscaledTime + 1.6f;
        }

        public void ShowResults(LevelDefinition level, float time, int deaths, bool newBest, float autoContinue, Action onContinue)
        {
            CloseAll();
            bannerUntil = deathPopUntil = -1f;
            Push(new ResultsScreen(level, time, deaths, newBest, autoContinue, onContinue));
        }

        public void ShowCredits()
        {
            CloseAll();
            AudioManager.Ensure().PlayMusic("victory");
            Push(new CreditsScreen());
        }

        // ------------------------------------------------------------ per frame
        private void Update()
        {
            MenuInput.Poll();
            if (stack.Count > 0) Top.Tick();
            else if (MenuInput.Pause && LevelRunner.Current != null && !LevelRunner.Current.IsComplete) OpenPause();
            UpdateHudValues();
        }

        // ------------------------------------------------------------ HUD
        private void BuildHud()
        {
            hud = new GameObject("HUD") { layer = Layer };
            hud.transform.SetParent(transform, false);
            var skin = UiSkin.Get();
            hudLevel = PixelText.Create(hud.transform, "Level", new Vector2(-9.6f, 5.0f), "", Color.white);
            hudDeaths = PixelText.Create(hud.transform, "Deaths", new Vector2(9.6f, 5.0f), "0", Color.white, TextAlign.Right);
            hudTime = PixelText.Create(hud.transform, "Time", new Vector2(9.6f, 4.35f), "", UiColors.Dim, TextAlign.Right);
            if (skin != null)
            {
                Icon(skin.skull, new Vector2(6.6f, 5.2f), "Skull");
                Icon(skin.clock, new Vector2(6.6f, 4.55f), "Clock");
            }
            banner = PixelText.Create(hud.transform, "Banner", new Vector2(0f, 3.0f), "", UiColors.Gold, TextAlign.Center, 2);
            bannerSub = PixelText.Create(hud.transform, "BannerSub", new Vector2(0f, 2.3f), "", Color.white, TextAlign.Center);
            deathPop = PixelText.Create(hud.transform, "DeathPop", new Vector2(0f, 2.2f), "", UiColors.Bad, TextAlign.Center, 2);
            deathTaunt = PixelText.Create(hud.transform, "DeathTaunt", new Vector2(0f, 1.5f), "", Color.white, TextAlign.Center);
            saveWarning = PixelText.Create(hud.transform, "SaveWarning", new Vector2(0f, -5.3f), "CAN'T SAVE PROGRESS", UiColors.Bad, TextAlign.Center);
            hud.SetActive(false);
        }

        private void Icon(Sprite s, Vector2 pos, string name)
        {
            var go = new GameObject(name) { layer = Layer };
            go.transform.SetParent(hud.transform, false);
            go.transform.localPosition = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = 1000;
        }

        private void SetHud(bool on)
        {
            if (hud != null && hud.activeSelf != on) hud.SetActive(on);
        }

        private void UpdateHudValues()
        {
            if (hud == null || !hud.activeSelf) return;
            var runner = LevelRunner.Current;
            if (runner == null) { SetHud(false); return; }
            // Strings only when the numbers change (the timer shows tenths): no garbage on most frames.
            if (runner.Deaths != shownDeaths) { shownDeaths = runner.Deaths; hudDeaths.Text = shownDeaths.ToString(); }
            int tenths = Mathf.FloorToInt(runner.ElapsedTime * 10f);
            if (tenths != shownTenths) { shownTenths = tenths; hudTime.Text = UiScreen.FormatTime(tenths / 10f); }
            bool saveFailed = GameProgress.SaveError != null;
            if (saveWarning.gameObject.activeSelf != saveFailed) saveWarning.gameObject.SetActive(saveFailed);
            float now = Time.unscaledTime;
            bool showBanner = now < bannerUntil;
            float a = Mathf.Clamp01((bannerUntil - now) / 0.5f);
            if (banner.gameObject.activeSelf != showBanner) { banner.gameObject.SetActive(showBanner); bannerSub.gameObject.SetActive(showBanner); }
            if (showBanner)
            {
                banner.Color = new Color(UiColors.Gold.r, UiColors.Gold.g, UiColors.Gold.b, a);
                bannerSub.Color = new Color(1f, 1f, 1f, a);
            }
            bool showDeath = now < deathPopUntil;
            deathPop.gameObject.SetActive(showDeath);
            deathTaunt.gameObject.SetActive(showDeath);
            if (showDeath) { banner.gameObject.SetActive(false); bannerSub.gameObject.SetActive(false); }
        }
    }
}
