using UnityEngine;

namespace WoodsGame
{
    /// <summary>One wild plant you can pick with E (see WildPlants).</summary>
    public class WildPlant : Interactable
    {
        public string gives; public int n = 1; public Vector2Int cell;

        public override void Interact(PlayerController p)
        {
            string id = gives == "semilla" ? "semilla_" + Homestead.Crops[Random.Range(0, Homestead.Crops.Length)].id : gives == "frasco_agua" ? "hierba" : gives;
            WildPlants.Pick(this); if (name.StartsWith("Plant_")) Album.Note("planta", name.Substring(6));
            Illness.Picked();
            Fx.Spawn(FxKind.Sparkle, (Vector2)transform.position + Vector2.up * 0.5f);
            Pickup.GrantOrDrop(id, n, transform.position);
            if (gives != "semilla" && Random.value < 0.25f) Pickup.GrantOrDrop("semilla_" + Homestead.Crops[Random.Range(0, Homestead.Crops.Length)].id, 1, transform.position);
            Destroy(gameObject);
        }
    }
}
