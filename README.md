# Randevu API

Kuaför, klinik veya danışmanlık gibi randevuyla çalışan yerler için REST API. Müşteri hizmeti ve personeli seçer, boş saatleri görür, randevu alır. Aynı saate iki kişi yazılamaz.

ASP.NET Core 9 · EF Core · SQLite · JWT · xUnit

## Çalıştırma

```
dotnet run --project src/Randevu.Api
```

API `http://localhost:5080` adresinde açılır. Veritabanı ilk açılışta oluşur ve örnek bir personel ile iki hizmet eklenir. OpenAPI tanımı: `/openapi/v1.json`

Geliştirme ortamındaki yönetici hesabı `appsettings.Development.json` içindedir. Canlı ortamda anahtar ortam değişkeniyle verilir, verilmezse uygulama açılmaz:

```
Jwt__Key=<en az 32 karakter>
```

## Uç noktalar

| | Adres | Kim |
|---|---|---|
| POST | `/api/auth/register`, `/api/auth/login` | herkes |
| GET | `/api/services`, `/api/staff` | herkes |
| GET | `/api/staff/{id}/slots?serviceId=1&date=2030-01-07` | herkes |
| POST | `/api/appointments` | müşteri |
| GET | `/api/appointments` | kendi randevuları |
| DELETE | `/api/appointments/{id}` | sahibi veya yönetici |
| GET | `/api/appointments/all?date=2030-01-07` | yönetici |
| POST | `/api/services`, `/api/staff` | yönetici |

## Nasıl çalışıyor?

**Boş saatler.** `SlotCalculator` veritabanını bilmez: mesai saatlerini, dolu aralıkları ve şu anki zamanı alır, boş aralıkları döndürür. Bu yüzden tek başına test edilebiliyor. Randevu alırken de aynı hesap kullanılıyor, yani listede görünmeyen bir saate kayıt yapılamıyor.

**Çift kayıt.** Müsaitlik kontrolü ve kayıt tek bir serializable transaction içinde. Testlerden biri aynı saate beş isteği aynı anda gönderip yalnızca birinin kabul edildiğini doğruluyor.

**İptal.** Müşteri randevuya iki saat kalana kadar iptal edebilir. Yönetici her zaman iptal edebilir.

**Saat dilimi.** Saatler işletmenin yerel saatidir. Sunucu farklı bir dilimdeyse `TZ` ayarlanmalı.

## Testler

```
dotnet test
```

API testleri gerçek HTTP istekleriyle, her test için ayrı bir SQLite dosyasında çalışır.

## Eksikler

- E-posta veya SMS hatırlatması yok
- Resmi tatil ve izin günü tanımlanamıyor
