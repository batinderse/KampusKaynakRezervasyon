# Arayüz Tasarım Kararları

## Tasarım hedefi

Arayüz, kampüs kaynaklarını yöneten kişinin takvim, talep, kullanıcı ve simülasyon işlemlerini tek uygulamada yürütebilmesi için tasarlandı. Öncelik; yoğun bir takvim gününde rezervasyon aralıklarını ayırt etmek, sık kullanılan eylemlere kısa yoldan erişmek ve her işlemden sonra modülün kararını açıkça göstermektir. Arayüz doğrulama ve fiyatlandırma kurallarını kendi başına uygulamaz; sonuçları rezervasyon modülünden alır.

## Ekran düzeni

Üst çubukta başlangıç dosyası seçimi, simüle saat ve sistem özeti bulunur. Bu bilgiler dosya değiştirirken ve zaman ilerletirken görünür kalır. Ana çalışma alanı sekmelere ayrılmıştır: **Kaynak Takvimi**, **Talep Formu**, **Kullanıcı Paneli**, **Olay Günlüğü** ve **Yeni Kayıtlar**. Sekmeler, farklı iş türlerini ayırırken aynı uygulama bağlamında tutar.

Kaynak Takvimi sekmesinde kaynaklar satırlarda, 08.00–22.00 aralığı yatay zaman ekseninde gösterilir. Rezervasyon, bakım ve hazırlık süreleri kaynak satırında işaretlenir. Seçilen kaydın ayrıntıları ve uygulanabilir eylemler yan panelde yer alır; böylece eylem için rezervasyon numarasını elle yazmak gerekmez. Takvim alanı ile ayrıntı paneli arasındaki ayırıcı genişlik ayarına izin verir.

Talep Formu, tekil ve paket taleplerini aynı akışta toplar. Her kalem kendi kaynak ve zaman alanlarını taşır; paket satırları numaralandırılır. Fiyat önizlemesi gönderimden önce gösterilir. Talep kabul edilince takvim sekmesi açılır ve yeni rezervasyon görünür hale gelir. Talep sahibi seçimi kullanıcı paneliyle eşzamanlı tutulur; talep formunda güncel bakiye de gösterilir.

Kullanıcı Paneli, seçilen kişinin bakiyesini, güvenilirliğini, rezervasyonlarını ve bekleme kayıtlarını birlikte sunar. Olay Günlüğü komut ve modül sonucunun JSON biçimini incelemeyi sağlar. Yeni Kayıtlar sekmesi kullanıcı ve kaynak ekleme formlarını yan yana gösterir; rol, sertifika, tür ve izinli rol seçimleri başlangıç dosyasındaki tanımlardan beslenir.

## Renk ve görsel hiyerarşi

Açık tema üzerinde Material Design’ın indigo ana rengi ve amber ikincil rengi kullanılır. Indigo, uygulama kimliği ve önemli gezinme öğeleri için; amber, takvimde bakım gibi dikkat gerektiren durumlar için tercih edilmiştir. Rezervasyon durumlarında yeşil, kırmızı, mavi ve nötr gri tonları kullanılarak durumlar birbirinden ayrılır. Renkler tek başına bilgi taşımasın diye durum metni ve simgeler de gösterilir.

Kartlar ve gruplandırılmış paneller, takvimdeki yoğun bilgiyi bölümlere ayırır. Başlıklar ve gövde metinleri farklı boyut ve ağırlıklarla hiyerarşi kurar; aralıklar ve hizalama, seçim alanları ile eylem düğmelerinin hangi bilgiye ait olduğunu açık eder. Reddedilen taleplerin açıklaması ve başarılı işlem özeti, ilgili formun yakınında gösterilir.

## Etkileşim kararları

- Başlangıç dosyası açılışta seçilebilir; yeni dosya yükleme oturum durumunu yeniden kurar. Oturum açma ekranı kullanılmaz.
- Takvimde gün değiştirilebilir, 15 dakikalık adımlar ve simüle saat çizgisi gösterilir. Rezervasyon seçilince ayrıntı ve eylemler aynı ekranda açılır.
- Talep formunda fiyat önizlemesi gönderimden önce çalıştırılır. Girdiler değiştiğinde eski önizleme geçersizleşir; kullanıcı yanlış ücretle gönderim yapmaz.
- Ret kodları ortak Türkçe açıklama sözlüğüyle sunulur. Paket reddinde her kalem kendi durum ve açıklamasıyla listelenir.
- Simüle saat 15 dakika veya 1 saat ilerletilebilir. Modülün ürettiği olaylar işlem bildirimi ve günlükte görünür.
- Liste seçenekleri yazı yerine seçimle girilir; yeni kullanıcı ve kaynak başarıyla eklendiğinde alanlar bir sonraki kayıt için temizlenir.

## Erişilebilirlik ve yoğun görünüm

Takvim 14 saatlik bir aralığı tek eksende gösterdiğinden, pencere minimum genişliği zaman dilimlerinin okunabilirliğini koruyacak şekilde belirlenmiştir. Saat başları daha güçlü, ara 15 dakikalık işaretler daha hafif çizilir. Kaynak sayısı arttığında satırlar dikey kaydırılır; seçili kaydın ayrıntıları sabit yan panelde kalır.

İşlem durumları metin ve renk birlikte kullanılarak verilir. Düğme etiketleri eylemi doğrudan adlandırır; giriş, çıkış ve iptal rezervasyonun göründüğü satırdan yapılır. Gereksiz onay pencereleri yerine işlem sonucu aynı yerde gösterilir.

## Teknik sınırlar

Arayüz Windows WPF masaüstü uygulamasıdır. Oturum verisi bellekte tutulur; başlangıç dosyasını yeniden yüklemek değişiklikleri sıfırlar. İş kuralları masaüstü kontrollerine kopyalanmaz; geçerlilik ve işlem sonucu çekirdek modülden gelir. Görsel tema Material Design WPF paketine dayanır.
