using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    /// <summary>
    /// Yumruk antrenmanı: Siyah İnci şehre yayılmadan önce ve şehri bıraktıktan sonra adamları beş semtte ücretsiz çalıştırır. Kavganın
    /// aynısıdır ama yaralamaz, bayılan olmaz. Sahnesi CityFight'tadır.
    /// </summary>
    internal sealed class CityCoach : MonoBehaviour
    {
        internal static CityCoach Current { get; private set; }
        static CareerState S => CareerMode.State;
        CareerRunner runner;
        int index = -1;
        float scan;
        Vector3 seat;
        internal Folk Man { get; private set; }

        internal static void Begin(Transform root, CareerRunner runner)
        {
            Current = Group(root, "Antrenör", new Vector3(-StreetBuilder.Offset.x, 0, 0)).gameObject.AddComponent<CityCoach>();
            Current.runner = runner;
        }

        void Find(Vector3 position)
        {
            var here = transform.InverseTransformPoint(position);
            int found = -1;
            float best = 32 * 32;
            // Şehirde Siyah İnci varken bu adamlar tezgâhlarının başındadır.
            if (!S.PearlOn)
                for (int i = 0; i < CareerState.PearlMen.Length; i++)
                {
                    var c = CareerState.PearlMen[i];
                    float d = new Vector2(c.X - here.x, c.Z - here.z).sqrMagnitude;
                    if (d < best) (best, found) = (d, i);
                }
            if (index == found && Man != null && Man.Frame) return;
            Clear();
            if (found < 0) return;
            var man = CareerState.PearlMen[found];
            seat = CityBuyers.Settle(transform, man.X, man.Z);
            if (seat.y < -.02f) return; // Şehir parçası henüz hazır olmayabilir.
            Man = CityPearl.Dress(transform, found);
            if (Man == null) return;
            index = found;
            Man.Frame.localPosition = seat;
            Man.Frame.localRotation = Quaternion.Euler(0, man.Yaw, 0);
            var mark = FightMark.Put(Man, FoeKind.Coach, found, man.Name, man.Level + 1);
            mark.Home = () => seat;
            mark.Done = end => { if (end != FightEnd.Fled) runner.Ui.Toast(end == FightEnd.Won ? $"{man.Name}: “{Okey.Core.Lang.T("Elin ağırmış. Bugünlük yeter.")}”" : $"{man.Name}: “{Okey.Core.Lang.T("Gardını indirme. Yine gel, çalışırız.")}”"); };
            var act = Man.Frame.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = $"{man.Name}  ·  yumruk antrenmanı  {man.Level + 1}/5";
            act.Available = () => Man != null && !FightMark.Holds(Man);
            act.Use = () => CityFight.Current.Start(mark);
        }

        void Clear()
        {
            Man?.Free();
            Man = null;
            index = -1;
        }

        void OnDisable() => Clear();

        void Update()
        {
            if (!HouseMode.Eye || !HouseMode.Eye.isActiveAndEnabled || !CareerMode.Active || S == null) { if (Man != null) Clear(); return; }
            if (HouseHud.Paused || Man != null && FightMark.Holds(Man)) return;
            var view = HouseMode.Eye.transform.position;
            if (Time.time >= scan) { Find(view); scan = Time.time + .45f; }
            if (Man == null || !Man.Frame) return;
            var d = view - Man.Frame.position;
            d.y = 0;
            if (d.sqrMagnitude is > .01f and < 49) Man.Frame.rotation = Quaternion.RotateTowards(Man.Frame.rotation, Quaternion.LookRotation(d), Time.deltaTime * 190);
            Man.Look = d.sqrMagnitude < 25 ? view : null;
            Man.Tick(Time.deltaTime, 0);
        }
    }
}
