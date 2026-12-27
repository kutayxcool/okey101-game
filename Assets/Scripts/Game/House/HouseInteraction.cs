using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Cue = Okey.Game.HouseSounds.Cue;

namespace Okey.Game
{
    internal sealed class HouseInteraction : MonoBehaviour
    {
        public static HouseInteraction Instance { get; private set; }
        public bool Busy { get; private set; }
        internal bool Lying => Busy && lying;
        /// <summary>Oturmadan önce durulan zemin (dünya uzayında).</summary>
        internal Vector3 Floor => standingPosition-Vector3.up*1.62f;
        /// <summary>Düzenleme sürerken bakılan yerlere dokunulmaz.</summary>
        internal static bool Idle;
        HouseWalker walker;
        Transform eye;
        Vector3 standingPosition;
        Quaternion standingRotation;
        HouseSpot current;
        bool lying, moving;
        float yaw, pitch, breath;
        readonly RaycastHit[] hits = new RaycastHit[32];
        const string SeatedPrompt = "[E] / [Boşluk] Kalk";
        string Rise => current.Leave!=null ? $"[E] / [Boşluk] {current.Leave}" : SeatedPrompt;

        internal void Setup(HouseWalker player,Camera camera,HouseLayout layout,HouseTv tv)
        {
            Instance=this;
            Idle=false;
            walker=player;
            eye=camera.transform;
            Bind(layout);
            Hinge(layout.FridgeDoor,-105,"Buzdolabını",false,layout.FridgeLight);
            screen=tv;
            BindTv(layout.TvBody);
        }

        HouseTv screen;
        /// <summary>Televizyonun gövdesine bakıp E ile açılır, kapanır.</summary>
        internal void BindTv(Transform body)
        {
            var power=body.gameObject.AddComponent<HouseInteractable>();
            power.DynamicPrompt=()=>screen.On ? "Televizyonu kapat" : "Televizyonu aç";
            power.Use=screen.Toggle;
        }

        /// <summary>Bir mekânın oturma yerlerini ve kapılarını çalışır hâle getirir (ev ve kariyerin diğer mekânları).</summary>
        internal void Bind(HouseLayout layout)
        {
            foreach (var seat in layout.Seats) BindSpot(seat,false);
            foreach (var bed in layout.Beds) BindSpot(bed,true);
            for (int i=0;i<layout.CabinetDoors.Count;i++)
                Hinge(layout.CabinetDoors[i],layout.CabinetOpenAngles[i],"Dolabı",false);
            for (int i=0;i<layout.Drawers.Count;i++)
                Drawer(layout.Drawers[i],layout.DrawerOpenOffsets[i]);
            for (int i=0;i<layout.RoomDoors.Count;i++)
            {
                var door=layout.RoomDoors[i];
                Hinge(door,layout.RoomDoorOpenAngles[i],"Kapıyı",true,null,layout.DoorPrompts.TryGetValue(door,out var say) ? say : null);
            }
            foreach (var door in layout.SwingDoors) DoubleDoor(door);
        }

        void OnDisable()
        {
            if (Instance==this) Instance=null;
        }

        void BindSpot(HouseSpot spot,bool bed)
        {
            var action=spot.Target.gameObject.AddComponent<HouseInteractable>();
            action.Prompt=spot.Prompt;
            var machine=spot.Machine;
            if (machine) action.DynamicPrompt=()=>machine.PromptAt(spot.Target);
            // Eşya taşınabilir: göz yeri hedefe göre saklanır, oturulduğu an hesaplanır.
            var place=spot.Target;
            var at=place.InverseTransformPoint(spot.EyePos);
            var turn=Quaternion.Inverse(place.rotation)*Quaternion.Euler(spot.EyeEuler);
            var glass=!bed && !machine && HouseMode.Layout!=null ? HouseMode.Layout.TvScreen : null;
            // Baştan televizyona bakan koltuk, taşındıktan sonra da onu arar.
            bool watches=glass && Vector3.Angle(glass.position-spot.EyePos,Quaternion.Euler(spot.EyeEuler)*Vector3.forward)<4;
            action.Use=()=>
            {
                if (machine && !machine.CanSitAt(spot.Target)) return;
                var now=spot;
                now.EyePos=place.TransformPoint(at);
                var look=place.rotation*turn;
                if (watches && glass && HomeDecor.Watch(now.EyePos,look*Vector3.forward,glass.position) is { } to) look=Quaternion.LookRotation(to);
                now.EyeEuler=look.eulerAngles;
                Sit(now,bed);
            };
        }

        void LateUpdate()
        {
            if (HouseHud.Paused || moving || !walker.enabled) return;
            if (Idle || CityFight.On) { HouseHud.Focus(false); HouseHud.SetPrompt(""); return; }
            var keys=Keyboard.current;
            bool use=keys!=null && keys.eKey.wasPressedThisFrame;
            if (Busy && current.Machine)
            {
                // Makine başında: E kalkar (makaralar durunca), kalan tuşlar makinenindir.
                HouseHud.Focus(false);
                if (use && current.Machine.Idle) { Stand(); return; }
                current.Machine.Drive(keys);
                var turn=(Mouse.current?.delta.ReadValue() ?? Vector2.zero)*Bootstrap.Current.settings.sensitivity;
                yaw=Mathf.Clamp(yaw+turn.x,-75,75);
                pitch=Mathf.Clamp(pitch-turn.y,-32,38);
                eye.SetPositionAndRotation(current.EyePos,Quaternion.Euler(Mathf.DeltaAngle(0,current.EyeEuler.x)+pitch,current.EyeEuler.y+yaw,0));
                return;
            }
            if (Busy)
            {
                // Otururken de sehpadaki eşyalar (sigara, çakmak, küllük, kumanda…) kalkmadan alınır:
                // bakılan bir eşya varsa E onu kullanır; yoksa E ya da Boşluk kalkar.
                var reach=lying ? null : FindTarget();
                if (reach && reach.transform==current.Target) reach=null;
                if (keys!=null && keys.spaceKey.wasPressedThisFrame || use && !reach)
                {
                    Stand();
                    return;
                }
                HouseHud.Focus(reach);
                // Kariyerde yatakta F ile sabaha kadar uyunur.
                bool canSleep=lying && CareerMode.Active;
                HouseHud.SetPrompt((reach ? "[E] "+reach.CurrentPrompt+"   ·   [Boşluk] Kalk"
                    : canSleep ? (TownLife.On && TownLife.Current.InBed ? "[F] Uyanık kal" : "[F] Sabaha kadar uyu")+"   ·   "+SeatedPrompt : Rise)+Zap("   ·   "));
                if (canSleep && keys!=null && keys.fKey.wasPressedThisFrame)
                {
                    CareerMode.Sleep();
                    return;
                }
                if (use && reach)
                {
                    reach.Use?.Invoke();
                    return;
                }
                var delta=(Mouse.current?.delta.ReadValue() ?? Vector2.zero)*Bootstrap.Current.settings.sensitivity;
                yaw=Mathf.Clamp(yaw+delta.x,-70,70);
                float basePitch=Mathf.DeltaAngle(0,current.EyeEuler.x);
                pitch=Mathf.Clamp(pitch-delta.y,-40,40);
                breath+=Time.deltaTime*1.45f;
                eye.SetPositionAndRotation(current.EyePos+Vector3.up*(lying ? .008f*Mathf.Sin(breath) : 0),
                    Quaternion.Euler(Mathf.Clamp(basePitch+pitch,-89,89),current.EyeEuler.y+yaw,0));
                return;
            }
            var target=FindTarget();
            Seen=target ? target.CurrentPrompt : null;
            HouseHud.Focus(target);
            string stop=target && target.Blocked!=null ? target.Blocked() : null;
            float wait=target && target.Hold!=null && stop==null ? target.Hold() : 0;
            if (stop!=null) use=false;
            HouseHud.SetPrompt(target ? stop ?? (target.Use==null ? target.CurrentPrompt : (wait>0 ? "[E] basılı tut · " : "[E] ")+target.CurrentPrompt)+Zap("   ·   ") : Zap(""));
            if (wait<=0)
            {
                // Sataşmanın halkasını CityFight doldurur.
                if (!CityFight.Current || CityFight.Current.Offer==null) HouseHud.Progress(0);
                held=0;
                if (use && target) target.Use?.Invoke();
                return;
            }
            // Basılı tutulan iş: başka yere bakınca ya da tuş bırakılınca baştan başlar.
            if (Holding is { } forced ? !forced : keys==null || !keys.eKey.isPressed || target!=holding && held>0 && !use) held=0;
            else if (use || Holding==true || target==holding && (held>0 || again)) held+=Time.deltaTime;
            again=held>0;
            holding=target;
            HouseHud.Progress(held/wait);
            if (held<wait) return;
            held=0;
            target.Use?.Invoke();
        }

        // Televizyona bakana kumandanın tuşları da yazılır.
        string Zap(string gap) => screen && screen.Hint is { } keys ? gap+keys : CityFight.Current && CityFight.Current.Offer is { } dare ? gap+dare : "";

        HouseInteractable holding;
        float held;
        /// <summary>Şu an basılı tutularak yapılan iş ve ilerlemesi (0–1).</summary>
        internal HouseInteractable Working(out float part)
        {
            part=held>0 && holding ? held/Mathf.Max(.01f,holding.Hold?.Invoke() ?? 1) : 0;
            return held>0 ? holding : null;
        }
        bool again; // iş bitti, tuş hâlâ basılı: aynı yerdeyse sıradakine geçer
        /// <summary>Denemelerde E'nin basılı tutulması.</summary>
        internal bool? Holding;

        /// <summary>Şu an bakılan nesne (denemeler için).</summary>
        internal HouseInteractable Aimed()=>FindTarget();

        /// <summary>Şu an bakılan nesnenin yazısı (denemeler için).</summary>
        internal string Seen { get; private set; }

        HouseInteractable FindTarget()
        {
            int n=Physics.RaycastNonAlloc(eye.position,eye.forward,hits,2.3f,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide);
            float nearest=float.PositiveInfinity;
            HouseInteractable result=null;
            for (int i=0;i<n;i++)
            {
                var hit=hits[i];
                if (hit.distance>=nearest || hit.collider.transform.IsChildOf(transform)) continue;
                var action=hit.collider.GetComponentInParent<HouseInteractable>();
                if (action && (!action.isActiveAndEnabled || action.Available?.Invoke()==false)) continue;
                if (!action && hit.collider.isTrigger) continue;
                // A solid surface without an action still occludes objects behind it.
                nearest=hit.distance;
                result=action;
            }
            return result;
        }

        void Sit(HouseSpot spot,bool bed)
        {
            if (Busy || HouseHud.Paused) return;
            Busy=true;
            walker.InputEnabled=false;
            standingPosition=eye.position;
            standingRotation=eye.rotation;
            current=spot;
            lying=bed;
            yaw=pitch=breath=0;
            StartCoroutine(MoveView(spot.EyePos,Quaternion.Euler(spot.EyeEuler),true));
        }

        /// <summary>Koltuk olmayan bir yere (konteyner gibi) gözünü taşır; kalkınca eski yerine döner.</summary>
        internal void Hide(HouseSpot spot)=>Sit(spot,false);

        internal void Stand()
        {
            if (!Busy || moving) return;
            if (current.Machine) current.Machine.Left();
            StartCoroutine(MoveView(standingPosition,standingRotation,false));
        }

        IEnumerator MoveView(Vector3 end,Quaternion rotation,bool sit)
        {
            moving=true;
            HouseHud.Focus(false);
            HouseHud.SetPrompt("");
            var from=eye.position;
            var start=eye.rotation;
            for (float t=0;t<1;)
            {
                yield return null;
                if (HouseHud.Paused) continue;
                t=Mathf.Min(1,t+Time.deltaTime/.48f);
                float u=Mathf.SmoothStep(0,1,t);
                eye.SetPositionAndRotation(Vector3.Lerp(from,end,u),Quaternion.Slerp(start,rotation,u));
            }
            moving=false;
            Busy=sit;
            walker.InputEnabled=!sit;
            HouseHud.SetPrompt(sit && !current.Machine ? Rise : "");
            if (sit && current.Machine) current.Machine.SatDown(current);
        }

        // The XZ projection of the upright capsule is a circle. Sweep the entire
        // leaf, including the broken panels, with a margin for angular sampling.
        bool Blocked(Transform door,float from,float to,float side,float width=.83f)
        {
            // Oyuncunun yeri kanadın değil kasanın uzayında ölçülür; kanat dönerken açı iki kez sayılmasın.
            var point=door.parent.InverseTransformPoint(transform.position)-door.localPosition;
            point.y=0;
            int steps=Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(to-from)/3));
            for (int i=0;i<=steps;i++)
            {
                var local=Quaternion.Euler(0,-Mathf.Lerp(from,to,(float)i/steps),0)*point;
                local.x-=side*Mathf.Clamp(local.x*side,0,width);
                if (local.sqrMagnitude<.31f*.31f) return true;
            }
            return false;
        }

        void Hinge(Transform pivot,float angle,string label,bool room,Light fridge=null,(string open,string close)? say=null)
        {
            var action=pivot.gameObject.AddComponent<HouseInteractable>();
            var source=HouseSounds.Source(pivot);
            var motor=fridge ? HouseSounds.Source(pivot.parent) : null;
            var initial=pivot.localEulerAngles;
            float yawNow=Mathf.DeltaAngle(0,initial.y);
            float side=-Mathf.Sign(angle);
            bool open=Mathf.Abs(yawNow)>1, running=false;
            action.Available=()=>!running;
            action.DynamicPrompt=()=>say is { } own ? open ? own.close : own.open : label+(open ? " kapat" : " aç");
            action.Use=()=>
            {
                if (running) return;
                float goal=open ? 0 : angle;
                if (room && Blocked(pivot,yawNow,goal,side)) return;
                StartCoroutine(Swing(goal));
            };

            IEnumerator Swing(float goal)
            {
                running=true;
                float start=yawNow;
                if (fridge && !open)
                {
                    fridge.enabled=true;
                    HouseSounds.Loop(motor,Cue.Hum,.14f);
                }
                if (!fridge) HouseSounds.Play(source,Cue.Creak,.33f);
                for (float t=0;t<1;)
                {
                    yield return null;
                    if (HouseHud.Paused) continue;
                    t=Mathf.Min(1,t+Time.deltaTime/.47f);
                    float next=Mathf.Lerp(start,goal,Mathf.SmoothStep(0,1,t));
                    if (room && Blocked(pivot,yawNow,next,side)) break;
                    yawNow=next;
                    pivot.localRotation=Quaternion.Euler(initial.x,yawNow,initial.z);
                }
                open=Mathf.Abs(yawNow)>1;
                if (fridge && !open)
                {
                    fridge.enabled=false;
                    motor.Stop();
                    HouseSounds.Play(source,Cue.Seal,.6f);
                }
                running=false;
            }
        }

        // İki yana da açılan çift kanatlı kapı: iki kanat birlikte, oyuncudan uzağa doğru açılır.
        void DoubleDoor(Transform frame)
        {
            const float Angle=88, Width=.655f;
            Transform left=frame.Find("Sol menteşe"), right=frame.Find("Sağ menteşe");
            var action=frame.gameObject.AddComponent<HouseInteractable>();
            var source=HouseSounds.Source(frame);
            float yawNow=0; // artı: yerel +Z'ye (içeri), eksi: dışarı
            bool running=false;
            bool Open()=>Mathf.Abs(yawNow)>1;
            bool Hit(float from,float to)=>Blocked(left,-from,-to,1,Width) || Blocked(right,from,to,-1,Width);
            action.Available=()=>!running;
            action.DynamicPrompt=()=>Open() ? "Kapıyı kapat" : "Kapıyı aç";
            action.Use=()=>
            {
                if (running) return;
                float goal=Open() ? 0 : frame.InverseTransformPoint(transform.position).z<0 ? Angle : -Angle;
                if (!Hit(yawNow,goal)) StartCoroutine(Swing(goal));
            };

            IEnumerator Swing(float goal)
            {
                running=true;
                float start=yawNow;
                HouseSounds.Play(source,Cue.Creak,.33f);
                for (float t=0;t<1;)
                {
                    yield return null;
                    if (HouseHud.Paused) continue;
                    t=Mathf.Min(1,t+Time.deltaTime/.55f);
                    float next=Mathf.Lerp(start,goal,Mathf.SmoothStep(0,1,t));
                    if (Hit(yawNow,next)) break;
                    yawNow=next;
                    left.localRotation=Quaternion.Euler(0,-yawNow,0);
                    right.localRotation=Quaternion.Euler(0,yawNow,0);
                }
                running=false;
            }
        }

        static void Drawer(Transform drawer,Vector3 offset)
        {
            var action=drawer.gameObject.AddComponent<HouseInteractable>();
            var source=HouseSounds.Source(drawer);
            var closed=drawer.localPosition;
            // Dresser drawer origins share the same local depth, including the ajar one.
            closed.z=0;
            bool open=drawer.localPosition.z>.01f, running=false;
            action.Available=()=>!running;
            action.DynamicPrompt=()=>open ? "Çekmeceyi kapat" : "Çekmeceyi aç";
            action.Use=()=>{ if (!running) action.StartCoroutine(Slide()); };
            IEnumerator Slide()
            {
                running=true;
                var start=drawer.localPosition;
                var end=open ? closed : closed+offset;
                HouseSounds.Play(source,Cue.Scrape);
                for (float t=0;t<1;)
                {
                    yield return null;
                    if (HouseHud.Paused) continue;
                    t=Mathf.Min(1,t+Time.deltaTime/.38f);
                    drawer.localPosition=Vector3.Lerp(start,end,Mathf.SmoothStep(0,1,t));
                }
                open=!open;
                running=false;
            }
        }
    }
}
