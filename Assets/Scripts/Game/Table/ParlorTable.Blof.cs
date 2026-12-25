using System.Collections.Generic;
using UnityEngine;
using Okey.Core;
using Okey.Core.Party;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Blöf: ortada kapalı yığın, son atılanlar yanında yelpaze durur. "Blöf!" denince o kartlar açılır,
    // herkes gördükten sonra yığın alana gider.
    internal sealed partial class ParlorTable
    {
        const float RevealTime = 2.9f;
        ParlorInfo blofHeld;        // açılma sürerken masada duran eski hal
        float blofUntil;
        bool blofRevealing;
        /// <summary>Açılan kartlar gösteriliyor; el daha değişmedi.</summary>
        public bool BlofRevealing => blofRevealing;

        (Vector3, Quaternion) BlofPile(int j)
        {
            float yaw = (j * 53 % 71) - 35, dx = (j * 29 % 11 - 5) * .006f, dz = (j * 47 % 11 - 5) * .006f;
            return (Face * new Vector3(-.17f + dx, 0, .03f + dz) + new Vector3(0, Felt + T * .5f + j * T * 1.12f, 0), Face * Quaternion.Euler(0, yaw, 180));
        }

        (Vector3, Quaternion) BlofLast(int k, int count, bool open)
        {
            float off = k - (count - 1) * .5f, wide = open ? .128f : .046f;
            return (Face * new Vector3(.16f + off * wide, 0, .03f + (open ? 0 : Mathf.Abs(off) * -.008f)) + new Vector3(0, Felt + .003f + k * Layer, 0),
                Face * Quaternion.Euler(0, open ? 0 : off * 9f, open ? 0 : 180));
        }

        void RefreshBlof()
        {
            bool called = prev != null && info.caller >= 0 && info.shown.Length > 0 && prev.shown.Length == 0;
            if (called) { blofHeld = prev; blofUntil = Time.time + RevealTime; blofRevealing = true; }
            else if (info.shown.Length == 0 && blofRevealing) blofRevealing = false;     // yeni atış geldi, bekleme bitti
            RenderBlof(blofRevealing ? blofHeld : info);
        }

        void TickBlof()
        {
            if (!blofRevealing || Time.time < blofUntil) return;
            blofRevealing = false;
            RenderBlof(info);
        }

        void RenderBlof(ParlorInfo i)
        {
            if (prev != null && prev.hand.Length != info.hand.Length) { Selected.Clear(); Hovered = -1; }
            Selected.RemoveWhere(k => k >= info.hand.Length);
            for (int k = 0; k < i.hand.Length; k++)
            {
                int id = i.hand[k];
                var m = Card($"h{id}_0", id, HandPose(me, k, i.hand.Length), BlofPile(0), Mathf.Lerp(HandScale, 1.5f, topDown));
                CardTable.SetClickable(m, Spot.Card, k, id, true);
            }
            for (int s = 0; s < n && s < i.handCounts.Length; s++)
                if (s != me)
                    for (int k = 0; k < i.handCounts[s]; k++) Card($"o{s}_{k}", -1, HandPose(s, k, i.handCounts[s]), BlofPile(0));
            int last = i.stock > 0 ? Mathf.Min(i.lastCount, i.stock) : 0, under = Mathf.Max(0, i.stock - last);
            var from = i.lastSeat >= 0 ? HandCenter(i.lastSeat) : BlofPile(0);
            for (int j = 0; j < under; j++) Card($"p{j}", -1, BlofPile(j), from, 1.1f);
            for (int k = 0; k < last; k++)
            {
                if (blofRevealing && k < info.shown.Length) Card($"p{under + k}", info.shown[k], BlofLast(k, last, true), BlofLast(k, last, false), 1.5f);
                else Card($"p{under + k}", -1, BlofLast(k, last, false), from, 1.25f);
            }
            int taker = info.caller < 0 ? -1 : info.honest ? info.caller : info.lastSeat;
            string text = "";
            if (blofRevealing) text = info.honest ? "Doğruymuş!" : "Yalan!";
            else if (i.rank > 0) text = $"{i.lastCount} tane {BlofGame.RankNames[i.rank]}";
            centerText.text = Lang.T(text);
            centerText.fontStyle = FontStyle.Bold;
            centerText.color = blofRevealing ? info.honest ? new Color(.72f, 1f, .75f) : new Color(1f, .36f, .28f) : new Color(1f, .96f, .8f);
            // Söylenen sayı oyuncuya doğru yatık durur, oturduğu yerden rahat okunur.
            centerText.transform.localPosition = Face * new Vector3(0, 0, -.36f) + new Vector3(0, Felt + .055f, 0);
            centerText.transform.localRotation = Face * Quaternion.Euler(42, 0, 0);
            centerText.transform.localScale = Vector3.one * (.0875f / 3.2f);   // satır yüksekliği 8,75 cm
            // Yığın alana gider; herkes pas geçtiyse masanın kenarına itilir.
            Sweep(taker >= 0 ? HandCenter(taker) : ((Vector3, Quaternion)?)(Face * new Vector3(-1.0f, 0, .75f) + Vector3.up * (Felt + .02f), Face * Quaternion.Euler(0, 40, 180)));
        }
    }
}
