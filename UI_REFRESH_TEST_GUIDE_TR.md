# FormBuilder — Arayüz & Kullanılabilirlik Kontrolü

Bu paket, testleri geçen `FormBuilder_Validation_Enhanced` sürümünün **UI yenilemesidir**. JSON şeması, DI, yetkilendirme, veritabanı tabloları ve C# backend validasyon kuralları **değiştirilmedi**.

## Neler değişti?

1. Dashboard: formları oluşturma, doğrulama, yayımlama ve paylaşma için dört adımlık yol ve son formlara hızlı erişim.
2. My Forms: All / Published / Drafts filtreleri (bulunan mevcut kayıtlar üzerinde, tarayıcıda çalışır); arama mevcut sunucu aramasını kullanır.
3. Studio: açık iş akışı, kaydedilmemiş değişiklik etiketi ve sayfadan çıkarken uyarı, JSON düzenlemeleri kaybolmadan önce onay, erişilebilir alan başlıkları, ID düzenlemesinde daha anlaşılır hata, preview testinde başarı/hata açıklaması.
4. Public Forms: zorunlu alanları doldurma ilerlemesi, hata alınırsa ilk hatalı alana odaklanma, daha anlaşılır tamamlandı mesajı.
5. Yumuşak pembe/lavanta krom vurgular, mobil ekran iyileştirmeleri ve erişilebilirlik ayrıntıları.

## Rider testi

1. Mevcut veritabanını ve projeni yedekle.
2. Yeni ZIP içindeki `FormBuilder.sln` dosyasını Rider'da aç; Restore ve `Build → Rebuild Solution` yap.
3. `FormBuilder.Web` → Run. Admin/Creator ile Dashboard'a gir; 4 istatistik ve 4 adımlı rehberi gör.
4. My Forms'ta **Published / Drafts** filtresini dene. Arama yaptıktan sonra filtreler yalnızca arama sonucuna uygulanır.
5. Studio'da başlığı veya bir alanı değiştir → `UNSAVED CHANGES` görünmeli. Kaydet → `SAVED` olmalı.
6. JSON Source'a bir karakter ekle, Apply demeden Visual Editor'a dön → 'unapplied JSON edits' uyarısı çıkmalı; vazgeçebilmelisin.
7. Live Preview'da required alanı boş bırakıp **Test validation** yap → kaç hatalı alan olduğunu gör. Geçerli değerler girip tekrarla → başarı mesajı.
8. Bir formu Publish+Save yap. Public linkte alanları doldurdukça ilerleme çubuğu ve Required sayacı güncellenmeli.
9. Geçersiz isim (Letters Only kurallı `Nil123`) gönderilmeye çalışıldığında hata göstermeli; geçerli isim sunulunca kayıt kabul edilmeli.
10. Regression: `dotnet run --project tests/ValidationChecks/ValidationChecks.csproj` ve `node tests/form-engine.test.cjs`.

## Notlar

- Yeni C# migration gerekmiyor, **veritabanı şeması değişmedi**. Önceki SQLite veritabanını eski proje kapalıyken yeni projede `FormBuilder.Web/App_Data/formbuilder.sqlite` konumuna kopyalayabilirsin.
- Bu UI sürümünde otomatik filtre ve önizleme sonuçları için DOM/JavaScript kullanılıyor; sunucu tarafı yetkilendirme ve validasyon eskisi gibi zorunlu.
- `My Forms` filtresi server-side sayfalama yapmaz; mevcut arama sonuçlarında çalışan görünüm filtresidir.
- Bu ortamda .NET SDK bulunmadığı için C# derlemesi Rider üzerinden doğrulanmalıdır. JavaScript kontrolleri ve mevcut Node testleri çalıştırıldı.
