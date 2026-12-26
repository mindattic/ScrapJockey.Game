using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>What a cross person needs to hear before they'll agree to have it settled (RSB-T170).</summary>
    public enum Temper { Sore, Proud, Careful, Tired }

    /// <summary>The job Nine is on: found in the manifests, or brought by the plot. Saved with the story.</summary>
    [Serializable]
    public sealed class JobState
    {
        public bool on, den, won;
        /// <summary>A small fight in a den, off the hundred (RSB-T174): what it pays against an ordinary job, and the step to go back to.</summary>
        public bool small;
        public float pay;
        public int back;
        /// <summary>The plot's name for it, or empty for one found in the manifests.</summary>
        public string set = "";
        public string scrapper = "", over = "";
        public int arc, client = -1, other = -1, lies;
        public float hard;
    }

    /// <summary>
    /// How work is found and what it's like (RSB-T165, RSB-T170): the rings round the flotilla, who drives for the other side, the words
    /// for talking two people into it, and how far up from Scrapper Rat a jockey has come.
    /// </summary>
    public static class Jobs
    {
        // ---------------------------------------------------------------- how far up

        static readonly (int wins, string name)[] ranks =
        {
            (0, "SCRAPPER RAT"), (4, "DEN FIGHTER"), (12, "JOBBING JOCKEY"), (24, "JOURNEYMAN"), (40, "NAME ON THE BOARD"), (58, "CONTENDER"), (78, "TITLE CONTENDER")
        };

        public static string RankOf(StoryState s)
        {
            if (s.beat.Contains("SOVEREIGN")) return "CHAMPION OF THE TWELVE SHIPS";
            string at = ranks[0].name;
            foreach (var r in ranks) if (s.beat.Count >= r.wins) at = r.name;
            return at;
        }

        /// <summary>What comes next, for the page: "3 MORE WINS TO DEN FIGHTER".</summary>
        public static string NextOf(StoryState s)
        {
            if (s.beat.Contains("SOVEREIGN")) return "";
            foreach (var r in ranks) if (s.beat.Count < r.wins) return r.wins - s.beat.Count + (r.wins - s.beat.Count == 1 ? " MORE WIN TO " : " MORE WINS TO ") + r.name;
            return "BEAT SOVEREIGN TO BE CHAMPION";
        }

        // ---------------------------------------------------------------- a hundred bouts

        /// <summary>
        /// How many jobs there are between one matter on the docket and the next. Ten matters, eighty-nine jobs and the last door make a
        /// hundred bouts, against every one of the hundred once.
        /// </summary>
        public static int Need(int at) => at <= 0 ? 0 : at < 9 ? 10 : at == 9 ? 9 : 1;
        public const int Bouts = 100;

        /// <summary>Bouts settled so far, won or lost.</summary>
        public static int Done(StoryState s)
        {
            int n = s.at + s.found;
            for (int i = 0; i < s.at; i++) n += Need(i);
            return Mathf.Min(n, Bouts);
        }

        // ---------------------------------------------------------------- milestones, and paying for them (RSB-T174)

        /// <summary>
        /// The fights that have to be prepared for, in the order they come: the mark of gear each one carries, and how much heavier it is than
        /// that makes it. Measured with -trial, so that a bot two marks short mostly loses and one that's ready mostly wins.
        /// </summary>
        public static readonly (string scrapper, int mark, float heft)[] Milestones =
        {
            ("AUROCH", 1, 1.45f), ("FURNACE", 2, 1.4f), ("HALYARD", 3, 1.25f), ("CADENCE", 3, 1.35f), ("KETTLEDRUM", 4, 0.94f), ("BULWARK", 4, 1.12f), ("SOVEREIGN", 5, 1f), ("IRONMONGER", 5, 0.96f)
        };
        public static float HeftOf(string scrapper)
        {
            foreach (var m in Milestones) if (m.scrapper == scrapper) return m.heft;
            return 1f;
        }

        public static int MilestoneOf(string scrapper)
        {
            foreach (var m in Milestones) if (m.scrapper == scrapper) return m.mark;
            return 0;
        }

        /// <summary>The next milestone that hasn't been won, or null when they all have.</summary>
        public static string NextMilestone(StoryState s)
        {
            foreach (var m in Milestones) if (!s.beat.Contains(m.scrapper)) return m.scrapper;
            return null;
        }

        /// <summary>Which of the hundred bouts a milestone is.</summary>
        public static int BoutOf(string scrapper)
        {
            int n = 0;
            for (int i = 0; i <= StoryScript.Season.Length; i++)
            {
                foreach (Turn t in StoryScript.Plot) if (t.Gap == i && t.Job != null && t.Job.Scrapper == scrapper) return n + t.At + 1;
                n += Need(i);
                if (i < StoryScript.Season.Length && StoryScript.Season[i].Fighter == scrapper) return n + 1;
                n++;
            }
            return Bouts;
        }

        /// <summary>The gear anybody else carries: half a mark behind the last milestone, so what was bought for that one still tells.</summary>
        public static float Ordinary(StoryState s)
        {
            float m = 0f;
            foreach (var x in Milestones) if (s.beat.Contains(x.scrapper)) m = Mathf.Max(m, x.mark - 0.5f);
            return m;
        }

        // The house machine of each ship's den, by its arc: nobody has ever ranked it, and it fights all night.
        static readonly (string name, string line)[] house =
        {
            ("PETITION", "Built by a committee. The arms disagree."), ("CRUMB", "Two flour sacks and a grudge."), ("SMALL BEER", "Leaks. Nobody asks what."), ("COMPOST", "It smells like it's winning."),
            ("LEFT LUGGAGE", "Nobody has ever come back for it."), ("FOOTNOTE", "Quiet. Gets you at the bottom of the page."), ("CLINKER", "Straight off the slag heap, and still warm."), ("DRIP", "It just keeps coming."),
            ("BUCKET", "A bucket, mostly. It has been hit by everybody."), ("COLD CUTS", "Lives in the store. Stiff till round two."), ("LAUNDRY DAY", "All sleeves."), ("SCALD", "Keep out from in front of it.")
        };
        static (string name, string line) House(int arc) => house[Mathf.Clamp(arc, 1, 12) - 1];

        public const int SmallFights = 3;
        static readonly float[] smallHard = { -2.5f, -1f, 0.2f }, smallPay = { 0.65f, 1f, 1.4f };
        public static readonly string[] SmallNames = { "AN EASY ONE", "A FAIR ONE", "A HARD ONE" };

        /// <summary>One of tonight's three. They move round the ships as they're fought, and there are always three.</summary>
        public static JobState Small(StoryState s, int i)
        {
            int arc = (s.small * 5 + i * 4) % 12 + 1;
            return new JobState
            {
                small = true, den = true, arc = arc, scrapper = House(arc).name, over = "the money", pay = smallPay[i], back = s.step,
                hard = Mathf.Clamp(HardFor(s, false) + smallHard[i], 1f, 9.5f)
            };
        }
        public static string SmallLine(int arc) => House(arc).line;

        /// <summary>Win or lose it covers the worst it can do to the machine, so nobody is ever stuck.</summary>
        public static int SmallPurse(StoryState s, float pay, bool won) => won ? Mathf.Max(Condition.LossFee, Mathf.RoundToInt(Condition.PurseFor(s.at / 3, true) * pay)) : Condition.LossFee;

        static readonly string[] calls =
        {
            "Anybody for the house machine? You, there. Nine. Mind the pipe.", "No matter, no Clerk, no refunds. Money on the crate. Go on.", "House against Nine! It's only money! It's hardly even that!", "You again. Good. The last one cried."
        };
        public static Scene SmallCall(JobState j, int n) => new Scene
        {
            Id = "small", Place = Place.Den, Cast = new Who[0], Fighter = j.scrapper,
            Beats = new[] { new Beat { Kind = BeatKind.Caption, Text = WhereOf(j.arc, true) + "." }, Say(Who.House, calls[Roll(n, calls.Length)], true), new Beat { Kind = BeatKind.Sting, Sting = Sting.Bell } }
        };

        // ---------------------------------------------------------------- where it's fought

        static readonly string[] halls = { "", "THE COUNCIL FLOOR", "THE BAND HALL", "THE BEARING HOUSE", "THE THRESHING FLOOR", "BAY FIVE", "THE READING ROOM", "THE CASTING FLOOR", "THE PUMP HALL", "THE WELL", "THE COUNTING HOUSE", "THE LOOM HALL", "THE SCHOOL" };
        static readonly string[] dens = { "", "UNDER THE QUEUE", "THE FLOUR LOFT", "THE GREASE PIT", "THE ROOT CELLAR", "THE LOST LUGGAGE", "THE BACK STACKS", "THE SLAG PIT", "THE DRY LOCK", "SUMP LANE", "THE COLD STORE", "THE DYE WORKS", "BEHIND THE BOILER" };

        public static string RoomOf(int arc, bool den) => (den ? dens : halls)[Mathf.Clamp(arc, 1, 12)];
        public static string WhereOf(int arc, bool den) => RoomOf(arc, den) + ", " + Flotilla.ArcName(arc);
        /// <summary>A den pays more: nobody reads the matter, nobody stops the bout, and they come in harder.</summary>
        public static float PayOf(bool den) => den ? 1.6f : 1f;

        /// <summary>A few dozen for a matter over a kettle, more as Nine's name goes round; a den never holds many.</summary>
        public static float HouseFor(StoryState s, bool den, int id) =>
            den ? 0.12f + 0.06f * Roll(id, 5) / 4f : Mathf.Clamp(0.12f + 0.5f * Done(s) / Bouts + 0.12f * (Roll(id, 5) - 2) / 2f, 0.12f, 0.8f);

        // ---------------------------------------------------------------- who drives for the other side

        const int Window = 8;

        static bool Reserved(string scrapper)
        {
            foreach (Settlement m in StoryScript.Season) if (m.Fighter == scrapper) return true;
            foreach (Turn t in StoryScript.Plot) if (t.Job != null && t.Job.Scrapper == scrapper) return true;
            return false;
        }

        public static FlotillaData.Jockey Jockey(string scrapper)
        {
            foreach (FlotillaData.Jockey j in Flotilla.Data.jockeys) if (j.scrapper == scrapper) return j;
            return null;
        }

        /// <summary>
        /// Who the other side hires: from the lowest few of the hundred Nine hasn't met, somebody off their own ship if there is one. So the
        /// climb goes up the board, and the choice of quarrel is a choice of opponent.
        /// </summary>
        public static FlotillaData.Jockey HiredBy(StoryState s, Manifest.Person other)
        {
            var near = new List<FlotillaData.Jockey>();
            for (int i = Flotilla.Data.jockeys.Length - 1; i >= 0 && near.Count < Window; i--)
            {
                FlotillaData.Jockey j = Flotilla.Data.jockeys[i];
                if (!Reserved(j.scrapper) && !s.met.Contains(j.scrapper)) near.Add(j);
            }
            foreach (FlotillaData.Jockey j in near) if (j.arc == other.Arc) return j;
            return near.Count == 0 ? null : near[Roll(other.Id, near.Count)];
        }

        /// <summary>How hard the next bout should be, 1 to 10: a little under the next matter on the docket, harder in a den, and harder for every lie.</summary>
        public static float HardFor(StoryState s, bool den) =>
            Mathf.Clamp(0.6f + (s.at - 1) + 0.9f * s.found / Mathf.Max(1, Need(s.at)) + (den ? 0.6f : 0f) + Mathf.Min(0.6f, 0.06f * s.blood), 1f, 10f);

        static readonly Dictionary<string, RobotDef> built = new Dictionary<string, RobotDef>();

        /// <summary>
        /// A Scrapper of the hundred, out of the same parts and moves as the ten: the same one every time for the same name and hardness. It only
        /// has the moves of fighters Nine has got as far as, so nothing turns up before the bout that teaches it.
        /// </summary>
        public static RobotDef Make(string scrapper, float hard, int known)
        {
            string key = scrapper + hard.ToString("0.00") + "/" + known;
            if (built.TryGetValue(key, out RobotDef made)) return made;
            uint seed = 2166136261u;
            foreach (char c in scrapper) seed = (seed ^ c) * 16777619u;
            int roll(int n) { seed = seed * 1664525u + 1013904223u; return n <= 1 ? 0 : (int)((seed >> 8) % (uint)n); }
            known = Mathf.Clamp(known, 2, Roster.All.Length);
            RobotDef best = null;
            float off = float.MaxValue;
            for (int i = 0; i < 40 && off > 0.15f; i++)
            {
                string any() => Roster.All[roll(known)].Name;
                var p = new RobotPlan { name = scrapper, @base = Roster.All[Mathf.Clamp(Mathf.RoundToInt(hard) - 1 + roll(3) - 1, 0, known - 1)].Name, moves = any(), special = any(), quirk = any() };
                for (int t = 0; t < Designs.Tempers.Length; t++) Designs.SetTemper(p, t, roll(5) - 2);
                RobotDef d = Designs.Make(Designs.Mix(Designs.Clean(p), true, roll));
                if (d == null) continue;
                float o = Mathf.Abs(Designs.Difficulty(d) - hard);
                if (o >= off) continue;
                off = o;
                best = d;
            }
            best = best ?? Designs.Make(new RobotPlan { @base = Roster.All[0].Name, name = scrapper });
            best.Name = scrapper;
            return built[key] = best;
        }

        /// <summary>A number from an id, the same every time.</summary>
        public static int Roll(int id, int n) => n <= 1 ? 0 : (int)(((uint)id * 2246822519u + 3266489917u >> 9) % (uint)n);

        // ---------------------------------------------------------------- talking them into it

        public static readonly string[] Ways =
        {
            "HEAR ALL OF IT", "SAY THEY'D WIN", "READ THEM THE RULES", "ASK WHAT IT'S COST THEM", "TELL THEM WHAT THE OTHER ONE SAID"
        };
        public static readonly string[] WayLines =
        {
            "Sit down and let them tell you, from the beginning", "They're in the right, and everybody will see it", "One a side, one bell, and it's written down after",
            "Years of crossing the corridor, and for what", "Nobody said it. It works every time, and it goes round"
        };
        public const int Lie = 4, Tries = 2;

        static readonly string[][] hints =
        {
            new[] { "Tells the whole story to anyone who stands still.", "Nobody has ever listened to the end of it.", "Says people only want the short version." },
            new[] { "Has never been wrong, and can give dates.", "Likes an audience.", "Has kept every certificate." },
            new[] { "Reads a thing twice before signing.", "Wants to know who'll be holding the pen.", "Asks what happens if somebody cheats." },
            new[] { "Takes the long way round so as not to meet.", "Sighs when the name comes up.", "Would like it to be over, and would never say so." }
        };
        /// <summary>What neighbours say of them: a way in, for somebody who reads it.</summary>
        public static string HintOf(Manifest.Person p) => hints[(int)p.Temper][Roll(p.Id, 3)];

        static readonly string[][] yes =
        {
            new[] { "Nobody's ever let me get to the end of it before. All right. Yes.", "And that's only the first year of it. You're a good listener. Where do I sign?" },
            new[] { "Well, of course I'd win. I've been saying so for years. Let them come and watch.", "In front of everybody? Good. I'll wear the jacket." },
            new[] { "One a side, and the Clerk writes it down. And nobody can say afterwards that they didn't agree. Yes. That's proper.", "You've read all of that? So have I. Page nine is very good. I'll do it." },
            new[] { "It's cost me the good stairs, for a start. Go on, then. Let's have it done.", "I used to like that person. That's the worst of it. Yes. End it, would you?" }
        };
        static readonly string[][] no =
        {
            new[] { "You're not really listening, are you?", "That's what everybody says, and then they go home." },
            new[] { "Are you saying I might lose?", "I don't need the practice, thank you. I'm right." },
            new[] { "And what's the catch?", "I'd want to see that written down." },
            new[] { "I haven't the energy to be talked to like that.", "Oh, what does it matter?" }
        };
        static readonly string[] fury = { "Said that, did they? About me? Give me the pen.", "I knew it. I always knew it. When? Tonight?", "They never. Did they? Right. Right." };
        static readonly string[] shut = { "I think you'd better go.", "No. And you can tell whoever sent you.", "The door's behind you. It sticks." };

        /// <summary>What they say to it, and whether that's a yes.</summary>
        public static bool Try(Manifest.Person p, int way, int tries, out string said)
        {
            if (way == Lie) { said = fury[Roll(p.Id, fury.Length)]; return true; }
            bool good = way == (int)p.Temper;
            said = good ? yes[(int)p.Temper][Roll(p.Id, 2)] : tries >= Tries ? shut[Roll(p.Id, shut.Length)] : no[(int)p.Temper][Roll(p.Id + way, 2)];
            return good;
        }

        public static string Greeting(Manifest.Person p, Manifest.Person other, Manifest.Quarrel q, bool second)
        {
            string year = q.Year >= 119 ? "since last year" : "for " + (120 - q.Year) + " years";
            if (second) return "Sent you, did they? It was over " + q.Over + ". I haven't thought about it at all. I think about it most nights.";
            switch (Roll(p.Id, 3))
            {
                case 0: return other.Name + "? We haven't spoken " + year + ". It was over " + q.Over + ".";
                case 1: return "If it's about " + other.Name + ", I've nothing to say. It was over " + q.Over + ", and it's gone on " + year + ".";
                default: return "Who told you? It's between me and " + other.Name + ". " + char.ToUpperInvariant(q.Over[0]) + q.Over.Substring(1) + ", if you must know.";
            }
        }

        // ---------------------------------------------------------------- the scenes round a found job

        static Beat Say(Who who, string text, bool toNine = false) => new Beat { Kind = BeatKind.Say, Who = who, Text = text, ToNine = toNine };

        /// <summary>The matter, before the bell. In a hall the Clerk reads it; in a den somebody shouts it over the betting.</summary>
        public static Scene Reading(JobState j)
        {
            Manifest.Person a = Manifest.All[j.client], b = Manifest.All[j.other];
            FlotillaData.Jockey who = Jockey(j.scrapper);
            Name(a, b, who);
            var beats = new List<Beat> { new Beat { Kind = BeatKind.Caption, Text = WhereOf(j.arc, j.den) + "." } };
            if (j.den) beats.Add(Say(Who.House, "Over " + j.over + "! " + a.Name + " has Nine. " + b.Name + " has " + j.scrapper + ". Slips by the door. Mind the pipe."));
            else
            {
                beats.Add(Say(Who.Clerk, "The matter is this. " + a.Name + " and " + b.Name + " have fallen out over " + j.over + "."));
                beats.Add(Say(Who.Clerk, "They have each hired a jockey, and will each abide by it. " + b.Name + " has hired " + who.name + ", in " + Title(j.scrapper) + "."));
            }
            beats.Add(Say(Who.Client, clientSays[(int)a.Temper][Roll(a.Id + 1, 2)], true));
            if (Roll(b.Id, 2) == 0) beats.Add(Say(Who.Other, otherSays[(int)b.Temper][Roll(b.Id + 1, 2)]));
            beats.Add(Say(Who.Rival, rivalSays[Roll(who.rank, rivalSays.Length)], true));
            beats.Add(new Beat { Kind = BeatKind.Sting, Sting = Sting.Bell });
            return new Scene { Id = "job", Place = PlaceOf(j.arc, j.den), Cast = new[] { Who.Clerk }, Fighter = j.scrapper, Beats = beats.ToArray() };
        }

        static readonly string[][] clientSays =
        {
            new[] { "I've written down some points for you to think about while you're in there. It's six pages.", "You remember what I told you? About the second winter? Think of that when you hit it." },
            new[] { "Do it so the back row can see.", "I've told everybody I know. Both of them have come." },
            new[] { "You have read the terms, haven't you? The whole of the terms?", "I've counted the seats, and the exits. Whenever you're ready." },
            new[] { "Just get it over with, would you? I've left something on the stove for the first time in years.", "Whichever way it goes, I'm sleeping tonight." }
        };
        static readonly string[][] otherSays =
        {
            new[] { "I'd have told them all this, if they'd asked. They never asked.", "It's not about that at all, you know. It's about what was said after." },
            new[] { "I've been looking forward to this. I had my hair cut.", "I hope they brought a handkerchief." },
            new[] { "I'd like it noted that I was here first.", "Is that glove regulation?" },
            new[] { "They look older. I suppose I do.", "I'd forgotten they had that laugh." }
        };
        static readonly string[] rivalSays =
        {
            "You're the one off the salvage ship. I thought you'd be bigger.", "No hard feelings. I've a rent to pay.", "I've watched you. You're tidy. It's a pity.", "My mother's in the third row, so I'm going to have to mean it.",
            "I've got this one down as a win. I've written it in ink.", "I hear you talk people into it. You talked me into a new kettle, so thank you.", "Let's give them their money's worth, and go for soup.",
            "This machine's got my granddad's hinges in it. He never lost either.", "They say you put your hands down once. Do they come up?", "I've been told to be careful of you. I don't know how."
        };

        /// <summary>What came of it. A quarrel that was honestly settled ends better than one that was lied into the ring.</summary>
        public static Scene Result(JobState j)
        {
            Manifest.Person a = Manifest.All[j.client], b = Manifest.All[j.other];
            Name(a, b, Jockey(j.scrapper));
            var beats = new List<Beat>();
            string of = j.won ? a.Name : b.Name;
            if (j.den) beats.Add(Say(Who.House, j.won ? "That's Nine's! " + a.Name + " has it! Slips to the hatch, one at a time!" : "Down goes Nine! " + b.Name + " has it! Don't all rush, there's hardly any of you to pay!"));
            else
            {
                beats.Add(Say(Who.Clerk, "It is settled. " + of + " was in the right about " + j.over + "."));
                beats.Add(new Beat { Kind = BeatKind.Sting, Sting = Sting.Settle });
            }
            int k = Roll(a.Id + b.Id, 4);
            if (j.lies > 0)
            {
                beats.Add(Say(j.won ? Who.Other : Who.Client, sour[k]));
                beats.Add(Say(j.won ? Who.Client : Who.Other, sourBack[k]));
            }
            else
            {
                beats.Add(Say(j.won ? Who.Other : Who.Client, kind[k]));
                beats.Add(Say(j.won ? Who.Client : Who.Other, kindBack[k]));
            }
            if (!j.won) beats.Add(Say(Who.Client, "You did your best, I suppose. Half's half.", true));
            return new Scene { Id = "job-done", Place = PlaceOf(j.arc, j.den), Cast = new[] { Who.Clerk }, Fighter = j.scrapper, Beats = beats.ToArray() };
        }

        static readonly string[] kind =
        {
            "Well, that's that, then. I don't know what I'm going to be cross about now.", "You were always going to win it. I only wanted somebody to say it out loud.",
            "I'd have given it to you, you know. Any time. If you'd knocked.", "Fair's fair. I've missed you, you awful person."
        };
        static readonly string[] kindBack =
        {
            "You could come round and be cross about the wallpaper. I've never liked it.", "Come and have half. There's far too much of it for one.", "I did knock. Year before last. You were out.", "I kept your cup. It's got a chip in it. It had a chip in it before."
        };
        static readonly string[] sour =
        {
            "I heard what you said about me. I hope it was worth it.", "Settled? You can't settle a thing like that. Not after what you said.", "Don't you smile at me. I know what you called my mother.", "You've won it, and you can sit and look at it on your own."
        };
        static readonly string[] sourBack = { "What did I say? What did I say?", "I never said anything. Who told you I did?", "I've never met your mother.", "What's got into you? I thought we'd shake hands." };

        public static Place PlaceOf(int arc, bool den) => den ? Place.Den : arc == 9 ? Place.Well : Place.Hall;

        static string Title(string scrapper) => scrapper.Substring(0, 1) + scrapper.Substring(1).ToLowerInvariant();

        static void Name(Manifest.Person a, Manifest.Person b, FlotillaData.Jockey who)
        {
            StoryScript.Called[Who.Client] = (a.Name.ToUpperInvariant(), "YOUR CLIENT");
            StoryScript.Called[Who.Other] = (b.Name.ToUpperInvariant(), "THE OTHER SIDE");
            StoryScript.Called[Who.Rival] = (who.name.ToUpperInvariant(), who.scrapper + ", NUMBER " + who.rank);
        }

        /// <summary>Between rounds: what the corner has seen of the way it fights.</summary>
        public static CornerLine[] Corner(RobotDef d)
        {
            string special = d.SpecialStyle ?? d.Style, quirk = d.QuirkStyle ?? d.Style;
            string answer = Designs.AnswerOf(Movesets.Of(d).Special);
            return new[]
            {
                new CornerLine(Who.Bettany, Designs.SpecialLine(special) + ". When you see it: " + answer + "."),
                new CornerLine(Who.Ossian, Designs.QuirkLine(quirk) + ". I've been watching.")
            };
        }
    }
}
