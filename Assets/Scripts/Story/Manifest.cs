using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The ships' manifests (RSB-T169): everyone alive aboard the twelve ships, what they do, their lives in a few lines, and who they have
    /// fallen out with. Written by tools/flotilla/generate.py. This is where a jockey for hire finds work.
    /// </summary>
    public static class Manifest
    {
        public sealed class Quarrel { public int With, Year; public string Over; }
        public sealed class Person
        {
            public int Id, Age, Gen, Arc;
            public string Name, Work, Life;
            /// <summary>Nine; or somebody with a name in the story or on the hundred, who isn't work.</summary>
            public bool You, Known;
            public readonly List<Quarrel> Quarrels = new List<Quarrel>();
            /// <summary>How they are when they're cross, which says what will move them: the same every time.</summary>
            public Temper Temper => (Temper)(((uint)Id * 2654435761u >> 12) % 4u);
            /// <summary>The quarrel there's work in: the latest with somebody who isn't in the story.</summary>
            public Quarrel Open
            {
                get
                {
                    if (You || Known) return null;
                    for (int i = Quarrels.Count - 1; i >= 0; i--) if (!All[Quarrels[i].With].Known && !All[Quarrels[i].With].You) return Quarrels[i];
                    return null;
                }
            }
        }

        static Person[] all;
        public static Person[] All => all ?? (all = Read());

        static Person[] Read()
        {
            TextAsset t = Resources.Load<TextAsset>("Flotilla/manifest");
            if (t == null) { Debug.LogError("[ScrapJockey] the ships' manifests are missing"); return new Person[0]; }
            string text;
            using (var zip = new GZipStream(new MemoryStream(t.bytes), CompressionMode.Decompress))
            using (var r = new StreamReader(zip, Encoding.UTF8)) text = r.ReadToEnd();
            string[] lines = text.Split('\n');
            var people = new Person[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                string[] f = lines[i].Split('\t');
                var p = people[i] = new Person { Id = i, Name = f[0], Age = int.Parse(f[1]), Gen = int.Parse(f[2]), Arc = int.Parse(f[3]), Work = f[4], You = f[5] == "you", Known = f[5] == "known", Life = f[7] };
                if (f[6] == "") continue;
                foreach (string q in f[6].Split('|'))
                {
                    string[] w = q.Split(new[] { ':' }, 3);
                    p.Quarrels.Add(new Quarrel { With = int.Parse(w[0]), Year = int.Parse(w[1]), Over = w[2] });
                }
            }
            return people;
        }

        /// <summary>Who's aboard a ship: everybody, or only those with a quarrel that hasn't been settled or shut in Nine's face.</summary>
        public static List<Person> Aboard(int arc, bool atOdds, List<int> closed)
        {
            var list = new List<Person>();
            foreach (Person p in All) if (p.Arc == arc && (!atOdds || p.Open != null && !closed.Contains(p.Id))) list.Add(p);
            list.Sort((a, b) => string.CompareOrdinal(Last(a.Name), Last(b.Name)) is int c && c != 0 ? c : string.CompareOrdinal(a.Name, b.Name));
            return list;
        }

        static string Last(string name) => name.Substring(name.LastIndexOf(' ') + 1);
    }
}
