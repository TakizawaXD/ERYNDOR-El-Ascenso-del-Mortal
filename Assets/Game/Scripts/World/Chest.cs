using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    public class Chest : Interactable
    {
        protected override bool Cullable => true;
        public Sprite[] frames;          // closed ... open
        public int coins = 5;
        public int potions;
        public int arrows;
        [Tooltip("regional key inside (key_torre, key_ruinas...): opening the chest gives it")]
        public string keyId;
        public string keyName;
        [Tooltip("the treasure of a dungeon master: random loot, see Treasure()")]
        public bool treasure;
        [Tooltip("a treasure opened once per save (the summit of a mountain)")]
        public string onceKey;
        [Tooltip("the title card of a summit treasure")]
        public string summitName;
        bool _open;
        SpriteRenderer _sr;

        public bool IsOpen => _open;
        public override bool CanInteract => !_open;

        string Id => MapDB.Key("chest", transform.position, gameObject.scene.name);

        void Awake() { _sr = GetComponent<SpriteRenderer>(); }

        void Start()
        {
            // opened in this save already: show it open and empty
            if ((!treasure || !string.IsNullOrEmpty(onceKey)) && GameManager.State.Has(string.IsNullOrEmpty(onceKey) ? Id : onceKey)) { _open = true; if (frames != null && frames.Length > 0) _sr.sprite = frames[frames.Length - 1]; }
        }

        public override void Interact(PlayerController p)
        {
            if (_open) return;
            _open = true;
            GameManager.State.Set(string.IsNullOrEmpty(onceKey) ? Id : onceKey);
            GameManager.State.chestsOpened++;
            Farming.Daily(GameManager.State);                    // daily challenges (Farming)
            Quests.Refresh();
            Sfx.Play("chest");
            StartCoroutine(OpenRoutine());
        }

        IEnumerator OpenRoutine()
        {
            if (frames != null)
                for (int i = 0; i < frames.Length; i++) { _sr.sprite = frames[i]; yield return new WaitForSeconds(0.08f); }
            var a = GameAssets.I;
            if (treasure) { yield return Treasure(); yield break; }
            for (int i = 0; i < coins; i++) Pickup.Drop(a.coinPrefab, transform.position + Vector3.down * 0.4f);
            // no potions any more: chests hold medicine ingredients (and sometimes a finished remedy)
            for (int i = 0; i < potions; i++) Pickup.DropMat(i == 0 ? "venda" : "hierba", transform.position + Vector3.down * 0.4f, 2);
            if ((Mathf.RoundToInt(transform.position.x) + Mathf.RoundToInt(transform.position.y)) % 3 == 2) Pickup.DropMat("frasco", transform.position + Vector3.down * 0.4f, 2);
            if (arrows > 0) { var pk = Pickup.Drop(a.arrowsPickupPrefab, transform.position + Vector3.down * 0.4f); if (pk) pk.amount = arrows; }
            // half of the chests hold a weapon or armour (deterministic per chest so reloading does not reroll)
            int seed = Mathf.Abs(Mathf.RoundToInt(transform.position.x * 31 + transform.position.y * 17));
            if (seed % 2 == 0)
            {
                var old = Random.state; Random.InitState(seed);
                var item = ItemDB.Roll(ItemDB.RollRarity(GameManager.State.Threat, Rarity.Common), Rarity.Epic);
                Random.state = old;
                if (item != null) Pickup.DropItem(item, transform.position + Vector3.down * 0.5f);
            }
            // a golden seed (2026-12-07): one chest in six, the same ones in every game; a villager turns it into a flask
            if (seed % 6 == 3) Pickup.DropMat(CraftDB.Seed, transform.position + Vector3.down * 0.4f, 1);
            if (VoidDimension.Contains(transform.position)) { var down = transform.position + Vector3.down * 0.4f; Pickup.DropMat(seed % 3 == 0 ? "cristal_oscuridad" : seed % 3 == 1 ? "mineral_abismal" : "fragmento_realidad", down, 2); Pickup.DropMat(seed % 2 == 0 ? "farol_bolsillo" : "elixir_vacio", down, 1); if (seed % 5 == 0) Pickup.DropMat("nucleo_dimensional", down, 1); }
            if (HellDimension.Contains(transform.position)) { Pickup.DropMat("brasa", transform.position + Vector3.down * 0.4f, 2); Pickup.DropMat("pocion_ignifuga", transform.position + Vector3.down * 0.4f, 1); Pickup.DropMat(seed % 3 == 0 ? "cristal_demonio" : seed % 3 == 1 ? "hierro_abismo" : "alma_perdida", transform.position + Vector3.down * 0.4f, 1 + seed % 2); }
            Fx.Spawn(FxKind.Sparkle, transform.position + Vector3.up * 0.5f);
            if (!string.IsNullOrEmpty(keyId)) KeyItems.NameKey(keyId, keyName);
            if (!string.IsNullOrEmpty(keyId) && GameManager.State.Set(keyId))
                UIRoot.TitleCard("OBTIENES: " + keyName, "ABRE UN PASO CERRADO DEL MUNDO");
        }

        // ------------------------------------------------------------ the treasure of a dungeon (2026-11-30)
        static readonly string[] TreasureMats = { "hierro", "cuero", "tela", "hierba", "frasco", "cristal", "plata", "obsidiana", "colmillo", "madera", "nucleo", "flor_luna" };
        static readonly string[] TreasureGoods = { "medicina", "unguento", "guiso", "venda", "bomba", "aceite_fuego", "aceite_hielo", "aceite_sagrado", "flecha_fuego", "flecha_plata", "flecha_veneno", "pocion_ignifuga", "elixir", "kit_reparar", "tonico", "pocion_mana", "regreso" };

        /// <summary>Opened once, after its master falls: a pile of coins, one piece of equipment made for your class (rare or
        /// better, often epic), sometimes a second one, a handful of materials and remedies, all rolled at random.</summary>
        IEnumerator Treasure()
        {
            var s = GameManager.State;
            var a = GameAssets.I;
            Vector3 at = transform.position + Vector3.down * 0.5f;
            Fx.Spawn(FxKind.Sparkle, transform.position + Vector3.up * 0.5f);
            Sfx.Jingle("levelup");
            int gold = Random.Range(40, 90) + s.Threat * 8;
            for (int i = 0; i < Mathf.Min(gold / 5, 24); i++) Pickup.Drop(a.coinPrefab, at);
            s.coins += gold - Mathf.Min(gold / 5, 24);                       // the rest goes straight into the purse
            yield return new WaitForSeconds(0.25f);
            var first = ItemDB.RollFor(s, ItemDB.RollRarity(s.Threat + 4, Rarity.Rare), Rarity.Legendary);
            if (first != null) { Pickup.DropItem(first, at + Vector3.left * 0.4f); UIRoot.ItemToast(first); }
            if (Random.value < 0.45f)
            {
                var second = ItemDB.RollFor(s, ItemDB.RollRarity(s.Threat, Rarity.Common), Rarity.Epic);
                if (second != null && second != first) Pickup.DropItem(second, at + Vector3.right * 0.4f);
            }
            int kinds = Random.Range(2, 5);
            for (int i = 0; i < kinds; i++)
            {
                string id = TreasureMats[Random.Range(0, TreasureMats.Length)];
                if (CraftDB.Get(id) != null) Pickup.DropMat(id, at, Random.Range(2, 5));
            }
            int goods = Random.Range(1, 4);
            for (int i = 0; i < goods; i++)
            {
                string id = TreasureGoods[Random.Range(0, TreasureGoods.Length)];
                if (CraftDB.Get(id) != null) Pickup.DropMat(id, at, Random.Range(1, 3));
            }
            if (s.Class.UsesBow) { var pk = Pickup.Drop(a.arrowsPickupPrefab, at); if (pk) pk.amount = Random.Range(15, 31); }
            Pickup.DropMat(CraftDB.Seed, at, 1);                             // every dungeon master guards a golden seed (2026-12-07)
            if (!string.IsNullOrEmpty(summitName))
            {
                // the summit pays for the climb: a second seed and a lasting blessing on top of the treasure
                Pickup.DropMat(CraftDB.Seed, at, 1);
                s.summits++;
                s.RecalcHP(true);
                UIRoot.TitleCard("¡CUMBRE DE " + summitName + "!", $"+{gold} MONEDAS, BOTÍN, DOS SEMILLAS DORADAS Y +5 VIDA MÁXIMA");
            }
            else UIRoot.TitleCard("¡TESORO DE LA MAZMORRA!", $"+{gold} MONEDAS, BOTÍN Y UNA SEMILLA DORADA");
            SaveSystem.Save(s);
        }

        /// <summary>Puts the treasure chest of a dungeon where its master fell (on free floor next to it).</summary>
        public static Chest SpawnTreasure(Vector2 near)
        {
            var a = GameAssets.I;
            if (a == null || a.hellChest == null || a.hellChest.Length == 0) return null;
            var wi = WorldInfo.Current;
            Vector2 at = near;
            foreach (var o in new[] { Vector2.zero, Vector2.down, Vector2.up, Vector2.left, Vector2.right, new Vector2(1, -1), new Vector2(-1, -1) })
                if (wi == null || wi.Walkable(near + o * 1.2f)) { at = near + o * 1.2f; break; }
            var go = new GameObject("DungeonTreasure");
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = a.hellChest[0]; sr.sortingOrder = Mathf.RoundToInt(-at.y * 10);
            go.transform.localScale = new Vector3(1.4f, 1.4f, 1);
            var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(0.85f, 0.55f); bc.offset = new Vector2(0, 0.3f);
            var ch = go.AddComponent<Chest>();
            ch.frames = a.hellChest; ch.treasure = true; ch.promptHeight = 1.4f;
            LightGlow.Attach(go.transform, new Vector2(0, 0.4f), 2.2f, new Color(1f, 0.85f, 0.4f), 0.8f, true);
            Fx.Spawn(FxKind.Summon, at, -1, 6f);
            Fx.Spawn(FxKind.Sparkle, at + Vector2.up * 0.5f);
            Sfx.Play("chest");
            return ch;
        }
    }
}
