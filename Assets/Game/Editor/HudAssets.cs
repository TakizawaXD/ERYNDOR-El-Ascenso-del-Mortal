using System.Linq;
using UnityEditor;
using UnityEngine;

namespace WoodsGame.EditorTools
{
    /// <summary>Sprites of the HUD that live in GameAssets: the ornate minimap frame, the green / blue bar fills and the
    /// quest bubbles shown over the townsfolk.
    /// GameBuilder assigns them on every build; this also fills them in right after a recompile when they are still
    /// empty, so the new HUD looks right without a full "Build Game".</summary>
    [InitializeOnLoad]
    public static class HudAssets
    {
        const string UI = "Assets/Art/UI/";

        static HudAssets()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                var a = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Game/Resources/GameAssets.asset");
                if (a == null || (a.hudMapFrame != null && a.barFillStamina != null && a.barFillXp != null && a.promptQuest != null)) return;
                Assign(a);
                EditorUtility.SetDirty(a);
                AssetDatabase.SaveAssets();
                Debug.Log("[HudAssets] HUD sprites assigned to GameAssets");
            };
        }

        public static void Assign(GameAssets a)
        {
            a.hudMapFrame = AssetDatabase.LoadAllAssetsAtPath(UI + "Map/ui_map_frame_9s12.png").OfType<Sprite>().FirstOrDefault();
            var fills = AssetDatabase.LoadAllAssetsAtPath(UI + "ui_bar_fills_8x6.png").OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
            if (fills.Length >= 3) { a.barFillStamina = fills[1]; a.barFillXp = fills[2]; }
            var prompts = AssetDatabase.LoadAllAssetsAtPath(UI + "ui_prompts_16x16.png").OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
            if (prompts.Length >= 4) { a.promptQuest = prompts[2]; a.promptReady = prompts[3]; }
        }
    }
}
