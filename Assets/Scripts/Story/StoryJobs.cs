using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// Working for a living between the matters on the docket (RSB-T165, RSB-T169, RSB-T170): reading the ships' manifests, talking two people
    /// into the ring, the jobs the plot brings, and the plot itself coming round (StoryPlot.cs).
    /// </summary>
    public sealed partial class StoryMode
    {
        // ---------------------------------------------------------------- what's going on

        bool OnJob => state != null && state.job.on;
        static SetJob SetOf(string id)
        {
            foreach (Turn t in StoryScript.Plot) if (t.Job != null && t.Job.Id == id) return t.Job;
            return null;
        }
        /// <summary>In a den for the money, with nothing being settled (RSB-T174).</summary>
        public bool OnSmall => OnJob && state.job.small;

        /// <summary>The gear the other corner carries: a milestone's own, or the ordinary run of it.</summary>
        public float Carries
        {
            get
            {
                if (state == null) return 0f;
                if (OnSmall) return Mathf.Max(0f, Jobs.Ordinary(state) - 0.5f);
                int mark = Jobs.MilestoneOf(OnJob ? state.job.scrapper : Matter.Fighter);
                return mark > 0 ? mark : Jobs.Ordinary(state);
            }
        }

        /// <summary>How much heavier than its gear the other corner is.</summary>
        public float Heft => state == null || OnSmall ? 1f : Jobs.HeftOf(OnJob ? state.job.scrapper : Matter.Fighter);

        /// <summary>Who the next bout on the page is against, if it's a milestone; or null.</summary>
        string MilestoneDue
        {
            get
            {
                string who = state.pending != "" ? SetOf(state.pending).Scrapper : DocketDue || state.Step == Step.Appeal ? Matter.Fighter : "";
                return Jobs.MilestoneOf(who) > 0 ? who : null;
            }
        }

        static string M(float mark) => mark.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        static bool Under(string scrapper) => Garage.Mark < Jobs.MilestoneOf(scrapper) - 0.3f;

        /// <summary>What there is to get ready for, for the page.</summary>
        string MilestoneLine
        {
            get
            {
                string who = Jobs.NextMilestone(state);
                if (who == null) return "";
                int off = Jobs.BoutOf(who) - BoutNumber;
                return (off <= 0 ? "MILESTONE: " + who : "NEXT MILESTONE: " + who + ", IN " + off + (off == 1 ? " BOUT" : " BOUTS")) + ".  IT CARRIES MARK " + Jobs.MilestoneOf(who) + " GEAR.  YOURS IS MARK " + M(Garage.Mark) +
                       (warned ? ".  PRESS AGAIN TO GO ANYWAY" : off <= 0 && Under(who) ? ".  NOT YET" : "");
            }
        }

        SetJob Set => OnJob && state.job.set != "" ? SetOf(state.job.set) : null;

        /// <summary>The Scrapper in the other corner when it's one of the hundred, or null when it's one of the ten.</summary>
        public RobotDef Def => OnJob ? Jobs.Make(state.job.scrapper, state.job.hard, state.at + 1) : null;

        /// <summary>What this bout pays.</summary>
        public int Purse(bool won) => OnSmall ? Jobs.SmallPurse(state, state.job.pay, won) : OnJob ? Purse(state.job.den, won) : Condition.PurseFor(state == null ? 0 : state.at, won);
        int Purse(bool den, bool won) => Mathf.RoundToInt(Condition.PurseFor(state.at / 3, won) * Jobs.PayOf(den));

        /// <summary>Where it's being fought, and which kind of room that is.</summary>
        public string Room => OnJob ? Jobs.WhereOf(state.job.arc, state.job.den) : "THE WELL, ARC NINE";
        public Venue Venue => !OnJob || state.job.arc == 9 && !state.job.den ? Venue.Well : state.job.den ? Venue.Den : Venue.Hall;

        /// <summary>Which of the hundred bouts it is.</summary>
        public int BoutNumber => Mathf.Min(Jobs.Bouts, Jobs.Done(state) + 1);

        bool Told(string id) => state.told.Contains(id);

        Turn Due()
        {
            if (state.pending != "") return null;
            foreach (Turn t in StoryScript.Plot) if (t.Gap == state.at && t.At <= state.found && !Told(t.Id)) return t;
            return null;
        }

        /// <summary>The docket's next matter waits till there have been enough jobs, and the plot has had its say.</summary>
        bool DocketDue => state.at < StoryScript.Season.Length && state.found >= Jobs.Need(state.at) && state.pending == "";

        /// <summary>There's room for a job of Nine's own finding, with places kept for the ones the plot will bring.</summary>
        bool CanLook
        {
            get
            {
                if (state.Step != Step.Season || state.at >= StoryScript.Season.Length) return false;
                int kept = 0;
                foreach (Turn t in StoryScript.Plot) if (t.Gap == state.at && t.Job != null && (!Told(t.Id) || state.pending == t.Job.Id)) kept++;
                return state.found + kept < Jobs.Need(state.at);
            }
        }

        /// <summary>Whatever in the plot has come round is played before the page. True if something was.</summary>
        bool TellPlot()
        {
            if (state.Step != Step.Season) return false;
            for (Turn t = Due(); t != null; t = Due())
            {
                Turn now = t;
                Action told = () =>
                {
                    state.told.Add(now.Id);
                    if (now.Job != null) state.pending = now.Job.Id;
                    StorySave.Write(state);
                };
                if (now.Scenes.Length > 0) { Play(() => { told(); Season(); }, now.Scenes); return true; }
                told();
            }
            return false;
        }

        // ---------------------------------------------------------------- on the job

        void StartSet()
        {
            SetJob s = SetOf(state.pending);
            state.job = new JobState
            {
                on = true, set = s.Id, scrapper = s.Scrapper, arc = s.Arc, den = s.Den, over = s.Matter,
                hard = s.Id == StoryScript.LastJob ? 10f : Mathf.Min(9.6f, Jobs.HardFor(state, s.Den) + 0.4f)
            };
            At(Step.Job);
            Resume();
        }

        void StartFound(Manifest.Person a, Manifest.Person b, Manifest.Quarrel q, int lies, bool den)
        {
            FlotillaData.Jockey who = Jobs.HiredBy(state, b);
            state.blood += lies;
            state.closed.Add(a.Id);
            state.closed.Add(b.Id);
            state.job = new JobState { on = true, client = a.Id, other = b.Id, over = q.Over, lies = lies, den = den, arc = b.Arc, scrapper = who.scrapper, hard = Jobs.HardFor(state, den) };
            Debug.Log("[ScrapJockey] job: " + a.Name + " against " + b.Name + " over " + q.Over + ", " + Room + ", against " + who.scrapper + ", lies " + lies);
            At(Step.Job);
            Resume();
        }

        /// <summary>A lost job of the plot's is there to be fought again; a found one is settled the other way, and that's that.</summary>
        void JobOver()
        {
            JobState j = state.job;
            SetJob set = Set;
            j.on = false;
            if (j.small) { state.small++; At((Step)j.back); Season(); return; }
            if (set != null && !j.won) { At(Step.Season); Season(); return; }
            state.found++;
            if (set != null) state.pending = "";
            bool end = set != null && set.Id == StoryScript.LastJob;
            At(end ? Step.Ending : Step.Season);
            if (end) Resume(); else Season();
        }

        Scene JobLost()
        {
            SetJob set = Set;
            if (set == null) return Jobs.Result(state.job);
            return new Scene
            {
                Id = "job-lost", Place = Jobs.PlaceOf(set.Arc, set.Den), Cast = new[] { Who.Bettany }, Fighter = set.Scrapper,
                Beats = new[] { new Beat { Kind = BeatKind.Say, Who = Who.Bettany, ToNine = true, Text = "Up. Slowly. That one's not over, and they know it's not over. We'll mend the machine, and then you'll go back in." } }
            };
        }

        // ---------------------------------------------------------------- small fights (RSB-T174)

        void OpenSmall()
        {
            Still(Page.Small);
            menu = 1;
        }

        void StartSmall(int i)
        {
            state.job = Jobs.Small(state, i);
            state.job.on = true;
            At(Step.Job);
            Resume();
        }

        void TickSmall(GameInput gi)
        {
            if (gi.Back) { AudioHub.I.Play(Sfx.Back); Season(); return; }
            if (gi.Up || gi.Down) { menu = (menu + (gi.Up ? Jobs.SmallFights - 1 : 1)) % Jobs.SmallFights; AudioHub.I.Play(Sfx.Select, 0.5f); }
            if (gi.Confirm && still > 0.35f) { AudioHub.I.Play(Sfx.Clink, 0.6f); StartSmall(menu); }
        }

        void DrawSmall()
        {
            float W = Ui.Width, x = W * 0.5f - 470f, wide = 940f;
            Ui.Fill(new Rect(0f, 0f, W, Ui.Height), new Color(0f, 0f, 0f, 0.8f));
            Ui.Text(new Rect(x, 24f, wide, 46f), "SMALL FIGHTS", 36, Pal.Bright, TextAnchor.MiddleLeft);
            Small(x, 76f, wide, "The dens, tonight. Nothing gets settled and nobody writes it down. It's for the money, as often as you like.", 18, Pal.Mid);
            Ui.Text(new Rect(x, 24f, wide, 46f), "SCRAP " + Garage.Scrap, 22, Pal.Bright, TextAnchor.MiddleRight);
            for (int i = 0; i < Jobs.SmallFights; i++)
            {
                JobState j = Jobs.Small(state, i);
                bool on = i == menu;
                var r = new Rect(x, 158f + i * 134f, wide, 122f);
                if (on) Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.65f));
                Ui.Frame(r, on ? Waiting : Pal.Dark);
                Color c = on ? Pal.Bright : Pal.Mid;
                Ui.Text(new Rect(r.x + 20f, r.y + 8f, wide, 36f), Jobs.SmallNames[i] + ": " + j.scrapper, 27, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(r.x + 20f, r.y + 46f, wide, 24f), Jobs.WhereOf(j.arc, true), 17, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(r.x + 20f, r.y + 76f, wide, 24f), Jobs.SmallLine(j.arc), 16, Pal.Mid, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(r.x, r.y + 8f, wide - 20f, 36f), "WIN " + Jobs.SmallPurse(state, j.pay, true) + "     LOSE " + Jobs.SmallPurse(state, j.pay, false), 22, c, TextAnchor.MiddleRight);
                if (!Clicked(r)) continue;
                Event.current.Use();
                if (on) StartSmall(i); else menu = i;
                return;
            }
            Ui.Text(new Rect(x, 590f, wide, 26f), MilestoneLine, 16, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x, 684f, wide, 26f), "UP / DOWN     ENTER  FIGHT     ESC  BACK", 15, Pal.Mid, TextAnchor.MiddleLeft);
        }

        /// <summary>The bot gets itself ready for a milestone as a player would: small fights till its gear will do. True if it has gone to one.</summary>
        bool Grind()
        {
            if (!Campaign.On || passBouts) return false;
            Campaign.Shop();
            if (MilestoneDue == null || !Under(MilestoneDue)) return false;
            StartSmall(1);
            return true;
        }

        // ---------------------------------------------------------------- the manifest

        const int RollRows = 20;
        int shipAt = 9, rollAt, rollTop;
        bool everyone;
        List<Manifest.Person> roll = new List<Manifest.Person>();

        void OpenManifest()
        {
            Still(Page.Manifest);
            Turn_(shipAt);
        }

        void Turn_(int arc)
        {
            shipAt = (arc + 11) % 12 + 1;
            roll = Manifest.Aboard(shipAt, !everyone, state.closed);
            rollAt = rollTop = 0;
        }

        void MoveRoll(int by)
        {
            if (roll.Count == 0) return;
            rollAt = Mathf.Clamp(rollAt + by, 0, roll.Count - 1);
            if (rollAt < rollTop) rollTop = rollAt;
            if (rollAt >= rollTop + RollRows) rollTop = rollAt - RollRows + 1;
        }

        void TickManifest(GameInput gi)
        {
            if (gi.Back) { AudioHub.I.Play(Sfx.Back); Season(); return; }
            if (gi.Left || gi.Right) { Turn_(shipAt + (gi.Right ? 1 : -1)); AudioHub.I.Play(Sfx.Select, 0.6f); }
            else if (gi.Up || gi.Down) { MoveRoll(gi.Down ? 1 : -1); AudioHub.I.Play(Sfx.Select, 0.4f); }
            else if (gi.Skip) { everyone = !everyone; Turn_(shipAt); AudioHub.I.Play(Sfx.Select, 0.6f); }
            else if (gi.Confirm && still > 0.35f) Approach();
        }

        Manifest.Person Looking => rollAt < roll.Count ? roll[rollAt] : null;

        void DrawManifest()
        {
            float W = Ui.Width, x = Mathf.Max(24f, W * 0.5f - 600f), wide = Mathf.Min(1200f, W - 48f), left = wide * 0.5f, px = x + wide * 0.54f, pw = wide * 0.46f;
            Ui.Fill(new Rect(0f, 0f, W, Ui.Height), new Color(0f, 0f, 0f, 0.88f));
            FlotillaData.Ship ship = Array.Find(Flotilla.Data.ships, s => s.arc == shipAt);
            Ui.Text(new Rect(x, 6f, 900f, 44f), "< " + Flotilla.ArcName(shipAt) + ", THE " + ship.name.ToUpperInvariant() + " >", 32, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x, 48f, wide, 24f), ship.known + ".  " + ship.people + " aboard.  " + (everyone ? "Everybody." : roll.Count + " with a quarrel nobody has settled."), 16, Pal.Mid, TextAnchor.MiddleLeft);
            const float H = 29f;
            for (int i = rollTop; i < Mathf.Min(roll.Count, rollTop + RollRows); i++)
            {
                Manifest.Person p = roll[i];
                var r = new Rect(x - 8f, 84f + (i - rollTop) * H, left + 8f, H - 1f);
                bool on = i == rollAt;
                if (on) { Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.5f)); Ui.Frame(r, Pal.Bright); }
                Color c = on ? Pal.Bright : p.Open != null || p.You ? Pal.Mid : Pal.Dark;
                Ui.Text(new Rect(x, r.y, 330f, r.height), p.Name, 17, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x + 336f, r.y, left - 390f, r.height), p.Work, 14, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x, r.y, left - 8f, r.height), p.Age.ToString(), 15, c, TextAnchor.MiddleRight);
                if (!Clicked(r)) continue;
                Event.current.Use();
                if (on) { Approach(); return; }
                rollAt = i;
            }
            Manifest.Person q = Looking;
            if (q == null) Ui.Text(new Rect(x, 100f, left, 30f), "NOBODY ABOARD IS CROSS WITH ANYBODY. IT WON'T LAST.", 17, Pal.Mid, TextAnchor.MiddleLeft);
            else
            {
                Ui.Text(new Rect(px, 80f, pw, 40f), q.Name.ToUpperInvariant(), 27, Pal.Bright, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(px, 118f, pw, 22f), q.Age + ", GEN " + q.Gen + (q.Work == "" ? "" : "     " + q.Work.ToUpperInvariant()), 15, Pal.Mid, TextAnchor.MiddleLeft);
                float y = 150f;
                Manifest.Quarrel odds = q.Open;
                if (q.You) y = Small(px, y, pw, "This is you. Struck off in year 119. There's a note on the file.", 17, Pal.Bright);
                else if (odds != null)
                {
                    Manifest.Person o = Manifest.All[odds.With];
                    y = Small(px, y, pw, "At odds with " + o.Name + " of " + Case(Flotilla.ArcName(o.Arc)) + ", over " + odds.Over + ", since year " + odds.Year + ".", 17, Pal.Bright);
                    y = Small(px, y + 6f, pw, "Neighbours say: " + Jobs.HintOf(q), 16, Pal.Bright);
                }
                Small(px, y + 14f, pw, q.Life, 15, Pal.Mid);
            }
            Ui.Text(new Rect(x, 684f, wide, 26f), "LEFT / RIGHT  SHIP     UP / DOWN  LOOK     ENTER  GO AND TALK TO THEM     TAB  " + (everyone ? "ONLY THE QUARRELS" : "EVERYBODY ABOARD") + "     ESC  BACK", 15, Pal.Mid, TextAnchor.MiddleLeft);
        }

        static string Case(string arc) => "Arc " + arc.Substring(4, 1) + arc.Substring(5).ToLowerInvariant();

        /// <summary>Text broken to fit; gives back where it ended.</summary>
        static float Small(float x, float y, float w, string text, int size, Color c)
        {
            int most = Mathf.FloorToInt(w / (size * 0.6f));
            float tall = size * 1.36f;
            string line = "";
            foreach (string word in text.Split(' '))
            {
                if (line != "" && line.Length + word.Length + 1 > most)
                {
                    Ui.Text(new Rect(x, y, w + 40f, tall), line, size, c, TextAnchor.MiddleLeft);
                    y += tall;
                    line = "";
                }
                line += (line == "" ? "" : " ") + word;
            }
            Ui.Text(new Rect(x, y, w + 40f, tall), line, size, c, TextAnchor.MiddleLeft);
            return y + tall;
        }

        // ---------------------------------------------------------------- talking them into it

        enum Talk { Client, Other, Where, Shut }
        Talk talk;
        Manifest.Person client, other, facing;
        Manifest.Quarrel quarrel;
        int talkRow, tries, lies;
        string said = "", before = "";
        readonly bool[] tried = new bool[Jobs.Ways.Length];

        void Approach()
        {
            Manifest.Person p = Looking;
            if (p == null || p.Open == null || state.closed.Contains(p.Id)) { AudioHub.I.Play(Sfx.Back, 0.6f); return; }
            client = p;
            quarrel = p.Open;
            other = Manifest.All[quarrel.With];
            lies = 0;
            AudioHub.I.Play(Sfx.Select);
            Still(Page.Talk);
            Meet(Talk.Client, "");
        }

        void Meet(Talk who, string last)
        {
            talk = who;
            before = last;
            tries = talkRow = 0;
            Array.Clear(tried, 0, tried.Length);
            facing = who == Talk.Client ? client : other;
            if (who == Talk.Client) said = Jobs.Greeting(client, other, quarrel, false);
            else if (who == Talk.Other) said = Jobs.Greeting(other, client, quarrel, true);
        }

        int TalkRows => talk == Talk.Where ? 2 : talk == Talk.Shut ? 0 : Jobs.Ways.Length;

        void TickTalk(GameInput gi)
        {
            if (gi.Back) { AudioHub.I.Play(Sfx.Back); OpenManifestAgain(); return; }
            int n = TalkRows;
            if (n > 0 && (gi.Up || gi.Down))
            {
                do talkRow = (talkRow + (gi.Up ? n - 1 : 1)) % n; while (talk != Talk.Where && tried[talkRow]);
                AudioHub.I.Play(Sfx.Select, 0.5f);
            }
            if (gi.Confirm && still > 0.35f) Answer(talkRow);
        }

        void OpenManifestAgain()
        {
            int row = rollAt, top = rollTop;
            Still(Page.Manifest);
            Turn_(shipAt);
            rollTop = Mathf.Clamp(top, 0, Mathf.Max(0, roll.Count - 1));
            rollAt = Mathf.Clamp(row, 0, Mathf.Max(0, roll.Count - 1));
        }

        void Answer(int row)
        {
            if (talk == Talk.Shut) { OpenManifestAgain(); return; }
            if (talk == Talk.Where) { AudioHub.I.Play(Sfx.Clink, 0.6f); StartFound(client, other, quarrel, lies, row == 1); return; }
            if (tried[row]) return;
            Manifest.Person p = facing;
            tries++;
            tried[row] = true;
            bool yes = Jobs.Try(p, row, tries, out said);
            if (row == Jobs.Lie) lies++;
            AudioHub.I.Play(yes ? Sfx.Clink : Sfx.Back, 0.6f);
            if (yes) { Meet(talk == Talk.Client ? Talk.Other : Talk.Where, p.Name + ": \"" + said + "\""); return; }
            if (tries >= Jobs.Tries)
            {
                talk = Talk.Shut;
                state.closed.Add(client.Id);
                // What was said to get this far was still said.
                state.blood += lies;
                StorySave.Write(state);
                return;
            }
            while (tried[talkRow]) talkRow = (talkRow + 1) % Jobs.Ways.Length;
        }

        void DrawTalk()
        {
            float W = Ui.Width, x = W * 0.5f - 470f, wide = 940f;
            Ui.Fill(new Rect(0f, 0f, W, Ui.Height), new Color(0f, 0f, 0f, 0.8f));
            if (talk == Talk.Where) { DrawWhere(x, wide); return; }
            Manifest.Person p = facing;
            Ui.Text(new Rect(x, 24f, wide, 24f), before == "" ? "THE ONE WHO MIGHT HIRE YOU" : "THE OTHER SIDE. THEY HAVE TO WANT IT TOO.", 16, Pal.Mid, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x, 46f, wide, 46f), p.Name.ToUpperInvariant(), 36, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x, 90f, wide, 24f), p.Age + "     " + p.Work.ToUpperInvariant() + "     " + Flotilla.ArcName(p.Arc), 16, Pal.Mid, TextAnchor.MiddleLeft);
            Small(x, 118f, wide, "Neighbours say: " + Jobs.HintOf(p), 17, Pal.Mid);
            if (before != "") Small(x, 148f, wide, before, 14, Pal.Mid);
            Small(x, 192f, wide, "\"" + said + "\"", 25, Pal.Bright);
            if (talk == Talk.Shut)
            {
                Ui.Text(new Rect(x, 330f, wide, 34f), "THAT DOOR IS SHUT. THERE ARE OTHERS.", 22, Pal.Mid, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x, 684f, wide, 26f), "ENTER  BACK TO THE MANIFEST", 16, Waiting, TextAnchor.MiddleLeft);
                return;
            }
            for (int i = 0; i < Jobs.Ways.Length; i++)
            {
                var r = new Rect(x, 306f + i * 68f, wide, 60f);
                bool on = i == talkRow, gone = tried[i];
                if (on) Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.65f));
                Ui.Frame(r, on ? Waiting : Pal.Dark);
                Color c = gone ? Pal.Dark : on ? Pal.Bright : Pal.Mid;
                Ui.Text(new Rect(r.x + 20f, r.y + 4f, wide, 30f), Jobs.Ways[i], 23, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(r.x + 20f, r.y + 33f, wide, 22f), gone ? "You've tried that." : Jobs.WayLines[i], 15, gone ? Pal.Dark : Pal.Mid, TextAnchor.MiddleLeft);
                if (i == Jobs.Lie) Ui.Text(new Rect(r.x, r.y, wide - 20f, r.height), "A LIE     BAD BLOOD +1", 16, c, TextAnchor.MiddleRight);
                if (!Clicked(r)) continue;
                Event.current.Use();
                if (on) Answer(i); else if (!gone) talkRow = i;
                return;
            }
            Ui.Text(new Rect(x, 684f, wide, 26f), "UP / DOWN     ENTER  SAY IT     ESC  LEAVE THEM BE          " + (Jobs.Tries - tries) + (Jobs.Tries - tries == 1 ? " CHANCE LEFT" : " CHANCES"), 15, Pal.Mid, TextAnchor.MiddleLeft);
        }

        void DrawWhere(float x, float wide)
        {
            FlotillaData.Jockey who = Jobs.HiredBy(state, other);
            Ui.Text(new Rect(x, 24f, wide, 46f), "THEY'LL SETTLE IT", 36, Pal.Bright, TextAnchor.MiddleLeft);
            Small(x, 78f, wide, client.Name + " hires you, against " + other.Name + ", over " + quarrel.Over + ".", 20, Pal.Mid);
            Small(x, 132f, wide, before, 17, Pal.Mid);
            Ui.Text(new Rect(x, 200f, wide, 40f), other.Name.ToUpperInvariant() + " HAS HIRED " + who.scrapper, 24, Pal.Bright, TextAnchor.MiddleLeft);
            Small(x, 238f, wide, "Number " + who.rank + ". " + who.name + ", " + who.age + ", " + who.won + " won and " + who.lost + " lost. " + who.line, 17, Pal.Mid);
            for (int i = 0; i < 2; i++)
            {
                bool den = i == 1, on = i == talkRow;
                var r = new Rect(x, 330f + i * 124f, wide, 112f);
                if (on) Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.65f));
                Ui.Frame(r, on ? Waiting : Pal.Dark);
                Color c = on ? Pal.Bright : Pal.Mid;
                Ui.Text(new Rect(r.x + 20f, r.y + 8f, wide, 36f), (den ? "SETTLE IT IN THE SCRAPPERS' DEN" : "SETTLE IT BY THE ACCORD"), 27, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(r.x + 20f, r.y + 44f, wide, 24f), Jobs.WhereOf(other.Arc, den), 17, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(r.x + 20f, r.y + 70f, wide, 24f), den ? "No Clerk, low pipes, and nobody to stop it. They'll come at you harder." : "Sanctioned. The Clerk reads it, and it's written down.", 16, Pal.Mid, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(r.x, r.y + 8f, wide - 20f, 36f), "WIN " + Purse(den, true) + "     LOSE " + Purse(den, false), 22, c, TextAnchor.MiddleRight);
                if (!Clicked(r)) continue;
                Event.current.Use();
                if (on) Answer(i); else talkRow = i;
                return;
            }
            Ui.Text(new Rect(x, 684f, wide, 26f), "UP / DOWN     ENTER  TAKE THE JOB     ESC  WALK AWAY", 15, Pal.Mid, TextAnchor.MiddleLeft);
        }

        // ---------------------------------------------------------------- for the bot, and for pictures

        /// <summary>The bot finds itself something: the first few quarrels it comes to, told the truth mostly, in a hall mostly.</summary>
        void FindJob()
        {
            for (int i = 0; i < 12; i++)
            {
                Turn_(shipAt + 5);
                if (roll.Count == 0) continue;
                Manifest.Person a = roll[Jobs.Roll(state.closed.Count + i, roll.Count)];
                int n = Jobs.Done(state);
                StartFound(a, Manifest.All[a.Open.With], a.Open, autoKeeps && n % 3 == 0 ? 1 : 0, n % 4 == 1);
                return;
            }
        }

        /// <summary>-scene manifest, talk, other, where, small or milestone.</summary>
        bool PicturePage(string name)
        {
            if (name != "manifest" && name != "talk" && name != "other" && name != "where" && name != "small" && name != "milestone") return false;
            state.Step = Step.Season;
            if (name == "small") { OpenSmall(); return true; }
            if (name == "milestone")
            {
                // As it is when the next matter on the docket is a milestone and all the jobs before it are done.
                foreach (Turn t in StoryScript.Plot) if (t.Gap == state.at) state.told.Add(t.Id);
                state.found = Jobs.Need(state.at);
                Season();
                return true;
            }
            OpenManifest();
            if (name == "manifest") { MoveRoll(3); return true; }
            Approach();
            if (name != "talk") Answer((int)client.Temper);
            if (name == "where") Answer((int)other.Temper);
            return true;
        }
    }
}
