using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>Kumarhanenin düzenlenen yüzü: salon, VIP kanadı ve asma kat.</summary>
    internal sealed class PalaceSite : DecorSite
    {
        readonly Palace palace;
        readonly System.Action finish;
        internal PalaceSite(Palace palace, System.Action finish) { this.palace = palace; this.finish = finish; }
        Venue V => palace.V;
        internal override string Title => V.Name;
        internal override Transform Root => palace.transform;
        internal override DecorPlan Plan => palace.Plan;
        internal override DecorData Data => palace.D.decor;
        internal override List<DecorBody> Bodies => palace.Bodies;
        internal override float Storey => Palace.Up;
        internal override IReadOnlyList<int> Levels => palace.Gallery ? new[] { 0, 1 } : new[] { 0 };
        internal override string LevelName(int level) => level == 0 ? palace.Vip ? "Salon, VIP" : "Salon" : "Asma kat";
        internal override float Cut => 3.2f;
        internal override bool Offers(int id) => DecorShop.For(id, palace.D.kind);
        internal override DecorGroup[] Groups { get; } = { DecorGroup.Gamble, DecorGroup.Machine, DecorGroup.Seat, DecorGroup.Rug, DecorGroup.Picture, DecorGroup.Ornament, DecorGroup.Plant, DecorGroup.Light };
        internal override bool Music => true;
        internal override DecorFace[] Faces { get; } = { DecorFace.Floor, DecorFace.Wall, DecorFace.Ceiling, DecorFace.Lamp, DecorFace.Curtain, DecorFace.Sign, DecorFace.Front, DecorFace.Uniform };
        internal override IReadOnlyList<Rect> Rooms(int level)
        {
            var hall = Rect.MinMaxRect(-Palace.Side, Palace.Back, Palace.Side, Palace.Inner);
            if (level == 1)
                return new[]
                {
                    Rect.MinMaxRect(-Palace.Side, Palace.Back, -Palace.Edge + .3f, Palace.Inner), Rect.MinMaxRect(Palace.Edge - .3f, Palace.Back, Palace.Side, Palace.Inner),
                    Rect.MinMaxRect(-Palace.Edge, Palace.Bridge, Palace.Edge, Palace.Inner)
                };
            return palace.Vip ? new[] { hall, Rect.MinMaxRect(DecorPlan.VipLeft, DecorPlan.VipBack, -Palace.Side + .01f, DecorPlan.VipFront) } : new[] { hall };
        }
        internal override bool CanBuy(int id, out string reason) => V.CanBuyDecor(id, out reason);
        internal override bool Buy(DecorItem item, out string reason) => V.BuyDecor(item, out reason);
        internal override bool Sell(DecorItem item, out string reason) => V.SellDecor(item, out reason);
        internal override bool BuyFace(DecorFace face, int style, out string reason) => V.BuyFace(face, style, out reason);
        internal override DecorBody Add(DecorItem item) => palace.Add(item);
        internal override void Remove(DecorBody body) => palace.Remove(body);
        internal override void Build(DecorFace face) => palace.Build(face);
        internal override void Recolor(DecorFace face) => palace.Recolor(face);
        internal override void Play(int music) => PalaceRadio.Preview(palace, music);
        internal override void Finish() => finish();
    }

    // Kumarhanenin müziği: tavandaki hoparlörlerden bütün salona yayılır.
    internal sealed class PalaceRadio : MonoBehaviour
    {
        Palace palace;
        AudioSource source;
        int playing;
        float preview;

        internal static PalaceRadio Of(Palace p)
        {
            var r = p.GetComponent<PalaceRadio>();
            if (r) return r;
            r = p.gameObject.AddComponent<PalaceRadio>();
            r.palace = p;
            r.source = KiraathanePeople.Source(Shapes.Root(p.transform, "Hoparlör", Palace.Heart + Vector3.up * 5).gameObject, 34);
            r.source.minDistance = 11;
            r.source.loop = true;
            r.source.volume = 0;
            return r;
        }

        internal static void Preview(Palace p, int music)
        {
            p.D.decor.music = music;
            Of(p).preview = Time.unscaledTime + 25;
        }

        internal bool Playing => source && source.isPlaying && source.volume > .02f;

        void Update()
        {
            var v = palace.V;
            int want = v.D.decor.music;
            var app = Bootstrap.Current;
            bool show = palace.Show && palace.Show.Playing; // sahnedeyken hoparlör susar
            bool quiet = CareerMode.AtTable || HouseHud.Frozen || show || !v.D.open && Time.unscaledTime > preview && !DecorEditor.Current;
            if (want != playing && source.volume < .02f)
            {
                source.Stop();
                source.clip = ShopRadio.Clip(want);
                playing = want;
            }
            float level = want != playing || want == 0 || quiet || !app ? 0 : .34f * app.settings.musicVolume;
            source.volume = Mathf.MoveTowards(source.volume, level, Time.unscaledDeltaTime * (want != playing ? 1.6f : .4f));
            if (level > 0 && source.clip && !source.isPlaying) source.Play();
            else if (level <= 0 && source.volume <= 0 && source.isPlaying) source.Pause();
        }
    }
}
