using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    /// <summary>Ara sokaklardaki çöp konteynerleri: polis görmeden içine giren, o gidene kadar kapağın aralığından bakar.</summary>
    internal sealed class CityBins : MonoBehaviour
    {
        static readonly (float x, float z, float yaw)[] spots =
        {
            (12, -91.2f, 180), (29.0f, -80, 90), (36.9f, -60, 270), (106, -43.3f, 0), (RichCity.BazaarX - 7.6f, -10, 90),
            (RichCity.Home - 4.75f, -38, 90), (RichCity.East - 4.75f, 9.6f, 90), (RichCity.West + 4.75f, -84, 270), (98, RichCity.South + 4.95f, 180), (20, RichCity.Coast - 4.7f, 180)
        };

        sealed class Bin
        {
            public Transform T, Out;
            public Transform[] Lids;
            public HouseSpot Spot;
            public float Open;
        }

        static readonly List<Bin> all = new();
        static Bin inside;
        /// <summary>Oyuncu bir konteynerin içinde mi?</summary>
        internal static bool Inside => inside != null && HouseInteraction.Instance && HouseInteraction.Instance.Busy;
        /// <summary>Memur girerken gördü: saklanmak işe yaramaz.</summary>
        internal static bool Watched { get; private set; }
        internal static int Count => all.Count;
        internal static Transform At(int i) => all[i].T;

        internal static void Build(Transform root)
        {
            all.Clear();
            inside = null;
            var yard = Group(root, "Çöp konteynerleri", new Vector3(-StreetBuilder.Offset.x, 0, 0));
            yard.gameObject.AddComponent<CityBins>();
            Physics.SyncTransforms();
            foreach (var (x, z, yaw) in spots)
            {
                var turn = Quaternion.Euler(0, yaw, 0);
                if (!Fit(yard, x, z, turn, out var at)) { Debug.Log($"OKEY konteyner sığmadı {x:F0},{z:F0}"); continue; }
                var g = Group(yard, "Çöp konteyneri", at, yaw);
                var b = new Bin { T = g, Lids = CraftGear.Dumpster(g) };
                // Lamba ve duvarla iç içe girmesin diye kapağın payı arkadadır.
                b.Spot = new HouseSpot { Prompt = "", Leave = "Çık", Target = g, EyePos = g.TransformPoint(new Vector3(.1f, 1.285f, .12f)), EyeEuler = new Vector3(3, g.eulerAngles.y, 0) };
                var act = g.gameObject.AddComponent<HouseInteractable>();
                var hit = g.gameObject.AddComponent<BoxCollider>();
                hit.isTrigger = true;
                hit.center = new Vector3(0, .7f, .1f);
                hit.size = new Vector3(1.8f, 1.4f, 1.25f);
                act.DynamicPrompt = () => CityCrowd.Current && CityCrowd.Current.Chased ? "Konteynere saklan" : "Çöp konteyneri  ·  içine gir";
                act.Use = () => Enter(b);
                StreetBuilder.SetLayer(g, StreetBuilder.Outside);
                all.Add(b);
            }
            Debug.Log($"OKEY konteyner {all.Count} / {spots.Length}");
        }

        // Yer doluysa duvar boyunca kayar.
        static bool Fit(Transform yard, float x, float z, Quaternion turn, out Vector3 at)
        {
            for (int i = 0; i < 25; i++)
            {
                float slide = (i + 1) / 2 * .5f * (i % 2 == 0 ? 1 : -1);
                at = new Vector3(x, .12f, z) + turn * Vector3.right * slide;
                var from = yard.TransformPoint(at + Vector3.up * 1.2f);
                if (!Physics.Raycast(from, Vector3.down, out var h, 2, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                at.y = yard.InverseTransformPoint(h.point).y;
                if (!Physics.CheckBox(yard.TransformPoint(at + turn * new Vector3(0, .8f, .1f)), new Vector3(1.0f, .68f, .56f), yard.rotation * turn, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            }
            at = default;
            return false;
        }

        static void Enter(Bin b)
        {
            var crowd = CityCrowd.Current;
            Watched = crowd && crowd.Chased && crowd.Sees;
            inside = b;
            HouseInteraction.Instance.Hide(b.Spot);
            HouseSounds.Play(HouseSounds.Source(b.T), HouseSounds.Cue.Creak, .5f);
        }

        internal static void Out() { if (HouseInteraction.Instance) HouseInteraction.Instance.Stand(); }

        void Update()
        {
            if (inside != null && !Inside) { inside = null; Watched = false; }
            foreach (var b in all)
            {
                float want = b == inside ? 13 : 0;
                if (Mathf.Abs(b.Open - want) < .01f) continue;
                b.Open = Mathf.MoveTowards(b.Open, want, Time.deltaTime * 40);
                foreach (var l in b.Lids) l.localEulerAngles = new Vector3(-b.Open, 0, 0);
            }
        }
    }
}
