using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>What each class has of its own (2026-12-27): figures, the Arquera's arrows and knife, the Mercenario's tricks, the
    /// Sacerdotisa's prayers and the voice of the Guerrero del Hacha.</summary>
    public class ClassTests
    {
        VirtualInput _in; static PlayerController Hero => PlayerController.Current; static PlayerAbilities Magic => PlayerAbilities.Current; static PlayerState St => GameManager.State;

        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_test_classes"; SaveSystem.Delete(); SpawnDirector.Enabled = false; GameInput.Source = _in = new VirtualInput(); Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }

        IEnumerator Start(string cls, int level = 20)
        {
            var st = PlayerState.NewCharacter(cls); WorldTests.Deterministic(st); st.level = level; GameManager.State = st; yield return WorldTests.LoadWorld();
            foreach (var e in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) e.enabled = false; Hero.health.SetInvulnerable(false); yield return Look(Vector2.right);
        }
        IEnumerator Look(Vector2 d) { _in.move = d; yield return null; yield return null; _in.move = Vector2.zero; yield return new WaitForFixedUpdate(); }
        static EnemyController Dummy(int n, Vector2 off)
        {
            var e = Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.InstanceID).Where(x => x.kind == EnemyKind.Orc && !x.isBoss).Skip(n).First();
            WorldTests.WakeFrozen(e); if (!EnemyController.Active.Contains(e)) EnemyController.Active.Add(e); e.health.Init(9999); e.maxHP = 9999; WorldTests.Teleport(e, (Vector2)Hero.transform.position + off); return e;
        }
        IEnumerator Tap(string key) { _in.Press(key); yield return null; yield return null; }
        IEnumerator Keys(string seq)
        {
            foreach (char k in seq)
            {
                if (k == 'R') { yield return Tap("Roll"); yield return new WaitForSeconds(0.2f); continue; }
                string move = Hero.LastMove; int step = Hero.ComboStep; yield return Tap(k == 'J' ? "Attack" : "Heavy"); float t0 = Time.time;
                yield return WorldTests.Until(() => Hero.Pose != null && Hero.Pose.Playing || Time.time - t0 > 1.4f || (Hero.Attacking && Time.time - t0 > 0.1f && (Hero.LastMove != move || Hero.ComboStep != step)), 3f, "key " + k); yield return new WaitForSeconds(0.12f);
            }
        }
        static readonly (string keys, string id)[] Seq = { ("JJJJ", "cadena"), ("JK", "rompeguardias"), ("JJK", "torbellino"), ("JJJK", "ejecucion"), ("KK", "terremoto"), ("RJ", "embestida"), ("RK", "verdugo"), ("JJRJJ", "danza") };
        static string Skin => Hero.BodyRenderer.sprite.texture.name;

        IEnumerator Ready(Vector2 home, EnemyController foe, Vector2 off)
        {
            yield return new WaitForSeconds(1.4f); WorldTests.Teleport(Hero, home); WorldTests.Teleport(foe, home + off); foe.health.Init(9999); Hero.RestoreStamina(); St.Mana = St.MaxMana; St.arrows = 30; yield return Look(Vector2.right);
        }

        [UnityTest] public IEnumerator Figures_OnlyThePlayers()
        {
            foreach (var (id, skin) in new[] { ("dark", "HeroBerserker"), ("mage", "HeroArchmage"), ("maga", "HeroSorceress"), ("merc", "HeroMercenary") })
            {
                var f = GameAssets.I.ClassIdle(id); Assert.IsTrue(f.Length > 0 && f.All(s => s.texture.name == "skin_" + skin), id); Assert.Greater(HeroLook.For(skin).Length, 3, skin);
            }
            var st = PlayerState.NewCharacter("maga", "Ana"); Assert.AreEqual("mage", st.classId); Assert.AreEqual("maga", st.Look); Assert.AreEqual("MAGA", st.Class.shortName); Assert.IsTrue(st.Class.UsesMagic && st.Class.female); Assert.AreEqual("MAGO", PlayerState.NewCharacter("mage").Class.shortName);
            Assert.AreEqual("maga", JsonUtility.FromJson<PlayerState>(JsonUtility.ToJson(st)).Look, "kept in the save"); yield return null;
        }

        /// <summary>The new figures are the player's alone: guards, villagers and enemies keep the drawings of the game (asked 2026-12-28).</summary>
        [UnityTest] public IEnumerator NewFigures_NobodyElseWearsThem()
        {
            yield return Start("merc"); Assert.AreEqual("skin_HeroMercenary", Skin); int people = 0;
            foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!sr.sprite || sr.GetComponentInParent<PlayerController>(true)) continue; people++; Assert.IsFalse(sr.sprite.texture.name.StartsWith("skin_Hero"), sr.transform.root.name + "/" + sr.name);
            }
            Assert.Greater(people, 1000);
        }

        IEnumerator Walk(string cls, string skin)
        {
            yield return Start(cls); yield return WorldScreenshots.Shot("figura_" + cls); string bad = "";
            foreach (var key in new[] { "", "Attack", "Heavy", "Roll", "Parry", "Special" })
            {
                if (key != "") _in.Press(key); for (float t = 0; t < 0.8f; t += Time.deltaTime) { yield return null; string n = Skin; if (n != "skin_" + skin && !n.StartsWith("combos_")) bad = key + ": " + n; }
            }
            Assert.AreEqual("", bad);
        }
        [UnityTest] public IEnumerator Figure_Maga() => Walk("maga", "HeroSorceress");
        [UnityTest] public IEnumerator Figure_Mago() => Walk("mage", "HeroArchmage");

        /// <summary>Four pages, the other figures and the colours, and the game starts with all of it.</summary>
        [UnityTest] public IEnumerator ClassSelect_PagesFiguresAndColors()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu"); yield return new WaitForSeconds(0.5f); WorldTests.OpenClassSelect(); yield return WorldTests.Until(() => ClassSelect.Current != null, 3f, "class select"); var cs = ClassSelect.Current; string bad = "";
            IEnumerator Shot(string n) { yield return new WaitForSecondsRealtime(0.45f); yield return WorldScreenshots.Shot("elegir_" + n); }
            void Fits(string id) { Canvas.ForceUpdateCanvases(); foreach (var t in cs.GetComponentsInChildren<UnityEngine.UI.Text>()) if (t.horizontalOverflow == HorizontalWrapMode.Wrap && t.cachedTextGenerator.characterCountVisible < t.text.Length) bad += id + ": '" + t.text + "' cortado; "; }
            Assert.IsFalse(cs.Open, "primero el campamento"); yield return new WaitForSecondsRealtime(1.5f); yield return Shot("campamento"); yield return WorldTests.Until(() => cs.Singing == "knight", 8f, "the knight sings"); cs.Select(KnightClass.IndexOf("merc")); yield return WorldTests.Until(() => cs.Singing == "merc", 5f, "then the mercenary"); foreach (var id in new[] { "dark", "mage", "blade", "samurai" }) { cs.Select(KnightClass.IndexOf(id)); yield return new WaitForSecondsRealtime(0.55f); yield return Shot("camp_" + id); }
            for (int i = 0; i < KnightClass.All.Length; i++)
            {
                var id = KnightClass.All[i].id; cs.Select(i); cs.Show(ClassSelect.Page.Sheet); yield return null; yield return null; Fits(id); Assert.AreEqual(3, ClassInfo.Pros(id).Length); Assert.AreEqual(2, ClassInfo.Cons(id).Length); if (id is "dark" or "merc" or "knight") yield return Shot("ficha_" + id);
                foreach (var pg in new[] { ClassSelect.Page.Combos, ClassSelect.Page.Powers }) { cs.Show(pg); int n = cs.RowCount; if (n < (pg == ClassSelect.Page.Combos ? 11 : 5)) bad += id + " " + pg + " " + n + "; "; for (int r = 0; r < n; r++) { cs.PickRow(r); yield return null; Fits(id); } cs.PickRow(0); if (id is "ranger" or "paladin" or "merc") yield return Shot(pg + "_" + id); }
                foreach (var f in KnightClass.FiguresOf(id)) { var k = KnightClass.Get(f); if (k.id != id) bad += f + " de " + k.id + "; "; if (GameAssets.I.ClassIdle(f).Length == 0) bad += f + " sin dibujo; "; if (HeroLook.For(k.Skin).Length == 0) bad += f + " sin colores; "; }
            }
            if (bad != "") Debug.Log("[Seleccion] " + bad); Assert.AreEqual("", bad); int mage = KnightClass.IndexOf("mage"); cs.Select(mage); cs.Show(ClassSelect.Page.Sheet); yield return Shot("mago"); cs.Swap(); Assert.AreEqual("MAGA", cs.Now.name); yield return Shot("maga"); cs.Show(ClassSelect.Page.Colors); cs.Paint(2); yield return Shot("color"); cs.Close(); Assert.IsFalse(cs.Open); yield return Shot("camp_maga");
            yield return new WaitForSecondsRealtime(0.3f); cs.Choose(); yield return Shot("nombre"); cs.onChosenNamed("maga", "Ana"); 
        }

        [Test] public void ColorsAndFigure_GoToTheNewGame()
        {
            var st = PlayerState.NewCharacter("merc_cuero"); Assert.AreEqual("merc", st.classId); Assert.AreEqual("HeroMercenaryLeather", st.Class.Skin); Assert.AreEqual("HeroMercenary", PlayerState.NewCharacter("merc").Class.Skin); st.figure = "maga"; Assert.AreEqual("merc", st.Look, "a figure of another class is not his"); Assert.IsTrue(st.Class.HasBook);
        }

        /// <summary>From afar, nine different ways of shooting; every one of them hurts.</summary>
        [UnityTest, Timeout(300000)] public IEnumerator Arquera_ArrowsFromAfar()
        {
            yield return Start("ranger"); Vector2 home = Hero.transform.position; var foe = Dummy(0, Vector2.right * 3f); string bad = ""; Assert.IsFalse(Hero.KnifeOut);
            foreach (var (keys, id) in Seq)
            {
                yield return Ready(home, foe, Vector2.right * 3f); int done = Hero.CombosDone, arrows = Hero.ArrowsLoosed; foreach (char k in keys) { yield return Keys(k.ToString()); }
                float t0 = Time.time; while (Hero.CombosDone == done && Time.time - t0 < 1.5f) yield return null; int hp = foe.health.hp; yield return new WaitForSeconds(0.15f); yield return WorldScreenshots.Shot("arquera_" + id);
                while (foe.health.hp >= hp && Time.time - t0 < 3.5f) yield return null; var c = ClassCombos.Of("ranger", id);
                if (Hero.CombosDone == done || Hero.LastCombo != id) bad += keys + " no sale; "; else { if (Hero.ArrowsLoosed == arrows) bad += c.name + " sin flechas; "; if (foe.health.hp >= hp) bad += c.name + " no hiere; "; }
            }
            Assert.AreEqual("", bad); Assert.AreEqual(9, ComboDB.All.Select(c => ClassCombos.Of("ranger", c.id).name).Distinct().Count());
        }

        [UnityTest, Timeout(300000)] public IEnumerator Arquera_KnifeUpClose()
        {
            yield return Start("ranger"); Vector2 home = Hero.transform.position; var foe = Dummy(0, Vector2.right * 0.95f); yield return new WaitForSeconds(0.3f); Assert.IsTrue(Hero.KnifeOut); Assert.AreEqual("skin_HeroRangerKnife", Skin); yield return WorldScreenshots.Shot("cuchilla_quieta");
            St.arrows = 30; int hp = foe.health.hp; yield return Tap("Attack"); yield return new WaitForSeconds(0.25f); yield return WorldScreenshots.Shot("cuchilla_tajo"); yield return new WaitForSeconds(0.4f); Assert.Less(foe.health.hp, hp, "the knife cuts"); Assert.AreEqual(30, St.arrows, "no arrow spent"); string bad = "";
            foreach (var (keys, id) in Seq.Take(5))
            {
                yield return Ready(home, foe, Vector2.right * 0.95f); int done = Hero.CombosDone, arrows = Hero.ArrowsLoosed; hp = foe.health.hp; yield return Keys(keys); float t0 = Time.time; while (Hero.CombosDone == done && Time.time - t0 < 1.5f) yield return null; yield return new WaitForSeconds(0.4f);
                if (Hero.LastCombo != id || Hero.CombosDone == done) bad += keys + " no sale; "; else if (foe.health.hp >= hp) bad += id + " no hiere; "; else if (Hero.ArrowsLoosed != arrows) bad += id + " dispara; ";
            }
            Assert.AreEqual("", bad); WorldTests.Teleport(foe, home + Vector2.right * 7f); yield return new WaitForSeconds(1.5f); Assert.IsFalse(Hero.KnifeOut); Assert.IsFalse(Skin.StartsWith("skin_"), "the bow again: " + Skin);
        }

        [UnityTest, Timeout(300000)] public IEnumerator Mercenario_FightsForCoin()
        {
            yield return Start("merc"); Vector2 home = Hero.transform.position; var foe = Dummy(0, Vector2.right * 0.95f); foe.coins = 40; int gold = St.coins; yield return Ready(home, foe, Vector2.right * 0.95f);
            yield return Keys("JJJJ"); yield return WorldTests.Until(() => Hero.LastCombo == "cadena", 2f, "pago"); yield return new WaitForSeconds(0.4f); yield return WorldScreenshots.Shot("merc_pago"); Assert.Greater(St.coins, gold); Assert.AreEqual(gold + 40, St.coins + foe.coins, "out of his purse");
            yield return Ready(home, foe, Vector2.right * 0.95f); yield return Keys("KK"); yield return WorldTests.Until(() => Hero.LastCombo == "terremoto", 2f, "humo"); yield return new WaitForSeconds(0.1f); int hp = Hero.health.hp;
            Hero.health.Damage(new DamageInfo { amount = 2, source = Team.Enemy, direction = Vector2.left }); Assert.AreEqual(hp, Hero.health.hp, "nobody touches him in the smoke"); yield return WorldScreenshots.Shot("merc_humo"); yield return new WaitForSeconds(1.6f); Hero.health.Damage(new DamageInfo { amount = 2, source = Team.Enemy, sure = true, direction = Vector2.left }); Assert.Less(Hero.health.hp, hp, "and then they do");
            yield return Ready(home, foe, Vector2.right * 0.95f); yield return Keys("JJRJJ"); yield return WorldTests.Until(() => Hero.LastCombo == "danza", 2f, "dagas"); yield return WorldTests.Until(() => Projectile.Live.Any(p => p.GetComponentInChildren<SpriteRenderer>().sprite.texture.name == "daga"), 2f, "the daggers"); yield return WorldScreenshots.Shot("merc_dagas");
        }

        /// <summary>Keeps the dummy in front of him, as a creature that comes back would be.</summary>
        class Pin : MonoBehaviour { public float at = 0.9f; void FixedUpdate() { if (Hero == null) return; var p = (Vector2)Hero.transform.position + Hero.facing * at; var rb = GetComponent<Rigidbody2D>(); if (rb) { rb.position = p; rb.linearVelocity = Vector2.zero; } transform.position = p; } }

        /// <summary>Each finisher of these three does what its line says.</summary>
        IEnumerator Order(string cls, System.Func<string, int, EnemyController, string> check)
        {
            yield return Start(cls); Vector2 home = Hero.transform.position; var foe = Dummy(0, Vector2.right * 0.95f); foe.gameObject.AddComponent<Pin>(); string bad = "";
            foreach (var (keys, id) in Seq)
            {
                yield return Ready(home, foe, Vector2.right * 0.95f); Hero.health.hp = Hero.health.maxHP / 2; int hp = Hero.health.hp, done = Hero.CombosDone; yield return Keys(keys);
                float t0 = Time.time; while (Hero.CombosDone == done && Time.time - t0 < 1.5f) yield return null; if (Hero.LastCombo != id || Hero.CombosDone == done) { bad += $"{keys}: '{Hero.LastCombo}' en vez de {id}; "; continue; }
                yield return new WaitForSeconds(0.22f); yield return WorldScreenshots.Shot(cls + "_" + id); yield return new WaitForSeconds(0.7f); if (foe.health.hp == 9999) bad += id + " no hiere; "; var r = check(id, hp, foe); if (r != "") bad += id + ": " + r + "; ";
            }
            Assert.AreEqual("", bad);
        }
        [UnityTest, Timeout(300000)] public IEnumerator Hachero_Bloodthirsty() => Order("dark", (id, hp, foe) => id switch
        {
            "cadena" or "embestida" => Hero.health.hp > hp ? "" : "no bebe", "rompeguardias" or "terremoto" or "torbellino" or "ejecucion" or "verdugo" => PlayerController.Bleeding(foe.health) ? "" : "no sangra",
            "danza" => PlayerController.FrenzyLeft > 5f && Hero.health.hp < hp ? "" : "sin frenesí", _ => "",
        });
        [UnityTest, Timeout(300000)] public IEnumerator Cruzado_HolyWar() => Order("crusader", (id, hp, foe) => id == "danza" && PlayerController.FaithLeft < 4f ? "sin fe" : "");
        [UnityTest, Timeout(300000)] public IEnumerator Real_HoldsTheLine() => Order("royal", (id, hp, foe) => id switch
        {
            "rompeguardias" => foe.Stunned ? "" : "no aturde", "terremoto" => PlayerController.WallLeft > 3f && PlayerController.OrderTaken <= 0.5f ? "" : "sin muralla", "verdugo" => PlayerController.BannerLeft > 7f && PlayerController.OrderDamage > 1.1f ? "" : "sin estandarte", _ => "",
        });

        [Test] public void Guest_LivesInTheHostsSeason()
        {
            GameManager.State = PlayerState.NewCharacter("knight"); GameManager.State.worldSeed = 4; for (int day = 1; day < 12; day++) for (int s = 0; s < 4; s++) { GameManager.State.day = day; Seasons.Follow(s); Assert.AreEqual(s, (int)Seasons.Current); Assert.AreEqual(Seasons.Current, RegionSky.SeasonOf(day)); }
            Seasons.Follow(-1); Assert.AreEqual(3, (int)Seasons.Current, "an older version says nothing"); Seasons.OnesOwn(); GameManager.State.day = 1; Assert.AreEqual(Season.Spring, Seasons.Current);
        }

        [UnityTest, Timeout(300000)] public IEnumerator Mercenario_Tricks()
        {
            yield return Start("merc"); Vector2 home = Hero.transform.position; var foe = Dummy(0, Vector2.right * 1.3f); string bad = ""; Assert.AreEqual(10, Spellbook.Tricks.Select(s => SkillArt.Motif(s.skill)).Distinct().Count(), "a picture each");
            foreach (var d in Spellbook.Tricks)
            {
                if (foe == null) foe = Dummy(0, Vector2.right * 1.3f); WorldTests.Teleport(Hero, home); WorldTests.Teleport(foe, home + Vector2.right * 1.3f); foe.health.Init(9999); Hero.RestoreStamina(); Hero.health.hp = 5; St.coins = 500; St.spell = d.key; Hero.Face(Vector2.right); yield return new WaitForFixedUpdate(); float st = Hero.Stamina;
                yield return Tap("Special"); yield return null; if (Magic.LastSpell != d.key) bad += d.key + " no sale; "; if (Hero.Stamina >= st) bad += d.key + " gratis; "; yield return new WaitForSeconds(0.45f); yield return WorldScreenshots.Shot("truco_" + d.key); yield return new WaitForSeconds(d.key == "m_barril" ? 2.2f : 1.4f);
                if (d.boon) { if (!PlayerAbilities.Boon(d.key)) bad += d.key + " no dura; "; if (d.key == "m_ron" && Hero.health.hp <= 5) bad += "ron no cura; "; }
                else if (d.key == "m_soborno") { if (St.coins != 500 - PlayerAbilities.BribeOf(St)) bad += "soborno no cobra; "; }
                else if (foe != null && foe.health.hp == 9999) bad += d.key + " no hiere; ";
            }
            Assert.AreEqual("", bad); if (foe == null) foe = Dummy(0, Vector2.right * 1.3f); foe.coins = 7; int gold = St.coins; Assert.IsTrue(PlayerAbilities.Boon("m_contrato")); foe.health.Damage(new DamageInfo { sure = true, amount = 99999, source = Team.Player, attacker = Hero.transform }); yield return new WaitForSeconds(0.3f); Assert.AreEqual(gold + 7, St.coins, "the contract pays");
        }

        [UnityTest, Timeout(300000)] public IEnumerator Sacerdotisa_HealsAndStrikes()
        {
            yield return Start("paladin"); Vector2 home = Hero.transform.position; var foe = Dummy(0, Vector2.right * 1.7f); string bad = "";
            Assert.AreEqual(10, Spellbook.Prayers.Select(s => SkillArt.Motif(s.skill)).Distinct().Count(), "a picture each"); Assert.IsFalse(Spellbook.Known(St, Spellbook.All[0]), "not the mage's");
            foreach (var d in Spellbook.Prayers)
            {
                WorldTests.Teleport(Hero, home); WorldTests.Teleport(foe, home + Vector2.right * 1.7f); foe.health.Init(9999); Hero.health.hp = 5; St.Mana = St.MaxMana; St.spell = d.key; Hero.Face(Vector2.right); yield return new WaitForFixedUpdate(); int mana = St.Mana;
                yield return Tap("Special"); yield return null; if (Magic.LastSpell != d.key) bad += d.key + " no sale; "; if (St.Mana >= mana) bad += d.key + " gratis; "; yield return new WaitForSeconds(0.45f); yield return WorldScreenshots.Shot("plegaria_" + d.key); yield return new WaitForSeconds(1.6f);
                if (d.boon) { if (!PlayerAbilities.Boon(d.key)) bad += d.key + " no dura; "; }
                else if (d.key != "luz" && foe.health.hp == 9999) bad += d.key + " no hiere; ";
                if ((d.key is "luz" or "nova_s" or "santuario" or "vida") && Hero.health.hp <= 5) bad += d.key + " no cura; ";
            }
            Assert.AreEqual("", bad); yield return WorldTests.Until(() => !Hero.Attacking, 2f, "free"); Assert.IsTrue(PlayerAbilities.Boon("milagro"));
            for (int i = 0; i < 6 && PlayerAbilities.Boon("milagro"); i++) { Hero.health.SetInvulnerable(false); Hero.health.Damage(new DamageInfo { amount = 9999, source = Team.Enemy, sure = true, direction = Vector2.left }); yield return new WaitForSeconds(0.3f); }
            yield return WorldScreenshots.Shot("plegaria_milagro_revive"); Assert.IsFalse(Hero.health.IsDead, "she rises"); Assert.GreaterOrEqual(Hero.health.hp, Hero.health.maxHP / 3); Assert.IsFalse(PlayerAbilities.Boon("milagro"), "only once");
        }

        /// <summary>The ten of a book: every one goes off, is paid for, and wounds or lasts as it says.</summary>
        IEnumerator Techniques(string cls, SpellDef[] book, string shot)
        {
            yield return Start(cls); Vector2 home = Hero.transform.position; var foe = Dummy(0, Vector2.right * 1.4f); string bad = ""; Assert.AreSame(book, Spellbook.BookOf(St)); Assert.IsTrue(St.Class.HasBook);
            Assert.AreEqual(10, book.Select(s => SkillArt.Motif(s.skill)).Distinct().Count(), "a picture each");
            foreach (var d in book)
            {
                yield return WorldTests.Until(() => !Hero.Attacking, 4f, d.key + ": free"); if (foe == null) foe = Dummy(0, Vector2.right * 1.4f); WorldTests.Teleport(Hero, home); WorldTests.Teleport(foe, home + Vector2.right * 1.4f); foe.health.Init(9999);
                Hero.RestoreStamina(); Hero.health.hp = 5; St.Mana = St.MaxMana; St.arrows = 20; St.spell = d.key; Hero.Face(Vector2.right); yield return new WaitForFixedUpdate(); float st = Hero.Stamina; int mana = St.Mana;
                yield return Tap("Special"); yield return null; if (Magic.LastSpell != d.key) { bad += d.key + " no sale; "; Debug.Log($"[Libro] {d.key}: ultimo {Magic.LastSpell}, vida {Hero.health.hp}, mana {St.Mana}, {Hero.ComboState}"); } if (d.key != "s_arco" && d.mana > 0 && Hero.Stamina >= st && St.Mana >= mana) bad += d.key + " gratis; ";
                yield return new WaitForSeconds(0.3f); yield return WorldScreenshots.Shot(shot + "_" + d.key); yield return new WaitForSeconds(1.7f);
                if (d.boon) { if (!PlayerAbilities.Boon(d.key)) bad += d.key + " no dura; "; }
                else if (d.key is "c_aire" or "w_beso") { if (Hero.health.hp <= 5) bad += d.key + " no cura; "; }
                else if (foe != null && foe.health.hp == 9999) bad += d.key + " no hiere; ";
            }
            Assert.AreEqual("", bad);
        }

        /// <summary>A guard stops the blow and pays it back.</summary>
        IEnumerator Answers(string key)
        {
            yield return WorldTests.Until(() => !Hero.Attacking, 3f, "free"); yield return new WaitForSeconds(0.5f); Hero.RestoreStamina(); St.Mana = St.MaxMana; foreach (var o in EnemyController.Active.ToArray()) if (Vector2.Distance(o.Body, Hero.Body) < 5f) WorldTests.Teleport(o, (Vector2)Hero.transform.position + Vector2.up * 9f); var foe = Dummy(0, Vector2.right * 1.2f); foe.health.Init(9999); Assert.IsTrue(PlayerAbilities.Boon(key), key); Hero.health.hp = 5; Hero.health.SetInvulnerable(false);
            Hero.health.Damage(new DamageInfo { amount = 2, source = Team.Enemy, sure = true, direction = Vector2.left, attacker = foe.transform }); yield return null; Assert.AreEqual(5, Hero.health.hp, "stopped"); Assert.Less(foe.health.hp, 9999, "answered");
        }

        [UnityTest, Timeout(600000)] public IEnumerator Book_Samurai()
        {
            yield return Techniques("samurai", Spellbook.Bushido, "samurai"); Assert.IsTrue(PlayerAbilities.Boon("s_ultimo")); Hero.health.hp = 1;
            for (int i = 0; i < 8 && PlayerAbilities.Boon("s_ultimo"); i++) { Hero.health.SetInvulnerable(false); Hero.health.Damage(new DamageInfo { amount = 9999, source = Team.Enemy, sure = true, direction = Vector2.left }); yield return new WaitForSeconds(0.3f); }
            Assert.IsFalse(Hero.health.IsDead, "he rises"); Assert.GreaterOrEqual(Hero.health.hp, Hero.health.maxHP / 3); Assert.IsFalse(PlayerAbilities.Boon("s_ultimo"), "only once");
        }
        [UnityTest, Timeout(600000)] public IEnumerator Book_Espadachina() { yield return Techniques("blade", Spellbook.Fencing, "espadachina"); yield return Answers("b_guardia"); }
        [UnityTest, Timeout(600000)] public IEnumerator Book_Caballero() { yield return Techniques("knight", Spellbook.Chivalry, "caballero"); }
        [UnityTest, Timeout(600000)] public IEnumerator Book_Maga() { yield return Techniques("maga", Spellbook.Witchcraft, "maga"); }

        [UnityTest] public IEnumerator Hachero_TalksAndRoars()
        {
            yield return Start("dark"); yield return WorldScreenshots.Shot("figura_dark"); Assert.AreEqual("skin_HeroBerserker", Skin); var foe = Dummy(0, Vector2.right * 1.2f); int roars = HeroVoice.Roars; Hero.health.hp = Mathf.CeilToInt(Hero.health.maxHP * 0.25f);
            for (int i = 0; i < 6 && HeroVoice.Roars == roars; i++) { Hero.health.Damage(new DamageInfo { amount = 1, source = Team.Enemy, sure = true, direction = Vector2.left, attacker = foe.transform }); yield return new WaitForSeconds(0.3f); }
            Assert.AreEqual(roars + 1, HeroVoice.Roars); Assert.AreNotEqual("", HeroVoice.LastLine); yield return WorldScreenshots.Shot("hachero_ruge");
        }
    }
}
