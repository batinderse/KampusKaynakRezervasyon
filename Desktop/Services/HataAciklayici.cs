namespace KampusKaynakRezervasyon.Desktop.Services;

/// <summary>
/// Sistem hata kodlarını kullanıcı dostu Türkçe açıklamalara dönüştürür.
/// </summary>
public static class HataAciklayici
{
    public static string Acikla(string? hataKodu)
    {
        if (string.IsNullOrWhiteSpace(hataKodu))
            return "Bilinmeyen bir hata oluştu.";

        return hataKodu.Trim() switch
        {
            "BULUNAMADI" => "Kullanıcı veya kaynak sistemde bulunamadı.",
            "ZAMAN_ADIMI_HATASI" => "Zaman formatı geçersiz (dakikalar 15'in katı olmalı ve bitiş başlangıçtan sonra olmalı).",
            "GECMIS_ZAMAN" => "Talep edilen zaman geçmişte kalmaktadır (simüle edilen sistem saatinden önce).",
            "CALISMA_SAATI_DISI" => "Talep edilen zaman aralığı kaynak çalışma saatleri (08:00 - 22:00) dışındadır veya aynı gün içinde değildir.",
            "SURE_SINIRI" => "Süre sınırı ihlali (rezervasyon en az 30 dakika ve rolün izin verdiği azami süre sınırında olmalıdır).",
            "ILERI_TARIH_SINIRI" => "İleri tarih sınırı aşıldı (Düşük güvenilirlikteki kullanıcılar en fazla 1 gün sonrasına talep yapabilir).",
            "ROL_IZNI_YOK" => "Kullanıcının rolü seçilen kaynağı rezerve etmek için yetkili değildir.",
            "SERTIFIKA_YOK" => "Kullanıcı bu kaynak türü için zorunlu olan sertifikaya sahip değildir.",
            "BAKIM" => "Talep edilen zaman aralığı kaynağın planlı bakım penceresiyle çakışmaktadır.",
            "KESISME" => "Kaynak belirtilen zaman diliminde başka bir onaylı/kullanımda olan rezervasyon ile çakışmaktadır.",
            "HAZIRLIK_IHLALI" => "Önceki rezervasyon ile arasında kaynağın gerektirdiği hazırlık/temizlik süresi bırakılmamıştır.",
            "ARDISIK_KULLANIM" => "Aynı kaynakta iki rezervasyon arasında en az 60 dakika boşluk bırakılmalıdır.",
            "GUVENILIRLIK_DUSUK" => "Güvenilirlik puanı 50'nin altında olan kullanıcılar paket rezervasyon yapamaz.",
            "PAKET_BOYUTU" => "Paket rezervasyonu en az 2, en fazla 4 kalemden oluşmalıdır.",
            "PAKET_RED" => "Paket içerisindeki bir veya birden fazla kalem uygunluk testini geçemedi.",
            "PAKET_ICI_KESISME" => "Paket içerisindeki kalemler kendi aralarında çakışmakta veya ardışık kullanım kuralını ihlal etmektedir.",
            "BAKIYE_YETERSIZ" => "Kullanıcının mevcut bakiyesi rezervasyon/paket toplam tutarını karşılamaya yetersizdir.",
            "BEKLEME_GEREKSIZ" => "Kaynak şu anda boş olduğundan bekleme listesine alınamaz.",
            "GIRIS_PENCERESI_DISI" => "Giriş penceresi dışındasınız (rezervasyon başlangıcından en erken 10 dakika önce giriş yapılabilir).",
            "DURUM_HATASI" => "Rezervasyonun mevcut durumu bu işlem için uygun değildir.",
            "SAAT_GERI" => "Simüle edilen saat geçmişe alınamaz.",
            "ID_MEVCUT" => "Bu kimlik (ID) sistemde zaten mevcut.",
            "TANIMSIZ_DEGER" => "Sistemde tanımlı olmayan bir rol veya kaynak türü kullanıldı.",
            "GECERSIZ_DEGER" => "Geçersiz değer girildi (kota aşımı veya güvenilirlik 0-100 aralığı dışında).",
            _ => $"Hata Kodu: {hataKodu}"
        };
    }
}
