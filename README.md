# YMH219 — Konuşma ve Metin

Özgür Ulusoy — 250541083

Nesne Tabanlı Programlama dersi için C# ile geliştirilen Windows Forms uygulaması. Yazılan metni seslendirir; mikrofondan alınan konuşmayı metne dönüştürür.

## Teknolojiler

- C#, .NET 10 ve Windows Forms
- System.Speech 10.0.14
- Windows SAPI seslendirme ve konuşma tanıma motorları

## Çalıştırma

Windows ve .NET 10 SDK gereklidir. Seslendirme için kurulu bir SAPI sesi ve ses çıkışı; konuşma tanıma için kurulu, System.Speech ile uyumlu bir tanıma motoru gerekir. Mikrofonla kullanımda Windows'un masaüstü uygulamalarına mikrofon erişimi açık olmalıdır.

Repository klasöründe:

```powershell
dotnet restore YMH219-SpeechApp.sln
dotnet run --project SpeechApp/SpeechApp.csproj
```

Visual Studio'da .NET masaüstü geliştirme bileşenleriyle çözüm dosyası da açılabilir.

## Kullanım

**Metinden Sese:** Kurulu seslerden birini seçin, o dilde metin yazın ve Başlat'a basın. Duraklat / Devam Et, Durdur ve Temizle düğmeleri bulunur. Okuma hızı -10 ile 10 arasında ayarlanabilir. Metin sınırı 20.000 karakterdir.

**Konuşmadan Metne:** Tanıma dilini seçip Mikrofonu Başlat'a basın. Tanınan cümleler metin alanında; saat ve güven değerleri geçmiş listesinde görünür. Durdur mikrofon girişini kapatır. Dinleme durduktan sonra metin temizlenebilir veya TXT Kaydet ile UTF-8 dosyası olarak saklanabilir. WAV Aç ile konuşma içeren PCM WAV dosyası da çözümlenebilir.

Seslendirme ve tanıma aynı anda başlatılamaz. Durum alanı mikrofonun ve işlemin durumunu gösterir. Eksik cihaz, tanıma motoru veya dosya hataları kullanıcıya bildirilir. Ses ve metin bir bulut servisine gönderilmez; API anahtarı gerekmez.

## Dil desteği

Seslendirme sesleri ve konuşma tanıma motorları ayrı listelerdir. Türkçe ses bulunması Türkçe konuşma tanımanın da kurulu olduğu anlamına gelmez. Uygulama yalnızca sistemde bulunan motorları gösterir.

Kontrol edilen bilgisayarda Türkçe seslendirme sesi bulunurken Türkçe tanıma motoru bulunmamaktadır. Konuşma tanıma örneği en-US motoruyla çalıştırılmıştır; bu motor seçiliyken İngilizce konuşulmalıdır. Tanıma doğruluğu mikrofon, ortam gürültüsü ve telaffuza bağlıdır.

## Ekran görüntüleri

Metin seslendirme:

![Metinden sese](docs/01-metinden-sese.png)

İngilizce örnek WAV dosyasından elde edilen metin, saat ve güven değerleri:

![Konuşmadan metne](docs/02-konusmadan-metne.jpg)

## Kontroller

```powershell
dotnet build YMH219-SpeechApp.sln -c Release
dotnet run --project SpeechApp.Checks/SpeechApp.Checks.csproj -c Release
```

Kontrol projesi en-US seslendirme sesi ve en-US tanıma motoru gerektirir. Gerçek SAPI motoruyla örnek ses üretimi ve çözümleme, boş/uzun metin, hız sınırı, eksik dosyadan sonra toparlanma ve işlem durumları dahil 12 kontrol içerir.

Derleme hatasız tamamlandı ve 12 kontrol geçti. Arayüzde seslendirme, duraklatma/devam etme, mikrofon başlatma/durdurma, WAV çözümleme, TXT kaydı ve temizleme denendi. Kaydedilen TXT içeriği tanınan metinle karşılaştırıldı. Tanıma testi sentezlenmiş sesle yapıldı; canlı insan konuşmasıyla doğruluk ölçümü yapılmadı.
