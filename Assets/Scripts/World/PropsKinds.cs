using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>What belongs in each kind of place, and which stages are that kind (RSG-T310). Groups are written as people or
    /// weather leave them: "drum3-6 drumdown0-1" is three to six drums and perhaps one on its side.</summary>
    sealed class PropsKind
    {
        public readonly string Name;
        /// <summary>No up or down: what stands here stands straight out of whatever it is on.</summary>
        public bool Any;
        public string[][] On;       // by Side: floor, wall, roof
        public string[] Life;
        public Group[][] Groups;

        public sealed class Group { public PropDef[] Of; public int[] From, To; }

        PropsKind(string name, string floor, string wall, string roof, string life, bool any = false)
        {
            Name = name;
            Any = any;
            On = new[] { Cut(floor), Cut(wall), Cut(roof) };
            Life = life == "" ? new string[0] : life.Split(' ');
        }
        static string[] Cut(string s) => s == "" ? new string[0] : s.Split('|');

        /// <summary>Read the groups, and add every shape they need to used.</summary>
        public void Ready(List<PropDef> used)
        {
            if (Groups == null)
            {
                Groups = new Group[3][];
                for (int s = 0; s < 3; s++)
                {
                    Groups[s] = new Group[On[s].Length];
                    for (int g = 0; g < On[s].Length; g++)
                    {
                        string[] w = On[s][g].Trim().Split(' ');
                        var one = Groups[s][g] = new Group { Of = new PropDef[w.Length], From = new int[w.Length], To = new int[w.Length] };
                        for (int i = 0; i < w.Length; i++)
                        {
                            int c = 0;
                            while (c < w[i].Length && !char.IsDigit(w[i][c])) c++;
                            string[] n = w[i].Substring(c).Split('-');
                            one.Of[i] = PropShapes.Of(w[i].Substring(0, c));
                            one.From[i] = int.Parse(n[0]);
                            one.To[i] = int.Parse(n[n.Length - 1]);
                        }
                    }
                }
            }
            foreach (Group[] side in Groups) foreach (Group g in side) foreach (PropDef d in g.Of) Use(d, used);
            foreach (string l in Life)
            {
                if (l == "devil") continue;
                Use(PropShapes.Of(l), used);
                if (l == "bird") Use(PropShapes.Of("perched"), used);
            }
        }
        static void Use(PropDef d, List<PropDef> used)
        {
            if (!used.Contains(d)) used.Add(d);
            if (d.Wheels != null) foreach (PropDef.Wheel w in d.Wheels) Use(w.Def = PropShapes.Of(w.Name), used);
        }

        static readonly Dictionary<string, PropsKind> kinds = new Dictionary<string, PropsKind>();
        static void Add(string name, string floor, string wall, string roof, string life, bool any = false) => kinds[name] = new PropsKind(name, floor, wall, roof, life, any);

        static PropsKind()
        {
            Add("Works", "drum2-5 drumdown0-1|crate2-4 stack0-1|stack1-2 crate0-2|gas1-2 worklamp0-1|reel1-2 cables0-0|pipes1 scrap0-1|genset1 drum0-2", "junction1|valves1-2|vent1-2|wallamp1", "hook1-2|cables1-2|pendant1-2", "drone moth");
            Add("Foundry", "ingots2-3 worklamp0-1|clinker2-4|drum2-4|gas1-2|scrap2-4 clinker0-1|pipes1 ingots0-1|shafts1 ingots0-1", "valves1-2|junction1|vent1-2", "hook1-2|cables1", "drone");
            Add("Trench", "shells1-3 crate1-2|sacks2-3|hedgehog2-4|crate2-4|scrap1-3 torn0-1|genset1 cables0-0 drum0-2|worklamp1 stack1", "junction1|vent1|wallamp1|valves1", "cables1-2|pendant1", "rat drone");
            Add("Dock", "crate2-4 stack0-1|stack1-2|bollard2-3|reel1-2 pipes0-1|drum3-5|genset1|lamppost1 crate1-3|raft1-2", "junction1|wallamp1|vent1|valves1", "hook1-2|cables1", "rat bird drone");
            Add("Yard", "scrap3-5|torn1-3 scrap1-2|drum3-6 drumdown1-2|pipes1 scrap1-2|gas1 worklamp1|scrap2-4|reel1 scrap0-2", "junction1|vent1|valves1", "hook1-2|cables1-2", "rat bird");
            Add("City", "cooler1-2|bins1-2|lamppost1 bins0-1|crate2-3|mast1 cooler0-1|stall1|dish1-2|drum1-2 crate0-2", "boxfan1-3|junction1|wallamp1-2|vent1-2|cables1", "cables1-2|pendant1-3", "rat bird moth");
            Add("Under", "drum2-4 drumdown0-1|crate2-4|bins1-2 scrap0-1|scrap2-3|genset1|pipes1|bollard2-3", "junction1|valves1-2|boxfan1-2|wallamp1|vent1", "cables1-2|pendant1-2|hook1", "rat moth");
            Add("Sump", "drum2-4 drumdown1-2|scrap2-4|pipes1-2|oiler1-3|scrap1-3|clinker1-3", "valves1-3|junction1|vent1", "cables1-2|hook1", "rat beetle");
            Add("Mine", "orecart1 ore1-2|ore2-3|timber1-2|rubble2-4 boulder0-2|drum1-3 crate0-2|worklamp1 crate1-2|stalagmite1-3|crystal1-2 rubble0-2", "wallamp1|junction1|crystal1-2", "stalactite1-3|cables1-2|pendant1", "bat rat");
            Add("Cave", "stalagmite2-5|rubble2-3 stalagmite0-2|boulder1-3|caps2-4|crystal1-2|boulder1 caps1-3|columns1", "shelf1-3|crystal1", "stalactite2-5|threads1-3", "bat moth beetle");
            Add("Fungus", "caps3-7|caps1-2 rubble1-2|bulbs2-4|log1 caps2-4|boulder1 caps1-3|stalagmite1-2", "shelf2-4|wallfern1-2", "threads1-3|stalactite1-2|vines1", "moth beetle");
            Add("Crystal", "crystal2-5|crystal1 rubble1-3|boulder1 crystal1-2|columns1|cairn1|icespikes0-0 rubble2-3", "crystal1-3", "crystal2-3|stalactite1-2", "moth");
            Add("Desert", "boulder1-3 rubble0-2|drygrass3-7|bones1|cairn1-2|rubble2-4 drygrass1-3|jars1|drumdown1 scrap0-1", "drygrass1-3|rubble0-0 wallfern0-1", "stalactite1-2", "lizard beetle bird devil");
            Add("Basalt", "columns1-3|clinker2-5|boulder1-3 clinker0-2|rubble2-4|cairn1|stalagmite1-2", "columns1", "stalactite2-4", "lizard");
            Add("Ruin", "drumstone1-2 slab1-2|fallencolumn1 rubble1-2|slab2-4|urns1-2|candles1-2|rubble2-3 drygrass1-3|cairn1", "ivy1-3|wallamp0-0 candles0-0", "censer1-2|vines1-2", "bird lizard moth");
            Add("Crypt", "boneheap1-3|urns1-3|candles1-3|slab1-3|boneheap1 candles1-2|fallencolumn1", "ivy1", "censer1-2|threads1-2", "bat beetle rat");
            Add("Jungle", "fern2-5|grass4-9|bigleaf1-3 fern0-2|bulbs1-3 grass1-3|log1 fern1-2|boulder1 grass2-4|caps1-3 grass0-3", "wallfern2-4|ivy1-3|shelf1-2", "vines1-4", "beetle lizard bird moth");
            Add("Reef", "staghorn1-3|brain1-2 anemone1-3|tubes1-3|weed3-6|fan1-2 staghorn0-1|boulder1 barnacles1-2 anemone0-2|jars1|barnacles1-3", "fan1-3|barnacles1-2|tubes1-2|anemone1-3", "weed1-3|barnacles1-3|fan1-2", "fish fish crab");
            Add("Drowned", "weed3-6|barnacles1-3 anemone0-2|drumdown1-2 weed0-2|tubes1-2|jars1|pots1-2|brain1 weed1-3|crate1-2 barnacles0-1", "barnacles1-3|fan1-2|junction1|anemone1-2", "weed1-3|barnacles1-2|cables1", "fish fish crab");
            Add("Ice", "icespikes1-3|drift1-3|boulder1-2 drift0-1|rubble2-3|crate1-3 drift1|cairn1|drum1-3 drift0-1", "icicles0-0 icespikes1", "icicles2-5", "bird");
            Add("Gut", "villi2-5|polyps2-4|villi1-2 polyps1-2|barnacles1-2|bones1|sinew0-0 villi2-3", "villi1-3|polyps1-3", "sinew2-4|villi1-2", "beetle");
            Add("Clock", "geardrive1|geardrive1 oiler0-2|shafts1-2|balls1-2|oiler2-4|crate1-2 oiler0-2|worklamp1 geardrive1", "valves1-2|junction1|vent1|geartrain1|geartrain1", "hook1-2|cables1|pendant1", "drone");
            Add("Lab", "cabinet2-4|trolley1-2|gas1-2|crate2-3|genset1|trolley1 cabinet1-2", "junction1-2|vent1-2|wallamp1|valves1", "striplight1-3|cables1", "drone");
            Add("Rig", "drum3-5 drumdown0-1|pots1-3|raft1-2|bollard1-3|reel1|pipes1-2|crate1-3", "junction1|valves1-2|wallamp1|barnacles1-3", "hook1-2|cables1", "bird crab");
            Add("Signal", "dish1-3|hut1 mast0-1|reel1-2|mast1 crate1-2|genset1 worklamp0-1|panels1-3|crate2-3 drygrass0-3", "junction1-2|dish1|wallamp1|vent1", "cables1-2|hook1", "drone bird");
            Add("Moon", "dome1-2 beacon0-1|drill1 crate1-2|panels1-3|tank1-2|beacon1|boulder1-3|rubble2-4|crate2-3 beacon0-1", "", "", "drone", true);
            Add("Wreck", "torn2-4|torn1 cables1-2|beacon1|tank1|crate1-2 torn1|drum2-3|dish1", "", "", "drone", true);
            Add("Bones", "boneheap1-3|bones1-2|rubble2-3|boulder1-3|slab1-2|crystal1", "barnacles1-2|crystal1", "stalactite1-3", "beetle bat");
        }

        // Each stage's kind of place, and what may be passing in its sky: C a convoy, T a tug and its tow, A the split asteroid and its city.
        static readonly string[] stages =
        {
            "",
            "Signal CTA", "Moon CT", "Moon CTA", "Mine", "Moon CTA", "Signal CT", "Wreck CTA", "Desert", "Moon CTA", "Foundry",
            "Crystal T", "Trench", "Trench", "Wreck T", "Trench", "Moon T", "Dock", "Crystal", "Wreck T", "Wreck T",
            "Drowned", "Reef", "Reef", "Drowned", "Reef", "Reef", "Reef", "Gut", "Rig", "Wreck CT",
            "Wreck CTA", "Ruin", "", "Wreck", "Fungus", "Desert", "Cave", "Mine", "Basalt", "",
            "Ice", "Ice", "Ice", "Desert", "Basalt", "Basalt", "Basalt", "Jungle", "Jungle", "Rig",
            "Desert", "Signal", "Lab", "Lab", "Ruin", "Ruin", "Ruin", "Crypt", "Ruin", "Ruin",
            "Dock CT", "Yard CT", "Wreck CTA", "Signal CT", "Under", "Yard", "Foundry", "Trench", "Trench", "Works",
            "Clock", "Clock", "Clock", "Sump", "Clock", "Clock", "Clock", "Clock", "Works", "Clock",
            "Dock CT", "City", "Under", "City", "City", "Moon CTA", "Drowned", "", "City", "Signal CT",
            "Wreck", "Moon", "Crystal", "", "", "Bones", "Basalt", "", "Signal", "",
        };

        // Where one stretch of a stage is another sort of place.
        static readonly Dictionary<string, string> stretches = new Dictionary<string, string>
        {
            { "2/The Berth", "Dock" }, { "4/The New Road", "Trench" }, { "9/The Rime", "Ice" }, { "13/The Footings", "Mine" }, { "15/The Long Rock", "Moon" },
            { "17/The Marshalling Yard", "Yard" }, { "35/The Survey Hulls", "Wreck" }, { "36/The Listening Floor", "Ruin" }, { "38/The Floor No Crew Reached", "Crystal" },
            { "41/The Streets Under", "City" }, { "44/The Buried Avenue", "Ruin" }, { "45/The Camps", "Mine" }, { "50/The Ice Shelf", "Ice" }, { "64/The Feed Halls", "Works" }, { "73/The Throttles", "Works" }, { "77/The Tailrace", "Sump" },
            { "83/The Old Town", "City" }, { "84/The Boiler Hall", "Works" }, { "86/The Storm Gate", "Trench" }, { "87/The Fall", "City" }, { "96/The Marrow", "Cave" },
        };

        public static PropsKind Of(int stage, out string sky)
        {
            string[] w = (stage > 0 && stage < stages.Length ? stages[stage] : "").Split(' ');
            sky = w.Length > 1 ? w[1] : "";
            return w[0] == "" ? null : kinds[w[0]];
        }

        public static PropsKind Of(int stage, District d) => d != null && d.Name != null && stretches.TryGetValue(stage + "/" + d.Name, out string kind) ? kinds[kind] : Of(stage, out _);
    }
}
