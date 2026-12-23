using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>Düzenlenen yer: kıraathane, kahvehane, kumarhane ya da ev. Düzenleme ekranı yalnız bunu tanır.</summary>
    internal abstract class DecorSite
    {
        internal abstract string Title { get; }
        internal abstract Transform Root { get; }
        internal abstract DecorPlan Plan { get; }
        internal abstract DecorData Data { get; }
        internal abstract List<DecorBody> Bodies { get; }
        internal virtual float Storey => OwnShop.Upper;
        internal virtual int Levels => 1;
        internal virtual string LevelName(int level) => level == 0 ? "Zemin kat" : "Üst kat";
        /// <summary>Kuş bakışında tavanın kesildiği yükseklik (katın zemininden).</summary>
        internal virtual float Cut => 2.35f;
        /// <summary>Katın odaları: kuş bakışında yalnız bunların içi görünür.</summary>
        internal abstract IReadOnlyList<Rect> Rooms(int level);
        internal virtual DecorFace[] Faces => System.Array.Empty<DecorFace>();
        internal virtual DecorGroup[] Groups => new[] { DecorGroup.Table, DecorGroup.Rug, DecorGroup.Picture, DecorGroup.Ornament, DecorGroup.Plant, DecorGroup.Light, DecorGroup.Seat };
        internal virtual bool Music => false;

        internal abstract bool CanBuy(int id, out string reason);
        internal abstract bool Buy(DecorItem item, out string reason);
        internal abstract bool Sell(DecorItem item, out string reason);
        internal virtual bool Busy(DecorItem item) => false;
        /// <summary>Yüzeyin satılmayan ilk hâlinin adı; boşsa kataloğun ilk biçimi geçerlidir.</summary>
        internal virtual string First(DecorFace face) => null;
        /// <summary>Biçimin denenmesine engel olan neden.</summary>
        internal virtual string Bars(DecorFace face, int style) => null;
        internal virtual bool BuyFace(DecorFace face, int style, out string reason) { reason = null; return false; }

        internal abstract DecorBody Add(DecorItem item);
        internal abstract void Remove(DecorBody body);
        internal DecorBody Renew(DecorBody body)
        {
            var item = body.Item;
            Remove(body);
            return Add(item);
        }
        internal virtual void Build(DecorFace face) { }
        internal virtual void Recolor(DecorFace face) { }
        internal virtual void Play(int music) { }
        /// <summary>Düzenleme bitti: yollar ve bağlar yenilenir.</summary>
        internal abstract void Finish();

        internal Vector3 At(DecorItem i) => new(i.x, i.level * Storey + i.y, i.z);
        internal bool Owns(DecorFace face, int style) => (Data.owned[(int)face] >> style & 1) != 0;
    }

    internal sealed class ShopSite : DecorSite
    {
        readonly OwnShop shop;
        readonly System.Action finish;
        internal ShopSite(OwnShop shop, System.Action finish) { this.shop = shop; this.finish = finish; }
        Venue V => shop.V;
        internal override string Title => V.Name;
        internal override Transform Root => shop.transform;
        internal override DecorPlan Plan => shop.Plan;
        internal override DecorData Data => shop.D.decor;
        internal override List<DecorBody> Bodies => shop.Bodies;
        internal override int Levels => shop.Upstairs ? 2 : 1;
        internal override bool Music => true;
        internal override DecorFace[] Faces { get; } = { DecorFace.Floor, DecorFace.Wall, DecorFace.Ceiling, DecorFace.Lamp, DecorFace.Curtain, DecorFace.Sign, DecorFace.Front, DecorFace.Uniform };
        internal override IReadOnlyList<Rect> Rooms(int level)
        {
            var main = Rect.MinMaxRect(shop.S, OwnShop.Back, shop.R, OwnShop.Inner);
            return level == 0 && shop.Side ? new[] { main, Rect.MinMaxRect(shop.L, DecorPlan.HallEnd, shop.S + .01f, OwnShop.Inner) } : new[] { main };
        }
        internal override bool CanBuy(int id, out string reason) => V.CanBuyDecor(id, out reason);
        internal override bool Buy(DecorItem item, out string reason) => V.BuyDecor(item, out reason);
        internal override bool Sell(DecorItem item, out string reason) => V.SellDecor(item, out reason);
        internal override bool Busy(DecorItem item) => V.Busy(item);
        internal override bool BuyFace(DecorFace face, int style, out string reason) => V.BuyFace(face, style, out reason);
        internal override DecorBody Add(DecorItem item) => shop.Add(item);
        internal override void Remove(DecorBody body) => shop.Remove(body);
        internal override void Build(DecorFace face) => shop.Build(face);
        internal override void Recolor(DecorFace face) => shop.Recolor(face);
        internal override void Play(int music) => ShopRadio.Preview(shop, music);
        internal override void Finish() => finish();
    }
}
