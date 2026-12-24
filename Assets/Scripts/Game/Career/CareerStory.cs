using System.Collections;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    /// <summary>
    /// Cemal Dayı'nın hikâyesinin sahnedeki yüzü: anlatılan bölümler, Hamdi ve Hoca'nın sözleri, çınarın kovuğu,
    /// fenerin altındaki Halit ve son masada bekleyenler. Kurallar CareerState.Story.cs'tedir.
    /// </summary>
    internal sealed class CareerStory : MonoBehaviour
    {
        // Halit'in görünüşü: emekli yüzü, lacivert ceket.
        const int HalitStyle = 1, HalitOutfit = 1;
        CareerRunner runner;
        HouseLayout home;
        Transform box, angler, photo;
        Bystander halit;
        bool leaving; // sözünü bitirip oltasını toplayana kadar yerinde durur
        readonly List<Patron> guests = new();
        float checkAt;
        bool hocaSpoke;
        static CareerState S => CareerMode.State;
        Interface Ui => runner.Ui;

        internal void Init(CareerRunner owner, HouseLayout layout)
        {
            runner = owner;
            home = layout;
            // Son bölümün masası: Halit ve Hoca Nazmi, ocağa yakın okey masasında; dördüncü sandalye boş durur.
            Guest(0, HalitStyle, HalitOutfit, "Halit", "Halit ile konuş");
            Guest(1, CareerRegulars.All[CareerRegulars.Hoca].Style, CareerRegulars.All[CareerRegulars.Hoca].Outfit, "Hoca Nazmi", "Hoca Nazmi ile konuş");
            Refresh();
        }

        void Guest(int chair, int style, int outfit, string name, string prompt)
        {
            var g = KiraathanePeople.Seat(home.TeaTables[0], chair, style, outfit, 0, 90 + chair, true);
            if (!g) return;
            var hit = g.gameObject.AddComponent<CapsuleCollider>();
            hit.isTrigger = true;
            hit.center = new(0, 1.0f, -SeatedFigure.HipDepth);
            hit.height = 1.1f;
            hit.radius = .3f;
            var talk = g.gameObject.AddComponent<HouseInteractable>();
            talk.Prompt = prompt;
            talk.Use = () => { if (!runner.Busy) TableTalk(name, g); };
            guests.Add(g);
        }

        void Update()
        {
            if (halit && angler.gameObject.activeInHierarchy)
            {
                // Yanına gelene yarım döner.
                var to = angler.InverseTransformPoint(HouseMode.Eye.transform.position);
                to.y = 0;
                float want = to.sqrMagnitude < 12 ? Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -48, 48) : 0;
                float now = Mathf.DeltaAngle(0, halit.transform.localEulerAngles.y);
                halit.transform.localRotation = Quaternion.Euler(0, Mathf.Lerp(now, want, 1 - Mathf.Exp(-2.6f * Time.deltaTime)), 0);
            }
            if (Time.unscaledTime < checkAt) return;
            checkAt = Time.unscaledTime + .5f;
            Refresh();
            // Hoca yenilince sözünü masadan kalkınca tutar.
            if (S.StoryReady && S.Story.chapter == (int)StoryStep.BeatHoca && !hocaSpoke && S.Place == CareerPlace.Beylerbeyi && !runner.Busy && runner.Table < 0 && !HouseHud.Paused)
            {
                hocaSpoke = true;
                Ui.Talk("Emekli Hoca Nazmi", "Satrançta sana yenildi", new[]
                {
                    "Mat… Güzel mat. Kırk yıldır bu soruyu soran çıkmadı evladım, sen hem sordun hem yendin.",
                    "Halit gitmeden önce bana bir anahtar bıraktı. “Cemal sormadan verme” dedi. Cemal hiç sormadı.",
                    "Al, senin olsun. Kutu, Çınaraltı Meydanı'ndaki ulu çınarın kovuğunda. Cemal'e söyle, geciktim."
                }, null, new TalkOption("Emanetin bende Hocam", () => Ui.Toast("Anahtarı aldın. Cemal Dayı'ya göster.")));
            }
        }

        /// <summary>Sahnedekileri hikâyenin bulunduğu yere eşitler.</summary>
        internal void Refresh()
        {
            bool table = S.Story.chapter >= (int)StoryStep.LastHand;
            for (int i = 0; i < guests.Count; i++)
                if (guests[i]) Show(guests[i].gameObject, table && (i == 0 || !S.StoryDone));
            if (box) Show(box.gameObject, S.StoryWaits(StoryStep.OpenHollow));
            if (angler) Show(angler.gameObject, S.HalitThere || leaving);
            if (S.StoryDone && !photo) Hang();
        }

        static void Show(GameObject g, bool on) { if (g.activeSelf != on) g.SetActive(on); }

        // ---------- Cemal Dayı ----------

        /// <summary>Ocağın başındaki konuşma: anlatacak bir şeyi varsa önce onu açar.</summary>
        internal void Cemal(TeaMan cemal)
        {
            Vector3 Face() => cemal.transform.position + Vector3.up * 1.62f;
            var c = S.Chapter;
            cemal.Attend(3);
            if (S.StoryReady)
            {
                int chapter = S.Story.chapter;
                cemal.Attend(20);
                Ui.Talk("Cemal Dayı", c.Title, c.Close, Face, new TalkOption(chapter == 4 ? "Bu masa hep dolu olsun" : "Buradayım Dayı", () =>
                {
                    if (!S.CloseStory(out int money, out int fame)) return;
                    runner.MoneyChanged();
                    ScreenSound.Play("kazan1", .6f);
                    Refresh();
                    Ui.StoryCard(chapter, money, fame);
                }));
                return;
            }
            if (!S.StoryOffered) { Ui.CareerCemal(); return; }
            cemal.Attend(30);
            Ui.Talk("Cemal Dayı", "Bir şey anlatmak istiyor", new[] { c.Tell[0] }, Face,
                new TalkOption("Dinliyorum Dayı", () =>
                {
                    Ui.Talk("Cemal Dayı", c.Title, c.Tell[1..], Face, new TalkOption("Tamam Dayı, hallederim", () =>
                    {
                        S.TakeStory();
                        hocaSpoke = false;
                        CareerMode.Save();
                        Refresh();
                        Ui.Toast(c.Goal + ". (Tab: Cep Defteri)");
                    }));
                }),
                new TalkOption(S.QuestReady ? "Önce hakkımı alayım" : "Bugün iş var mı?", Ui.CareerCemal),
                new TalkOption("Sonra gelirim", null));
        }

        // ---------- Ocakçı Hamdi ----------

        internal bool Hamdi(Bystander keeper)
        {
            if (!S.StoryWaits(StoryStep.AskHamdi)) return false;
            keeper.Speak(14);
            Ui.Talk("Ocakçı Hamdi", "Beylerbeyi Kahvehanesi", new[]
            {
                "Bu fotoğraf… Nereden buldun bunu? Babamın dükkânda duvarında asılıydı, bir gün indirdi.",
                "Çırakmış o zaman. Soldaki Cemal abi, ortadaki bizim Hoca. Sağdaki Halit. Kasayı alıp kaçan Halit.",
                "Babam ölürken dedi ki, “Halit hırsız değildi oğlum.” Gerisini Hoca Nazmi bilir. Ama ona da kimse sormuyor."
            }, () => keeper.transform.position + Vector3.up * 1.62f, new TalkOption("Sağ ol Hamdi abi", () =>
            {
                S.StoryHit(StoryStep.AskHamdi);
                CareerMode.Save();
                Ui.Toast("Halit… Cemal Dayı'ya dön.");
            }));
            return true;
        }

        // ---------- Semtler ----------

        /// <summary>Semt ilk kez kurulurken hikâyenin oradaki parçasını ekler.</summary>
        internal void Arrived(CareerPlace place, Transform root)
        {
            if (place == CareerPlace.Meydan) Hollow(root);
            else if (place == CareerPlace.Fener) Angler(root);
            Refresh();
        }

        void Hollow(Transform root)
        {
            var g = Meydan.Hollow(root);
            // Teneke para kutusu: boyası dökülmüş, asma kilitli.
            box = Group(g, "Para kutusu", new(-.012f, -.118f, .066f), 8);
            Soft(box, new(0, .045f, 0), new(.20f, .085f, .12f), .010f, Finish(0x3f5a4a, .42f, .3f));
            Soft(box, new(0, .092f, 0), new(.206f, .020f, .126f), .008f, Finish(0x4c6b58, .45f, .3f));
            Soft(box, new(0, .070f, .064f), new(.030f, .034f, .012f), .004f, Brass);
            foreach (int s in new[] { -1, 1 }) Soft(box, new(s * .072f, .05f, .0615f), new(.012f, .078f, .004f), .001f, Finish(0x8a5a30, .2f));
            StreetBuilder.SetLayer(g, StreetBuilder.Outside);
            var hit = Root(g, "Kovuğa bak", new(0, 0, .06f)).gameObject.AddComponent<BoxCollider>();
            hit.size = new(.62f, .80f, .30f);
            hit.isTrigger = true;
            var act = hit.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => S.StoryWaits(StoryStep.OpenHollow) ? "Elini kovuğa sok" : S.Story.chapter > (int)StoryStep.OpenHollow || S.StoryReady ? "Boş kovuk" : "Ağaç kovuğu";
            act.Hold = () => S.StoryWaits(StoryStep.OpenHollow) ? 1.4f : 0;
            act.Use = () =>
            {
                if (runner.Busy) return;
                if (!S.StoryWaits(StoryStep.OpenHollow)) { Ui.Toast(S.Story.chapter > (int)StoryStep.OpenHollow || S.StoryReady ? "Kutu artık Cemal Dayı'da." : "İçi karanlık. Bir şey parlıyor gibi ama elin gitmiyor."); return; }
                ScreenSound.Play("ac", .7f);
                Ui.Talk("Teneke kutu", "Hoca Nazmi'nin anahtarı kilide uyuyor", new[]
                {
                    "Kilit direniyor, sonra tık diye açılıyor. İçinde ikiye katlanmış bir mektup, yarısı ödenmiş bir senet ve birkaç eski para var."
                }, null, new TalkOption("Mektubu oku", () => Ui.StoryLetter(() =>
                {
                    S.StoryHit(StoryStep.OpenHollow);
                    CareerMode.Save();
                    Refresh();
                    Ui.Toast("Kutu yanında. Cemal Dayı'ya götür.");
                })));
            };
        }

        void Angler(Transform root)
        {
            var at = new Vector3(-17, 0, Fener.Quay - .78f);
            leaving = false;
            angler = Group(root, "Fenerdeki adam", at);
            halit = Stand(angler, "Halit", Vector3.zero, 0, HalitStyle, HalitOutfit, 1);
            // Olta: korkuluğun üstünden denize uzanır; misina suya iner.
            var rod = Smooth(8, new(.10f, .74f, .16f), new(.10f, 1.02f, .52f), new(.12f, 1.72f, 1.70f), new(.14f, 2.10f, 3.0f), new(.15f, 2.02f, 3.55f));
            // Olta Halit'e bağlıdır: konuşurken bize dönünce o da döner.
            var hold = halit ? halit.transform : angler;
            Put(hold, "Olta", Meydan.Taper(rod, .017f, .004f, 7), Finish(0x6a4524, .5f));
            Put(hold, "Makara", Tube(new[] { new Vector3(.055f, .93f, .40f), new Vector3(.155f, .93f, .40f) }, .038f, 12), Finish(0x2a2e36, .6f, .4f));
            Put(hold, "Misina", Tube(Smooth(6, new(.15f, 2.02f, 3.55f), new(.17f, .9f, 3.95f), new(.18f, -1.6f, 4.05f)), .0025f, 4), Finish(0xdfe6ea, .6f));
            // Kova, katlanır iskemle ve lüks lambası.
            var bucket = Group(angler, "Kova", new(.62f, 0, .02f));
            Put(bucket, "Gövde", Turned(new Vector2(0, 12), new Vector2(112, 12), new Vector2(142, 250), new Vector2(150, 252), new Vector2(150, 246), new Vector2(118, 0), new Vector2(0, 0)), Finish(0x3a6a9a, .45f));
            Put(bucket, "Su", Turned(new Vector2(0, 200), new Vector2(134, 200)), Finish(0x1a3a4a, .92f));
            var stool = Group(angler, "İskemle", new(-.58f, 0, -.42f), 24);
            Soft(stool, new(0, .42f, 0), new(.36f, .03f, .30f), .010f, Finish(0x8a3a2a, .1f));
            foreach (int s in new[] { -1, 1 })
            {
                Put(stool, "Ayak", Tube(new[] { new Vector3(s * .16f, .41f, -.14f), new Vector3(s * .16f, .01f, .15f) }, .011f, 6), Finish(0xb8bcc0, .6f, .4f));
                Put(stool, "Ayak", Tube(new[] { new Vector3(s * .16f, .41f, .14f), new Vector3(s * .16f, .01f, -.15f) }, .011f, 6), Finish(0xb8bcc0, .6f, .4f));
            }
            var lamp = Group(angler, "Lüks lambası", new(.98f, 0, -.16f));
            Put(lamp, "Taban", Turned(new Vector2(0, 90), new Vector2(60, 90), new Vector2(86, 60), new Vector2(88, 0), new Vector2(0, 0)), Finish(0x3f6a3a, .5f, .2f));
            Put(lamp, "Şapka", Turned(new Vector2(0, 330), new Vector2(20, 326), new Vector2(82, 268), new Vector2(80, 258), new Vector2(0, 262)), Finish(0x3f6a3a, .5f, .2f));
            Disc(lamp, new(0, .172f, 0), .086f, .165f, 0xffd890, true);
            foreach (int s in new[] { -1, 1 }) Put(lamp, "Tel", Tube(new[] { new Vector3(s * .062f, .08f, 0), new Vector3(s * .062f, .27f, 0) }, .005f, 5), Finish(0x2a2a2a, .4f));
            StreetBuilder.SetLayer(angler, StreetBuilder.Outside);
            var glow = Root(lamp, "Işık", new(-.12f, .55f, -.35f)).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 5.5f;
            glow.intensity = 1.5f;
            glow.color = new Color(1, .80f, .52f);
            glow.cullingMask = 1 << StreetBuilder.Outside;
            glow.shadows = LightShadows.None;
            if (!halit) return;
            var talk = halit.gameObject.AddComponent<HouseInteractable>();
            talk.Prompt = "Olta atan adamla konuş";
            talk.Use = () => { if (!runner.Busy) Meet(); };
        }

        void Meet()
        {
            Vector3 Face() => halit.transform.position + Vector3.up * 1.62f;
            halit.Speak(30);
            Ui.Talk("Olta atan adam", "Fener Burnu rıhtımı", new[]
            {
                "Balık yok bu akşam. Zaten balık için gelmiyorum. Karşıdaki ışıklara bakıyorum.",
                "…Bu kutu. Bu kutu bizim kutu. Demek Nazmi anahtarı verdi. Demek Cemal sonunda sordu.",
                "Ben Halit. Kırk yıldır bir çay sesi duysam başımı çeviririm. Nasıl? Kızgın mı bana?"
            }, Face, new TalkOption("Kızgın değil. Çayı koymuş, soğuyormuş", () => Ui.Talk("Halit", "Cemal Dayı'nın eski ortağı", new[]
            {
                "Çayı koymuş… Ah Cemal. O çayı kırk yıl önce de öyle koyardı, içen olur diye.",
                $"Gelirim gelmesine de, bir borcum kaldı tefecide, {Cash(CareerState.OldBond)}. Kapına bela getirmeyeyim diye uzak duruyorum."
            }, Face,
                new TalkOption("O senedi ben kapatırım", () => Leave(true), note: Cash(CareerState.OldBond), off: S.Money < CareerState.OldBond),
                new TalkOption("Birlikte hallederiz, sen gel", () => Leave(false)))));
        }

        static string Cash(long n) => Interface.Cash(n);

        void Leave(bool pay)
        {
            leaving = true;
            if (pay) S.PayOldBond();
            else S.StoryHit(StoryStep.FindHalit);
            runner.MoneyChanged();
            halit.Speak(8);
            Ui.Talk("Halit", "Cemal Dayı'nın eski ortağı", new[]
            {
                pay ? "Bunu bana kimse yapmadı evlat. Kendi oğlum olsa bu kadar yapmazdı. Unutmam, unutturmam." : "Haklısın. Kırk yıl kaçtım, borç yine peşimde. Bari çayı kaçırmayayım.",
                "Oltayı toplayıp geliyorum. Cemal'e söyle, şekeri iki tane atsın. Hatırlar o."
            }, () => halit.transform.position + Vector3.up * 1.62f, new TalkOption("Seni bekleriz", () => StartCoroutine(Go())));

            IEnumerator Go()
            {
                runner.Hold(true);
                yield return Ui.CareerFade(1, .7f, "Halit oltasını topladı, lambasını söndürdü…");
                yield return new WaitForSecondsRealtime(1.2f);
                leaving = false;
                Refresh();
                yield return Ui.CareerFade(0, .7f);
                runner.Hold(false);
                Ui.Toast("Cemal Dayı'ya müjdeyi ver.");
            }
        }

        // ---------- Dördüncü sandalye ----------

        int said;
        void TableTalk(string who, Patron at)
        {
            string[] waits = who == "Halit"
                ? new[] { "Dördüncü sandalye boş duruyor, görüyorsun. Bir okey kazan da oturmayı hak et bakalım.", "Kırk yıl oltaya bakan adamın taş dizişi yavaş olur. Sen bana bakma, oyna." }
                : new[] { "Cemal hâlâ taşı eliyle saklıyor evladım. Kırk yılda hiçbir şey öğrenmemiş.", "Satrançta yendin, güzel. Ama okey başka. Okeyde bu ikisi beni hep yenerdi." };
            string[] after =
            {
                "Cemal her sabah iki şeker atıyor bardağıma. Hiç sormadı bile, attı.",
                "Fenere arada gidiyorum hâlâ. Ama artık ışıklara değil, balığa bakıyorum.",
                "Sen olmasan bu masa üç kişilik bile değildi. Otur, bir el atalım."
            };
            var lines = S.StoryDone ? after : waits;
            Ui.Talk(who, S.StoryDone ? "Çiçek Kıraathanesi'nin yeni müdavimi" : "Eski masada", new[] { lines[said++ % lines.Length] }, () => at.transform.position + Vector3.up * 1.25f, new TalkOption("Afiyet olsun", null));
        }

        // Üç ortağın fotoğrafı, vitrinin üstünde.
        void Hang()
        {
            var shelf = runner.Home.Decor.Anchor(HomePieces.Trophies);
            var tex = Interface.StoryArt("foto");
            if (!shelf || !tex) return;
            photo = Group(shelf, "Üç ortağın fotoğrafı", new(-.02f, 1.972f, .02f), 0);
            var lean = Root(photo, "Çerçeve", new(0, .118f, 0));
            lean.localRotation = Quaternion.Euler(-9, 0, 0);
            Soft(lean, new(0, 0, -.006f), new(.335f, .235f, .018f), .006f, Finish(0x3a2214, .55f));
            Soft(lean, new(0, 0, .004f), new(.300f, .200f, .004f), .001f, Finish(0xf0e6d0, .1f));
            var pic = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
            Destroy(pic.GetComponent<Collider>());
            pic.SetParent(lean, false);
            pic.localPosition = new(0, 0, .0072f);
            pic.localRotation = Quaternion.Euler(0, 180, 0);
            pic.localScale = new(.276f, .176f, 1);
            pic.GetComponent<Renderer>().sharedMaterial = StreetKit.Lit(tex, .25f);
            Box(photo, new(0, .06f, -.045f), new(.02f, .13f, .006f), 0x2a180e).localRotation = Quaternion.Euler(18, 0, 0);
        }
    }
}
