using System.ComponentModel.DataAnnotations;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>Kullanıcı rolleri.</summary>
public enum UserRole
{
    [Display(Name = "Yönetici")] Admin = 1,
    [Display(Name = "Danışman")] Advisor = 2,
    [Display(Name = "Öğrenci")] Student = 3
}

/// <summary>Birim ağacındaki düğüm türleri (Üniversite > Fakülte > Bölüm).</summary>
public enum UnitType
{
    [Display(Name = "Üniversite")] University = 1,
    [Display(Name = "Fakülte")] Faculty = 2,
    [Display(Name = "Bölüm")] Department = 3
}

/// <summary>Öğrencinin sistemdeki durumu (OBİS senkronizasyonu ile güncellenir).</summary>
public enum StudentStatus
{
    [Display(Name = "Aktif")] Active = 1,
    [Display(Name = "Pasif (Kaydı Silindi)")] Passive = 2,
    [Display(Name = "Mezun")] Graduated = 3
}

public enum EducationType
{
    [Display(Name = "Normal Öğretim")] Normal = 1,
    [Display(Name = "İkinci Öğretim")] Evening = 2
}

public enum BloodType
{
    [Display(Name = "A Rh+")] APositive = 1,
    [Display(Name = "A Rh-")] ANegative = 2,
    [Display(Name = "B Rh+")] BPositive = 3,
    [Display(Name = "B Rh-")] BNegative = 4,
    [Display(Name = "AB Rh+")] ABPositive = 5,
    [Display(Name = "AB Rh-")] ABNegative = 6,
    [Display(Name = "0 Rh+")] ZeroPositive = 7,
    [Display(Name = "0 Rh-")] ZeroNegative = 8
}

/// <summary>Öğrencinin kaldığı yer (formdaki "Adresi" satırı).</summary>
public enum HousingType
{
    [Display(Name = "Ev (Aile Yanı)")] Home = 1,
    [Display(Name = "KYK / Devlet Yurdu")] KykDormitory = 2,
    [Display(Name = "Özel Yurt")] PrivateDormitory = 3,
    [Display(Name = "Diğer")] Other = 4,
    [Display(Name = "Öğrenci Evi (Kira)")] StudentHouseRent = 5
}

public enum StudentWorkType
{
    [Display(Name = "Çalışmıyor")] None = 0,
    [Display(Name = "Kısmi Zamanlı (Part-Time)")] PartTime = 1,
    [Display(Name = "Sigortalı Tam Zamanlı")] FullTime = 2
}

public enum ParentType
{
    [Display(Name = "Anne")] Mother = 1,
    [Display(Name = "Baba")] Father = 2
}

public enum ParentEmploymentStatus
{
    [Display(Name = "Çalışıyor")] Working = 1,
    [Display(Name = "Çalışmıyor")] NotWorking = 2,
    [Display(Name = "Emekli")] Retired = 3
}

public enum EducationLevel
{
    [Display(Name = "Okuryazar Değil")] Illiterate = 1,
    [Display(Name = "Okuryazar")] Literate = 2,
    [Display(Name = "İlkokul")] Primary = 3,
    [Display(Name = "Ortaokul")] Middle = 4,
    [Display(Name = "Lise")] HighSchool = 5,
    [Display(Name = "Ön Lisans")] Associate = 6,
    [Display(Name = "Lisans")] Bachelor = 7,
    [Display(Name = "Yüksek Lisans")] Master = 8,
    [Display(Name = "Doktora")] Doctorate = 9
}

public enum ParentsMaritalStatus
{
    [Display(Name = "Birlikte")] Together = 1,
    [Display(Name = "Boşanmış")] Divorced = 2,
    [Display(Name = "Ayrı")] Separated = 3
}

/// <summary>Ailenin oturduğu ev.</summary>
public enum FamilyHousingType
{
    [Display(Name = "Kendi Evi")] OwnHouse = 1,
    [Display(Name = "Lojman / Kira Ödemeden Oturulan Yakının Evi")] RentFree = 2,
    [Display(Name = "Kredi Ödemeli Kendi Evi")] Mortgage = 3,
    [Display(Name = "Kira")] Rent = 4
}

[Flags]
public enum DisabledFamilyMembers
{
    [Display(Name = "Yok")] None = 0,
    [Display(Name = "Anne")] Mother = 1,
    [Display(Name = "Baba")] Father = 2,
    [Display(Name = "Kardeş")] Sibling = 4
}

[Flags]
public enum FamilyAssets
{
    [Display(Name = "Yok")] None = 0,
    [Display(Name = "Yazlık Ev")] SummerHouse = 1,
    [Display(Name = "Dükkân")] Shop = 2,
    [Display(Name = "Kira Getiren Ev")] RentalHouse = 4,
    [Display(Name = "Araba")] Car = 8
}

/// <summary>Danışman görüşme notu kategorileri.</summary>
public enum AdvisorNoteCategory
{
    [Display(Name = "Genel Görüşme")] General = 1,
    [Display(Name = "Akademik Durum")] Academic = 2,
    [Display(Name = "Burs / Sosyal Destek")] Scholarship = 3,
    [Display(Name = "Staj / Kariyer")] Career = 4,
    [Display(Name = "Özel Durum")] Special = 5
}
