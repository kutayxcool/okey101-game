using System.Collections;
using UnityEngine;
using Okey.Core;
using Okey.Core.Career;

namespace Okey.Game
{
    // Geliştirici testi (-okeyCareerPart eglence): boş masada başka oyun seçmek, cumartesi tombalası ve maç sonu.
    internal static partial class CareerShots
    {
        static IEnumerator SideTables()
        {
            var app = Bootstrap.Current;
            var ui = app.UI;
            var data = CareerMode.State.Data;
            yield return Shot("e_basla");
            foreach (var (venue, place) in new[] { (CareerVenue.Cicek, CareerPlace.Home), (CareerVenue.Beylerbeyi, CareerPlace.Beylerbeyi) })
            {
                if (picks != null && System.Array.IndexOf(picks, (int)venue) < 0) continue;
                if (place != CareerPlace.Home) yield return Arrive(place);
                int table = -1;
                for (int i = 0; i < Runner.Tables.Count && table < 0; i++) if (Runner.Tables[i].Venue == venue && Runner.Tables[i].Regular < 0) table = i;
                Check(table >= 0, $"{venue} boş masası {table}");
                foreach (int game in CareerState.SideGames(venue))
                {
                    data.day = 5;
                    data.minute = game == RoomRules.Tombala ? CareerState.NightFrom + 10 : 14 * 60;
                    data.money = 20000;
                    data.diceToday = 0;
                    ui.CareerSitPanel(table, game);
                    yield return new WaitForSecondsRealtime(.4f);
                    yield return Shot($"e_{(int)venue}_{game}_sayfa");
                    ui.CloseCareerPage();
                    Runner.Sit(table, 1000, game);
                    yield return Seated();
                    Check(CareerMode.AtTable && app.View != null && app.View.game == game, $"{RoomRules.GameNames[game]} açıldı");
                    yield return new WaitForSecondsRealtime(3);
                    yield return Shot($"e_{(int)venue}_{game}_masa");
                    if (game is RoomRules.BilekGuresi or RoomRules.Blof)
                    {
                        // Bir maç sonuna kadar: para, saat ve yeniden oynama aynı oyunda kalır.
                        Match.AutoplayHumans = true;
                        yield return Finish(app);
                        Match.AutoplayHumans = false;
                        long net = data.money - 20000;
                        Check(!CareerMode.State.Seated && net == (net > 0 ? 1000 * (RoomRules.SeatsFor(game) - 1) : -1000), $"maç bitti, net={net}, saat={CareerMode.State.Clock}");
                        yield return new WaitForSecondsRealtime(2);
                        yield return Shot($"e_{(int)venue}_{game}_sonuc");
                        if (game == RoomRules.BilekGuresi)
                        {
                            Check(Runner.Rematch(1000), "bir maç daha");
                            app.NewMatch(1000);
                            yield return new WaitForSecondsRealtime(2);
                            Check(app.View.game == game && CareerMode.State.Seated, "aynı oyunda yeni maç");
                        }
                    }
                    app.Leave();
                    yield return Seated();
                    Check(!CareerMode.AtTable, $"masadan kalkıldı, para={data.money}");
                }
            }
        }
    }
}
