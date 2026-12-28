using System;
using System.Linq;
using ProjectTroll.Audio;
using ProjectTroll.Levels;
using ProjectTroll.Platform;
using ProjectTroll.Progression;
using UnityEngine;

namespace ProjectTroll.UI
{
    public static class UiColors
    {
        public static readonly Color Gold = new Color(1f, 0.85f, 0.35f);
        public static readonly Color Dim = new Color(0.62f, 0.58f, 0.7f);
        public static readonly Color Locked = new Color(0.45f, 0.42f, 0.5f);
        public static readonly Color Good = new Color(0.45f, 0.9f, 0.55f);
        public static readonly Color Bad = new Color(1f, 0.42f, 0.38f);
        public static readonly Color[] World = { Color.white, new Color(0.55f, 0.9f, 0.5f), new Color(1f, 0.6f, 0.3f), new Color(0.7f, 0.6f, 1f) };
    }

    // ------------------------------------------------------------------ main menu
    public class MainMenuScreen : MenuScreen
    {
        private static readonly string[] Taglines =
        {
            "TRUST NOTHING. EXCEPT THIS MENU.",
            "THE FLOOR IS PROBABLY FINE.",
            "THOSE SPIKES ARE DEFINITELY REAL.",
            "ALL FLAGS ARE CHECKPOINTS. PROBABLY.",
        };

        protected override void Build()
        {
            Text("PROJECT", 0f, 4.3f, UiColors.Dim, TextAlign.Center, 2);
            Text("TROLL", 0f, 1.95f, UiColors.Gold, TextAlign.Center, 4);
            string tag = Taglines[(GameProgress.Data.totalDeaths / 7) % Taglines.Length];
            Text(tag, 0f, 1.05f, Color.white);

            int done = GameProgress.CompletedCount;
            var resume = GameProgress.ResumeLevel();
            Add(done == 0 ? "NEW GAME" : "CONTINUE", Continue,
                done == 0 || resume == null ? (Func<string>)null : () => resume.levelId);
            Add("LEVEL SELECT", () => Ui.Push(new LevelSelectScreen()));
            Add("SETTINGS", () => Ui.Push(new SettingsScreen()));
            Add("ACHIEVEMENTS", () => Ui.Push(new AchievementsScreen()));
            Add("QUIT", Quit);
            ListTop = -0.35f;
            Spacing = 0.78f;
            BuildList(9.5f);

            Text($"{done}/{GameProgress.Catalog?.Count ?? 0} LEVELS   {GameProgress.Data.totalDeaths} DEATHS", 0f, -5.2f, UiColors.Dim);
            if (GameProgress.SaveError != null)
                Text("CAN'T SAVE PROGRESS: CHECK DISK SPACE AND FOLDER PERMISSIONS", 0f, 0.45f, UiColors.Bad);
        }

        private void Continue()
        {
            var level = GameProgress.ResumeLevel();
            if (level != null) Ui.StartLevel(level);
        }

        private static void Quit()
        {
            GameProgress.Save();
#if UNITY_EDITOR
            Debug.Log("[GameUI] Quit (ignored in the editor).");
#else
            Application.Quit();
#endif
        }
    }

    // ------------------------------------------------------------------ level select
    public class LevelSelectScreen : UiScreen
    {
        private const float CellW = 1.45f, CellH = 1.3f;
        private LevelCatalog catalog;
        private int selected;
        private SpriteRenderer frame;
        private PixelText title, info, info2;

        public int SelectedIndex => selected;
        public LevelDefinition SelectedLevel => catalog != null && catalog.Count > 0 ? catalog.levels[selected] : null;

        protected override void Build()
        {
            catalog = GameProgress.Catalog;
            Dim(0.55f);
            Text("LEVEL SELECT", 0f, 4.6f, UiColors.Gold, TextAlign.Center, 2);
            if (catalog == null || catalog.Count == 0) return;
            var resume = GameProgress.ResumeLevel();
            selected = Mathf.Max(0, catalog.IndexOf(resume));
            string[] worldNames = { "", "MEADOW", "FOUNDRY", "CASTLE" };
            for (int i = 0; i < catalog.Count; i++)
            {
                var l = catalog.levels[i];
                int col = (l.index - 1) % 12, row = l.world - 1;
                Vector2 p = CellPos(col, row);
                bool unlocked = GameProgress.IsUnlocked(l), done = GameProgress.IsCompleted(l);
                Panel(p.x, p.y, CellW - 0.15f, CellH - 0.15f, 900, unlocked ? Color.white : new Color(0.6f, 0.6f, 0.65f));
                if (!unlocked) Sprite(Skin.lockIcon, p.x, p.y);
                else
                {
                    Text($"{l.index}", p.x, p.y - TextMid + 0.1f, done ? UiColors.Good : Color.white);
                    if (done) Sprite(Skin.check, p.x + 0.36f, p.y - 0.34f, 1002, 1f);
                }
                if (col == 0) Text($"W{l.world} {worldNames[Mathf.Clamp(l.world, 0, 3)]}", -9.5f, p.y + 0.75f - TextMid, UiColors.World[Mathf.Clamp(l.world, 0, 3)], TextAlign.Left);
            }
            frame = Sprite(Skin.panel, 0, 0, 899); // behind the cells: shows as a gold border around the chosen one
            frame.drawMode = SpriteDrawMode.Sliced;
            frame.size = new Vector2(CellW + 0.2f, CellH + 0.2f);
            frame.color = new Color(1f, 0.8f, 0.2f, 0.9f);
            Panel(0f, -4.3f, 19f, 1.9f);
            title = Text("", 0f, -3.85f, Color.white);
            info = Text("", 0f, -4.5f, UiColors.Dim);
            info2 = Text("", 0f, -5.15f, UiColors.Dim);
            Refresh();
        }

        private static Vector2 CellPos(int col, int row) =>
            new Vector2(Snap((col - 5.5f) * CellW), Snap(2.55f - row * 1.95f));

        public override void Tick()
        {
            if (catalog == null || catalog.Count == 0) { if (MenuInput.Back) Ui.Pop(); return; }
            int col = (catalog.levels[selected].index - 1) % 12, row = catalog.levels[selected].world - 1;
            int ncol = col, nrow = row;
            if (MenuInput.Left) ncol = (col + 11) % 12;
            if (MenuInput.Right) ncol = (col + 1) % 12;
            if (MenuInput.Up) nrow = (row + 2) % 3;
            if (MenuInput.Down) nrow = (row + 1) % 3;
            if (ncol != col || nrow != row)
            {
                int idx = Array.FindIndex(catalog.levels, l => l.world == nrow + 1 && (l.index - 1) % 12 == ncol);
                if (idx >= 0) { selected = idx; GameAudio.Play("menu_move"); }
            }
            if (MenuInput.Confirm && Ready) Choose();
            else if (MenuInput.Back && Ready) { GameAudio.Play("menu_back"); Ui.Pop(); }
            Refresh();
        }

        public void SelectIndex(int i)
        {
            selected = Mathf.Clamp(i, 0, catalog.Count - 1);
            Refresh();
        }

        public void Choose()
        {
            var l = SelectedLevel;
            if (l == null) return;
            if (!GameProgress.IsUnlocked(l)) { GameAudio.Play("menu_locked"); return; }
            GameAudio.Play("menu_select");
            Ui.StartLevel(l);
        }

        private void Refresh()
        {
            if (frame == null) return;
            var l = catalog.levels[selected];
            Vector2 p = CellPos((l.index - 1) % 12, l.world - 1);
            frame.transform.localPosition = new Vector3(p.x, p.y, 0f);
            bool unlocked = GameProgress.IsUnlocked(l);
            title.Text = unlocked ? $"{l.levelId}  {l.displayName.ToUpperInvariant()}" : $"{l.levelId}  ???";
            var r = GameProgress.Data.Find(l.levelId);
            if (!unlocked) { info.Text = "LOCKED: FINISH THE LEVEL BEFORE IT"; info2.Text = ""; return; }
            string diff = new string('*', Mathf.Clamp(l.difficulty, 1, 5));
            if (r != null && r.completed)
            {
                info.Text = $"BEST {FormatTime(r.bestTime)}   FEWEST DEATHS {Mathf.Max(0, r.fewestDeaths)}";
                info2.Text = $"DIFFICULTY {diff}   TOTAL DEATHS HERE {r.deaths}";
            }
            else
            {
                info.Text = $"NOT FINISHED YET   DEATHS HERE {(r != null ? r.deaths : 0)}";
                info2.Text = $"DIFFICULTY {diff}   PAR {FormatTime(l.parTime)}";
            }
        }
    }

    // ------------------------------------------------------------------ settings
    public class SettingsScreen : MenuScreen
    {
        protected override void Build()
        {
            Dim(0.6f);
            Text("SETTINGS", 0f, 4.2f, UiColors.Gold, TextAlign.Center, 2);
            var s = GameProgress.Data.settings;
            Add("MASTER VOLUME", null, () => Pct(s.masterVolume), d => { s.masterVolume = Step(s.masterVolume, d); GameSettings.Apply(); });
            Add("MUSIC", null, () => Pct(s.musicVolume), d => { s.musicVolume = Step(s.musicVolume, d); GameSettings.Apply(); });
            Add("SOUND EFFECTS", null, () => Pct(s.sfxVolume), d => { s.sfxVolume = Step(s.sfxVolume, d); GameSettings.Apply(); GameAudio.Play("jump"); });
            Add("FULLSCREEN", null, () => s.fullscreen ? "ON" : "OFF", d => { s.fullscreen = !s.fullscreen; GameSettings.Apply(); });
            Add("SCREEN SHAKE", null, () => s.screenShake ? "ON" : "OFF", d => { s.screenShake = !s.screenShake; GameSettings.Apply(); });
            Add("BACK", OnBack);
            ListTop = 2.3f;
            BuildList(12f);
            Text("LEFT / RIGHT TO CHANGE", 0f, -4.6f, UiColors.Dim);
        }

        private static string Pct(float v) => $"{Mathf.RoundToInt(v * 100f),3}%";
        private static float Step(float v, int d) => Mathf.Clamp01(Mathf.Round(v * 10f + d) / 10f);

        protected override void OnBack()
        {
            GameProgress.Save();
            GameAudio.Play("menu_back");
            Ui.Pop();
        }
    }

    // ------------------------------------------------------------------ achievements
    public class AchievementsScreen : UiScreen
    {
        protected override void Build()
        {
            Dim(0.6f);
            Text("ACHIEVEMENTS", 0f, 4.5f, UiColors.Gold, TextAlign.Center, 2);
            var p = PlatformServices.Current;
            Panel(0f, -0.2f, 17.5f, 8.2f);
            for (int i = 0; i < Achievements.All.Length; i++)
            {
                var a = Achievements.All[i];
                bool got = p.IsAchievementUnlocked(a.id);
                float y = 3.1f - i * 1.05f;
                Sprite(got ? Skin.star : Skin.lockIcon, -7.8f, y - 0.05f);
                Text(a.name.ToUpperInvariant(), -7.0f, y + 0.05f, got ? UiColors.Gold : Color.white, TextAlign.Left);
                Text(a.description.ToUpperInvariant(), -7.0f, y - 0.5f, UiColors.Dim, TextAlign.Left);
            }
            Text($"PLATFORM: {p.Name.ToUpperInvariant()}", 0f, -5.1f, UiColors.Locked);
        }

        public override void Tick()
        {
            if ((MenuInput.Back || MenuInput.Confirm) && Ready) { GameAudio.Play("menu_back"); Ui.Pop(); }
        }
    }

    // ------------------------------------------------------------------ pause
    public class PauseScreen : MenuScreen
    {
        public override bool PausesGame => true;

        protected override void Build()
        {
            Dim(0.5f);
            Text("PAUSED", 0f, 3.6f, UiColors.Gold, TextAlign.Center, 3);
            var runner = LevelRunner.Current;
            if (runner != null && runner.Level != null)
                Text($"{runner.Level.levelId}  {runner.Level.displayName.ToUpperInvariant()}   DEATHS {runner.Deaths}", 0f, 2.3f, UiColors.Dim);
            Add("RESUME", Resume);
            Add("RESTART LEVEL", () => { Ui.CloseAll(); LevelRunner.Current?.Restart(); });
            Add("LEVEL SELECT", () => Ui.Push(new LevelSelectScreen()));
            Add("SETTINGS", () => Ui.Push(new SettingsScreen()));
            Add("MAIN MENU", () => { GameProgress.Save(); Ui.GoToMainMenu(); });
            ListTop = 1.0f;
            BuildList(9f);
        }

        private void Resume() => Ui.CloseAll();

        protected override void OnBack()
        {
            GameAudio.Play("menu_back");
            Resume();
        }

        public override void Tick()
        {
            if (MenuInput.Pause && Ready) { Resume(); return; }
            base.Tick();
        }
    }

    // ------------------------------------------------------------------ results
    public class ResultsScreen : UiScreen
    {
        private readonly LevelDefinition level;
        private readonly float time;
        private readonly int deaths;
        private readonly bool newBest;
        private readonly Action onContinue;
        private readonly float autoContinue;
        private bool done;
        private PixelText hint;

        public override bool HidesHud => false;

        public ResultsScreen(LevelDefinition level, float time, int deaths, bool newBest, float autoContinue, Action onContinue)
        {
            this.level = level;
            this.time = time;
            this.deaths = deaths;
            this.newBest = newBest;
            this.autoContinue = autoContinue;
            this.onContinue = onContinue;
        }

        protected override void Build()
        {
            Panel(0f, 0.6f, 11f, 4.6f);
            Text("LEVEL CLEAR!", 0f, 1.9f, UiColors.Gold, TextAlign.Center, 2);
            if (level != null) Text($"{level.levelId}  {level.displayName.ToUpperInvariant()}", 0f, 1.15f, UiColors.Dim);
            Text($"TIME   {FormatTime(time)}{(newBest ? "  NEW BEST!" : "")}", 0f, 0.35f, newBest ? UiColors.Good : Color.white);
            Text($"DEATHS {deaths}{(deaths == 0 ? "  FLAWLESS!" : "")}", 0f, -0.35f, deaths == 0 ? UiColors.Good : Color.white);
            hint = Text("SPACE / A: NEXT", 0f, -1.15f, UiColors.Dim);
        }

        public override void Tick()
        {
            if (done) return;
            hint.Color = Mathf.FloorToInt(Time.unscaledTime * 3f) % 2 == 0 ? UiColors.Dim : Color.white;
            if ((MenuInput.Confirm && Age > 0.35f) || (autoContinue >= 0f && Age >= autoContinue))
            {
                done = true;
                onContinue?.Invoke();
            }
        }
    }

    // ------------------------------------------------------------------ the end
    public class CreditsScreen : UiScreen
    {
        protected override void Build()
        {
            Dim(0.75f);
            Text("YOU MADE IT.", 0f, 3.3f, UiColors.Gold, TextAlign.Center, 3);
            Text("ALL 36 LEVELS. NOTHING WAS FAIR.", 0f, 1.9f, Color.white);
            Text("EXCEPT THE THINGS THAT WERE.", 0f, 1.3f, Color.white);
            var data = GameProgress.Data;
            float total = data.levels.Where(l => l.completed).Sum(l => l.bestTime);
            Text($"TOTAL DEATHS {data.totalDeaths}", 0f, 0.1f, UiColors.Dim);
            Text($"SUM OF BEST TIMES {FormatTime(total)}", 0f, -0.5f, UiColors.Dim);
            Text("PROJECT TROLL", 0f, -2.0f, Color.white, TextAlign.Center, 2);
            Text("THANKS FOR PLAYING", 0f, -2.8f, UiColors.Dim);
            Text("SPACE / A: MAIN MENU", 0f, -4.6f, UiColors.Locked);
        }

        public override void Tick()
        {
            if ((MenuInput.Confirm || MenuInput.Back) && Age > 1f) Ui.GoToMainMenu();
        }
    }
}
