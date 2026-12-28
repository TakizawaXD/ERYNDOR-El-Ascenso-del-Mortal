using System.Linq;
using UnityEditor;
using UnityEngine;

namespace WoodsGame.EditorTools
{
    /// <summary>Sprites of the Hell dimension and of the building mode, stored in GameAssets (2026-11-28).
    /// GameBuilder assigns them on every build; this also fills them in right after a recompile when they are still empty,
    /// so Hell and building work without a full "Build Game".
    /// Hell art: Tools/ArtGen2/hell.py (ground, lava, spires) + catacomb and effect sprites. Building: camp props.</summary>
    [InitializeOnLoad]
    public static class HellAssets
    {
        const string WA = "Assets/Art/World/";

        static HellAssets()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                EnsureHeroPalette();                              // hero customisation material, whatever else is assigned
                var a = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Game/Resources/GameAssets.asset");
                if (a == null || (a.hellGround != null && a.hellLava != null && a.hellLava.Length > 0 && a.buildCampfire != null && a.buildCampfire.Length > 0
                                  && a.hellBossPrefab != null && a.hellGroundChunks != null && a.hellGroundChunks.Length > 0 && a.hellVolcano != null && a.hellVolcano.Length > 0 && a.hellStairs != null && a.hellChest != null && a.hellChest.Length > 0)) return;
                Assign(a);
                EnsureHeroPalette();
                EditorUtility.SetDirty(a);
                AssetDatabase.SaveAssets();
                Debug.Log("[HellAssets] Hell and building sprites assigned to GameAssets");
            };
        }

        static Sprite[] Sheet(string path) => WoodsArt.EditorTools.ArtAssetBuilder.SlicedSprites(path) ?? new Sprite[0];
        static Sprite One(string path) => Sheet(path).FirstOrDefault();

        /// <summary>Resources/HeroPalette.mat: the shared material of hero customisation (keeps its shader in the build).</summary>
        public static void EnsureHeroPalette()
        {
            const string path = "Assets/Game/Resources/HeroPalette.mat";
            var sh = Shader.Find("WoodsGame/HeroPalette");
            if (sh == null) { Debug.LogWarning("[HellAssets] shader WoodsGame/HeroPalette not found yet"); return; }
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); Debug.Log("[HellAssets] created " + path); }
            else if (m.shader != sh) { m.shader = sh; EditorUtility.SetDirty(m); }
            const string uiPath = "Assets/Game/Resources/HeroPaletteUI.mat";               // the preview of the customisation panel
            var ush = Shader.Find("WoodsGame/HeroPaletteUI");
            if (ush == null) { Debug.LogWarning("[HellAssets] shader WoodsGame/HeroPaletteUI not found yet"); return; }
            var um = AssetDatabase.LoadAssetAtPath<Material>(uiPath);
            if (um == null) { um = new Material(ush); AssetDatabase.CreateAsset(um, uiPath); Debug.Log("[HellAssets] created " + uiPath); }
            else if (um.shader != ush) { um.shader = ush; EditorUtility.SetDirty(um); }
        }

        public static void Assign(GameAssets a)
        {
            EnsureHeroPalette();
            a.hellGround = One(WA + "Hell/hell_ground_seamless.png");
            a.hellLava = Sheet(WA + "Hell/hell_lava_seamless_anim_32x32.png");
            a.hellSpire = One(WA + "Hell/hell_spire.png");
            a.hellBones = One(WA + "Hell/hell_bones.png");
            a.hellCrack = One(WA + "Hell/hell_crack_glow.png");
            a.hellFire = Sheet(WA + "Catacombs/fire_anim_16x48.png");
            a.hellNozzle = One(WA + "Catacombs/firejet_nozzle.png");
            a.hellBrazier = One(WA + "Catacombs/brazier.png");
            a.hellThrone = One(WA + "Catacombs/throne.png");
            a.hellPillars = new[] { "pillar_a", "pillar_b", "pillar_c", "pillar_d" }.Select(n => One(WA + "Catacombs/" + n + ".png")).Where(s => s != null).ToArray();
            a.hellRune = Sheet(WA + "Catacombs/runecircle_anim_64x40.png");
            a.hellPortal = Sheet(WA + "Effects/rune_circle_anim_96x56.png");
            a.hellGroundChunks = AssetDatabase.FindAssets("hell_ground_ t:Sprite", new[] { WA + "Hell/Ground" })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p)
                .Select(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().FirstOrDefault()).Where(s => s != null).ToArray();
            a.hellDeadTree = One(WA + "Nature/tree_dead.png");
            a.hellRuin = One(WA + "Structures/ruin_wall.png");
            a.hellSkullPost = One(WA + "Catacombs/post_skull.png");
            a.hellRock = One(WA + "Nature/rock_big.png");
            a.hellVolcano = Sheet(WA + "Structures/volcano_big_anim_160x128.png");
            a.hellStairs = One(WA + "Catacombs/stairs_arch.png");
            a.hellWaystone = One(WA + "Catacombs/pedestal.png");
            a.hellChest = Sheet(WA + "Props/chest_anim_16x16.png");
            a.summonerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Summoner.prefab");
            a.hellBossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/HellDevil.prefab")
                             ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/DemonLord.prefab");

            a.buildCampfire = Sheet(WA + "Props/campfire_anim_20x20.png");
            a.buildTorch = Sheet(WA + "Props/torch_anim_16x34.png");
            var fence = Sheet(WA + "Nature/fence_16x16.png");
            a.buildFence = fence.Length > 1 ? new[] { fence[1] } : fence;
            a.buildWall = new[] { One(WA + "Structures/ruin_wall.png") };
            a.buildBedroll = new[] { One(WA + "Props/camp_bedroll.png") };
            a.buildStash = new[] { One(WA + "Props/camp_stash.png") };
            a.buildWorkbench = new[] { One(WA + "Props/camp_workbench.png") };
            a.buildTent = new[] { One(WA + "Props/camp_tent.png") };
            if (a.hellLava.Length == 0) Debug.LogWarning("[HellAssets] Hell art missing: run python Tools/ArtGen2/hell.py and let Unity import it");
        }
    }
}
