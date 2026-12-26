using System.Collections.Generic;

namespace ScrapJockey
{
    /// <summary>What people are called over their words, and how the words are broken to fit (RSB-T49).</summary>
    public static partial class StoryScript
    {
        public const int LineLetters = 62, MostLines = 3;

        /// <summary>Who the client, the other side and the jockey are on the job in hand (RSB-T165).</summary>
        public static readonly Dictionary<Who, (string name, string role)> Called = new Dictionary<Who, (string name, string role)>();

        public static string NameOf(Who w)
        {
            switch (w)
            {
                case Who.Clerk: return "THE CLERK";
                case Who.WrenGrown: return "WREN";
                case Who.Mostyn: return "DR. MOSTYN";
                case Who.Sharie: return "SHARIE";
                case Who.Officer: return "AN OFFICER";
                case Who.House: return "THE DOORMAN";
                case Who.Client:
                case Who.Other:
                case Who.Rival: return Called.TryGetValue(w, out var c) ? c.name : "";
                default: return w.ToString().ToUpperInvariant();
            }
        }

        public static string RoleOf(Who w)
        {
            switch (w)
            {
                case Who.Clerk: return "INES QUILLON";
                case Who.Bettany: return "YOUR TRAINER";
                case Who.Ossian: return "YOUR MECHANIC";
                case Who.Wren: return "WATER BUCKET";
                case Who.WrenGrown: return "FIVE GENERATIONS ON";
                case Who.Dov: return "FOUNDRY APPRENTICES";
                case Who.Thole: return "THE FARMS";
                case Who.Dray: return "THE FOUNDRY";
                case Who.Vantongeren: return "HULL RIGGERS";
                case Who.Mostyn: return "THE CLINIC";
                case Who.Lisk: return "THE ARCHIVE";
                case Who.Jory: return "ONE ESCOTT TWIN";
                case Who.Bram: return "THE OTHER ONE";
                case Who.Vey: return "STORES";
                case Who.Sunniva: return "THE WATCH";
                case Who.Abara: return "THE COUNCIL";
                case Who.Sharie: return "THE BRIDE, SO THEY SAY";
                case Who.Silvestri: return "A TILE LAYER";
                case Who.Thea: return "THE POST, AND AN OLD FLAME";
                case Who.Abena: return "TAUGHT YOU TO BOX";
                case Who.Seamus: return "YOUR OLD FRIEND";
                case Who.Officer: return "THE WATCH, NAME WITHHELD";
                case Who.House: return "NO NAMES";
                case Who.Client:
                case Who.Other:
                case Who.Rival: return Called.TryGetValue(w, out var c) ? c.role : "";
                default: return "";
            }
        }

        public static string[] Wrap(string text)
        {
            var lines = new List<string>();
            string line = "";
            foreach (string word in text.Split(' '))
            {
                if (line != "" && line.Length + 1 + word.Length > LineLetters) { lines.Add(line); line = word; }
                else line = line == "" ? word : line + " " + word;
            }
            lines.Add(line);
            return lines.ToArray();
        }
    }
}
