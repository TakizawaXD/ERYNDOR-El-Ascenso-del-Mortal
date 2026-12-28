using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The errands of Hell. They live in the journal with every other quest (Quests.All); the people of Hell give them (HellPerson).</summary>
    public static class HellQuests
    {
        public class Job
        {
            public string id, who, title, what, ask, done, bring, reward; public int goal = 1; public Func<PlayerState, int> count; public Func<PlayerState, bool> needs; public Action<PlayerState> pay; public Func<Vector2?> where;
            public string On => "hell_q_" + id; public string Handed => "hell_qd_" + id;
            public bool Paid(PlayerState s) => s.Has("quest_inf_" + id);
            /// <summary>How far it goes; what must be delivered only counts once handed over.</summary>
            public int Count(PlayerState s) => bring != null ? (s.Has(Handed) ? goal : s.InBag(bring)) : count(s);
            public int Progress(PlayerState s) => bring != null ? (s.Has(Handed) ? goal : 0) : s.Has(On) ? count(s) : 0;
        }
        static int F(PlayerState s, string f) => s.Has(f) ? 1 : 0;
        static int Giants(PlayerState s) => F(s, "boss_H_K") + F(s, "boss_H_E") + F(s, "boss_H_M");
        static Vector2? NextGiant() { foreach (char r in "EKM") if (!HellDimension.Calm(r)) return HellDimension.Lair(r); return null; }
        static Vector2? Person(string id) { foreach (var p in HellPerson.All) if (p && p.id == id && !p.cheap) return p.transform.position; return null; }

        public static readonly List<Job> Jobs = new List<Job>
        {
            new Job { id = "mapa", who = "virgilia", title = "CARTÓGRAFA DEL ABISMO", what = "PISA LAS 13 REGIONES DEL INFIERNO.", goal = 13, count = s => "ABCDIJHEFKNMG".Count(c => s.Has("hell_reg_" + c)), ask = "Nadie ha dibujado un mapa entero de esto: los que bajan no suelen fijarse. Recorre las trece regiones y yo lo dibujaré.",
                reward = "3 LINGOTES INFERNALES Y 10 ALMAS", pay = s => { s.Give("lingote_infernal", 3); s.Give("alma_perdida", 10); } },
            new Job { id = "sellos", who = "virgilia", title = "LOS TRES SELLOS", what = "DERROTA AL TITÁN DE MAGMA, A IGNARATH Y AL GENERAL CAÍDO.", goal = 3, count = Giants, needs = s => s.Has("hell_q_mapa"), where = NextGiant, ask = "En el Campo de la Última Guerra hay una escalera que no baja a ningún infierno conocido. La cierran tres sellos y los tres respiran: un titán, un dragón y un general.",
                reward = "+1 CORAZÓN Y 2 PUNTOS DE HABILIDAD", pay = s => { s.altarHearts++; s.altarPoints += 2; s.RecalcHP(false); } },
            new Job { id = "general", who = "soldado", title = "LA ORDEN DE RETIRADA", what = "DERROTA AL GENERAL CAÍDO EN EL CAMPO DE LA ÚLTIMA GUERRA.", count = s => F(s, "boss_H_M"), where = () => HellDimension.Lair('M'), ask = "Mientras el general esté en pie, el cuerno sigue sonando. Túmbalo tú, que a ti no te puede dar órdenes.", reward = "400 MONEDAS Y 5 ALMAS", pay = s => { s.coins += 400; s.Give("alma_perdida", 5); } },
            new Job { id = "flores", who = "jardinera", title = "LO QUE CRECE EN LA CENIZA", what = "LLEVA 6 FLORES DE CENIZA A PROSERPINA, EN EL BOSQUE CALCINADO.", bring = "flor_ceniza", goal = 6, where = () => Person("jardinera"), ask = "Tráeme seis flores de ceniza. Las plantaré juntas: solas se mueren de vergüenza.", done = "Mira, ya se saludan. Bebe esto cuando el calor te gane: lo hago yo.", reward = "3 POCIONES DE ASCUA Y EXPERIENCIA", pay = s => { s.Give("pocion_ascua", 3); s.AddXpSafe(300 + s.level * 20); } },
            new Job { id = "jaulas", who = "sepulturero", title = "JAULAS SIN DUEÑO", what = "ABRE 8 JAULAS DE ALMAS.", goal = 8, count = HellCage.Open, ask = "Hay doce jaulas repartidas por ahí. Ocho me bastan para dormir tranquilo. No duermo, pero ya me entiendes.", reward = "500 MONEDAS Y 2 CRISTALES DEMONÍACOS", pay = s => { s.coins += 500; s.Give("cristal_demonio", 2); } },
            new Job { id = "nino", who = "nino", title = "HASTA EL ÚLTIMO NÚMERO", what = "LLEVA 5 ALMAS PERDIDAS AL NIÑO DE DITE.", bring = "alma_perdida", goal = 5, where = () => Person("nino"), ask = "Los otros niños también se perdieron. Si traes a cinco, podemos esperar todos juntos y contar por turnos.", done = "¡Ahora sí llegamos al final! Toma mi campanilla. Suena aunque no la muevas.", reward = "+1 CORAZÓN", pay = s => { s.altarHearts++; s.RecalcHP(false); } },
            new Job { id = "guardia", who = "capitan", title = "LA ÚLTIMA GUARDIA", what = "RECHAZA UNA INVASIÓN DEMONÍACA (HABLA CON LA CAPITANA PARA LLAMARLA).", count = s => F(s, "hell_ev_Invasion"), where = () => Person("capitan"), ask = "Llevo tres siglos aguantando esta posición. Ayúdame una vez. Solo una, y podré decir que no estuve sola.", reward = "4 HIERROS DEL ABISMO Y 300 MONEDAS", pay = s => { s.Give("hierro_abismo", 4); s.coins += 300; } },
            new Job { id = "forja", who = "herrero", title = "METAL QUE NO OLVIDA", what = "FORJA UN ARMA INFERNAL CON FERRÁN.", count = s => F(s, "hell_forged"), where = () => Person("herrero"), ask = "Hace siglos que no hago nada digno. Trae hierro del abismo y azufre, funde lingotes y elige pieza. Quiero oír ese golpe otra vez.", reward = "UN PUNTO DE HABILIDAD", pay = s => s.altarPoints++ },
        };
        public static IEnumerable<Job> Of(string who) => Jobs.Where(j => j.who == who);
        public static void Accept(Job j) { GameManager.State.Set(j.On); Sfx.Play("page"); Quests.Refresh(); GameManager.AutoSave(); }
        public static bool Deliver(Job j) { var s = GameManager.State; if (j.bring == null || s.Has(j.Handed) || !s.Consume(j.bring, j.goal, false)) return false; s.Set(j.Handed); Quests.Refresh(); GameManager.AutoSave(); return true; }
        public static IEnumerable<Quests.Quest> Build()
        {
            int i = 0; foreach (var j in Jobs) { var q = j; i++; yield return new Quests.Quest { id = "inf_" + q.id, title = q.title, chain = $"ENCARGOS DEL INFIERNO {i}/{Jobs.Count}", description = q.what, lore = q.ask, epilogue = q.done, goal = q.goal, progress = q.Progress, rewardText = q.reward, reward = q.pay, visible = s => s.Has(q.On), where = s => HellDimension.PlayerInside ? q.where?.Invoke() : null }; }
        }
    }
}
