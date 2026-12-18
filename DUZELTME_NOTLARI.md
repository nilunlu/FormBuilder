# Duzeltilen surum (14 Aralik 2026)

- `FormBuilder.Web/Controllers/AdminController.cs` dosyasindaki `EscapeCsv()` metodu duzeltildi (CS1002 / CS1513 / CS8997).
- `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Sqlite` ve `Microsoft.EntityFrameworkCore.Design` referanslari .NET 10.0.16 seviyesine alindi.
- Gercek .NET derlemesi bu ortamda test edilemedi. Rider'da NuGet Restore ve Build Solution yapilmali.
- NuGet Audit uyarilari tekrar kontrol edilmeli; `10.0.16` transitive dependency paketlerini de gunceller.
- Mevcut yerel SQLite veritabani ayri tutuldugu icin bu ZIP icinde yoktur.
