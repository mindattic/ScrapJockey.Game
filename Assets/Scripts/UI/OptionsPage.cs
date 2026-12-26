using System;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The options (RSB-T167): video, graphics and sound, over whichever menu opened them. Whoever ticks that menu ticks this instead while it's
    /// open. Everything takes effect as it's changed, and is kept.
    /// </summary>
    public static class OptionsPage
    {
        sealed class Row
        {
            public string Name, Line = "";
            public Func<string> Value;
            /// <summary>How full the bar is, for a setting that's an amount; or null.</summary>
            public Func<float> Bar;
            public int Steps = 10;
            public Action<int> Step;
            public Action<int> Set;
        }

        static readonly string[] tabs = { "VIDEO", "GRAPHICS", "SOUND" };
        static readonly Row[][] pages = { Video(), Graphics(), Sound() };
        const float RowTop = 172f, RowStep = 58f, RowHeight = 50f, BarWidth = 330f;

        public static bool IsOpen { get; private set; }
        static int tab, row, dragging = -1;

        static Row[] Rows => pages[tab];

        static Row Pick(string name, Settings.Choice c, string line, bool bar = false) => new Row
        {
            Name = name, Line = line, Value = () => c.Name, Bar = bar ? () => c.Share : (Func<float>)null, Steps = c.Names.Length - 1,
            Step = by => c.At = bar ? c.At + by : (c.At + by + c.Names.Length) % c.Names.Length, Set = to => c.At = to
        };

        static Row[] Video() => new[]
        {
            new Row { Name = "DISPLAY", Line = "F switches between a window and full screen at any time", Value = () => Settings.ModeName, Step = Settings.StepMode },
            new Row { Name = "RESOLUTION", Line = "The sizes this screen can show", Value = () => Settings.ShapeName, Step = Settings.StepShape },
            Pick("V-SYNC", Settings.Sync, "Stops the picture tearing, and holds the frame rate to the screen's"),
            Pick("FRAME RATE", Settings.Rate, "The most frames a second, when V-SYNC is off"),
            Pick("BRIGHTNESS", Settings.Brightness, "Turn it down for a dark room", true)
        };

        static Row[] Graphics() => new[]
        {
            new Row { Name = "CHUNKY PIXELS", Line = "The old red screen. Off draws every line sharp", Value = () => PixelView.I.On ? "ON" : "OFF", Step = _ => PixelView.I.Toggle() },
            Pick("PIXEL SIZE", Settings.PixelSize, "Smaller pixels show more, and ask more of the machine"),
            Pick("SMOOTH EDGES", Settings.Smooth, "Only when chunky pixels are off"),
            new Row { Name = "SCAN LINES", Line = "The dark lines across the screen", Value = () => Game.I.Scanlines ? "ON" : "OFF", Step = _ => Game.I.ToggleScanlines() },
            Pick("CROWD", Settings.Crowd, "How many of the people who came are drawn, from the next bout"),
            Pick("SCREEN SHAKE", Settings.Shake, "How far a heavy hit throws the picture", true),
            Pick("STATIC", Settings.Static, "How badly the picture breaks up as your machine does", true),
            Pick("FLASHES", Settings.Flashes, "The red flash when something lands")
        };

        static Row Loud(string name, Mixer.Of w) => new Row
        {
            Name = name, Value = () => Mixer.Get(w) * 100 / Mixer.Top + "%", Bar = () => Mixer.Get(w) / (float)Mixer.Top,
            Step = by => Volume(w, Mixer.Get(w) + by), Set = to => Volume(w, to)
        };

        static Row[] Sound() => new[]
        {
            Loud("MASTER", Mixer.Of.Master), Loud("SOUND EFFECTS", Mixer.Of.Effects), Loud("MUSIC", Mixer.Of.Music), Loud("VOICES", Mixer.Of.Voice),
            new Row { Name = "ANNOUNCERS", Line = "Two people talking over your fight", Value = () => Ringside.Off ? "OFF" : "ON", Step = _ => Ringside.Off = !Ringside.Off },
            new Row { Name = "ALL SOUND", Line = "M does this at any time", Value = () => AudioHub.I.Muted ? "OFF" : "ON", Step = _ => AudioHub.I.ToggleMute() }
        };

        /// <summary>Moves a volume and lets you hear what it moved; the music is playing already.</summary>
        static void Volume(Mixer.Of w, int to)
        {
            int from = Mixer.Get(w);
            if (!Mixer.Set(w, to)) return;
            if (to > from && AudioHub.I.Muted) AudioHub.I.ToggleMute();
            if (w == Mixer.Of.Voice) Ringside.I.Sample();
            else if (w != Mixer.Of.Music) AudioHub.I.Play(Sfx.Hit);
        }

        public static void Open() => Open(0);
        public static void Open(int at)
        {
            Settings.Look();
            IsOpen = true;
            tab = Mathf.Clamp(at, 0, tabs.Length - 1);
            row = 0;
            dragging = -1;
        }

        public static void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Settings.Tick(true);
            PlayerPrefs.Save();
            Game.I.Relabel();
            Debug.Log("[ScrapJockey] options: sound " + AudioHub.I.Levels + "; " + Settings.Rate.Name + " frames, v-sync " + Settings.Sync.Name + ", pixels " + Settings.PixelSize.Name);
        }

        static void Leave()
        {
            Close();
            AudioHub.I.Play(Sfx.Back);
        }

        static void Turn(int to)
        {
            tab = (to + tabs.Length) % tabs.Length;
            row = 0;
            dragging = -1;
            AudioHub.I.Play(Sfx.Select, 0.6f);
        }

        /// <summary>Row 0 is the tabs, the last is BACK, and the settings are between them.</summary>
        static int BackRow => Rows.Length + 1;

        public static void Tick(GameInput gi)
        {
            Settings.Tick();
            // Pause first: the pad's Start is both Pause and Confirm.
            if (gi.Pause || gi.Back || gi.Confirm && row == BackRow) { Leave(); return; }
            if (gi.Skip) { Turn(tab + 1); return; }
            int was = row;
            if (gi.Up) row = (row + BackRow) % (BackRow + 1);
            if (gi.Down) row = (row + 1) % (BackRow + 1);
            if (row != was) AudioHub.I.Play(Sfx.Select, 0.5f);
            if (row == BackRow) return;
            int by = gi.Left != gi.Right ? (gi.Right ? 1 : -1) : 0;
            if (row == 0)
            {
                if (by == 0) return;
                Turn(tab + by);
                return;
            }
            Row r = Rows[row - 1];
            if (by == 0 && gi.Confirm && r.Bar == null) by = 1;
            if (by == 0) return;
            r.Step(by);
            if (tab != 2) AudioHub.I.Play(Sfx.Select, 0.5f);
        }

        static Rect Tab(int i) => new Rect(Ui.Width * 0.5f - 330f + i * 224f, 104f, 212f, 42f);
        static Rect At(int i) => new Rect(Ui.Width * 0.5f - 460f, RowTop + (i - 1) * RowStep, 920f, RowHeight);
        static Rect Bar(int i) => new Rect(Ui.Width * 0.5f + 20f, RowTop + (i - 1) * RowStep + 14f, BarWidth, RowHeight - 28f);

        public static void Draw()
        {
            Mouse(Event.current);
            if (Event.current.type != EventType.Repaint) return;
            float W = Ui.Width;
            Ui.Fill(new Rect(0f, 0f, W, Ui.Height), new Color(0f, 0f, 0f, 0.95f));
            Ui.Text(new Rect(0f, 24f, W, 70f), "OPTIONS", 56, Pal.Bright);
            for (int i = 0; i < tabs.Length; i++)
            {
                Rect r = Tab(i);
                if (i == tab) Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.8f));
                Ui.Frame(r, i == tab ? row == 0 ? Pal.Bright : Pal.Mid : Pal.Dark, i == tab && row == 0 ? 3f : 2f);
                Ui.Text(r, tabs[i], 24, i == tab ? Pal.Bright : Pal.Mid);
            }
            for (int i = 1; i <= BackRow; i++)
            {
                bool sel = i == row;
                Rect r = At(i);
                Color c = sel ? Pal.Bright : Pal.Mid;
                if (sel)
                {
                    Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.65f));
                    Ui.Frame(r, Pal.Bright);
                }
                if (i == BackRow) { Ui.Text(r, "BACK", 24, c); continue; }
                Row s = Rows[i - 1];
                Ui.Text(new Rect(r.x + 20f, r.y, 320f, r.height), s.Name, 24, c, TextAnchor.MiddleLeft);
                if (s.Bar != null)
                {
                    Ui.Segments(Bar(i), s.Bar(), s.Steps, c, new Color(0.2f, 0f, 0f, 1f));
                    Ui.Text(new Rect(r.xMax - 100f, r.y, 84f, r.height), s.Value(), 21, c, TextAnchor.MiddleRight);
                }
                else Ui.Text(new Rect(r.xMax - 480f, r.y, 464f, r.height), "<  " + s.Value() + "  >", 23, c, TextAnchor.MiddleRight);
            }
            string line = row == 0 || row == BackRow ? "" : Rows[row - 1].Line;
            if (tab == 2 && AudioHub.I.Muted) line = "ALL SOUND IS OFF.  M TURNS IT BACK ON";
            Ui.Text(new Rect(0f, 650f, W, 26f), line, 17, Pal.Bright);
            Ui.Text(new Rect(0f, 682f, W, 26f), "UP / DOWN  CHOOSE     LEFT / RIGHT  CHANGE     TAB  NEXT PAGE     ESC  BACK", 15, Pal.Mid);
        }

        static void Mouse(Event e)
        {
            if (!e.isMouse) return;
            if (e.type == EventType.MouseUp) dragging = -1;
            if (e.type == EventType.MouseDown && e.button == 0)
            {
                for (int i = 0; i < tabs.Length; i++) if (Tab(i).Contains(e.mousePosition)) { if (i != tab) Turn(i); e.Use(); return; }
                for (int i = 1; i <= BackRow; i++)
                {
                    if (!At(i).Contains(e.mousePosition)) continue;
                    row = i;
                    if (i == BackRow) { Leave(); break; }
                    Row r = Rows[i - 1];
                    if (r.Bar != null) { if (e.mousePosition.x > Bar(i).x - 20f) dragging = i; }
                    else if (e.mousePosition.x > At(i).x + 380f) { r.Step(e.mousePosition.x > At(i).xMax - 240f ? 1 : -1); AudioHub.I.Play(Sfx.Select, 0.5f); }
                    break;
                }
            }
            if (IsOpen && dragging >= 1 && dragging <= Rows.Length && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
                Rows[dragging - 1].Set(Mathf.Clamp(Mathf.RoundToInt((e.mousePosition.x - Bar(dragging).x) / BarWidth * Rows[dragging - 1].Steps), 0, Rows[dragging - 1].Steps));
            e.Use();        // the menu underneath doesn't hear it
        }
    }
}
