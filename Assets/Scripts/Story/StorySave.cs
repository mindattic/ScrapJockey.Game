using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>Where a story has got to. Each is somewhere it can be left and picked up again.</summary>
    public enum Step { Opening, Before, Reading, After, Lost, Appeal, Season, Ending, Done, Spar, Job, JobWon, JobLost }     // saved by number: Spar comes first, but goes last

    [Serializable]
    public sealed class StoryState
    {
        public int schema = Now;
        public const int Now = 2;
        /// <summary>Which settlement is next or being fought, 0..9; 10 when they're all settled.</summary>
        public int at;
        public int step;
        /// <summary>What was done with the file: "", StoryScript.Opened or StoryScript.Kept.</summary>
        public string file = "";
        /// <summary>How often this matter has been lost, and how often any has.</summary>
        public int losses, appeals;

        // ---- working for a living (RSB-T165)
        /// <summary>Jobs done since the last matter was settled, and how many lies it has taken to get work.</summary>
        public int found, blood;
        /// <summary>Small fights fought for the money (RSB-T174).</summary>
        public int small;
        /// <summary>What was done with Silvestri: "", StoryScript.Down or StoryScript.Hit.</summary>
        public string end = "";
        /// <summary>The Scrappers Nine has fought, the ones beaten, and which turns of the plot have come round.</summary>
        public List<string> met = new List<string>(), beat = new List<string>(), told = new List<string>();
        /// <summary>The job the plot has brought that hasn't been won yet.</summary>
        public string pending = "";
        /// <summary>People in the manifests with nothing more to say to Nine.</summary>
        public List<int> closed = new List<int>();
        public JobState job = new JobState();

        public Step Step { get => (Step)step; set => step = (int)value; }
    }

    /// <summary>
    /// The story's own save (RSB-T49), apart from the circuit's record. A save that can't be read starts the story again
    /// rather than stopping the game, and one that makes no sense is put right as far as it can be.
    /// </summary>
    public static class StorySave
    {
        const string Key = "scrapjockey.story";

        /// <summary>Nothing is written this session: the bot is playing, or it's for pictures.</summary>
        public static bool ReadOnly;

        public static StoryState Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            if (json == "") return null;
            try
            {
                StoryState s = JsonUtility.FromJson<StoryState>(json);
                return s == null ? null : Tidy(s);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ScrapJockey] the story's save can't be read, so it starts again: " + e.Message);
                return null;
            }
        }

        public static StoryState Tidy(StoryState s)
        {
            int all = StoryScript.Season.Length;
            s.at = Mathf.Clamp(s.at, 0, all);
            if (!Enum.IsDefined(typeof(Step), s.step)) s.Step = s.at == 0 ? Step.Opening : Step.Season;
            if (s.file != StoryScript.Opened && s.file != StoryScript.Kept) s.file = "";
            if (s.at > 0 && s.Step == Step.Spar) s.Step = Step.Season;
            s.losses = Mathf.Max(0, s.losses);
            s.appeals = Mathf.Max(0, s.appeals);
            // Past the ninth, the file has been dealt with one way or the other.
            if (s.at >= 9 && s.file == "") s.file = StoryScript.Kept;
            if (s.schema < 2)
            {
                // From before there were jobs: the matters settled stand, and a story that had ended has ended.
                for (int i = 0; i < s.at; i++) Fought(s, StoryScript.Season[i].Fighter, true);
                if (s.at >= all) { Fought(s, "IRONMONGER", true); s.end = StoryScript.Down; s.found = 1; }
                s.schema = StoryState.Now;
            }
            if (s.end != StoryScript.Down && s.end != StoryScript.Hit) s.end = "";
            JobState j = s.job;
            int people = j.on && !j.small && j.set == "" ? Manifest.All.Length : 0;
            if (j.on && !j.small && (Jobs.Jockey(j.scrapper) == null || j.set == "" && (j.client < 0 || j.other < 0 || j.client >= people || j.other >= people))) j.on = false;
            if ((s.Step == Step.Job || s.Step == Step.JobWon || s.Step == Step.JobLost) != j.on) { j.on = false; if (s.Step >= Step.Job) s.Step = Step.Season; }
            if (s.pending != "" && !Array.Exists(StoryScript.Plot, t => t.Job != null && t.Job.Id == s.pending)) s.pending = "";
            // The last door is after the docket (RSB-T163).
            bool over = s.beat.Contains("IRONMONGER");
            if (j.on && j.small) return s;          // it goes back to wherever it was
            if (s.at >= all && over && s.Step != Step.Ending && s.Step != Step.Done && s.Step != Step.JobWon) s.Step = Step.Ending;
            if (s.at >= all && !over && s.Step != Step.Job && s.Step != Step.JobLost) s.Step = Step.Season;
            if (s.at < all && (s.Step == Step.Ending || s.Step == Step.Done)) s.Step = Step.Season;
            return s;
        }

        /// <summary>One of the hundred has been met in the ring.</summary>
        public static void Fought(StoryState s, string scrapper, bool won)
        {
            if (!s.met.Contains(scrapper)) s.met.Add(scrapper);
            if (won && !s.beat.Contains(scrapper)) s.beat.Add(scrapper);
        }

        public static void Write(StoryState s)
        {
            if (ReadOnly || s == null) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }
    }
}
