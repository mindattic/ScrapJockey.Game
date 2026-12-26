using System;

namespace ScrapJockey
{
    /// <summary>
    /// Better gear (RSB-T174): what the workshop can buy for a Scrapper that parts and tuning can't give it. Four kinds, five marks each, kept
    /// for good. A milestone fight carries gear of its own, so a jockey who turns up without any is outweighed. Like tuning it's the
    /// jockey's: never in a robot's file or on the wire.
    /// </summary>
    public static class Gear
    {
        public const int Fists = 0, Plating = 1, Cells = 2, Motors = 3, Count = 4;
        public const int MostMark = 5;
        const float AMark = 0.07f, ACell = 0.05f, AMotor = 0.03f, ALevel = 0.025f;
        static readonly int[] costs = { 140, 260, 400, 560, 700 };
        static readonly string[] names = { "FISTS", "PLATING", "CELLS", "MOTORS" };
        static readonly string[] lines = { "Heavier hands. Every punch is worth more.", "More metal in the way of theirs.", "A bigger battery, so more punches in it.", "Quicker hands, and quicker feet." };
        static readonly string[][] made =
        {
            new[] { "door knockers", "vice jaws", "rail couplings", "an anvil, sawn in half", "docking clamps" },
            new[] { "baking trays", "locker doors", "boiler plate", "a hatch cover", "war door, off-cuts" },
            new[] { "lamp cells", "trolley cells", "lift batteries", "a shuttle's spare", "a lock's own supply" },
            new[] { "fan motors", "loom motors", "lift motors", "crane motors", "docking motors" }
        };

        public static string NameOf(int kind) => names[kind];
        public static string LineOf(int kind) => lines[kind];
        /// <summary>What a mark is made of; only ever what nobody needs.</summary>
        public static string MadeOf(int kind, int mark) => mark <= 0 ? "stock" : made[kind][Math.Min(mark, MostMark) - 1];

        /// <summary>The scrap the next mark costs; 0 when there isn't one.</summary>
        public static int CostOf(int mark) => mark < 0 || mark >= MostMark ? 0 : costs[mark];

        public static int[] Tidy(int[] marks)
        {
            var t = new int[Count];
            for (int i = 0; marks != null && i < Math.Min(Count, marks.Length); i++) t[i] = Math.Max(0, Math.Min(MostMark, marks[i]));
            return t;
        }

        /// <summary>On top of the parts, the role and the tuning, and past what any of those can reach.</summary>
        public static RobotStats On(int[] marks, RobotStats s)
        {
            s.Power *= 1f + AMark * marks[Fists];
            s.Armour *= 1f + AMark * marks[Plating];
            s.Charge *= 1f + ACell * marks[Cells];
            s.Speed *= 1f + AMotor * marks[Motors];
            return s;
        }

        /// <summary>How far a Scrapper has been brought on, 0 to 5: its gear mostly, and its tuning.</summary>
        public static float MarkOf(int[] marks, int[] tune)
        {
            float g = 0f, t = 0f;
            foreach (int m in marks) g += m;
            foreach (int l in tune) t += l;
            return (3f * g / marks.Length + t / tune.Length) / 4f;
        }

        /// <summary>How much more an opponent with gear of a mark hits for, and takes: what the same mark, tuned to match, is worth to the pilot.</summary>
        public static float Worth(float mark) => (1f + AMark * mark) * (1f + ALevel * mark);
    }
}
