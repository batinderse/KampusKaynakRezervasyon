using System.Collections.ObjectModel;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using KampusKaynakRezervasyon.Core.Models;
using KampusKaynakRezervasyon.Core.Services;
using KampusKaynakRezervasyon.Desktop.Models;
using KampusKaynakRezervasyon.Desktop.Services;

namespace KampusKaynakRezervasyon.Desktop;

public partial class MainWindow : Window
{
    private readonly RezervasyonSistemi _sistem = new();
    private int _komutSayaci = 1;

    public ObservableCollection<KaynakItem> KaynakListesi { get; } = [];
    public ObservableCollection<KullaniciItem> KullaniciListesi { get; } = [];
    public ObservableCollection<string> SaatDilimleri { get; } = [];
    public ObservableCollection<PaketKalemModel> PaketKalemleri { get; } = [];

    private static readonly JsonSerializerOptions JsonAyar = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    public MainWindow() : this(null)
    {
    }

    public MainWindow(string? baslangicYolu = null)
    {
        InitializeComponent();
        SaatDilimleriniHazirla();

        DataContext = this;
        ItemsPaketKalemleri.ItemsSource = PaketKalemleri;

        FormTarihleriniAyarla();
        VarsayilanKalemleriYukle();
        BaslangicVerisiniYukle(baslangicYolu);
    }

    private void SaatDilimleriniHazirla()
    {
        SaatDilimleri.Clear();
        for (var saat = 8; saat <= 22; saat++)
        {
            for (var dk = 0; dk < 60; dk += 15)
            {
                if (saat == 22 && dk > 0) break;
                SaatDilimleri.Add($"{saat:D2}:{dk:D2}");
            }
        }
    }

    private void FormTarihleriniAyarla()
    {
        var simdikiTarih = DateTime.Today;
        DpTekBaslangicTarih.SelectedDate = simdikiTarih;
        DpTekBitisTarih.SelectedDate = simdikiTarih;

        CmbTekBaslangicSaat.ItemsSource = SaatDilimleri;
        CmbTekBitisSaat.ItemsSource = SaatDilimleri;

        CmbTekBaslangicSaat.SelectedItem = "10:00";
        CmbTekBitisSaat.SelectedItem = "12:00";
    }

    private void VarsayilanKalemleriYukle()
    {
        PaketKalemleri.Clear();
        var bugun = DateTime.Today;

        PaketKalemleri.Add(new PaketKalemModel
        {
            Sira = 0,
            BaslangicTarihi = bugun,
            BaslangicSaati = "10:00",
            BitisTarihi = bugun,
            BitisSaati = "12:00",
            Durum = "BEKLIYOR",
            HataAciklamasi = "Henüz değerlendirilmedi."
        });

        PaketKalemleri.Add(new PaketKalemModel
        {
            Sira = 1,
            BaslangicTarihi = bugun,
            BaslangicSaati = "13:00",
            BitisTarihi = bugun,
            BitisSaati = "15:00",
            Durum = "BEKLIYOR",
            HataAciklamasi = "Henüz değerlendirilmedi."
        });
    }

    private void BaslangicVerisiniYukle(string? ozelDosyaYolu = null)
    {
        string? dosyaYolu = ozelDosyaYolu;

        if (string.IsNullOrWhiteSpace(dosyaYolu))
        {
            var adaylar = new[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "baslangic.json"),
                Path.Combine(Directory.GetCurrentDirectory(), "Data", "baslangic.json"),
                Path.GetFullPath("Data/baslangic.json")
            };

            dosyaYolu = adaylar.FirstOrDefault(File.Exists);
        }

        if (dosyaYolu is null || !File.Exists(dosyaYolu))
        {
            MessageBox.Show(
                "Başlangıç veri dosyası (baslangic.json) bulunamadı. Lütfen sağ üstteki 'Veri Yükle' butonu ile dosyayı seçiniz.",
                "Bilgi",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        try
        {
            var json = File.ReadAllText(dosyaYolu);
            var veri = JsonSerializer.Deserialize<BaslangicVerisi>(json);
            if (veri is null)
            {
                MessageBox.Show("Başlangıç verisi boş veya okunamadı.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            _sistem.DurumuYukle(veri);

            TxtSimuleSaat.Text = $"Sistem Saati: {_sistem.SimuleSaat:yyyy-MM-ddTHH:mm}";

            // Form tarihlerini sistemin simüle tarihine göre güncelle
            DpTekBaslangicTarih.SelectedDate = _sistem.SimuleSaat.Date;
            DpTekBitisTarih.SelectedDate = _sistem.SimuleSaat.Date;

            foreach (var kalem in PaketKalemleri)
            {
                kalem.BaslangicTarihi = _sistem.SimuleSaat.Date;
                kalem.BitisTarihi = _sistem.SimuleSaat.Date;
            }

            // Kaynakları yükle
            KaynakListesi.Clear();
            foreach (var k in veri.Kaynaklar)
            {
                KaynakListesi.Add(new KaynakItem(k.Id, k.Ad, k.Tur, $"{k.Id} - {k.Ad} ({k.Tur})"));
            }

            CmbTekKaynak.ItemsSource = KaynakListesi;
            CmbTekKaynak.DisplayMemberPath = "DisplayText";
            CmbTekKaynak.SelectedValuePath = "Id";
            if (KaynakListesi.Count > 0)
            {
                CmbTekKaynak.SelectedIndex = 0;
                foreach (var kalem in PaketKalemleri)
                {
                    if (string.IsNullOrEmpty(kalem.KaynakId))
                    {
                        kalem.KaynakId = KaynakListesi[0].Id;
                    }
                }
            }

            // Kullanıcıları yükle
            KullaniciListesi.Clear();
            foreach (var k in veri.Kullanicilar)
            {
                KullaniciListesi.Add(new KullaniciItem(
                    k.Id,
                    k.Ad,
                    k.Rol,
                    _sistem.Bakiyeler.GetValueOrDefault(k.Id, k.Bakiye),
                    _sistem.Guvenilirlikler.GetValueOrDefault(k.Id, k.Guvenilirlik),
                    k.Sertifikalar,
                    $"{k.Id} - {k.Ad} ({k.Rol})"));
            }

            CmbKullanici.ItemsSource = KullaniciListesi;
            CmbKullanici.DisplayMemberPath = "DisplayText";
            CmbKullanici.SelectedValuePath = "Id";
            if (KullaniciListesi.Count > 0)
            {
                CmbKullanici.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Başlangıç verisi yüklenirken hata oluştu: {ex.Message}", "Yükleme Hatası", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CmbKullanici_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        KullaniciBilgileriniGuncelle();
        FiyatOnizlemeGuncelle();
    }

    private void KullaniciBilgileriniGuncelle()
    {
        if (CmbKullanici.SelectedItem is not KullaniciItem secili)
        {
            TxtKullaniciRol.Text = "-";
            TxtKullaniciBakiye.Text = "-";
            TxtKullaniciGuvenilirlik.Text = "-";
            TxtKullaniciSertifikalar.Text = "-";
            return;
        }

        var guncelBakiye = _sistem.Bakiyeler.GetValueOrDefault(secili.Id, secili.Bakiye);
        var guncelGuven = _sistem.Guvenilirlikler.GetValueOrDefault(secili.Id, secili.Guvenilirlik);

        TxtKullaniciRol.Text = secili.Rol;
        TxtKullaniciBakiye.Text = guncelBakiye.ToString();
        TxtKullaniciGuvenilirlik.Text = guncelGuven.ToString();
        TxtKullaniciSertifikalar.Text = secili.Sertifikalar.Count > 0
            ? string.Join(", ", secili.Sertifikalar)
            : "Yok";
    }

    private void FormAlanlari_Changed(object sender, EventArgs e)
    {
        FiyatOnizlemeGuncelle();
    }

    private void FiyatOnizlemeGuncelle()
    {
        if (CmbTekKaynak?.SelectedValue is null ||
            DpTekBaslangicTarih?.SelectedDate is null ||
            CmbTekBaslangicSaat?.SelectedItem is null ||
            DpTekBitisTarih?.SelectedDate is null ||
            CmbTekBitisSaat?.SelectedItem is null ||
            CmbKullanici?.SelectedValue is null)
        {
            return;
        }

        var kullaniciId = CmbKullanici.SelectedValue.ToString()!;
        var kaynakId = CmbTekKaynak.SelectedValue.ToString()!;
        var baslangic = $"{DpTekBaslangicTarih.SelectedDate.Value:yyyy-MM-dd}T{CmbTekBaslangicSaat.SelectedItem}";
        var bitis = $"{DpTekBitisTarih.SelectedDate.Value:yyyy-MM-dd}T{CmbTekBitisSaat.SelectedItem}";

        var fiyatKomutGovdesi = new Dictionary<string, object>
        {
            ["komut"] = "fiyat",
            ["kullanici"] = kullaniciId,
            ["kaynak"] = kaynakId,
            ["baslangic"] = baslangic,
            ["bitis"] = bitis
        };

        var jsonElement = JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(fiyatKomutGovdesi));
        var komut = new KomutSatiri(_komutSayaci++, "fiyat", jsonElement);

        var sonuc = _sistem.KomutCalistir(komut);
        TxtTekFiyatKomutCiktisi.Text = JsonSerializer.Serialize(sonuc, JsonAyar);

        if (sonuc.TryGetValue("durum", out var d) && d?.ToString() == "TAMAM")
        {
            TxtTekFiyatDurumu.Text = $"✓ Talep öncesi hesaplanan ücret: {sonuc["ucret"]} Puan";
            TxtTekFiyatDurumu.Foreground = System.Windows.Media.Brushes.Green;
        }
        else
        {
            var hataKodu = sonuc.GetValueOrDefault("kod")?.ToString();
            TxtTekFiyatDurumu.Text = $"✕ Talep öncesi kural ihlali: {hataKodu} - {HataAciklayici.Acikla(hataKodu)}";
            TxtTekFiyatDurumu.Foreground = System.Windows.Media.Brushes.Crimson;
        }
    }

    private void BtnTekFiyatHesapla_Click(object sender, RoutedEventArgs e)
    {
        FiyatOnizlemeGuncelle();
    }

    private void BtnTekTalepGonder_Click(object sender, RoutedEventArgs e)
    {
        if (CmbKullanici.SelectedValue is null)
        {
            MessageBox.Show("Lütfen bir kullanıcı seçiniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (CmbTekKaynak.SelectedValue is null)
        {
            MessageBox.Show("Lütfen bir kaynak seçiniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var kullaniciId = CmbKullanici.SelectedValue.ToString()!;
        var kaynakId = CmbTekKaynak.SelectedValue.ToString()!;
        var baslangic = $"{DpTekBaslangicTarih.SelectedDate!.Value:yyyy-MM-dd}T{CmbTekBaslangicSaat.SelectedItem}";
        var bitis = $"{DpTekBitisTarih.SelectedDate!.Value:yyyy-MM-dd}T{CmbTekBitisSaat.SelectedItem}";

        var rezGovdesi = new Dictionary<string, object>
        {
            ["komut"] = "rezervasyon",
            ["kullanici"] = kullaniciId,
            ["kaynak"] = kaynakId,
            ["baslangic"] = baslangic,
            ["bitis"] = bitis
        };

        var jsonElement = JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(rezGovdesi));
        var komut = new KomutSatiri(_komutSayaci++, "rezervasyon", jsonElement);

        var sonuc = _sistem.KomutCalistir(komut);
        TxtTekSonucJson.Text = JsonSerializer.Serialize(sonuc, JsonAyar);

        if (sonuc.TryGetValue("durum", out var d) && d?.ToString() == "TAMAM")
        {
            BrdTekBasari.Visibility = Visibility.Visible;
            BrdTekHata.Visibility = Visibility.Collapsed;

            TxtTekBasariRezNo.Text = sonuc["rezervasyon_id"]?.ToString() ?? "-";
            TxtTekBasariUcret.Text = $"{sonuc["ucret"]} Puan";
            TxtTekBasariYeniBakiye.Text = $"{sonuc["bakiye"]} Puan";

            KullaniciBilgileriniGuncelle();
            FiyatOnizlemeGuncelle();
        }
        else
        {
            BrdTekBasari.Visibility = Visibility.Collapsed;
            BrdTekHata.Visibility = Visibility.Visible;

            var hataKodu = sonuc.GetValueOrDefault("kod")?.ToString() ?? "HATA";
            TxtTekHataKodu.Text = hataKodu;
            TxtTekHataAciklama.Text = HataAciklayici.Acikla(hataKodu);
        }
    }

    #region PAKET REZERVASYON İŞLEMLERİ

    private void BtnKalemEkle_Click(object sender, RoutedEventArgs e)
    {
        if (PaketKalemleri.Count >= 4)
        {
            MessageBox.Show("Bir paket en fazla 4 kalem içerebilir.", "Paket Sınırı", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var yeniSira = PaketKalemleri.Count;
        var tarih = _sistem.SimuleSaat.Date;
        var varsayilanKaynak = KaynakListesi.FirstOrDefault()?.Id ?? string.Empty;

        PaketKalemleri.Add(new PaketKalemModel
        {
            Sira = yeniSira,
            KaynakId = varsayilanKaynak,
            BaslangicTarihi = tarih,
            BaslangicSaati = "10:00",
            BitisTarihi = tarih,
            BitisSaati = "12:00",
            Durum = "BEKLIYOR",
            HataAciklamasi = "Henüz değerlendirilmedi."
        });

        PaketSiralariniYenile();
    }

    private void BtnKalemSil_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is PaketKalemModel kalem)
        {
            PaketKalemleri.Remove(kalem);
            PaketSiralariniYenile();
        }
    }

    private void BtnKalemTemizle_Click(object sender, RoutedEventArgs e)
    {
        PaketKalemleri.Clear();
    }

    private void PaketSiralariniYenile()
    {
        for (var i = 0; i < PaketKalemleri.Count; i++)
        {
            PaketKalemleri[i].Sira = i;
        }
    }

    private void BtnPaketFiyatHesapla_Click(object sender, RoutedEventArgs e)
    {
        if (CmbKullanici.SelectedValue is null)
        {
            MessageBox.Show("Lütfen önce bir kullanıcı seçiniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (PaketKalemleri.Count is < 2 or > 4)
        {
            TxtPaketFiyatOzeti.Text = $"✕ Paket Boyutu Hatası: Paket 2 ile 4 kalem arasında olmalıdır (Şu an: {PaketKalemleri.Count}).";
            TxtPaketFiyatOzeti.Foreground = System.Windows.Media.Brushes.Crimson;
            return;
        }

        var kullaniciId = CmbKullanici.SelectedValue.ToString()!;
        var toplamFiyat = 0;
        var tumKalemlerGecerli = true;
        var kalemSonuclari = new List<object>();

        foreach (var kalem in PaketKalemleri)
        {
            var fiyatGovde = new Dictionary<string, object>
            {
                ["komut"] = "fiyat",
                ["kullanici"] = kullaniciId,
                ["kaynak"] = kalem.KaynakId,
                ["baslangic"] = kalem.BaslangicIso,
                ["bitis"] = kalem.BitisIso
            };

            var jsonElement = JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(fiyatGovde));
            var komut = new KomutSatiri(_komutSayaci++, "fiyat", jsonElement);
            var sonuc = _sistem.KomutCalistir(komut);

            kalemSonuclari.Add(sonuc);

            if (sonuc.TryGetValue("durum", out var d) && d?.ToString() == "TAMAM")
            {
                var ucret = Convert.ToInt32(sonuc["ucret"]);
                kalem.Ucret = ucret;
                kalem.Durum = "TAMAM";
                kalem.HataKodu = null;
                kalem.HataAciklamasi = $"✓ Ön Fiyat: {ucret} Puan (Geçerli)";
                toplamFiyat += ucret;
            }
            else
            {
                tumKalemlerGecerli = false;
                var hata = sonuc.GetValueOrDefault("kod")?.ToString() ?? "HATA";
                kalem.Durum = "RED";
                kalem.HataKodu = hata;
                kalem.HataAciklamasi = $"✕ Fiyat Reddi: {hata} - {HataAciklayici.Acikla(hata)}";
            }
        }

        TxtPaketFiyatKomutCiktisi.Text = JsonSerializer.Serialize(kalemSonuclari, JsonAyar);

        if (tumKalemlerGecerli)
        {
            TxtPaketFiyatOzeti.Text = $"✓ Tüm kalemler için tahmini toplam paket ücreti: {toplamFiyat} Puan";
            TxtPaketFiyatOzeti.Foreground = System.Windows.Media.Brushes.Green;
        }
        else
        {
            TxtPaketFiyatOzeti.Text = "✕ Bazı kalemler kural ihlali içeriyor. Kalem değerlendirmelerini inceleyiniz.";
            TxtPaketFiyatOzeti.Foreground = System.Windows.Media.Brushes.Crimson;
        }
    }

    private void BtnPaketTalepGonder_Click(object sender, RoutedEventArgs e)
    {
        if (CmbKullanici.SelectedValue is null)
        {
            MessageBox.Show("Lütfen önce bir kullanıcı seçiniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (PaketKalemleri.Count is < 2 or > 4)
        {
            BrdPaketBasari.Visibility = Visibility.Collapsed;
            BrdPaketHata.Visibility = Visibility.Visible;
            TxtPaketHataKodu.Text = "PAKET_BOYUTU";
            TxtPaketHataAciklama.Text = HataAciklayici.Acikla("PAKET_BOYUTU");
            TxtPaketSonucJson.Text = "{\"durum\":\"RED\",\"kod\":\"PAKET_BOYUTU\",\"kalemler\":[]}";
            return;
        }

        var kullaniciId = CmbKullanici.SelectedValue.ToString()!;
        var kalemlerPayload = PaketKalemleri.Select(k => new Dictionary<string, object>
        {
            ["kaynak"] = k.KaynakId,
            ["baslangic"] = k.BaslangicIso,
            ["bitis"] = k.BitisIso
        }).ToList();

        var paketGovdesi = new Dictionary<string, object>
        {
            ["komut"] = "paket",
            ["kullanici"] = kullaniciId,
            ["kalemler"] = kalemlerPayload
        };

        var jsonElement = JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(paketGovdesi));
        var komut = new KomutSatiri(_komutSayaci++, "paket", jsonElement);

        var sonuc = _sistem.KomutCalistir(komut);
        TxtPaketSonucJson.Text = JsonSerializer.Serialize(sonuc, JsonAyar);

        if (sonuc.TryGetValue("durum", out var d) && d?.ToString() == "TAMAM")
        {
            // Paket Kabul Edildi
            BrdPaketBasari.Visibility = Visibility.Visible;
            BrdPaketHata.Visibility = Visibility.Collapsed;

            TxtPaketBasariId.Text = sonuc["paket_id"]?.ToString() ?? "-";
            var rezler = sonuc.GetValueOrDefault("rezervasyonlar") as IEnumerable<object>;
            TxtPaketBasariRezler.Text = rezler != null ? string.Join(", ", rezler) : "-";
            TxtPaketBasariToplam.Text = $"{sonuc["toplam"]} Puan";
            TxtPaketBasariYeniBakiye.Text = $"{sonuc["bakiye"]} Puan";

            // Kalemlerin tamamını başarılı işaretle
            foreach (var kalem in PaketKalemleri)
            {
                kalem.Durum = "TAMAM";
                kalem.HataKodu = null;
                kalem.HataAciklamasi = "✓ Kalem başarıyla onaylandı ve rezervasyon oluşturuldu.";
            }

            KullaniciBilgileriniGuncelle();
        }
        else
        {
            // Paket Reddedildi
            BrdPaketBasari.Visibility = Visibility.Collapsed;
            BrdPaketHata.Visibility = Visibility.Visible;

            var hataKodu = sonuc.GetValueOrDefault("kod")?.ToString() ?? "RED";
            TxtPaketHataKodu.Text = hataKodu;
            TxtPaketHataAciklama.Text = HataAciklayici.Acikla(hataKodu);

            // PAKET_RED kuralı: Hangi kalemin geçtiği ve hangisinin neden reddedildiği her kalemin kendi satırında gösterilmelidir!
            if (hataKodu == "PAKET_RED" && sonuc.GetValueOrDefault("kalemler") is IEnumerable<object> kalemListesi)
            {
                foreach (var item in kalemListesi)
                {
                    if (item is Dictionary<string, object?> kalemDict)
                    {
                        var sira = Convert.ToInt32(kalemDict["sira"]);
                        var durum = kalemDict.GetValueOrDefault("durum")?.ToString();
                        var kod = kalemDict.GetValueOrDefault("kod")?.ToString();

                        var model = PaketKalemleri.FirstOrDefault(k => k.Sira == sira);
                        if (model is not null)
                        {
                            if (durum == "TAMAM")
                            {
                                model.Durum = "TAMAM";
                                model.HataKodu = null;
                                model.HataAciklamasi = "✓ Kalem uygunluk testini geçti.";
                            }
                            else
                            {
                                model.Durum = "RED";
                                model.HataKodu = kod;
                                model.HataAciklamasi = $"✕ Red Sebebi: {kod} - {HataAciklayici.Acikla(kod)}";
                            }
                        }
                    }
                }
            }
            else
            {
                // Genel bir paket hatası ise (örn: GUVENILIRLIK_DUSUK, BAKIYE_YETERSIZ, PAKET_ICI_KESISME)
                foreach (var kalem in PaketKalemleri)
                {
                    kalem.Durum = "RED";
                    kalem.HataKodu = hataKodu;
                    kalem.HataAciklamasi = $"✕ Genel Paket Reddi: {hataKodu} - {HataAciklayici.Acikla(hataKodu)}";
                }
            }
        }
    }

    #endregion

    private void BtnVeriYenile_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new OpenFileDialog
        {
            Filter = "JSON Dosyaları (*.json)|*.json|Tüm Dosyalar (*.*)|*.*",
            Title = "Başlangıç Veri Dosyasını Seçin (baslangic.json)"
        };

        if (openFileDialog.ShowDialog() == true)
        {
            BaslangicVerisiniYukle(openFileDialog.FileName);
        }
    }
}

public sealed record KaynakItem(string Id, string Ad, string Tur, string DisplayText);
public sealed record KullaniciItem(string Id, string Ad, string Rol, int Bakiye, int Guvenilirlik, IReadOnlyList<string> Sertifikalar, string DisplayText);
