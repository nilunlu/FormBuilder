# FormBuilder – Rider ile başlatma

1. ZIP'i aç, Rider'da **FormBuilder.sln** dosyasını seç.
2. Rider'ın NuGet paketlerini indirmesini (Restore) bekle. İlk defa internet gerekir.
3. Run configuration olarak **FormBuilder.Web** seç.
4. Yeşil Run'a bas ve **http://localhost:5083** adresini aç.
5. **Register** ile ilk hesabı oluştur. *Development* ortamındaki ilk kullanıcı Admin olur.
6. Üst menüden **Studio** seç. Yeni formu düzenle, **Publish form** kutusunu seç ve **Save form** de.
7. Formun `/f/...` bağlantısını ayrı / gizli pencerede aç, doldur ve gönder.
8. **Dashboard / My Forms / Responses** bölümlerinden gerçek kayıtları incele.

Örnek JSON: `examples/student-application.json` (Studio → JSON Source → yapıştır → Apply JSON).

**Önemli:** Bu proje dosyaları hazır ancak bu çalışma ortamında .NET SDK olmadığı için C# derlemesi ve gerçek veritabanı testi yapılamadı. Rider'da Build/Run sırasında hata görürsen ekran görüntüsünü gönder. Şifreleri ve veritabanını paylaşma.

Veritabanı otomatik olarak `FormBuilder.Web/App_Data/formbuilder.sqlite` içinde oluşturulur. Başlangıç sürümünde `EnsureCreated` kullanıldı, **migration dosyaları yok**. Sonradan tablo yapısını değiştirirsek migration'a geçeceğiz.

Bu proje localhost üzerinde geliştirme/prototip amaçlıdır; internete açmadan önce README'deki güvenlik adımlarını uygula.


## Creator ve Share/Embed — yeni surum
1. Admin hesabi ile giris yap. `http://localhost:5083/admin/users` sayfasinda eski User hesaplarini Creator yapabilirsin.
2. Yeni kayit olan hesaplar (Development ortamindaki ilk Admin haric) otomatik Creator olur.
3. Creator `http://localhost:5083/studio` panelinde kendi formunu olusturabilir.
4. Formu Publish yaptiktan sonra My Forms > Share / Embed sayfasindan link veya iframe kodunu kopyalayabilir.
5. Misafirler birden fazla yanit kabul eden formlari doldurabilir. Tek yanitli formlar hesaba giris gerektirir; bunlari iframe yerine dogrudan link ile paylas.
6. Mevcut veritabani dosyan varsa `FormBuilder.Web/App_Data/formbuilder.sqlite` dosyasinin yedegini al; yeni projeye tasimak istersen uygulama kapaliyken ayni konuma kopyala.
