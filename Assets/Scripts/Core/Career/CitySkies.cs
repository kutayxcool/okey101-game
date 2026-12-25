using System;

namespace Okey.Core.Career
{
    /// <summary>
    /// RichCity'nin havası: yalnız güne ve saate bağlıdır, ortak mahallede herkes aynı yağmuru görür. İlk gün hep açıktır.
    /// Yağmur iki üç saat sürer, sis sabahladır; ikisi de yavaşça gelir, yavaşça gider.
    /// </summary>
    public static class CitySkies
    {
        public enum Kind { Clear, Cloudy, Rain, Fog }

        const float Ease = 25; // dakika: başlayıp bitmesi bu kadar sürer

        static uint Mix(int day, int salt)
        {
            uint h = (uint)(day * 374761393 + salt * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }

        /// <summary>O günün havası. Dört günde bir kadar yağmur, altı günde bir kadar sis.</summary>
        public static Kind Of(int day)
        {
            if (day <= 1) return Kind.Clear;
            uint d = Mix(day, 1) % 100;
            return d < 26 ? Kind.Rain : d < 42 ? Kind.Fog : d < 62 ? Kind.Cloudy : Kind.Clear;
        }

        /// <summary>Yağışın ya da sisin başlangıç ve bitişi, günün dakikası.</summary>
        public static (float from, float to) Span(int day)
        {
            switch (Of(day))
            {
                case Kind.Rain:
                    float from = 9 * 60 + Mix(day, 2) % (11 * 60);
                    return (from, from + 130 + Mix(day, 3) % 110);
                case Kind.Fog: return (6 * 60, 10 * 60 + Mix(day, 2) % 90);
                default: return (0, 0);
            }
        }

        static float Level(int day, float minute, Kind kind)
        {
            if (Of(day) != kind) return 0;
            var (from, to) = Span(day);
            return Math.Max(0, Math.Min(1, Math.Min(minute - from, to - minute) / Ease));
        }

        /// <summary>0 kuru, 1 sağanak.</summary>
        public static float Rain(int day, float minute) => Level(day, minute, Kind.Rain);
        /// <summary>0 açık, 1 göz gözü görmez.</summary>
        public static float Fog(int day, float minute) => Level(day, minute, Kind.Fog);

        /// <summary>Yolun ıslaklığı: yağmurla ıslanır, dinince bir buçuk saatte kurur.</summary>
        public static float Wet(int day, float minute)
        {
            if (Of(day) != Kind.Rain) return 0;
            var (from, to) = Span(day);
            return minute < from ? 0 : minute <= to ? Math.Min(1, (minute - from) / Ease) : Math.Max(0, 1 - (minute - to) / 90);
        }

        /// <summary>Bulutluluk, 0–1: yağmurdan önce toplanır.</summary>
        public static float Cloud(int day, float minute)
        {
            switch (Of(day))
            {
                case Kind.Cloudy: return .55f;
                case Kind.Rain:
                    var (from, to) = Span(day);
                    return Math.Max(.25f, Math.Min(1, 1 - Math.Max(from - minute, minute - to) / 90));
                default: return 0;
            }
        }
    }
}
