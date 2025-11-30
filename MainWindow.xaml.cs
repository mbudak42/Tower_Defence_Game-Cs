using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.IO;
using System.Windows.Media.Imaging;

// LÜTFEN NAMESPACE ADININ Tower_Defance_Game OLDUĞUNDAN EMİN OLUN
namespace Tower_Defance_Game
{
    // Kule sınıfı GameElement.cs dosyasında olduğu için buraya 'using' eklemiyoruz, 
    // ancak WPF projesinde aynı namespace içinde oldukları için doğrudan görünürler.
    using KuleKonum = Kule.KuleKonum;

    public partial class MainWindow : Window
    {
        // --- OYUN AYARLARI VE SABİTLER ---
        private const int BASLANGIC_CAN = 100;
        private const int BASLANGIC_PARA = 200;

        private readonly (double X, double Y)[] YOL_KOORDINATLARI = new[]
        {
            (0.0, 100.0), (150.0, 100.0), (150.0, 300.0), (400.0, 300.0),
            (400.0, 100.0), (650.0, 100.0), (650.0, 400.0), (800.0, 400.0)
        };

        // --- OYUN DURUMU ---
        private int Can;
        private int Para;
        private int DalgaNo;
        private bool OyunBitti = false;
        private string SeciliKuleTipi = null;
        private double Sayac = 0.0;
        private double SpawnTimer = 0.0;

        private List<Dusman> Dusmanlar = new List<Dusman>();
        private List<KuleKonum> Kuleler = new List<KuleKonum>();
        private List<Dusman> BekleyenDusmanlar = new List<Dusman>();
        private List<string> GunlukMesajlari = new List<string>();

        private DispatcherTimer GameTimer;
        private StreamWriter LogDosyasi;
        private readonly double DeltaTime = 0.03;

        public MainWindow()
        {
            InitializeComponent(); // XAML öğelerini C# koduna bağlar. (Çok kritik!)
            BaslangicAyarlariKur();
            OyunDongusuBaslat();
        }

        private void BaslangicAyarlariKur()
        {
            Can = BASLANGIC_CAN;
            Para = BASLANGIC_PARA;
            DalgaNo = 0;

            try
            {
                LogDosyasi = new StreamWriter("savunma_gunlugu.txt", false, System.Text.Encoding.UTF8);
            }
            catch (IOException ex)
            {
                MessageBox.Show($"Log dosyası açılamadı: {ex.Message}");
            }

            Logla("Simülasyon Başladı. Tema: 'Fantastik Kule Savunması'.");
            Logla($"Başlangıç Can: {Can}, Para: {Para}");

            ArayuzuGuncelle();
            CizimAlaniKur(); // Yol dokusunu eklemek için çağrılır
        }

        private void CizimAlaniKur()
        {
            // XAML'de tanımladığımız ImageBrush'ı bul ve kullan
            Brush yolFircasi = (Brush)this.FindResource("YolDokusuFircasi");

            // Harita Yolunu Çiz
            Polyline yolCizimi = new Polyline
            {
                Stroke = yolFircasi, // Yüklenen fırçayı Stroke olarak kullan
                StrokeThickness = 50,
                StrokeLineJoin = PenLineJoin.Round
            };

            foreach (var (x, y) in YOL_KOORDINATLARI)
            {
                yolCizimi.Points.Add(new Point(x, y));
            }

            OyunAlaniCanvas.Children.Add(yolCizimi);
            Panel.SetZIndex(yolCizimi, 0); // En arkada
        }

        private void OyunDongusuBaslat()
        {
            GameTimer = new DispatcherTimer();
            GameTimer.Interval = TimeSpan.FromSeconds(DeltaTime);
            GameTimer.Tick += OyunDongusu;
            GameTimer.Start();
        }

        private void OyunDongusu(object sender, EventArgs e)
        {
            if (OyunBitti)
            {
                GameTimer.Stop();
                return;
            }

            // ... (Oyun Mantığı - Kopyaladığınız eski kod bloğu buraya gelecek) ...

            // 0. SAYAÇ GÜNCELLEME
            Sayac += DeltaTime;
            lblSayac.Content = $"⏱️ Sayaç: {Math.Floor(Sayac)}s";

            // 1. Düşman Doğurma (Spawn)
            if (BekleyenDusmanlar.Any() && SpawnTimer >= 2.0)
            {
                var yeniDusman = BekleyenDusmanlar.First();
                BekleyenDusmanlar.RemoveAt(0);

                yeniDusman.X = YOL_KOORDINATLARI[0].X;
                yeniDusman.Y = YOL_KOORDINATLARI[0].Y;
                yeniDusman.HedefNoktaIndex = 1;
                Dusmanlar.Add(yeniDusman);

                Logla($"Düşman {yeniDusman.Ad} sahaya girdi.");
                SpawnTimer = 0;
            }

            if (BekleyenDusmanlar.Any())
            {
                SpawnTimer += DeltaTime;
            }

            // 2. Düşman Hareketi
            var silinecekDusmanlar = new List<Dusman>();

            foreach (var d in Dusmanlar)
            {
                d.Guncelle(DeltaTime);

                var hedefX = YOL_KOORDINATLARI[d.HedefNoktaIndex].X;
                var hedefY = YOL_KOORDINATLARI[d.HedefNoktaIndex].Y;

                var dx = hedefX - d.X;
                var dy = hedefY - d.Y;
                var mesafe = Math.Sqrt(Math.Pow(dx, 2) + Math.Pow(dy, 2));

                if (mesafe > 0)
                {
                    var hareket = d.Hiz * DeltaTime;
                    if (hareket >= mesafe)
                    {
                        d.X = hedefX;
                        d.Y = hedefY;
                        d.HedefNoktaIndex++;
                        if (d.HedefNoktaIndex >= YOL_KOORDINATLARI.Length)
                        {
                            Can -= d.HasarMiktari;
                            Logla($"{d.Ad} kaleye ulaştı! Hasar: {d.HasarMiktari}. Kalan Can: {Can}");
                            silinecekDusmanlar.Add(d);
                        }
                    }
                    else
                    {
                        d.X += (dx / mesafe) * hareket;
                        d.Y += (dy / mesafe) * hareket;
                    }
                }
            }

            // 3. Kule Atışları
            var dusmanKonumlari = Dusmanlar.ToDictionary(d => d, d => (d.X, d.Y));

            foreach (var kuleKonum in Kuleler)
            {
                var kuleObj = kuleKonum.Nesne;
                kuleObj.BeklemeSuresi -= DeltaTime;

                if (kuleObj.BeklemeSuresi <= 0)
                {
                    List<Dusman> hedefAdaylari = Dusmanlar;

                    if (kuleObj is SahiKulesi)
                    {
                        hedefAdaylari = Dusmanlar.Where(d => !d.Ucan).ToList();
                    }

                    var menzildekiler = kuleObj.MenzildekileriBul(hedefAdaylari, kuleKonum.X, kuleKonum.Y, dusmanKonumlari);

                    if (menzildekiler.Any())
                    {
                        // Tuple Ayrıştırma Hatası Çözümü (Item2 yerine isimli erişim)
                        var ilkOge = menzildekiler.First();
                        var hedef = ilkOge.dusman;

                        if (kuleObj is SahiKulesi sahiKulesi)
                        {
                            sahiKulesi.AtesEt(hedef, Logla, Dusmanlar, dusmanKonumlari);
                        }
                        else
                        {
                            kuleObj.AtesEt(hedef, Logla);
                        }
                        kuleObj.BeklemeSuresi = kuleObj.AtisHizi;
                    }
                }
            }

            // 4. Ölü Düşmanları Temizle
            foreach (var d in Dusmanlar.Where(d => d.Can <= 0).ToList())
            {
                Para += d.Odul;
                Logla($"{d.Ad} imha edildi. Ödül: {d.Odul}. Toplam Para: {Para}");
                silinecekDusmanlar.Add(d);
            }

            foreach (var d in silinecekDusmanlar.Distinct().ToList())
            {
                Dusmanlar.Remove(d);
            }

            // 5. Oyun Durumu Kontrolü
            if (Can <= 0)
            {
                OyunBitti = true;
                Logla("Kale çöktü. KAYBETTİNİZ.");
                MessageBox.Show("Kaleniz Ele Geçirildi!", "Oyun Bitti", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            ArayuzuGuncelle();
            OyunAlaniCizdir();
        }

        // ... (Kalan yardımcı metotlar buraya gelecek)
        private void ArayuzuGuncelle()
        {
            lblBilgi.Content = $"Altın: {Para}\nKale Canı: {Can}%\nDalga: {DalgaNo}";
        }

        private void OyunAlaniCizdir()
        {
            // Önceki çizimleri temizle (Yolu koruyarak)
            var yolCizimi = OyunAlaniCanvas.Children.OfType<Polyline>().FirstOrDefault();
            OyunAlaniCanvas.Children.Clear();
            if (yolCizimi != null)
            {
                OyunAlaniCanvas.Children.Add(yolCizimi);
            }
            else
            {
                CizimAlaniKur(); // Eğer yol silindiyse tekrar çiz
            }

            // Kuleleri Çiz
            const double KULE_TARGET_SIZE = 70;
            foreach (var kule in Kuleler)
            {
                var kuleImage = new Image
                {
                    Width = KULE_TARGET_SIZE,
                    Height = KULE_TARGET_SIZE,
                    Source = new BitmapImage(new Uri($"/assets/{KuleGorselAdi(kule.Nesne)}.png", UriKind.Relative))
                };
                Canvas.SetLeft(kuleImage, kule.X - KULE_TARGET_SIZE / 2);
                Canvas.SetTop(kuleImage, kule.Y - KULE_TARGET_SIZE / 2);
                OyunAlaniCanvas.Children.Add(kuleImage);
                Panel.SetZIndex(kuleImage, 10);
            }

            // Düşmanları Çiz
            const double DUSMAN_TARGET_SIZE = 50;
            foreach (var dusman in Dusmanlar)
            {
                // Düşman Görseli
                var dusmanImage = new Image
                {
                    Width = DUSMAN_TARGET_SIZE,
                    Height = DUSMAN_TARGET_SIZE,
                    Source = new BitmapImage(new Uri($"/assets/{DusmanGorselAdi(dusman)}.png", UriKind.Relative))
                };
                Canvas.SetLeft(dusmanImage, dusman.X - DUSMAN_TARGET_SIZE / 2);
                Canvas.SetTop(dusmanImage, dusman.Y - DUSMAN_TARGET_SIZE / 2);
                OyunAlaniCanvas.Children.Add(dusmanImage);
                Panel.SetZIndex(dusmanImage, 20);

                // Sağlık Barı
                const double BAR_GENISLIK = 30;
                const double BAR_YUKSEKLIK = 4;
                double oran = dusman.Can / dusman.MaxCan;
                double barY = dusman.Y - (DUSMAN_TARGET_SIZE / 2) - 5;
                double barX = dusman.X - BAR_GENISLIK / 2;

                // Kırmızı Arka Plan
                Rectangle arkaBar = new Rectangle
                {
                    Width = BAR_GENISLIK,
                    Height = BAR_YUKSEKLIK,
                    Fill = Brushes.Red
                };
                Canvas.SetLeft(arkaBar, barX);
                Canvas.SetTop(arkaBar, barY);
                OyunAlaniCanvas.Children.Add(arkaBar);
                Panel.SetZIndex(arkaBar, 21);

                // Yeşil Can
                Rectangle canBar = new Rectangle
                {
                    Width = BAR_GENISLIK * oran,
                    Height = BAR_YUKSEKLIK,
                    Fill = Brushes.LimeGreen
                };
                Canvas.SetLeft(canBar, barX);
                Canvas.SetTop(canBar, barY);
                OyunAlaniCanvas.Children.Add(canBar);
                Panel.SetZIndex(canBar, 22);
            }
        }

        // Görsel isimlerini döndüren yardımcı metotlar
        private string DusmanGorselAdi(Dusman d)
        {
            if (d is Sovalye) return "Zirhli";
            if (d is Ejderha) return "Ucan";
            if (d is Goblin) return "Standart";
            return "Standart";
        }

        private string KuleGorselAdi(Kule k)
        {
            if (k is TaretKulesi) return "Okcu";
            if (k is DondurmaKulesi) return "Buz";
            if (k is SahiKulesi) return "Topcu";
            return "Okcu";
        }

        // --- BUTON VE ETKİNLİK METOTLARI ---
        private void KuleSec_Click(object sender, RoutedEventArgs e)
        {
            SeciliKuleTipi = (sender as Button).Tag?.ToString();
            Logla($"Seçilen Kule: {SeciliKuleTipi}");
        }

        private void OyunAlaniCanvas_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (string.IsNullOrEmpty(SeciliKuleTipi)) return;

            var konum = e.GetPosition(OyunAlaniCanvas);
            KuleInsaEt(konum.X, konum.Y);
        }

        private void KuleInsaEt(double x, double y)
        {
            Kule yeniKule = null;

            if (SeciliKuleTipi == "Taret") yeniKule = new TaretKulesi();
            else if (SeciliKuleTipi == "Dondurma") yeniKule = new DondurmaKulesi();
            else if (SeciliKuleTipi == "Sahi") yeniKule = new SahiKulesi();

            if (yeniKule == null) return;

            int maliyet = yeniKule.Maliyet;

            if (Para >= maliyet)
            {
                if (Kuleler.Any(k => Math.Sqrt(Math.Pow(k.X - x, 2) + Math.Pow(k.Y - y, 2)) < 30))
                {
                    Logla("Bu alana zaten kule inşa edilmiş!");
                    return;
                }

                Para -= maliyet;
                Kuleler.Add(new KuleKonum { Nesne = yeniKule, X = x, Y = y });
                Logla($"Kullanıcı ({x:F0},{y:F0}) konumuna {yeniKule.Ad} inşa etti. Kalan Para: {Para}");

                SeciliKuleTipi = null;
                ArayuzuGuncelle();
            }
            else
            {
                Logla("Yetersiz Para!");
            }
        }

        private void BtnDalga_Click(object sender, RoutedEventArgs e)
        {
            SonrakiDalga();
        }

        private void SonrakiDalga()
        {
            if (Dusmanlar.Any() || BekleyenDusmanlar.Any())
            {
                Logla("Önceki dalga henüz tamamlanmadı!");
                return;
            }

            DalgaNo++;

            if (DalgaNo == 1)
            {
                BekleyenDusmanlar = new List<Dusman>
                {
                    new Goblin(101), new Goblin(102), new Sovalye(103), new Sovalye(104), new Ejderha(105)
                };
            }
            else if (DalgaNo == 2)
            {
                BekleyenDusmanlar = new List<Dusman>
                {
                    new Goblin(201), new Goblin(202), new Goblin(203), new Sovalye(204), new Sovalye(205), new Sovalye(206),
                    new Ejderha(207), new Ejderha(208), new Ejderha(209), new Ejderha(210)
                };
            }
            else
            {
                Logla("Tüm Dalgalar Bitti! KAZANDINIZ!");
                MessageBox.Show("Kaleyi Başarıyla Savundunuz!", "Zafer", MessageBoxButton.OK, MessageBoxImage.Information);
                OyunBitti = true;
                return;
            }

            Logla($"Dalga {DalgaNo} Başladı. Gelen Düşman Sayısı: {BekleyenDusmanlar.Count}");
            SpawnTimer = 0;
            ArayuzuGuncelle();
        }

        // --- LOGLAMA VE PENCERE KAPATMA ---
        private void Logla(string mesaj)
        {
            LogDosyasi?.WriteLine(mesaj);
            LogDosyasi?.Flush();

            GunlukMesajlari.Add(mesaj);
            if (GunlukMesajlari.Count > 10)
            {
                GunlukMesajlari.RemoveAt(0);
            }

            lblGunluk.Content = string.Join("\n", GunlukMesajlari);
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            LogDosyasi?.Close();
        }
    }
}