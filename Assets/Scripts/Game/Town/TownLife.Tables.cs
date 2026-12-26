using System.Linq;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Arkadaşlarla aynı masada oyun: masayı açan duyurur, ötekiler onun bilgisayarına bağlanır. Herkes kendi bahsini koyar.
    internal sealed partial class TownLife
    {
        internal TownTable[] Tables { get; private set; } = new TownTable[0];
        TownTable mineTable;

        internal TownTable TableOf(int m) => Tables.FirstOrDefault(t => t.owner == m);

        /// <summary>Bu noktada arkadaşın kurduğu, henüz başlamamış masa.</summary>
        internal TownTable At(CareerPlace place, Vector3 at)
        {
            int flat = FlatNow;
            return Tables.FirstOrDefault(t => t.owner != Me && t.open && !t.started && t.place == (int)place && t.flat == flat && (t.at - at).sqrMagnitude < .25f);
        }

        /// <summary>Masa bizim kurduğumuz mu, duyurulmak üzere mi?</summary>
        internal bool Hosting => mineTable != null;

        /// <summary>Masanın bulunduğu semtte (evdeyse o evde) miyiz?</summary>
        internal bool AtTable(TownTable t) => t.place == S.Data.place && t.flat == FlatNow;

        /// <summary>Masanın olduğu yere gider.</summary>
        internal void GoTo(TownTable t)
        {
            if (t.flat == Me || World && t.flat >= 0) Runner.GoHome();
            else if (t.flat >= 0) Visit(t.flat);
            else if (t.place != S.Data.place) Runner.Travel((CareerPlace)t.place);
        }

        /// <summary>Aynı ağdaki masanın adresi; masayı kurucu açtıysa bağlandığımız adrestir.</summary>
        internal string AddressFor(TownTable t) => !string.IsNullOrEmpty(t.address) ? t.address : address;

        void TablesChanged(TownTable[] now)
        {
            var before = Tables;
            Tables = now;
            foreach (var t in now)
                if (t.owner != Me && !t.started && before.All(o => o.owner != t.owner || o.game != t.game || o.started))
                {
                    ScreenSound.Play("bildirim", .6f);
                    Ui?.Toast($"{NameOf(t.owner)} {RoomRules.GameNames[t.game]} masası kurdu, {(RoomRules.IsCasinoGame(t.game) ? "seni bekliyor" : "bahis " + Interface.Cash(t.stake))}. Y ile katıl.");
                }
            Ui?.TownChanged();
        }

        // Arkadaşın kendi mekânında kurduğu masa: bizdeki görüntüsünde masaya bakıp E ile oturulur.
        readonly System.Collections.Generic.Dictionary<int, HouseInteractable> calls = new();

        void Calls()
        {
            foreach (var t in Tables)
            {
                bool shown = t.owner != Me && t.open && !t.started && t.venue == (int)CareerVenue.Own && AtTable(t) && !CareerMode.AtTable;
                calls.TryGetValue(t.owner, out var call);
                if (!shown) { if (call) Destroy(call.gameObject); continue; }
                if (!call)
                {
                    var g = Shapes.Root(HouseMode.Root, "Masa çağrısı", t.at + Vector3.up * .86f);
                    var box = g.gameObject.AddComponent<BoxCollider>();
                    box.isTrigger = true;
                    box.size = new Vector3(1.1f, .5f, 1.1f);
                    call = calls[t.owner] = g.gameObject.AddComponent<HouseInteractable>();
                    int owner = t.owner;
                    call.DynamicPrompt = () => TableOf(owner) is { } on ? $"{NameOf(owner)} seni {RoomRules.GameNames[on.game]} masasına bekliyor" : "";
                    call.Use = () => { if (!Runner.Busy && TableOf(owner) is { started: false } on) Ui.TownJoin(on); };
                }
                call.transform.localPosition = t.at + Vector3.up * .86f;
            }
            foreach (var (owner, call) in calls) if (call && TableOf(owner) == null) Destroy(call.gameObject);
        }

        /// <summary>Masa açıldı; bağlantı bilgisi arkadaşlara gider.</summary>
        internal void Announce(TownTable t)
        {
            mineTable = t;
            if (!CareerMode.AtTable) { mineTable = null; return; } // kurulurken vazgeçilmiş
            Send(TownTag.Table, t);
            Debug.Log($"OKEY mahalle masa oyun={t.game} port={t.port} kod={t.code}");
        }

        /// <summary>Masanın durumu değişti: oturan sayısı, oyunun başlaması ya da masanın kapanması.</summary>
        internal void TableNow(int seated, bool started, bool open)
        {
            if (mineTable == null || mineTable.seated == seated && mineTable.started == started && open) return;
            (mineTable.seated, mineTable.started, mineTable.open) = (seated, started, open);
            Send(TownTag.Table, mineTable);
            if (!open) mineTable = null;
        }

        /// <summary>Masaya oturuldu ya da kalkıldı: eli süren masa sabahı bekletir.</summary>
        internal void Seated(bool on) => Send(TownTag.Seat, new TownFlag { on = on });
    }
}
