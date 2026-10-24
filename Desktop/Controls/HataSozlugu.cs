namespace KampusKaynakRezervasyon.Desktop.Controls;

internal static class HataSozlugu
{
    private static readonly IReadOnlyDictionary<string, string> Aciklamalar = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["BULUNAMADI"] = "İstenen kullanıcı, kaynak veya rezervasyon bulunamadı.",
        ["ID_MEVCUT"] = "Bu kimlik zaten kullanımda.",
        ["ZAMAN_ADIMI_HATASI"] = "Başlangıç ve bitiş geçerli, 15 dakikalık saat dilimlerinde olmalı; bitiş başlangıçtan sonra gelmelidir.",
        ["GECMIS_ZAMAN"] = "Geçmiş bir zamana rezervasyon yapılamaz.",
        ["CALISMA_SAATI_DISI"] = "Rezervasyon aynı gün 08.00–22.00 arasında olmalıdır.",
        ["SURE_SINIRI"] = "Rezervasyon süresi rolünüzün izin verdiği sınırlar dışında.",
        ["ILERI_TARIH_SINIRI"] = "Seçilen tarih rolünüzün ileri tarih sınırını aşıyor.",
        ["ROL_IZNI_YOK"] = "Rolünüz bu kaynağı rezerve edemez.",
        ["SERTIFIKA_YOK"] = "Bu kaynak için gerekli sertifikanız bulunmuyor.",
        ["BAKIM"] = "Kaynak seçilen aralıkta bakımda.",
        ["KESISME"] = "Kaynak bu zaman aralığında başka bir rezervasyonla çakışıyor.",
        ["HAZIRLIK_IHLALI"] = "Rezervasyonlar arasında gerekli hazırlık süresi bırakılmamış.",
        ["BAKIYE_YETERSIZ"] = "Bakiyeniz bu talep için yetersiz.",
        ["ARDISIK_KULLANIM"] = "Aynı kaynakta rezervasyonlarınız arasında en az 60 dakika olmalıdır.",
        ["BEKLEME_GEREKSIZ"] = "Talep şu anda uygundur; bekleme kaydı açmaya gerek yok.",
        ["PAKET_RED"] = "Paket içindeki bir veya daha fazla kalem uygun değil.",
        ["PAKET_BOYUTU"] = "Paket 2–4 kalem içermelidir.",
        ["PAKET_ICI_KESISME"] = "Paket kalemleri aynı kaynakta çakışıyor veya gerekli ara süreyi bırakmıyor.",
        ["GUVENILIRLIK_DUSUK"] = "Güvenilirlik puanı paket talebi için yetersiz.",
        ["TANIMSIZ_DEGER"] = "Rol, sertifika veya kaynak türü başlangıç dosyasında tanımlı değil.",
        ["GECERSIZ_DEGER"] = "Bakiye rol kotasına uygun olmalı; güvenilirlik 0–100 arasında tam sayı olmalı.",
        ["DURUM_HATASI"] = "Bu işlem rezervasyonun mevcut durumunda yapılamaz.",
        ["GIRIS_PENCERESI_DISI"] = "Giriş, rezervasyon başlangıcından 10 dakika önce ile 15 dakika sonrası arasında yapılabilir.",
        ["KOMUT_BULUNAMADI"] = "İstenen işlem tanınmıyor."
    };

    public static string Aciklama(string kod, string varsayilan) => Aciklamalar.GetValueOrDefault(kod, varsayilan);
}
