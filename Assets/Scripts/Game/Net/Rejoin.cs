using System.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Okey.Game
{
    // Bağlantısı kopan oyuncu masaya kendiliğinden döner: masa ekranda durur, aynı adrese ya da masa koduna yeniden bağlanılır.
    // Koltuğu sunucuda bekler (Match.Away.cs); aynı ad ve anahtarla gelen eski koltuğuna, elindeki taşlara oturur.
    internal sealed class Rejoin : MonoBehaviour
    {
        const float Patience = 80, EachTry = 9;
        Bootstrap app;
        NetworkManager manager;
        bool online, landed;
        string code, refused;
        float until;

        internal bool On { get; private set; }
        internal int Tries { get; private set; }
        internal int Left => Mathf.Max(0, Mathf.CeilToInt(until - Time.realtimeSinceStartup));

        internal static Rejoin Attach(Bootstrap app, NetworkManager manager)
        {
            var r = app.gameObject.AddComponent<Rejoin>();
            r.app = app;
            r.manager = manager;
            return r;
        }

        internal void Begin(bool wasOnline, string tableCode)
        {
            On = true;
            Tries = 0;
            refused = null;
            online = wasOnline;
            code = tableCode;
            until = Time.realtimeSinceStartup + Patience;
            Debug.Log("OKEY rejoin start");
            app.ui?.ShowRejoin(this);
            StartCoroutine(Run());
        }

        /// <summary>Deneme sürerken bağlantı düştü; neden doluysa kapı kapanmıştır, yeniden denenmez.</summary>
        internal void Dropped(string why) { if (why != null) refused = why; }
        internal void Landed() => landed = true;

        internal void Stop()
        {
            if (!On) return;
            On = false;
            StopAllCoroutines();
            app.ui?.HideRejoin();
        }

        IEnumerator Run()
        {
            var transport = GetComponent<UnityTransport>();
            while (refused == null && Time.realtimeSinceStartup < until)
            {
                Tries++;
                if (manager.IsListening && !manager.ShutdownInProgress) manager.Shutdown();
                while (manager.IsListening || manager.ShutdownInProgress) yield return null;
                yield return new WaitForSecondsRealtime(Tries == 1 ? .4f : 1.6f);
                landed = false;
                if (online)
                {
                    var join = RelayConnector.JoinAsync(transport, code);
                    while (!join.IsCompleted) yield return null;
                    if (join.IsFaulted)
                    {
                        // Kod artık bilinmiyorsa kurucu masayı kapatmıştır; öteki hatalarda internet henüz gelmemiştir.
                        if (RelayConnector.Describe(join.Exception) == RelayConnector.BadCode) refused = "Kurucu masayı kapattı.";
                        continue;
                    }
                }
                if (!manager.StartClient()) continue;
                float give = Time.realtimeSinceStartup + EachTry;
                while (!landed && refused == null && manager.IsListening && Time.realtimeSinceStartup < give) yield return null;
                if (!landed) continue;
                On = false;
                Debug.Log($"OKEY rejoin done tries={Tries}");
                app.ui?.HideRejoin();
                app.Toast("Masaya geri döndün, kaldığın yerden devam.");
                yield break;
            }
            string why = refused ?? "Masaya geri bağlanılamadı.";
            On = false;
            app.ui?.HideRejoin();
            app.Leave(why);
        }
    }
}
