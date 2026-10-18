# Zorlu Test Senaryosu: Kurallar, Tuzaklar ve Sınır Değerleri

Bu test senaryosu, Kocaeli Üniversitesi Yazılım Laboratuvarı I Proje 1 (Kampüs Kaynak Rezervasyon Sistemi) şartnamesindeki **tüm kuralları (K1 - K11)**, hiyerarşik hata önceliklerini, sınır değerlerini ve uç durumları (edge-cases) test etmek için özel olarak tasarlanmıştır.

## Senaryo Dosyaları

* Başlangıç Dosyası: [`baslangic.json`](file:///c:/Users/Yoga/Documents/Codex/2026-10-06/linear-plugin-linear-openai-curated-remote/outputs/KampusKaynakRezervasyon/TestSenaryolari/ZorluTest/baslangic.json)
* Komut Dosyası (52 Komut): [`komutlar.jsonl`](file:///c:/Users/Yoga/Documents/Codex/2026-10-06/linear-plugin-linear-openai-curated-remote/outputs/KampusKaynakRezervasyon/TestSenaryolari/ZorluTest/komutlar.jsonl)
* Beklenen Çıktılar: [`sonuclar.jsonl`](file:///c:/Users/Yoga/Documents/Codex/2026-10-06/linear-plugin-linear-openai-curated-remote/outputs/KampusKaynakRezervasyon/TestSenaryolari/ZorluTest/sonuclar.jsonl)
* Otomatik Doğrulama Betiği (Windows): [`calistir_test.bat`](file:///c:/Users/Yoga/Documents/Codex/2026-10-06/linear-plugin-linear-openai-curated-remote/outputs/KampusKaynakRezervasyon/TestSenaryolari/ZorluTest/calistir_test.bat)
* Otomatik Doğrulama Betiği (Linux/macOS): [`calistir_test.sh`](file:///c:/Users/Yoga/Documents/Codex/2026-10-06/linear-plugin-linear-openai-curated-remote/outputs/KampusKaynakRezervasyon/TestSenaryolari/ZorluTest/calistir_test.sh)

---

## Test Edilen Kritik Sınır Durumları ve Mantık Tuzakları

| Komut No | Test Edilen Durum / Hata Kodu | Açıklama ve Dokümandaki Kural |
| :--- | :--- | :--- |
| **1** | `ID_MEVCUT` | `kullanici_ekle` ile başlangıç dosyasında zaten var olan `u1` eklenmeye çalışılır. |
| **2** | `TANIMSIZ_DEGER` | `kullanici_ekle` ile sistemde tanımlı olmayan bir rol (`REKTOR`) eklenmeye çalışılır. |
| **3** | `GECERSIZ_DEGER` | `kullanici_ekle` ile rolün haftalık kotasını aşan bakiye (`150 > 120`) girilir. |
| **4** | `GECERSIZ_DEGER` | `kullanici_ekle` ile 0-100 aralığı dışında güvenilirlik (`105 > 100`) girilir. |
| **5** | `TAMAM` | Geçerli yeni kullanıcı `u5` başarıyla sisteme eklenir. |
| **6** | `ID_MEVCUT` | `kaynak_ekle` ile mevcut `YAZ-1` eklenmeye çalışılır. |
| **7** | `TANIMSIZ_DEGER` | `kaynak_ekle` ile tanımlı olmayan tür (`DRONE`) eklenmeye çalışılır. |
| **8** | `TANIMSIZ_DEGER` | `kaynak_ekle` ile izinli rollerde tanımlı olmayan rol (`MEMUR`) eklenmeye çalışılır. |
| **9** | `TAMAM` | Yeni kaynak `ODA-2` başarıyla sisteme eklenir. |
| **10** | `ZAMAN_ADIMI_HATASI` | Başlangıç dakikası 15'in katı değil (`09:10`). |
| **11** | `ZAMAN_ADIMI_HATASI` | Bitiş saati başlangıç saatinden önce (`10:00 - 09:00`). |
| **12** | `GECMIS_ZAMAN` | Simüle saatten önceki bir zaman aralığı (`07:00 - 08:00`, simüle saat `08:00`). |
| **13** | `GECMIS_ZAMAN` | Başlangıcı geçmişte, bitişi gelecekte aralık (`07:45 - 09:00`). |
| **14** | `CALISMA_SAATI_DISI` | 22:00'ı aşan rezervasyon (`21:00 - 22:15`). |
| **15** | `CALISMA_SAATI_DISI` | Gece yarısını aşan (farklı gün) rezervasyon (`21:00 - 01:00`). |
| **16** | `SURE_SINIRI` | 30 dakikadan kısa rezervasyon (`09:00 - 09:15` = 15 dk). |
| **17** | `SURE_SINIRI` | Rolün azami süresini aşan rezervasyon (Öğrenci azami 180 dk, talep 240 dk). |
| **18** | `ILERI_TARIH_SINIRI` | Güvenilirliği 50'nin altındaki (`u3`, güvenilirlik: 40) kullanıcının 1 günden ileriye talep yapması. |
| **19** | `ROL_IZNI_YOK` | Öğrencinin sadece araştırmacı ve teknisyenlere açık olan `CIH-1` kaynağını istemesi. |
| **20** | `SERTIFIKA_YOK` | Kullanıcı `u3`'ün zorunlu `LAB_GUVENLIK` sertifikası olmadan `LAB-1` istemesi. |
| **21** | `BAKIM` | 12:00-13:00 arasındaki bakım penceresiyle çakışma (`11:30 - 12:30`). |
| **22** | `TAMAM (r1)` | **Bakım Bitişi Sınırı:** Bakım 13:00'da biter, talep 13:00'da başlar. Bakımdan sonra hazırlık süresi aranmaz (K2). |
| **23** | `TAMAM (r2)` | **Pik Saat Çarpanı:** CIH-1 enerji yoğun, 10:00-12:00 arası pik çarpanı 1.5 uygulanır. |
| **24** | `TAMAM (r3)` | YAZ-2 için onaylı rezervasyon oluşturulur. |
| **25** | `HAZIRLIK_IHLALI` | YAZ-1'de r1 14:00'da biter. Hazırlık 20 dk olduğu için 14:15 başlangıçlı talep reddedilir. |
| **26** | `ARDISIK_KULLANIM` | Aynı kullanıcı aynı kaynakta iki rezervasyon arasında en az 60 dk boşluk bırakmalıdır (30 dk bırakılmış). |
| **27** | `TAMAM (r4)` | Öğrenci `u2` için geçerli rezervasyon açılır. |
| **28** | `fiyat TAMAM` | Durum ve bakiye değiştirmeden ücret sorgulanır. |
| **29** | `GUVENILIRLIK_DUSUK` | Güvenilirliği < 50 olan kullanıcı paket rezervasyon yapamaz (`kalemler: []`). |
| **30** | `PAKET_BOYUTU` | 1 kalemli paket denemesi (En az 2, en fazla 4 kalem olmalı). |
| **31** | `PAKET_RED` | Kalemlerden biri bakımla çakışır. Hangi kalemin geçtiği, hangisinin kaldığı detaylı raporlanır. |
| **32** | `PAKET_ICI_KESISME` | Kalemler tek başına uygun olsa da aynı kaynakta aralarında 60 dk boşluk yoktur. |
| **33** | `BAKIYE_YETERSIZ` | Kalemler uygun olsa da kullanıcının toplam ücreti karşılayacak bakiyesi yoktur. |
| **34** | `TAMAM (p1)` | 2 kalemli paket onaylanır, `r5` ve `r6` rezervasyonları tek seferde atomik açılır. |
| **35** | `BEKLEME_GEREKSIZ` | Boş bir saat için bekleme listesi açılamaz. |
| **36** | `ROL_IZNI_YOK` | Bekleme açabilmek için diğer şartlar sağlanmalı; rol izni yoksa bekleme açılamaz. |
| **37** | `bekleme TAMAM (b1)` | Güvenilirliği 95 olan kullanıcı sıraya girer (`sira: 1`). |
| **38** | `bekleme TAMAM (b2)` | Güvenilirliği 80 olan kullanıcı sıraya girer (`sira: 2`). **Öncelik testi:** 95 > 80! |
| **39** | `GIRIS_PENCERESI_DISI` | Rezervasyon başlangıcına 10 dakikadan fazla varken giriş yapılamaz. |
| **40** | `sorgu kaynak` | Kaynakta hem BAKIM hem REZERVASYON aralıkları başlangıç saatine göre listelenir. |
| **41** | `saat` | Zaman 09:55'e ilerletilir (giriş penceresine girilir). |
| **42** | `giris TAMAM` | 10 dakika öncesi penceresinde giriş yapılır, durum `KULLANIMDA` olur. |
| **43** | `saat` | Zaman 10:20'ye alınır. r3 başlangıcından 15 dk geçtiği için `GELMEDI` tetiklenir (-15 ceza!). |
| **44** | `giris DURUM_HATASI` | `GELMEDI` durumundaki rezervasyona giriş yapılamaz. |
| **45** | `cikis TAMAM & OTOMATIK_ATAMA` | r2 erken çıkış yapar. Kaynak erken boşalınca bekleme listesindeki `b1` için anında `OTOMATIK_ATAMA` tetiklenir! |
| **46** | `iptal TAMAM` | Başlangıca 2 saatten fazla, 24 saatten az varken iptal: %50 iade! |
| **47** | `TAMAM (r8)` | Kullanıcı `u1` sonraki haftaya rezervasyon yapar. |
| **48** | `saat (HAFTALIK_SIFIRLAMA)` | Zaman bir sonraki Pazartesi 08:00'e sarılır. Pazartesi 00:00'da kotalar sıfırlanır! |
| **49** | `TAMAM (r9)` | Kullanıcı kotasından 4 puan harcar (bakiye: 296). |
| **50** | `iptal (KOTA TAVANI TESTİ)` | Önceki haftadan kalan `r8` (ücret: 48) iptal edilir. Normalde 48 iade almalıdır ama kota tavanı 300 olduğundan **yalnızca 4 puan eklenir, iade alanı 4 döner!** |
| **51** | `sorgu kullanici` | Kullanıcının güncel bakiyesi (sıfırlanmış kota), güvenilirliği ve rezervasyonları doğrulanır. |
| **52** | `sorgu kaynak` | O gün için tamamlanmış/gelinmemiş rezervasyonların doluluk sorgusunda yer almadığı doğrulanır. |
