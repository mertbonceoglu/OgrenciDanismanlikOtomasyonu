# Öğrenci Danışmanlık Otomasyonu (TF-ÖİŞL-13)

Teknoloji Fakültesi için geliştirilmiş, OBİS entegrasyonlu ve Docker üzerinde çalışmaya hazır modern **Öğrenci Danışmanlık Otomasyon Sistemi**.

---

## 🚀 Hızlı Başlangıç

### Seçenek 1: Docker Compose ile Tek Komutta Çalıştırma (Canlı / Sunucu)

Sunucuda hiçbir kurulum yapmadan (sadece Docker kurulu olması yeterlidir) tüm sistemi ayağa kaldırmak için:

```bash
docker-compose up -d --build
```

- **Uygulama Adresi:** `http://localhost:5000`
- **Veritabanı:** MSSQL 2022 Express (Konteyner içinde otomatik oluşturulur ve `sql_data` biriminde kalıcı saklanır)
- **Başlangıç Verileri:** Birim ağacı, dekanlık admini, demo danışmanlar ve mock OBİS senkronizasyonu ile 11 öğrenci otomatik yüklenir.

---

### Seçenek 2: Yerel Geliştirme Ortamı (.NET 10 SDK)

```bash
# Bağımlılıkları yükle ve veritabanını güncelle
cd src/OgrenciDanismanlik.Web
dotnet ef database update

# Uygulamayı başlat (Varsayılan port: 5173)
dotnet run --launch-profile http
```

Tarayıcınızda `http://localhost:5173` adresine gidiniz.

---

## 🔑 Test / Demo Kullanıcı Hesapları

Giriş ekranında **"Hızlı Test Hesapları"** kutucuklarına tıklayarak tek tıkla formları doldurabilirsiniz:

| Rol | Kullanıcı Adı | Şifre | Açıklama |
|---|---|---|---|
| **Yönetici (Admin)** | `admin` | `Admin123!` | Dekanlık Yöneticisi (Birim ağacı, danışman yönetimi, OBİS senkronizasyonu) |
| **Danışman (Hoca)** | `10001` | `Danisman123!` | Dr. Öğr. Üyesi Ali Yılmaz (Kendisine bağlı öğrencileri görür, not ekler) |
| **Danışman (Hoca)** | `10002` | `Danisman123!` | Doç. Dr. Fatma Kılıç |
| **Danışman (Hoca)** | `10003` | `Danisman123!` | Prof. Dr. Hasan Ekinci (Yazılım Müh.) |
| **Öğrenci** | `250101001` | `10000000146` (TC No) | Elif Yıldız (1. Girişte şifre değiştirme ve KVKK onayı zorunludur) |

---

## 🛠️ Mimari ve Teknolojik Tercihler

- **Framework:** .NET 10 (LTS - En güncel ve uzun ömürlü .NET sürümü)
- **Veritabanı & ORM:** Microsoft SQL Server & Entity Framework Core (Code-First)
- **Arayüz:** ASP.NET Core MVC (Razor), Modern Vanilla CSS Tasarım Sistemi (Plus Jakarta Sans tipografisi, cam efektleri, mikro-animasyonlar, responsive mobil uyumlu)
- **Kimlik Doğrulama:** ASP.NET Core Cookie Authentication & PBKDF2 Password Hashing (İleride merkezi SSO veya LDAP bağlantısına hazır soyutlama)
- **Arka Plan Servisleri:** `PeriodicTimer` tabanlı `ObisSyncBackgroundService` (Sunucuda ekstra araç gerekmeden periyodik senkronizasyon)

---

## 📋 Veritabanı ve Veri Modeli (TF-ÖİŞL-13)

Veritabanı ilişkisel ve mantıksal tablolara ayrılmıştır:

1. **`Units`**: Üniversite &rarr; Fakülte &rarr; Bölüm hiyerarşisi (Self-referencing).
2. **`Users`**: Giriş kimlikleri, hash'lenmiş şifreler ve roller.
3. **`Advisors`**: Sicil numarası, unvan, bağlı bölüm ve öğrenci ilişkileri.
4. **`Students`**: OBİS'ten çekilen salt-okunur resmi bilgiler (Ad, Soyad, TC, Bölüm, Öğretim Türü, Sınıf, GANO).
5. **`AdvisorAssignments`**: Danışman atama geçmişi (Öğrencinin geçmişteki tüm danışmanları tarih aralığıyla saklanır).
6. **`AdvisorNotes`**: Danışmanın öğrenci hakkında aldığı görüş ve hatırlatmalar (Notlar doğrudan öğrenciye bağlıdır; danışman değişse bile yeni danışmana aktarılır).
7. **`StudentPersonalInfos`**: Fotoğraf, kan grubu, cep telefonu, ikamet adresi, barınma türü, önceki lise.
8. **`StudentHealthInfos`**: Engel oranı/açıklaması, kronik hastalık, şehit/gazi çocuğu, yetiştirme yurdu.
9. **`StudentParents`**: Anne ve Baba için tek tabloda öğrenim, meslek, sosyal güvence, gelir ve hayatta olma durumu.
10. **`StudentFamilyInfos`**: Aile birlikteliği, ortalama gelir, oturulan ev, sahip olunan mülkler (flags enum), kardeş sayıları, öğrencinin kendi bursu, kredisi ve çalışma geliri.
11. **`ObisSyncLogs`**: Her senkronizasyonun başlangıç zamanı, tetikleyeni, eklenen/güncellenen/pasife alınan öğrenci sayıları ve hata kayıtları.

---

## 🔄 OBİS Entegrasyonu (Mock vs. Canlı)

Geliştirme aşamasında gerçek OBİS API'si yerine `MockData/obis-mock-data.json` dosyası kullanılır.

- Fakülte gerçek API'yi canlıya aldığında **tek bir satır kod bile değiştirmeden** sadece `appsettings.json` (veya Docker ortam değişkenleri) güncellenir:

```json
"Obis": {
  "UseMock": false,
  "BaseUrl": "https://obis.universite.edu.tr/api/v1",
  "ApiKey": "FAKULTE_GIZLI_ANAHTARI",
  "SyncIntervalMinutes": 180
}
```

---

## ⚖️ KVKK Uyumluluğu

- **Aydınlatma ve Açık Rıza Ayrımı:** Genel aydınlatma onayı ile sağlık/özel durum verilerinin işlenmesine ilişkin açık rıza iki ayrı onay kutusu olarak sunulur.
- **Sürümlendirme:** KVKK metni güncellendiğinde (`Kvkk:Version`), sistem öğrencilerden otomatik olarak tekrar onay talep eder.
- **Güvenlik Filtresi:** KVKK onayını tamamlamamış öğrenciler `[RequireKvkkApproval]` filtresi ile doğrudan onay sayfasına yönlendirilir.
