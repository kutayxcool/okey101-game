namespace Okey.Core.Career
{
    // Ev: katalogdan telefonla sipariş, teslim süresi ve evcil hayvanlar.
    public sealed partial class CareerState
    {
        public const int OrderUntil = 22 * 60; // dükkânlar bu saatten sonra telefona bakmaz

        /// <summary>Siparişin eve gelip kurulmasına kadar geçen oyun dakikası.</summary>
        public static int DeliveryMinutes(int id) => CareerGoods.All[id].Kind switch
        {
            GoodsKind.Repair => 120,
            GoodsKind.Furniture or GoodsKind.Car => 60,
            _ => 30
        };

        public bool CanBuy(int id, out string reason)
        {
            reason = (uint)id >= CareerGoods.All.Length ? "Böyle bir eşya yok."
                : !Running ? "Kariyer bitti."
                : Owns(id) ? "Bu zaten sende var."
                : Data.money < PriceOfGoods(id) ? "Cebinde o kadar para yok." : null;
            return reason == null;
        }

        public bool CanOrder(int id, out string reason)
        {
            if (!CanBuy(id, out reason)) return false;
            if (Place != CareerPlace.Home || Seated) reason = "Sipariş evdeki telefondan verilir.";
            else if (Data.minute >= OrderUntil) reason = "Dükkânlar 22:00'de kapanıyor. Sabah ara.";
            return reason == null;
        }

        /// <summary>Telefonla sipariş: para ödenir, teslimat ve ustalık süresi saate eklenir.</summary>
        public bool Order(int id, out string reason)
        {
            if (!CanOrder(id, out reason) || !Buy(id, out reason)) return false;
            Data.minute += DeliveryMinutes(id);
            return true;
        }

        /// <summary>Kedi ya da köpek sevildi. Günün ilk sevgisi mahallede iyi konuşulur: +1 ün.</summary>
        public int StrokePet()
        {
            if (!Running || !Owns(CareerGoods.Cat) && !Owns(CareerGoods.Dog) || Data.petDay == Data.day + 1) return 0;
            Data.petDay = Data.day + 1;
            Do(Deed.PetLove);
            AddFame(1);
            return 1;
        }
    }
}
