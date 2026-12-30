using UnityEngine;

namespace WoodsGame
{
    /// <summary>The animator of a boss (Resources/Jefes/&lt;id&gt;). The prefabs only carry their first picture: the sheets load when the hero
    /// comes near (JefeLook), so 27 giants do not sit in memory all the time.</summary>
    public class JefeRef : ScriptableObject { public RuntimeAnimatorController body; /** what its sheets weigh in memory, in MB (Ligeros) */ public float mb; }
}
