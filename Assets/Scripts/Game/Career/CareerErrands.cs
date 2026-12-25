using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Cemal Dayı'nın günlük işleri: çay dağıtmak, Beylerbeyi'ne paket götürmek, bir müdavimi yenmek.
    /// Kurallar CareerState'tedir; burası konuşmayı, müşterilere verilen çayı ve elde taşınanı yürütür.
    /// </summary>
    internal sealed class CareerErrands : MonoBehaviour
    {
        CareerRunner runner;
        TeaMan cemal;
        AudioSource sfx;
        readonly HashSet<Patron> served = new();
        Transform tray, parcel;
        readonly List<GameObject> glasses = new();
        static CareerState S => CareerMode.State;

        internal void Init(CareerRunner owner, HouseLayout home)
        {
            runner = owner;
            cemal = home.TeaMan;
            sfx = KiraathanePeople.Source(HouseMode.Eye.gameObject, 5);
            var talk = cemal.gameObject.AddComponent<HouseInteractable>();
            talk.DynamicPrompt = () => S.StoryReady ? "Cemal Dayı'ya anlat" : S.StoryOffered ? "Cemal Dayı ile konuş: bir şey anlatacak" : S.QuestReady ? "Cemal Dayı'dan hakkını al" : S.QuestOffered ? "Cemal Dayı ile konuş: bir işi var" : "Cemal Dayı ile konuş";
            talk.Use = () =>
            {
                if (runner.Busy) return;
                runner.Story.Cemal(cemal);
            };
            foreach (var table in home.TeaTables)
                foreach (var guest in table.GetComponentsInChildren<Patron>(true)) Offer(guest);
            Carry();
        }

        // Müşteri, yalnızca çay dağıtma işindeyken ve çayını almamışken seçilebilir.
        void Offer(Patron guest)
        {
            var hit = guest.gameObject.AddComponent<CapsuleCollider>();
            hit.isTrigger = true;
            hit.center = new(0, 1.0f, -SeatedFigure.HipDepth);
            hit.height = 1.1f;
            hit.radius = .3f;
            var give = guest.gameObject.AddComponent<HouseInteractable>();
            give.Available = () => S.Quest == CareerQuest.Tea && !S.QuestReady && !served.Contains(guest);
            give.DynamicPrompt = () => $"Çayını ver ({S.Data.questStep + 1}/{CareerState.TeaCups})";
            give.Use = () =>
            {
                served.Add(guest);
                guest.Refill();
                S.StepQuest(CareerQuest.Tea);
                CareerMode.Save();
                if (!KiraathanePeople.Quiet) sfx.PlayOneShot(SoundBank.Pick("Sounds/Ambience", "cay_") ?? CemalDayiNpc.BuildClinkClip(), .4f * KiraathanePeople.Volume);
                runner.Ui.Toast(S.QuestReady ? "Tepsi boşaldı. Cemal Dayı'ya dön." : $"Afiyet olsun. Tepside {CareerState.TeaCups - S.Data.questStep} çay kaldı.");
            };
        }

        internal void Take()
        {
            S.TakeQuest();
            served.Clear();
            CareerMode.Save();
            runner.Ui.Toast("Cemal Dayı: " + (S.Quest switch
            {
                CareerQuest.Tea => "Hah, al tepsiyi. Dökme sakın!",
                CareerQuest.Parcel => "Paketi Hamdi'ye ver, başka kimseye değil.",
                _ => "Göreyim seni. Masadan kalkarken sesini duyayım."
            }));
        }

        internal void Finish()
        {
            if (!S.FinishQuest(out int money, out int fame)) return;
            runner.MoneyChanged();
            runner.Ui.Toast($"Cemal Dayı: Eline sağlık. Al şu {Interface.Cash(money)}, helal olsun. (+{fame} ün)");
        }

        // Elde taşınan tepsi ve paket, kameraya bağlıdır.
        void Carry()
        {
            var eye = HouseMode.Eye.transform;
            tray = Root(eye, "Çay tepsisi", new(-.2f, -.27f, .52f));
            tray.localRotation = Quaternion.Euler(-9, 0, 2);
            Disc(tray, Vector3.zero, .3f, .008f, 0xc9ccd0);
            Disc(tray, new(0, .006f, 0), .27f, .006f, 0xb4b8bc);
            for (int i = 0; i < CareerState.TeaCups; i++)
            {
                var at = Quaternion.Euler(0, 45 + i * 90, 0) * new Vector3(0, .012f, .078f);
                var g = Root(tray, "Çay", at);
                Disc(g, Vector3.zero, .07f, .005f, 0xf1ece0);
                Kiraathane.Glass(g, new(0, .004f, 0), true);
                glasses.Add(g.gameObject);
            }
            parcel = Root(eye, "Paket", new(-.23f, -.25f, .5f));
            parcel.localRotation = Quaternion.Euler(-6, 24, 3);
            Block(parcel, Vector3.zero, new(.2f, .13f, .15f), PlaceKit.Finish(0xa9814f, .12f), 0xa9814f);
            Box(parcel, Vector3.zero, new(.204f, .134f, .012f), 0xe8dcc0);
            Box(parcel, Vector3.zero, new(.012f, .134f, .154f), 0xe8dcc0);
            Ball(parcel, new(0, .072f, 0), new(.035f, .02f, .03f), 0xe8dcc0);
            Box(parcel, new(.052f, .066f, -.045f), new(.07f, .002f, .04f), 0xf4f0e4);
            foreach (var t in new[] { tray, parcel })
                foreach (var c in t.GetComponentsInChildren<Collider>(true)) Destroy(c);
        }

        void Update()
        {
            if (S == null) return;
            bool free = !CareerMode.AtTable && !HouseHud.Paused && S.Running;
            bool tea = free && S.Quest == CareerQuest.Tea && !S.QuestReady;
            if (tray.gameObject.activeSelf != tea) tray.gameObject.SetActive(tea);
            bool box = free && S.Quest == CareerQuest.Parcel && !S.QuestReady;
            if (parcel.gameObject.activeSelf != box) parcel.gameObject.SetActive(box);
            if (!tea) return;
            for (int i = 0; i < glasses.Count; i++) if (glasses[i].activeSelf != i >= S.Data.questStep) glasses[i].SetActive(i >= S.Data.questStep);
        }
    }
}
