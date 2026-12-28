using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>A named place of the overworld (dungeon entrance, cemetery, shrine, ruins, village, tower...). It is
    /// revealed on the map (M) the first time you get close; dungeons show their name and location only once found.</summary>
    public class WorldPOI : MonoBehaviour
    {
        public static readonly List<WorldPOI> All = new List<WorldPOI>();
        public string poiName = "LUGAR";
        public string kind = "ruin";              // city village tower dungeon cemetery shrine ruin secret tree volcano
        public float revealRadius = 7f;

        // built once per place and kind (2026-12-26): it used to be written anew every frame, for every place of the world
        string _id, _idKind; Vector3 _idAt;
        public string Id { get { var at = transform.position; if (_id == null || at != _idAt || _idKind != kind) { _idAt = at; _idKind = kind; _id = "poi_" + MapDB.Key(kind, at, gameObject.scene.name); } return _id; } }
        public bool Discovered => GameManager.State.Has(Id);

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Update()
        {
            if (!FramePacing.Every(15)) return;
            var p = PlayerController.Current;
            if (p == null || Vector2.Distance(p.transform.position, transform.position) > revealRadius || Discovered) return;
            GameManager.State.Set(Id);
            if (kind == "dungeon" || kind == "secret" || kind == "tree" || kind == "cemetery")
                UIRoot.TitleCard(poiName, kind == "dungeon" ? "MAZMORRA DESCUBIERTA" : kind == "secret" ? "LUGAR SECRETO" : "LUGAR DESCUBIERTO");
            else UIRoot.Toast("Descubierto: " + UIRoot.Pretty(poiName), 2.2f);
        }
    }
}
