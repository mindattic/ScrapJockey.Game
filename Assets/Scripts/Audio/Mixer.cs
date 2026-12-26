using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// How loud everything is (RSB-T97): master over the lot, and sound effects, music and voices under it. All are at the
    /// top until somebody turns them down, and they're remembered.
    /// </summary>
    public static class Mixer
    {
        public enum Of { Master, Effects, Music, Voice }
        public const int Top = 10;
        static readonly string[] Keys = { "scrapjockey.volume.master", "scrapjockey.volume.effects", "scrapjockey.volume.music", "scrapjockey.volume.voice" };
        static int[] at;

        static int[] At
        {
            get
            {
                if (at != null) return at;
                at = new int[Keys.Length];
                for (int i = 0; i < at.Length; i++) at[i] = Mathf.Clamp(PlayerPrefs.GetInt(Keys[i], Top), 0, Top);
                return at;
            }
        }

        public static int Get(Of w) => At[(int)w];

        /// <summary>What to multiply by. Squared, so halfway along sounds about half as loud.</summary>
        public static float Gain(Of w)
        {
            float v = At[(int)w] / (float)Top;
            return v * v;
        }

        /// <summary>True if that moved it.</summary>
        public static bool Set(Of w, int to)
        {
            to = Mathf.Clamp(to, 0, Top);
            if (At[(int)w] == to) return false;
            At[(int)w] = to;
            if (!PressKeys.On) PlayerPrefs.SetInt(Keys[(int)w], to);
            if (w == Of.Master) AudioHub.I.ApplyMaster();
            return true;
        }
    }
}
