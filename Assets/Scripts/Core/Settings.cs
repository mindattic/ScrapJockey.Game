using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// How the game is shown on this machine (RSB-T167): the window, the frame rate and how the picture is drawn. Kept between sessions.
    /// How loud it is lives in Mixer. Unity itself remembers the window's size and mode.
    /// </summary>
    public static class Settings
    {
        /// <summary>A setting with a few values to step through.</summary>
        public sealed class Choice
        {
            readonly string key;
            readonly int first;
            readonly Action changed;
            int at = -1;
            public readonly string[] Names;

            public Choice(string key, int first, Action changed, params string[] names)
            {
                this.key = "scrapjockey.set." + key;
                this.first = first;
                this.changed = changed;
                Names = names;
            }

            public int At
            {
                get => at >= 0 ? at : at = Mathf.Clamp(PlayerPrefs.GetInt(key, first), 0, Names.Length - 1);
                set
                {
                    value = Mathf.Clamp(value, 0, Names.Length - 1);
                    if (value == At) return;
                    at = value;
                    if (!PressKeys.On) PlayerPrefs.SetInt(key, value);
                    changed?.Invoke();
                }
            }

            public string Name => Names[At];
            public float Share => At / (Names.Length - 1f);
        }

        static string[] Percents
        {
            get
            {
                var p = new string[11];
                for (int i = 0; i < p.Length; i++) p[i] = i * 10 + "%";
                return p;
            }
        }

        static readonly int[] rates = { 30, 60, 90, 120, 144, 240, -1 };
        static readonly float[] sizes = { 240f, 360f, 540f };
        static readonly int[] samples = { 0, 2, 4, 8 };

        public static readonly Choice Sync = new Choice("vsync", 0, Pace, "OFF", "ON");
        public static readonly Choice Rate = new Choice("rate", 1, Pace, "30", "60", "90", "120", "144", "240", "NO LIMIT");
        public static readonly Choice Brightness = new Choice("brightness", 10, null, "50%", "55%", "60%", "65%", "70%", "75%", "80%", "85%", "90%", "95%", "100%");
        public static readonly Choice PixelSize = new Choice("pixels", 1, null, "BIG", "MEDIUM", "SMALL");
        public static readonly Choice Smooth = new Choice("smooth", 2, Pace, "OFF", "2X", "4X", "8X");
        public static readonly Choice Shake = new Choice("shake", 10, null, Percents);
        public static readonly Choice Flashes = new Choice("flashes", 1, null, "OFF", "ON");
        public static readonly Choice Static = new Choice("static", 10, null, Percents);
        public static readonly Choice Crowd = new Choice("crowd", 2, null, "THIN", "HALF", "FULL");

        /// <summary>About how many rows of pixels the chunky picture has.</summary>
        public static float Lines => sizes[PixelSize.At];

        /// <summary>The frame rate and the smoothing, as they're set. A bot running flat out sets its own.</summary>
        public static void Pace()
        {
            if (Trials.On || Campaign.On && Campaign.Quick) return;
            QualitySettings.vSyncCount = Sync.At;
            Application.targetFrameRate = rates[Rate.At];
            QualitySettings.antiAliasing = samples[Smooth.At];
        }

        // ---------------------------------------------------------------- the window

        static readonly FullScreenMode[] modes = { FullScreenMode.Windowed, FullScreenMode.FullScreenWindow, FullScreenMode.ExclusiveFullScreen };
        static readonly string[] modeNames = { "WINDOW", "BORDERLESS FULL SCREEN", "FULL SCREEN" };
        static List<Vector2Int> shapes;
        static int mode, shape;
        static float due = -1f;

        /// <summary>Reads what the window is now, before the page shows it.</summary>
        public static void Look()
        {
            mode = Mathf.Max(0, Array.IndexOf(modes, Screen.fullScreenMode));
            shapes = new List<Vector2Int>();
            foreach (Resolution r in Screen.resolutions)
            {
                var s = new Vector2Int(r.width, r.height);
                if (s.x >= 960 && s.y >= 540 && !shapes.Contains(s)) shapes.Add(s);
            }
            var now = new Vector2Int(Screen.width, Screen.height);
            if (!shapes.Contains(now)) shapes.Add(now);
            shapes.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            shape = shapes.IndexOf(now);
            due = -1f;
        }

        public static string ModeName => modeNames[mode];
        /// <summary>A borderless full screen is always the screen's own size.</summary>
        public static bool Sized => modes[mode] != FullScreenMode.FullScreenWindow;
        public static string ShapeName => Sized ? shapes[shape].x + " X " + shapes[shape].y : "THE SCREEN'S OWN";

        public static void StepMode(int by) { mode = (mode + by + modes.Length) % modes.Length; due = Time.unscaledTime + 0.8f; }
        public static void StepShape(int by)
        {
            if (!Sized) return;
            shape = Mathf.Clamp(shape + by, 0, shapes.Count - 1);
            due = Time.unscaledTime + 0.8f;
        }

        /// <summary>The window changes a moment after the last press, not at every step on the way to the one that's wanted.</summary>
        public static void Tick(bool now = false)
        {
            if (due < 0f || !now && Time.unscaledTime < due) return;
            due = -1f;
            Resolution own = Screen.currentResolution;
            Vector2Int s = Sized ? shapes[shape] : new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
            Screen.SetResolution(s.x, s.y, modes[mode], own.refreshRateRatio);
            Debug.Log("[ScrapJockey] screen: " + s.x + "x" + s.y + " " + modes[mode]);
        }
    }
}
