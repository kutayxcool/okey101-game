using System;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>
    /// Kariyerde oturulabilen bir masa. Oyuncu Spot'a bakıp E'ye basar; oyun masası dünya merkezine kurulurken
    /// ev kökü, At noktası merkeze gelecek şekilde kaydırılır (HouseMode.Suspend).
    /// </summary>
    internal sealed class CareerTable
    {
        public int Game, Variant; // çeşit: bilardoda sekiz top/üç bant, dartta 301/501
        public CareerVenue Venue;
        public Transform Spot;
        public Vector3 At;          // oyun masasının merkezi ve yönü, ev kökünün yerelinde
        public float Yaw;
        public Action<bool> Clear;  // oturunca çevredeki dekoru kaldırır, kalkınca geri koyar
        public int Regular = -1;    // masada oturan müdavim (CareerRegulars.All sırası)
        public Bout Bout;           // sıradan bahis masası değilse hangi özel maç oynanır (şampiyona, koğuş, düello)
        public Func<string> Prompt; // özel maç masasının yazısı
    }
}
