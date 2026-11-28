# Öğrenci Danışmanlık Otomasyonu (`tf.selcuk.edu.tr/danismanlik`)

Selçuk Üniversitesi Teknoloji Fakültesi Bilgisayar Mühendisliği (`331100`) için geliştirilmiş Öğrenci Danışmanlık Otomasyonu sistemidir.

---

## Klasör Yapısı

```text
OgrenciDanismanlikOtomasyonu/
├── baslat.bat                          # Yerel hızlı başlatıcı (http://localhost:5173/danismanlik)
├── docker-compose.yml                  # SQL Server + OBİS API + Web kurulumu
├── Dockerfile / Dockerfile.obis        # Konteyner tanımları
├── OgrenciDanismanlik.slnx             # Çözüm dosyası
├── docs/                               # Yerel raporlar ve referans formlar (.gitignore ile hariç)
│   ├── raporlar/
│   └── referans-formlar/
└── src/
    ├── OgrenciDanismanlik.MockObisApi/ # Bağımsız Okul/OBİS Mock Web Servis API (Port 5174)
    └── OgrenciDanismanlik.Web/         # Ana ASP.NET Core MVC Uygulaması (Port 5173, /danismanlik)
```

---

## Bağımsız Web Servisleri (3 Servis Sözleşmesi)

1. **1. Web Servisi (`GET /api/advisors/{registryNumber}/students`):**
   Danışmanın 4–5 haneli sicil numarası gönderildiğinde, öğrenci numaralarının altında iç içe (nested) yapıda 6 temel resmi bilgi (*Ad Soyad, Fakülte, Bölüm, Kaçıncı Sınıf, GANO, Aktif / Mezun Olabilir*) döndürür.
2. **2. Web Servisi (`GET /api/departments/{departmentCode}/advisors`):**
   6 haneli bölüm kodu (`331100`) gönderildiğinde bölümdeki danışman öğretim elemanlarının sicil numaralarını ve temel bilgilerini döndürür.
3. **3. Web Servisi (`POST /api/auth/verify`):**
   Kurumsal e-posta ve şifreyi okul kimlik doğrulama servisinde kontrol eder; şifre ve rol sızdırmadan yalnızca `{ isAuthenticated: true/false }` döndürür. Rol ayrımı uygulamanın yerel `Users.Role` tablosundan yapılır.

> **Not:** Canlı sunum kolaylığı için aynı 3 JSON uç noktası ana uygulama altında da (`/danismanlik/api/...`) erişilebilir durumdadır ve harici `5174` portu kapalı olduğunda `HttpObisClient` otomatik olarak dahili `MockObisClient` yedeğine geçer.

---

## Kohort (Sınıf) Veri Yapısı ve Özellikler

- **10 Danışman × 60 Aktif Öğrenci (Toplam 600 Aktif + 8 Arşiv Öğrenci):**
  Her danışman kendi giriş dönemi / sınıf kohortunun danışmanıdır (`10001–10003`: 1. Sınıf, `10004–10005`: 2. Sınıf, `10006–10007`: 3. Sınıf, `10008–10010`: 4. Sınıf; yalnızca birkaç danışmanda 1–2 kişilik kayıt dondurma/intibak istisnası).
- **Öğrenci Bilgi Formu (TF-ÖİŞL-13):** Webcam ile fotoğraf çekme veya dosya yükleme, resmi/raporsuz sağlık özel durumu, anne-baba çalışma durumu kilidi, KYK burs/kredi tekil seçimi, çoklu kardeş ve gelir bilgileri, resmi tek sayfa A4 PDF indirme.
- **Yemek/İhtiyaç Bursu Değerlendirmesi:** Bölüm Başkanı yıllık net asgari ücret ve dönem tarihlerini günceller; sistem kişi başı gelir dilimlerine göre 100 tam puanlık değerlendirmeyi otomatik hesaplar.
- **Dinamik Filtreleme, Sayfalama ve Excel Çıktısı:** Danışman ve Bölüm Başkanı ekranlarında sayfalamalı liste, uygulanan filtreye duyarlı tek sayfa Excel dışa aktarma (`.xlsx`) ve gizlilik korumalı danışman görüşme kayıtları.

---

## Hızlı Başlangıç

### Seçenek 1: Yerel Başlatma (`baslat.bat`)
Proje kökündeki `baslat.bat` dosyasını çalıştırın. LocalDB başlatılır, sunucu ayağa kalkar ve tarayıcı otomatik olarak **`http://localhost:5173/danismanlik`** adresini açar.

### Seçenek 2: Docker Compose
```bash
docker-compose up -d --build
```
Uygulama `http://localhost:5000/danismanlik` adresinden yayınlanır.

---

## Test Kullanıcı Hesapları (Kurumsal E-posta Girişi)

| Rol | Kurumsal E-posta | Şifre | Açıklama |
| :--- | :--- | :--- | :--- |
| **Bölüm Başkanı** | `kemal.ozkan@selcuk.edu.tr` | `Admin123!` | Bölüm özeti, salt-okunur öğrenci/danışman listesi, dönem ve net asgari ücret ayarı |
| **Danışman** | `ali.yilmaz@selcuk.edu.tr` *(veya diğer 9 danışman)* | `Danisman123!` | Kohort öğrenci listesi, burs puanı inceleme, görüşme kayıtları, genel duyurular, Excel/PDF |
| **Öğrenci** | `250101001@ogr.selcuk.edu.tr` | `Ogrenci123!` | KVKK onayı, TF-ÖİŞL-13 bilgi formu, webcam fotoğraf, dolu PDF indirme |
