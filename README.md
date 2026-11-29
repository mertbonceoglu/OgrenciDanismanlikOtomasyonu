# Öğrenci Danışmanlık Otomasyonu

Selçuk Üniversitesi Teknoloji Fakültesi Bilgisayar Mühendisliği bölümü için geliştirilmiş öğrenci danışmanlık, bilgi formu (`TF-ÖİŞL-13`) ve burs puanlama otomasyonudur.

## Klasör Yapısı

- `src/OgrenciDanismanlik.Web/` — Ana ASP.NET Core MVC web uygulaması (öğrenci, danışman ve bölüm başkanı panelleri).
- `src/OgrenciDanismanlik.MockObisApi/` — Bağımsız okul/OBİS web servisi simülasyonu (danışman, öğrenci ve giriş doğrulama uçları).
- `baslat.bat` — Windows üzerinde projeyi tek tıkla başlatan betik.
- `docker-compose.yml` — SQL Server ve uygulamayı konteyner olarak çalıştırmak için Docker Compose yapılandırması.
- `OgrenciDanismanlik.slnx` — Visual Studio / .NET çözüm dosyası.

## Nasıl Başlatılır?

**Gereksinimler:** .NET 10 SDK ve SQL Server LocalDB *(Windows'ta Visual Studio ile birlikte gelir)*.

1. Proje kökündeki `baslat.bat` dosyasına çift tıklayın (veya terminalden `dotnet run --project src/OgrenciDanismanlik.Web --launch-profile http` çalıştırın).
2. Tarayıcı otomatik olarak **`http://localhost:5173/danismanlik`** adresini açacaktır.

**Docker ile başlatmak için:**

```bash
docker-compose up -d --build
```

## Test Hesapları

| Rol | Kurumsal E-posta | Şifre |
| :--- | :--- | :--- |
| **Bölüm Başkanı** | `kemal.ozkan@selcuk.edu.tr` | `Admin123!` |
| **Danışman** | `ali.yilmaz@selcuk.edu.tr` | `Danisman123!` |
| **Öğrenci** | `250101001@ogr.selcuk.edu.tr` | `Ogrenci123!` |
