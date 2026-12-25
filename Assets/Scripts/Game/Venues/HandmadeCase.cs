using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>Mekâna konan el emeği vitrini: içindeki paketler gerçek stoktur, bakınca çantadan mal konur.</summary>
    internal sealed class HandmadeCase : MonoBehaviour
    {
        static readonly List<HandmadeCase> all = new();
        Venue v;
        DecorBody body;
        Transform goods;
        long shown = -1;
        float checkAt;

        internal static void Begin(DecorBody body, Venue v)
        {
            if (body.Item.id != DecorShop.Showcase || v.Ghost) return;
            var me = body.gameObject.AddComponent<HandmadeCase>();
            (me.v, me.body) = (v, body);
            me.goods = Shapes.Root(body.transform, "Mal");
            var hit = body.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new Vector3(0, .8f, .05f);
            hit.size = new Vector3(1.3f, 1.5f, .8f);
            var act = body.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => $"El emeği vitrini  ·  {v.CaseCount} / {Venue.CaseRoom} paket";
            act.Blocked = () => DecorEditor.Current ? "" : null;
            act.Use = () => Bootstrap.Current.UI.CasePage(v);
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>Vitrinden bir paket gitti: üstünden parası yükselir.</summary>
        internal static void Sold(Venue v)
        {
            foreach (var c in all)
                if (c.v == v) { c.checkAt = 0; return; }
        }

        void Update()
        {
            if (Time.time < checkAt || CareerMode.State == null) return;
            checkAt = Time.time + .8f;
            long key = 5;
            foreach (var p in v.Case) key = key * 31 + p.recipe * 7 + (p.count + 1) / 2;
            if (key == shown) return;
            shown = key;
            PackArt.Fill(goods, body.Cells, v.Case, 2, gameObject.layer);
        }
    }
}
