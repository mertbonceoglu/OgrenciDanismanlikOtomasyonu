# Öğrenci Danışmanlık Otomasyonu

Selçuk Üniversitesi Teknoloji Fakültesi Bilgisayar Mühendisliği bölümü için geliştirilmiş öğrenci danışmanlık otomasyonudur.

## Klasör Yapısı

- `src/OgrenciDanismanlik.Web/` — Ana ASP.NET Core MVC web uygulaması (öğrenci, danışman ve bölüm başkanı panelleri).
- `src/OgrenciDanismanlik.MockObisApi/` — Bağımsız okul/OBİS web servisi simülasyonu (danışman, öğrenci ve giriş doğrulama uçları).
- `baslat.bat` — Windows üzerinde projeyi tek tıkla başlatan betik.
- `docker-compose.yml` — SQL Server ve uygulamayı konteyner olarak çalıştırmak için Docker Compose yapılandırması.
- `OgrenciDanismanlik.slnx` — Visual Studio / .NET çözüm dosyası.

## Web Servisleri ve Veri Akışı

Öğrenci, danışman ve şifre bilgileri otomasyon içinde elle oluşturulmaz; okulun OBİS/SSO sistemini taklit eden harici `OgrenciDanismanlik.MockObisApi` servisinden JSON olarak çekilir *(servis kapalıysa dahili yedek devreye girer)*:

- **Danışman Listesi:** Bölüm koduyla bölümdeki danışmanları getirir (`GET /danismanlik/api/departments/331100/advisors`).
- **Öğrenci Listesi:** Danışman sicil numarasıyla bağlı öğrencileri getirir (`GET /danismanlik/api/advisors/10001/students`).
- **Kimlik Doğrulama:** Kurumsal e-posta ve şifre kontrolü sonucu yalnızca `true / false` döner (`POST /danismanlik/api/auth/verify`).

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
