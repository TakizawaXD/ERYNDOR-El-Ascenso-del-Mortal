using System;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Everything that persists: class, attributes, inventory, progression, world flags, clock and the save position.</summary>
    [Serializable]
    public class PlayerState
    {
        // ---------------------------------------------------------------- class + attributes
        public string classId = KnightClass.Default;
        public long savedAt;                                  // when it was last saved (Unix seconds): the cloud keeps the newest
        public string heroName = "";                          // the name the player gave the character ("" = the class name)
        public string DisplayName => string.IsNullOrEmpty(heroName) ? Class.shortName : heroName;
        public int str = 3, vit = 4, agi = 3, dex = 3, def = 3;   // FUERZA, VITALIDAD, AGILIDAD, DESTREZA, DEFENSA
        public int attrPoints;
        /// <summary>2026-12-05: three more attributes. INTELIGENCIA (magic attack, mana), VOLUNTAD (resists poison, burning
        /// and stuns, more stamina and mana regeneration) and SUERTE (criticals, coins and better loot).
        /// -1 = an old save: they start at the class's value the first time they are read.</summary>
        public int mag = -1, wil = -1, luk = -1;
        public int Mag { get { if (mag < 0) mag = StartAttr(5); return mag; } set => mag = value; }
        public int Wil { get { if (wil < 0) wil = StartAttr(6); return wil; } set => wil = value; }
        public int Luk { get { if (luk < 0) luk = StartAttr(7); return luk; } set => luk = value; }
        /// <summary>The new attributes a class starts with (old mages keep their magic: it used to come from Fuerza).</summary>
        int StartAttr(int a)
        {
            switch (a)
            {
                case 5: return classId == "mage" ? Mathf.Max(7, str) : classId == "paladin" ? Mathf.Max(5, str) : 2;
                case 6: return classId == "paladin" ? 6 : classId == "samurai" || classId == "royal" || classId == "crusader" ? 5 : 3;
                default: return classId == "ranger" || classId == "blade" ? 5 : classId == "merc" ? 6 : 3;
            }
        }

        // ---------------------------------------------------------------- stats + inventory
        public int maxHP = 12, hp = 12, coins, arrows = 10, potions, kills;   // potions: legacy (old saves), see Migrate
        public int bank;                                           // coins kept at the bank: safe when you fall (2026-12-07)
        public int karma;                   // what weighs on your name: 10 for each guard killed (CityLaw)
        public int level = 1, xp;
        public int mana = -1;                                 // magic classes (Mago, Sacerdotisa): -1 = full (old saves)
        public int swordBonus, heartsBought;
        public List<RealmState> realms = new List<RealmState>();    // the six kingdoms (2026-12-26): favour, titles, houses, what is going on
        public int altarHearts, altarPoints;                        // what the altars and the errands of Hell gave (2026-12-25)
        public int orcKills, bloodKills, demonKills, chestsOpened, eliteKills, champions, hellKills, treesCut;
        public List<BuiltThing> built = new List<BuiltThing>();      // things you built (B): kind and position
        public float pinX = -1, pinY = -1;                    // the destination marked on the map (-1: none), its name and map (2026-12-05)
        public string pinName = "", pinMap = "";
        public bool HasPin => Is(pinX, pinY); public bool HasRest => Is(saveX, saveY); public bool HasAuto => Is(autoX, autoY);
        static bool Is(float x, float y) => !(x == -1f && y == -1f);         // the south and the kingdoms lie at negative numbers: only (-1, -1) means none
        public List<LookEntry> look = new List<LookEntry>();         // hero customisation: colour of each garment (HeroLook)
        public int lookVersion = 1;
        public List<string> skills = new List<string>();             // skill tree (SkillDB): one entry per learned rank
        public List<string> flags = new List<string>();      // boss_K, boss_Q, boss_B, chest_x_y, region_a, buy_sword_n...
        public float saveX = -1, saveY = -1;                  // last campfire / bed (respawn + continue point)
        public float autoX = -1, autoY = -1;                  // autosave: where you were (Continue starts here; dying uses the rest point)
        public string saveMap = "";                           // scene of that rest point ("" in old saves = World)
        public string map = "";                               // scene (map) you are in right now
        public List<string> defeated = new List<string>();    // "map|x|y|until": map residents killed, back after 'until' (game minutes)
        public float TotalMinutes => day * 1440f + clock;     // game time that never wraps (respawn timers across maps)

        // ---------------------------------------------------------------- equipment
        public List<string> inventory = new List<string>();
        public string weapon = "sword_long", bow = "bow_short", armor = "armor_chain";

        public ItemDef Weapon => ItemDB.Get(weapon) ?? ItemDB.Get("sword_short");
        public ItemDef Bow => ItemDB.Get(bow) ?? ItemDB.Get("bow_short");
        public ItemDef ArmorItem => ItemDB.Get(armor) ?? ItemDB.Get("armor_cloth");

        public bool Owns(string id) => inventory.Contains(id) || weapon == id || bow == id || armor == id;

        // ---------------------------------------------------------------- materials, consumables, storage (CraftDB)
        public List<ItemStack> bag = new List<ItemStack>();        // carried (capped per stack, see MatDef.BagCap)
        public LostSoul soul = new LostSoul();                      // what you carried when you last fell (HeroSoul)
        public List<ItemStack> stash = new List<ItemStack>();      // camp storage (shared by every camp)
        public List<ItemStack> upgrades = new List<ItemStack>();   // equipment id -> forge level (+1..+5)
        // the hunting loop (Farming, 2026-12-07)
        public List<ItemStack> huntKills = new List<ItemStack>();  // enemy type -> kills (hunting mastery)
        public int bestStreak, bestStreakToday, dailyDay;
        public List<string> daily = new List<string>();            // today's challenges: "kind|n|base|done"
        public List<ItemStack> wear = new List<ItemStack>();       // equipment id -> durability lost
        public string quick = "venda";                             // selected quick item (Q uses it, R cycles)
        public string spell = "rayo";                               // the Mago's spell on the L key (Spellbook)
        public string ammo = "";                                   // special arrows loaded in the bow
        public float hungerSpent;                                  // 0 = fed, 100 = starving (Survival)
        public string oil = ""; public int oilHits;                // weapon oil and the hits it has left
        public List<NpcMemory> npcs = new List<NpcMemory>();       // what every townsperson remembers about you
        public List<string> summons = new List<string>();          // enemy types bound by the Summoner's curse (max 4)
        public List<string> cats = new List<string>();             // tamed cats (v1.1.0): "coat|name|scratches"
        public int activeCat = -1;                                 // the one that walks with you (-1: none)
        public bool catWaits;                                      // told to wait where it is
        // v2.0: the homestead and the trades
        public List<string> pets = new List<string>(); public string pet = "";   // exotic companions owned, and the one with you
        public List<string> mounts = new List<string>(); public string mount = "";      // the stable and the one that is saddled
        public WorldLife life = new WorldLife();                                       // the living world (WorldSim)
        public List<string> settlers = new List<string>(); public string guest = "";    // who lives at your base ("trade|name") and who asks to
        public int settlerDay, siegeDay, siegesWon;
        public List<string> ill = new List<string>(), immune = new List<string>();     // illnesses "id|minute caught" and "id|immune until"
        public int docStep, docBase, docDay = -1, healDay = -1; public bool docOn; public string docTown = "", docJob = "";   // the missions of the doctors (Doctors)
        public int cycle;                                          // times the story was started again with the same hero (Ascension)
        public string ending = ""; public List<string> endings = new List<string>();   // how this story ended, and every ending ever seen
        public List<ItemStack> album = new List<ItemStack>();      // what you have found: "pez:trucha", "planta:bayas" -> times (Album)
        public string track = "", lastEvent = "";                       // mission followed; last world event
        public int worldSeed, eventsWon, harvests; public bool signsTold;          // what makes this world unlike any other (WorldEvents)
        public List<ItemStack> jobs = new List<ItemStack>();       // trade -> orders delivered (JobBoard)
        public string job = ""; public int jobDay, jobsToday, fishCaught;
        public bool migrated;                                      // old saves: potions turned into medicine once
        public List<string> achievements = new List<string>();     // unlocked achievements (Achievements)
        public List<JournalEntry> journal = new List<JournalEntry>();   // written on save, for the account page on the web
        public List<AchView> achView = new List<AchView>();             // idem: every achievement with its progress

        static int Find(List<ItemStack> l, string id) { for (int i = 0; i < l.Count; i++) if (l[i].id == id) return i; return -1; }
        public static int CountIn(List<ItemStack> l, string id) { int i = Find(l, id); return i < 0 ? 0 : l[i].n; }
        public int InBag(string id) => CountIn(bag, id);
        public int InStash(string id) => CountIn(stash, id);
        /// <summary>Bag + camp storage (crafting at a camp can use both).</summary>
        public int Total(string id) => InBag(id) + InStash(id);

        public static void AddTo(List<ItemStack> l, string id, int n)
        {
            if (n <= 0) return;
            int i = Find(l, id);
            if (i < 0) l.Add(new ItemStack(id, n)); else l[i].n += n;
        }

        public static int TakeFrom(List<ItemStack> l, string id, int n)
        {
            int i = Find(l, id); if (i < 0 || n <= 0) return 0;
            int k = Mathf.Min(n, l[i].n);
            l[i].n -= k; if (l[i].n <= 0) l.RemoveAt(i);
            return k;
        }

        // ---------------------------------------------------------------- how much fits (v2.0)
        public const int BagSlots = 24, ChestSlots = 16;
        /// <summary>Different things your chests can hold: every chest you build adds sixteen.</summary>
        public int StoreSlots { get { int n = 0; foreach (var b in built) if (b.kind == "baul") n += ChestSlots; return n; } }

        /// <summary>How many of this still fit in the bag.</summary>
        public int Room(string id)
        {
            var m = CraftDB.Get(id); if (m == null) return 0;
            int have = InBag(id);
            return have == 0 && bag.Count >= BagSlots ? 0 : Mathf.Max(0, m.BagCap - have);
        }
        public bool ChestRoom(string id) => InStash(id) > 0 && stash.Count <= StoreSlots || stash.Count < StoreSlots;

        /// <summary>Takes from the world what fits in the bag; returns how many were taken (the rest stays where it was).</summary>
        public int Take(string id, int n)
        {
            int k = Mathf.Min(n, Room(id));
            if (k > 0) { AddTo(bag, id, k); if (CraftDB.Get(id).Consumable && !QuickReady(quick)) quick = id; }
            return Mathf.Max(0, k);
        }

        /// <summary>Experience from peaceful work.</summary>
        public void AddXpSafe(int n) { if (n > 0) Progression.AddXP(n); }

        /// <summary>For rewards, which are never lost. Adds to the bag up to the carry cap; the rest is sent to the camp storage. Returns how many went to storage.</summary>
        public int Give(string id, int n = 1)
        {
            var m = CraftDB.Get(id); if (m == null || n <= 0) return 0;
            int room = Room(id);
            int toBag = Mathf.Min(room, n);
            AddTo(bag, id, toBag);
            AddTo(stash, id, n - toBag);
            if (m.Consumable && !QuickReady(quick)) quick = id;
            return n - toBag;
        }

        /// <summary>Uses materials from the bag first, then (when allowed, at a camp) from storage.</summary>
        public bool Consume(string id, int n, bool useStash)
        {
            if ((useStash ? Total(id) : InBag(id)) < n) return false;
            int k = TakeFrom(bag, id, n);
            if (k < n) TakeFrom(stash, id, n - k);
            return true;
        }

        public int Level(string itemId) => CountIn(upgrades, itemId);
        public int Wear(string itemId) => CountIn(wear, itemId);
        /// <summary>0..1 durability left.</summary>
        public float Condition(string itemId) { var it = ItemDB.Get(itemId); return it == null ? 1f : Durability(itemId) / (float)Mathf.Max(1, CraftDB.MaxDurability(it)); }
        /// <summary>How much of its power a piece of equipment keeps as it wears (2026-11-28): full above half durability,
        /// then down to 75 % at a quarter, and half when it breaks.</summary>
        public float WearFactor(string itemId)
        {
            if (Broken(itemId)) return 0.5f;
            float c = Condition(itemId);
            return c >= 0.5f ? 1f : c >= 0.25f ? 0.88f : 0.75f;
        }
        public int Durability(string itemId) => Mathf.Max(0, CraftDB.MaxDurability(ItemDB.Get(itemId)) - Wear(itemId));
        public bool Broken(string itemId) => !string.IsNullOrEmpty(itemId) && ItemDB.Get(itemId) != null && Durability(itemId) <= 0;
        public void AddWear(string itemId, int n) { if (!string.IsNullOrEmpty(itemId) && Durability(itemId) > 0) AddTo(wear, itemId, Mathf.Min(n, Durability(itemId))); }
        public void Repair(string itemId, int amount = 99999) { TakeFrom(wear, itemId, amount); }
        public void Upgrade(string itemId) { AddTo(upgrades, itemId, 1); RecalcHP(false); }

        /// <summary>Consumables in the bag, in a stable order (the quick slot cycles through these).</summary>
        /// <summary>The healing flasks on the quick slot (2026-12-07): chosen like any item, so Q can hold food, a remedy or the flask.</summary>
        public const string FlaskQuick = "@frasco";
        /// <summary>Is this quick choice still usable (the flask always is: it refills at a campfire)?</summary>
        public bool QuickReady(string id) => id == FlaskQuick ? FlaskMax > 0 : !string.IsNullOrEmpty(id) && InBag(id) > 0;

        public List<string> QuickItems()
        {
            var l = new List<string>();
            if (FlaskMax > 0) l.Add(FlaskQuick);
            foreach (var m in CraftDB.Mats) if (m.Consumable && InBag(m.id) > 0) l.Add(m.id);
            return l;
        }

        public string CycleQuick()
        {
            var l = QuickItems();
            if (l.Count == 0) { quick = ""; return quick; }
            int i = l.IndexOf(quick);
            quick = l[(i + 1) % l.Count];
            return quick;
        }

        public NpcMemory Memory(string npc)
        {
            foreach (var m in npcs) if (m.id == npc) return m;
            var n = new NpcMemory { id = npc };
            npcs.Add(n);
            return n;
        }

        /// <summary>Old saves: the potion count becomes medicine in the bag.</summary>
        public void Migrate()
        {
            if (migrated) return;
            migrated = true;
            if (potions > 0) { Give("medicina", potions); potions = 0; }
            if (bag.Count == 0 && stash.Count == 0) { Give("venda", 2); Give("tela", 2); Give("hierba", 2); }
        }

        /// <summary>Adds to the bag (one of each item). Returns false if it was already owned.</summary>
        public bool AddItem(string id)
        {
            if (ItemDB.Get(id) == null || Owns(id)) return false;
            inventory.Add(id);
            return true;
        }

        /// <summary>Equips an owned item in its slot; the previous one goes back to the bag.</summary>
        public bool Equip(string id)
        {
            var it = ItemDB.Get(id);
            if (it == null || !Owns(id) || !Class.CanUse(it)) return false;     // class weapon rules (KnightClass.CanUse)
            inventory.Remove(id);
            string old = it.slot == ItemSlot.Weapon ? weapon : it.slot == ItemSlot.Bow ? bow : armor;
            if (it.slot == ItemSlot.Weapon) weapon = id; else if (it.slot == ItemSlot.Bow) bow = id; else armor = id;
            if (!string.IsNullOrEmpty(old) && old != id && !inventory.Contains(old)) inventory.Add(old);
            RecalcHP(false);
            return true;
        }

        // ---------------------------------------------------------------- world clock (minutes of the day, 0..1440)
        public float clock = 8 * 60;
        public int day = 1;

        // ---------------------------------------------------------------- skill tree (SkillDB, 2026-11-30)
        public int SkillRank(string id) { int n = 0; foreach (var x in skills) if (x == id) n++; return n; }
        /// <summary>Unspent skill points: earned from the level (so old saves get theirs too) minus the ranks learned.</summary>
        public int SkillPoints { get { CacheSkills(); return SkillDB.PointsAt(this) - skills.Count; } }
        public List<string> abilitySlots = new List<string>();      // the actives on the keys 1, 2, 3 (skill ids, "" = empty)
        [NonSerialized] SkillMods _mods; [NonSerialized] HashSet<string> _skillFlags; [NonSerialized] int _modsCount = -1; [NonSerialized] string _modsClass;
        void CacheSkills()
        {
            if (_mods != null && _modsCount == skills.Count && _modsClass == classId) return;
            // skills of an older tree (or of another class) give their points back
            skills.RemoveAll(id => { var x = SkillDB.Get(id); return x == null || !id.StartsWith(classId + "_"); });
            while (abilitySlots.Count < 3) abilitySlots.Add("");
            for (int i = 0; i < abilitySlots.Count; i++) if (!string.IsNullOrEmpty(abilitySlots[i]) && !skills.Contains(abilitySlots[i])) abilitySlots[i] = "";
            _mods = new SkillMods(); _skillFlags = new HashSet<string>();
            foreach (var id in skills)
            {
                var d = SkillDB.Get(id);
                if (d == null) continue;
                _mods.Add(d.mods);
                if (!string.IsNullOrEmpty(d.flag)) _skillFlags.Add(d.flag);
            }
            _modsCount = skills.Count; _modsClass = classId;
        }
        public SkillMods Mods { get { CacheSkills(); return _mods; } }
        /// <summary>True when a learned skill switches this special behaviour on (see SkillDB).</summary>
        public bool Skill(string flag) { CacheSkills(); return _skillFlags.Contains(flag); }
        public void Learn(string id)
        {
            skills.Add(id); _mods = null;
            CacheSkills();
            // a new active goes to the first free key (1, 2, 3)
            var d = SkillDB.Get(id);
            if (d != null && d.kind == SkillKind.Active && !abilitySlots.Contains(id))
            {
                int free = abilitySlots.IndexOf("");
                if (free >= 0) abilitySlots[free] = id;
            }
        }

        /// <summary>Puts a learned active on key 1, 2 or 3 (moving it if it was on another key).</summary>
        public void AssignAbility(string id, int slot)
        {
            CacheSkills();
            if (slot < 0 || slot > 2 || SkillRank(id) == 0) return;
            for (int i = 0; i < abilitySlots.Count; i++) if (abilitySlots[i] == id) abilitySlots[i] = "";
            abilitySlots[slot] = id;
        }

        public const int MaxLevel = 100;                     // 100 since 2026-12-07 (it was 80)
        /// <summary>Each level costs more than the last, and the gap keeps growing (2026-11-30): 8, 15, 25, 37, 54... 175 at
        /// level 10, 627 at 20, 1351 at 29 (it was a straight line: 8 + 6 per level).</summary>
        /// Level cap 80 (2026-11-30): the curve keeps climbing and gets a cubic term, so the last levels are a long road:
        /// 10, 20, 31... 217 at level 10, 794 at 20, 1,783 at 30, 5,185 at 50, 14,165 at 79 (a creature is
        /// always worth the same, see Nature: to keep rising you need worthier foes, not more of the easy ones).
        public int XpToNext
        {
            get
            {
                int l = level - 1;
                return 10 + l * 8 + Mathf.RoundToInt(1.6f * l * l + 0.008f * l * l * l);
            }
        }

        // ---------------------------------------------------------------- mana (2026-11-30)
        /// <summary>The Mago and the Sacerdotisa pay their magic (bolts, spells and their active skills) with mana instead of
        /// stamina. Mana barely comes back on its own (1 point every 6 s): it is refilled by mana potions (crafted at a camp),
        /// the elixir, and resting at a campfire or a bed.</summary>
        public bool UsesMana => classId == "mage" || classId == "paladin";
        public int MaxMana => UsesMana ? 30 + Mathf.RoundToInt(EMag * 2f + EDex * 0.5f + EVit) + Mods.stamina / 2 : 0;   // Inteligencia (2026-12-05)
        public int Mana { get { if (mana < 0 || mana > MaxMana) mana = MaxMana; return mana; } set { mana = Mathf.Clamp(value, 0, MaxMana); } }

        // ---------------------------------------------------------------- derived stats
        /// <summary>Balance (2026-11-30): attributes give less and less. Each point counts in full up to 12, half up to 24 and
        /// a quarter beyond, so piling everything into one attribute no longer makes a god (or a one-hit corpse); spreading
        /// the points pays. Every derived stat below reads Eff(attribute), not the raw number.</summary>
        public static float Eff(int x) => x <= 12 ? x : x <= 24 ? 12 + (x - 12) * 0.5f : 18 + (x - 24) * 0.25f;
        float EStr => Eff(str); float EVit => Eff(vit); float EAgi => Eff(agi); float EDex => Eff(dex); float EDef => Eff(def);
        float EMag => Eff(Mag); float EWil => Eff(Wil); float ELuk => Eff(Luk);

        /// <summary>Ataque mágico (2026-12-05): the staff's bolts and the spells read Inteligencia instead of Fuerza.</summary>
        public int MagicDamage
        {
            get
            {
                int d = 1 + Mathf.FloorToInt(EMag / 2) + (Weapon.kind == WeaponKind.Staff ? Weapon.damage + CraftDB.UpgradeDamage(Level(weapon)) : 0)
                        + (classId == "mage" ? 1 : 0) + Mods.magicDmg;
                return Mathf.Max(1, Mathf.RoundToInt(d * (Weapon.kind == WeaponKind.Staff ? WearFactor(weapon) : 1f)));
            }
        }
        /// <summary>Voluntad: poison, burning (and the like) last less, up to half.</summary>
        public float StatusResist => Mathf.Min(0.5f, 0.025f * EWil);
        /// <summary>Suerte: more coins and better finds on the bodies (1 = normal).</summary>
        public float LootLuck => 1f + 0.04f * ELuk + (Fountain.Lucky ? 0.25f : 0f);     // a coin in a fountain: +25 % for 5 min

        public KnightClass Class => KnightClass.Get(Look);
        public string figure = "";                                  // another figure of the class (KnightClass.FiguresOf): "maga"...
        /// <summary>The id of what is seen: the class, or its other figure.</summary>
        public string Look => !string.IsNullOrEmpty(figure) && KnightClass.IsFigureOf(classId, figure) ? figure : classId;
        public int MaxHPFromStats => 6 + Mathf.RoundToInt(EVit * 2) + (heartsBought + altarHearts) * 2 + summits * 5 + ArmorItem.hp + CraftDB.UpgradeHP(Level(armor)) + Mods.hp;
        public int SwordDamage
        {
            get
            {
                int d = 1 + Mathf.FloorToInt(EStr / 2) + swordBonus + Weapon.damage + CraftDB.UpgradeDamage(Level(weapon))
                        + (classId == "samurai" && Weapon.kind == WeaponKind.Katana ? 2 : 0);      // Samurai: bushido
                d += Mods.meleeDmg;
                return Mathf.Max(1, Mathf.RoundToInt(d * (1f + Mods.meleePct) * WearFactor(weapon)));   // a worn blade cuts less (2026-11-28)
            }
        }
        /// <summary>Arrow damage. Balance (2026-11-28): the bow scaled with half the Dexterity plus a class bonus, pierced two
        /// enemies and every arrow of a multishot bow hit for full damage - far above the melee classes. Now a third of the
        /// Dexterity, no flat class bonus (her perk is the piercing), see PlayerController.ShootArrows for pierce / multishot.</summary>
        public int ArrowDamage => Class.UsesBow ? BaseArrow : Class.GoodBow ? Mathf.Max(1, Mathf.RoundToInt(BaseArrow * 0.85f)) : Mathf.Max(1, Mathf.RoundToInt(BaseArrow * 0.6f));     // v2.0: everybody shoots, but only the Arquera shoots well
        int BaseArrow => 1 + Mathf.FloorToInt(EDex / 3) + Bow.damage + CraftDB.UpgradeDamage(Level(bow)) + (ammo == "flecha_plata" ? 2 : 0) + Mods.arrowDmg;
        public float CritChance => Mathf.Min(0.5f, 0.022f * EDex + 0.006f * ELuk + Weapon.crit + ArmorItem.crit + (classId == "blade" ? 0.1f : 0f) + Mods.crit);
        public float BowCritChance => Mathf.Min(0.45f, 0.018f * EDex + 0.006f * ELuk + Bow.crit + ArmorItem.crit + Mods.crit);
        public int Armor => Mathf.FloorToInt(EDef / 3) + (classId == "royal" ? 1 : 0) + Mods.armor + (Skill("bulwark") ? 1 : 0) + (Broken(armor) ? 0 : ArmorItem.defense + CraftDB.UpgradeDefense(Level(armor)));                     // flat damage reduction (never below 1 dmg)
        public float DodgeChance => Mathf.Min(0.25f, 0.009f * EAgi + Mods.dodge);          // chance to avoid a hit completely
        public float SpeedMultiplier => Mathf.Clamp(1f + (EAgi - 3) * 0.022f + ArmorItem.speedMod + Mods.speed, 0.6f, 1.4f);
        public float RollCooldown => Mathf.Max(0.35f, 0.6f - EAgi * 0.012f);
        /// <summary>Healing items heal more with Vitality (and +50% for the Paladin).</summary>
        public int HealPower(int baseHeal) => Mathf.RoundToInt((baseHeal + Mathf.FloorToInt(EVit / 3)) * (classId == "paladin" ? 3 : 2) / 2 * (1f + Mods.healPct));
        /// <summary>What one healing flask gives back: 40 % of your life, never less than the old potion.</summary>
        public int PotionHeal => Mathf.Max(HealPower(6), Mathf.RoundToInt(maxHP * 0.4f));

        // ---------------------------------------------------------------- healing flasks (2026-12-07)
        // Five that are never used up: Q drinks one, and they all fill again whenever you rest (campfire, bed, altar) or
        // fall. Each golden seed given to a villager adds one more. They only heal: they cannot be sold, crafted or lost.
        public const int FlaskStart = 5, FlaskCap = 15;
        public int flaskMax = FlaskStart, flasks = -1;                 // -1: full (old saves)
        public int FlaskMax => Mathf.Clamp(flaskMax, FlaskStart, FlaskCap);
        public int Flasks { get => flasks < 0 ? FlaskMax : Mathf.Min(flasks, FlaskMax); set => flasks = Mathf.Clamp(value, 0, FlaskMax); }
        public void RefillFlasks() => flasks = FlaskMax;
        public int summits;                                         // mountain summits reached (2026-12-07): +5 max HP each
        public int fountainDay = -1;                                // the game day you last threw a coin in a fountain
        // cupboards, crates and sacks searched today (HomeFurniture): all of them are full again the next day
        public int searchDay = -1;
        public List<string> searched = new List<string>();
        public bool Searched(string key) => searchDay == day && searched.Contains(key);
        public void Search(string key) { if (searchDay != day) { searchDay = day; searched.Clear(); } if (!searched.Contains(key)) searched.Add(key); }
        // ---------------------------------------------------------------- stamina (runtime, never saved)
        public float MaxStamina => 60 + EVit * 3 + EAgi * 3 + EWil * 2 + Mods.stamina;
        public float StaminaRegen => (32 + EAgi * 2f) * (1f + Mods.staminaRegen);
        /// <summary>Danger grows with what you kill: more spawns, tougher enemies, more elites (1..10).</summary>
        public int Threat => Mathf.Clamp(1 + kills / 18, 1, 10);

        public bool Has(string flag) => flags.Contains(flag);
        public bool Set(string flag)
        {
            if (flags.Contains(flag)) return false;
            flags.Add(flag);
            return true;
        }

        /// <summary>New character of the given class: base attributes, starting kit, full health.</summary>
        public static PlayerState NewCharacter(string classId, string name = "")
        {
            var k = KnightClass.Get(classId);
            var s = new PlayerState { classId = k.id, figure = k.figure, str = k.str, vit = k.vit, agi = k.agi, dex = k.dex, def = k.def };
            s.mag = s.StartAttr(5); s.wil = s.StartAttr(6); s.luk = s.StartAttr(7);
            s.arrows = k.startArrows; s.potions = 0; s.migrated = true; Quests.NewHero(s);
            s.Give("venda", k.startPotions + 1); s.Give("tela", 2); s.Give("hierba", 2); s.quick = "venda";
            s.Give("regreso", 2);                                     // Volver a la hoguera (2026-12-05)
            if (s.UsesMana) { s.Give("pocion_mana", 3); s.Give("flor_luna", 1); s.Give("seta_azul", 1); s.Give("frasco", 1); }
            s.weapon = k.startWeapon; s.bow = k.startBow; s.armor = k.startArmor;
            s.heroName = (name ?? "").Trim();
            s.RecalcHP(true);
            return s;
        }

        public void RecalcHP(bool fill)
        {
            int before = maxHP;
            maxHP = Mathf.Max(2, MaxHPFromStats);
            hp = fill ? maxHP : Mathf.Clamp(hp + Mathf.Max(0, maxHP - before), 0, maxHP);
        }

        public const int AttrCount = 8;
        public int Get(int attr) => attr switch { 0 => str, 1 => vit, 2 => agi, 3 => dex, 4 => def, 5 => Mag, 6 => Wil, _ => Luk };
        /// <summary>Adds d to an attribute (no points spent; the sheet uses it to preview one more point).</summary>
        public void Add(int attr, int d)
        {
            switch (attr)
            {
                case 0: str += d; break;
                case 1: vit += d; break;
                case 2: agi += d; break;
                case 3: dex += d; break;
                case 4: def += d; break;
                case 5: Mag += d; break;
                case 6: Wil += d; break;
                default: Luk += d; break;
            }
        }

        public bool Spend(int attr)
        {
            if (attrPoints <= 0) return false;
            attrPoints--;
            Add(attr, 1);
            if (attr == 1) RecalcHP(false);
            return true;
        }

        public PlayerState Clone() => JsonUtility.FromJson<PlayerState>(JsonUtility.ToJson(this));
    }

    /// <summary>What one townsperson remembers about you (saved).</summary>
    /// <summary>Your soul where you fell: it keeps the coins and the bag you carried until you beat it (HeroSoul).
    /// No soul when <see cref="map"/> is empty (JsonUtility never stores null).</summary>
    [Serializable]
    public class LostSoul
    {
        public string map = "";
        public float x, y;
        public int coins;
        public List<ItemStack> bag = new List<ItemStack>();
        public long when;
        public bool Exists => !string.IsNullOrEmpty(map);
        public int Things { get { int n = 0; foreach (var b in bag) n += b.n; return n; } }
    }

    [Serializable]
    public class NpcMemory
    {
        public string id;
        public int talks;              // conversations held
        public int lastDay = -1;       // day of the last conversation
        public int affinity;           // how much they like you (gifts, quests, kind answers)
        public int quest;              // 0 not offered, 1 accepted, 2 completed
        public int questBase;          // counter value when the quest was accepted (kill quests)
        // renewable contracts (Bounties.cs), offered once the personal job is done: one at a time, a new one each day
        public int bounty;             // 0 none, 1 accepted
        public int bountyKind, bountyN, bountyBase, bountyCoins, bountyXp, bountyDay = -1, bountiesDone;
        public string bountyMat = "";
        public string bountyItem = "";  // 2026-12-05: the goods they add to the pay (empty on contracts taken before)
        public int bountyItemN, bountyToday;   // how many; contracts handed in to them on bountyDay
        public List<string> notes = new List<string>();    // things you told them / did for them
        public bool Knows(string note) => notes.Contains(note);
        public void Note(string note) { if (!notes.Contains(note)) notes.Add(note); }
    }

    /// <summary>Three save slots in PlayerPrefs (JSON). Slot 1 keeps the old single-slot key, so saves made before
    /// slots existed show up there. Everything saves to the active slot (<see cref="Key"/>); the main menu picks it
    /// with <see cref="UseSlot"/> before a new game or a continue, so a new game never overwrites another one unasked.</summary>
    public static class SaveSystem
    {
        public const int Slots = 3;
        const string LastSlotKey = "woods_save_last_slot";

        public static string KeyFor(int slot) => slot <= 0 ? "woods_save_v2" : $"woods_save_v2_s{slot + 1}";

        public static string Key = KeyFor(0);         // the active slot; tests switch this to their own key
        public static int Slot { get; private set; }

        /// <summary>Makes a slot the active one (and remembers it as the last one played).</summary>
        public static void UseSlot(int slot)
        {
            Slot = Mathf.Clamp(slot, 0, Slots - 1);
            Key = KeyFor(Slot);
            PlayerPrefs.SetInt(LastSlotKey, Slot);
            PlayerPrefs.Save();
        }

        /// <summary>A copy of the game as it was before a new game + (one per slot).</summary>
        public static void KeepBefore(PlayerState s) { PlayerPrefs.SetString(Key + "_antes", JsonUtility.ToJson(s)); PlayerPrefs.Save(); }

        public static int LastSlot => Mathf.Clamp(PlayerPrefs.GetInt(LastSlotKey, 0), 0, Slots - 1);
        public static bool HasSlot(int slot) => PlayerPrefs.HasKey(KeyFor(slot));
        /// <summary>Is there any game to continue? With a custom <see cref="Key"/> (tests use their own) only that one counts,
        /// so the player's real saves never leak into a test.</summary>
        public static bool HasAny
        {
            get
            {
                bool usingSlots = false;
                for (int i = 0; i < Slots; i++) if (Key == KeyFor(i)) usingSlots = true;
                if (!usingSlots) return HasSave;
                for (int i = 0; i < Slots; i++) if (HasSlot(i)) return true;
                return false;
            }
        }

        /// <summary>Reads a slot without making it active (for the slot list). Null when empty or unreadable.</summary>
        public static PlayerState Peek(int slot)
        {
            if (!HasSlot(slot)) return null;
            try { return JsonUtility.FromJson<PlayerState>(PlayerPrefs.GetString(KeyFor(slot))); }
            catch { return null; }
        }

        /// <summary>"1. Andrés · Caballero · Nv 3 · Día 2" or "1. (vacía)".</summary>
        public static string Describe(int slot)
        {
            var s = Peek(slot);
            if (s == null) return $"{slot + 1}. (vacía)";
            var k = KnightClass.Get(s.classId);
            string cls = k != null ? Title(k.shortName) : "Héroe";
            string who = string.IsNullOrWhiteSpace(s.heroName) ? cls : s.heroName.Trim();
            if (who.Length > 12) who = who.Substring(0, 12);
            string plus = s.cycle > 0 ? " · +" + s.cycle : "";
            return who == cls ? $"{slot + 1}. {cls} · Nv {s.level} · Día {s.day}{plus}" : $"{slot + 1}. {who} · {cls} · Nv {s.level}{plus}";
        }

        static string Title(string caps)
        {
            if (string.IsNullOrEmpty(caps)) return caps;
            var sb = new System.Text.StringBuilder(caps.Length);
            bool up = true;
            foreach (char c in caps) { sb.Append(up ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c)); up = c == ' ' || c == '.'; }
            return sb.ToString();
        }

        public static bool HasSave => PlayerPrefs.HasKey(Key);

        public static void Save(PlayerState s) => Save(s, true);

        /// <summary>flush = also write PlayerPrefs to disk now. The minute-by-minute autosave passes false (2026-11-30): the
        /// disk write was a small freeze every minute; the save stays in memory and reaches the disk on the next flush
        /// (every few minutes, at rest points, important events and when the game closes).</summary>
        public static void Save(PlayerState s, bool flush)
        {
            s.savedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            Achievements.Snapshot(s);                         // readable summary for the account page (cheap)
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(s));
            if (flush) Flush();
        }

        /// <summary>Writes the saves to disk and, with an account, queues the active slot for the cloud.</summary>
        public static void Flush()
        {
            PlayerPrefs.Save(); _lastFlush = Time.unscaledTime;
            for (int i = 0; i < Slots; i++)
                if (Key == KeyFor(i) && PlayerPrefs.HasKey(Key)) { Account.QueueUpload(i, PlayerPrefs.GetString(Key)); break; }
        }

        // ---------------------------------------------------------------- raw access for the cloud sync
        [Serializable] class Stamp { public long savedAt; }
        public static string Raw(int slot) => HasSlot(slot) ? PlayerPrefs.GetString(KeyFor(slot)) : null;
        public static void WriteRaw(int slot, string json) => PlayerPrefs.SetString(KeyFor(slot), json);
        /// <summary>Keeps the local copy of a slot before the cloud replaces it ("woods_save_v2..._bak").</summary>
        public static void Backup(int slot) { if (HasSlot(slot)) PlayerPrefs.SetString(KeyFor(slot) + "_bak", Raw(slot)); }
        public static long SavedAt(string json)
        {
            try { var t = JsonUtility.FromJson<Stamp>(json); return t != null ? t.savedAt : 0; } catch { return 0; }
        }
        static float _lastFlush;
        public static float SinceFlush => Time.unscaledTime - _lastFlush;

        public static PlayerState Load()
        {
            if (!HasSave) return null;
            try { var s = JsonUtility.FromJson<PlayerState>(PlayerPrefs.GetString(Key)); s?.Migrate(); return s; }
            catch { return null; }
        }

        public static void Delete() { PlayerPrefs.DeleteKey(Key); PlayerPrefs.Save(); }
    }
}
