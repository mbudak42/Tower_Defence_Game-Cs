using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using System.Security.Cryptography.X509Certificates;

// LÜTFEN BU NAMESPACE ADINI KENDİ PROJE ADINIZLA (Tower_Defance_Game) KONTROL EDİN!
namespace Tower_Defance_Game
{

    // =============================================================================
    // DUSMAN SINIFLARI - Kalıtım ve Kapsülleme
    // =============================================================================

    public abstract class Dusman
    {
        // KAPSULLEME: Auto-Implemented Properties (Sadece getter/init)
        public string Ad { get; private set; }
        public float MaxCan { get; private set; }
        public float OrijinalHiz { get; private set; }
        public int Zirh { get; private set; }
        public int Odul { get; private set; }
        public int HasarMiktari { get; private set; }
        public bool Ucan { get; private set; }

        // KAPSULLEME: Can için özel getter/setter (değerin 0'dan küçük olmamasını sağlar)
        private float _can;
        public float Can
        {
            get => _can;
            set => _can = Math.Max(0.0f, value);
        }

        // Oyun İçi Durumlar
        public double X { get; set; }
        public double Y { get; set; }
        public int HedefNoktaIndex { get; set; } = 1;
        public double YavaslamaSuresi { get; private set; } = 0.0;
        private double _anlikHiz;
        public double Hiz => _anlikHiz; // Anlık Hızı döndürür

        public Dusman(string ad, float can, float hiz, int zirh, int odul, int hasarMiktari, bool ucan)
        {
            Ad = ad;
            MaxCan = can;
            Can = can;
            OrijinalHiz = hiz;
            _anlikHiz = hiz;
            Zirh = zirh;
            Odul = odul;
            HasarMiktari = hasarMiktari;
            Ucan = ucan;
        }

        public void Yavaslat(double oran, double sure)
        {
            // Mevcut yavaşlama süresi yenisinden kısaysa veya yoksa uygula
            if (sure > YavaslamaSuresi)
            {
                _anlikHiz = OrijinalHiz * (1.0 - oran);
                YavaslamaSuresi = sure;
            }
        }

        public void Guncelle(double deltaTime)
        {
            if (YavaslamaSuresi > 0)
            {
                YavaslamaSuresi -= deltaTime;
                if (YavaslamaSuresi <= 0)
                {
                    _anlikHiz = OrijinalHiz; // Hızı normale döndür
                }
            }
        }

        // SOYUTLAMA
        public abstract string OzelYetenek();
    }

    // SOMUT DÜŞMAN SINIFLARI
    public class Goblin : Dusman
    {
        public Goblin(int idNo) :
            base($"Goblin-{idNo}", can: 50, hiz: 50, zirh: 0, odul: 10, hasarMiktari: 5, ucan: false)
        { }

        public override string OzelYetenek() => "Standart saldırı";
    }

    public class Sovalye : Dusman
    {
        public Sovalye(int idNo) :
            base($"Sovalye-{idNo}", can: 75, hiz: 25, zirh: 50, odul: 20, hasarMiktari: 10, ucan: false)
        { }

        public override string OzelYetenek() => $"Zırh Savunması: {Zirh} zırh değeri";
    }

    public class Ejderha : Dusman
    {
        public Ejderha(int idNo) :
            base($"Ejderha-{idNo}", can: 50, hiz: 75, zirh: 0, odul: 15, hasarMiktari: 5, ucan: true)
        { }

        public override string OzelYetenek() => "Uçma Yeteneği: Topçu Kulesi hedef alamaz.";
    }


    // =============================================================================
    // KULE SINIFLARI - Kalıtım ve Polimorfizm
    // =============================================================================

    public abstract class Kule
    {
        public string Ad { get; protected set; }
        public int Hasar { get; protected set; }
        public int Menzil { get; protected set; }
        public double AtisHizi { get; protected set; }
        public int Maliyet { get; protected set; }
        public double BeklemeSuresi { get; set; } = 0.0;

        // WPF Tarafında Kulenin Pozisyonunu Tutmak İçin Yardımcı Sınıf
        public class KuleKonum
        {
            public Kule Nesne { get; set; }
            public double X { get; set; }
            public double Y { get; set; }
        }

        public Kule(string ad, int hasar, int menzil, double atisHizi, int maliyet)
        {
            Ad = ad;
            Hasar = hasar;
            Menzil = menzil;
            AtisHizi = atisHizi;
            Maliyet = maliyet;
        }

        // POLİMORFİZM ve SOYUTLAMA
        public abstract void AtesEt(Dusman hedef, Action<string> logFonksiyonu, List<Dusman> tumDusmanlar = null, Dictionary<Dusman, (double x, double y)> koordinatlar = null);

        // ÖNCEKİ HATALARI ÇÖZEN İSİMLENDİRİLMİŞ TUPLE METODU
        public List<(Dusman dusman, double ussMesafesi)> MenzildekileriBul(List<Dusman> dusmanlarListesi, double kuleX, double kuleY, Dictionary<Dusman, (double x, double y)> dusmanKoordinatlari)
        {
            // Tuple isimlendirmesini açıkça belirtiyoruz.
            var menzildekiler = new List<(Dusman dusman, double ussMesafesi)>();
            double yolSonuX = 800;
            double yolSonuY = 400;

            foreach (var dusman in dusmanlarListesi)
            {
                if (dusmanKoordinatlari.ContainsKey(dusman))
                {
                    var (dx, dy) = dusmanKoordinatlari[dusman];
                    double mesafe = Math.Sqrt(Math.Pow(dx - kuleX, 2) + Math.Pow(dy - kuleY, 2));

                    if (mesafe <= Menzil)
                    {
                        double ussMesafesi = Math.Sqrt(Math.Pow(dx - yolSonuX, 2) + Math.Pow(dy - yolSonuY, 2));

                        // İSİMLENDİRİLMİŞ TUPLE EKLEME (Bu kısım kritik)
                        menzildekiler.Add((dusman: dusman, ussMesafesi: ussMesafesi));
                    }
                }
            }

            // Üsse en yakın olana göre sırala (üssMesafesi'ne göre)
            return menzildekiler.OrderBy(x => x.ussMesafesi).ToList();
        }

        // Zırh hasar azaltma formülünü uygular
        protected double HesaplaNetHasar(int tabanHasar, int zirh, double carpan = 1.0)
        {
            double zirhEtkisi = 1.0 - (zirh / (zirh + 100.0));
            return tabanHasar * carpan * zirhEtkisi;
        }
    }

    // SOMUT KULE SINIFLARI
    public class TaretKulesi : Kule
    {
        public TaretKulesi() :
            base(ad: "Taret Kulesi", hasar: 10, menzil: 150, atisHizi: 1.0, maliyet: 50)
        { }

        public override void AtesEt(Dusman hedef, Action<string> logFonksiyonu, List<Dusman> tumDusmanlar = null, Dictionary<Dusman, (double x, double y)> koordinatlar = null)
        {
            double carpan = (hedef is Sovalye) ? 0.5 : 1.0;

            double netHasar = HesaplaNetHasar(Hasar, hedef.Zirh, carpan);
            hedef.Can -= (float)netHasar;

            logFonksiyonu(
                $"{Ad} -> {hedef.Ad} | Taban Hasar: {Hasar}, Carpan: x{carpan} | " +
                $"Net Hasar: {netHasar:F1} | Kalan Can: {hedef.Can:F1}/{hedef.MaxCan}"
            );
        }
    }

    public class DondurmaKulesi : Kule
    {
        public DondurmaKulesi() :
            base(ad: "Dondurma Kulesi", hasar: 15, menzil: 120, atisHizi: 2.0, maliyet: 70)
        { }

        public override void AtesEt(Dusman hedef, Action<string> logFonksiyonu, List<Dusman> tumDusmanlar = null, Dictionary<Dusman, (double x, double y)> koordinatlar = null)
        {
            double netHasar = HesaplaNetHasar(Hasar, hedef.Zirh);
            hedef.Can -= (float)netHasar;

            hedef.Yavaslat(oran: 0.5, sure: 3.0);

            logFonksiyonu(
                $"{Ad} -> {hedef.Ad} | Net Hasar: {netHasar:F1} | Yavaslatma: %50 (3sn) | " +
                $"Kalan Can: {hedef.Can:F1}/{hedef.MaxCan}"
            );
        }
    }

    public class SahiKulesi : Kule
    {
        private const int EtkiYaricapi = 50;

        public SahiKulesi() :
            base(ad: "Sahi Kulesi", hasar: 20, menzil: 140, atisHizi: 3.0, maliyet: 75)
        { }

        public override void AtesEt(Dusman anaHedef, Action<string> logFonksiyonu, List<Dusman> tumDusmanlar, Dictionary<Dusman, (double x, double y)> koordinatlar)
        {
            if (anaHedef is Ejderha)
            {
                logFonksiyonu($"{Ad} ucan hedef tespit etti, ates etmedi.");
                return;
            }

            var (merkezX, merkezY) = koordinatlar[anaHedef];
            var vurduguDusmanlar = new List<string>();

            foreach (var d in tumDusmanlar)
            {
                if (d is Ejderha) continue;

                if (koordinatlar.ContainsKey(d))
                {
                    var (dx, dy) = koordinatlar[d];
                    double mesafe = Math.Sqrt(Math.Pow(dx - merkezX, 2) + Math.Pow(dy - merkezY, 2));

                    if (mesafe <= EtkiYaricapi)
                    {
                        double netHasar = HesaplaNetHasar(Hasar, d.Zirh);
                        d.Can -= (float)netHasar;
                        vurduguDusmanlar.Add($"{d.Ad}({netHasar:F1})");
                    }
                }
            }

            if (vurduguDusmanlar.Any())
            {
                logFonksiyonu(
                    $"{Ad} PATLAMA! | Merkez: {anaHedef.Ad} | " +
                    $"Etkilenenler: {string.Join(", ", vurduguDusmanlar)}"
                );
            }
            // else durumunu kaldırdık, çünkü hedef bulamazsa kule menzildekileri bul metodunda hedef seçmezdi.
            // Ancak, atış sıklığını sıfırladığı için bu log gereksiz.
        }
    }
}