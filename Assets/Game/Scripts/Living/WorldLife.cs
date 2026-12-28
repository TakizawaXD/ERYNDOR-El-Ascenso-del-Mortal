using System;
using System.Collections.Generic;

namespace WoodsGame
{
    // What the living world remembers (2026-12-25). Plain data, saved inside PlayerState.life: no scene objects here.

    /// <summary>A settlement: its stores, its people and what it is going through.</summary>
    [Serializable]
    public class TownState
    {
        public string id;
        public float[] stock = new float[0];         // one per WorldSim.Goods
        public float wealth = 50, safety = 60, mood = 60, harm, crops = 1f;    // 0..100; harm 0..100 (what a raid broke); crops 0..1.3
        public int works;                            // what it has built since the game began (0..3)
        public string state = ""; public float stateUntil;     // "" · asedio · fiesta · victoria · luto
        public int helped, ignored;                  // what the hero did (or did not do) for it
        public float dry;                            // days without rain (drought)
    }

    /// <summary>A caravan or any other company on the road. Its place is a fraction of its route: nobody has to see it move.</summary>
    [Serializable]
    public class PartyState
    {
        public int id, n, guards; public string kind = "caravana", from, to; public int good = -1;
        public float left, eta;                      // total hours: when it set out, when it arrives
        public bool risk, done;                      // somebody waits for it on the road
    }

    /// <summary>Something that happens at a place for a while, and ends well or badly with or without the hero.</summary>
    [Serializable]
    public class IncidentState
    {
        public int id, n, good = -1; public string kind, town, faction = "", other = "";
        public float x, y, born, until; public bool known, won, busy;
    }

    [Serializable] public class NewsItem { public float at; public string town = "", kind = "", text; }
    [Serializable] public class FactionState { public string id; public float power = 50, standing; public string goal = "", ally = ""; public float allyUntil; }
    [Serializable] public class HerdAnimal { public string kind; public float born, fed, taken; }

    [Serializable]
    public class WorldLife
    {
        public float hour = -1;                      // the last hour simulated (day * 24 + hour)
        public int next = 1, rolls;
        public List<TownState> towns = new List<TownState>();
        public List<PartyState> parties = new List<PartyState>();
        public List<IncidentState> incidents = new List<IncidentState>();
        public List<FactionState> factions = new List<FactionState>();
        public List<NewsItem> news = new List<NewsItem>();
        public List<HerdAnimal> herd = new List<HerdAnimal>();       // the animals of your base
        public List<string> finds = new List<string>();              // "id|name|day": hidden places you found
        public List<string> trades = new List<string>();             // "npc|new trade": people whose life changed
        public string merc = ""; public float mercUntil;             // the mercenary you pay
    }
}
