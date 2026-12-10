
# BIST Analytics

### Borsa İstanbul Hisse Takip, Teknik Analiz ve Sanal Portföy Platformu

![C#](https://img.shields.io/badge/C%23-512BD4?style=for-the-badge)
![.NET](https://img.shields.io/badge/.NET_10-512BD4?style=for-the-badge)
![Python](https://img.shields.io/badge/Python-3776AB?style=for-the-badge)
![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927?style=for-the-badge)
![JavaScript](https://img.shields.io/badge/JavaScript-F7DF1E?style=for-the-badge)
![Docker](https://img.shields.io/badge/Docker-2496ED?style=for-the-badge)

## Proje Hakkında

BIST Analytics, Borsa İstanbul'da işlem gören hisse
senetlerinin güncel ve geçmiş fiyat verilerini analiz
etmek, teknik göstergeler üzerinden AL/SAT sinyalleri
üretmek ve sanal portföy işlemleri gerçekleştirmek
amacıyla geliştirilen web tabanlı bir finansal analiz
platformudur.

Proje, Marmara Üniversitesi Teknoloji Fakültesi
Bilgisayar Mühendisliği Bölümü, BLM3001 Veritabanı
Yönetim Sistemleri dersi kapsamında geliştirilmektedir.

## Proje Özellikleri

- [ ] Gerçek piyasa verilerinin otomatik aktarılması
- [ ] Piyasa özeti ve interaktif dashboard
- [ ] Hisse senedi arama ve filtreleme
- [ ] İnteraktif mum ve çizgi grafikleri
- [ ] SMA20 ve SMA50 teknik göstergeleri
- [ ] Otomatik AL/SAT sinyal üretimi
- [ ] Sektörel analiz ve ısı haritaları
- [ ] Sanal portföy yönetimi
- [ ] Kişiselleştirilebilir izleme listesi
- [ ] Hisse performans karşılaştırması
- [ ] Geçmiş verilerle strateji testi
- [ ] Fiyat alarmları
- [ ] Sistem yönetim paneli
- [ ] İnteraktif veritabanı şeması
- [ ] Raporlama ve dışa aktarma

## Kullanılan Teknolojiler

| Katman | Teknoloji |
|---|---|
| Backend | ASP.NET Core MVC, C# |
| Veritabanı | Microsoft SQL Server |
| Veri erişimi | ADO.NET, Microsoft.Data.SqlClient |
| Frontend | HTML, CSS, JavaScript, Razor |
| Veri servisi | Python, yfinance, pyodbc |
| Grafikler (planlanan) | Lightweight Charts, Apache ECharts |
| Altyapı | Docker |
| Versiyon kontrolü | Git, GitHub |

## Sistem Mimarisi

```mermaid
flowchart TD
    A[Yahoo Finance] --> B[Python Data Service]
    B --> C[StagingFiyat]
    C --> D[SQL Server - BistDB]
    D --> E[Technical Analysis and Signals]
    D --> F[ASP.NET Core Backend]
    E --> F
    F --> G[REST API]
    G --> H[Interactive Web Interface]
    H --> I[Dashboard]
    H --> J[Stock Analysis]
    H --> K[Virtual Portfolio]
    H --> L[Sector Analysis]
```

## Veritabanı Tasarımı

Veritabanı ilişkisel model kullanılarak tasarlanmış
ve üçüncü normal forma (3NF) uygun hale getirilmiştir.

| Tablo | Açıklama |
|---|---|
| Sektor | Sektör bilgileri |
| Hisse | Hisse senedi bilgileri |
| FiyatGecmisi | Geçmiş fiyat hareketleri |
| AnlikFiyat | Son fiyat bilgileri |
| TeknikGosterge | Teknik analiz sonuçları |
| Sinyal | AL/SAT sinyalleri |
| Kullanici | Kullanıcı hesapları |
| IzlemeListesi | Takip edilen hisseler |
| PortfoyIslem | Sanal alım ve satım işlemleri |
| StagingFiyat | Geçici veri aktarım alanı |
| IslemLog | Sistem ve işlem kayıtları |

### ER Diyagramı

![ER Diagram](rapor/diagramlar/Bist_Proje.drawio.png)

## Proje Yapısı

```text
bist-takip-sistemi/
├── archive/
│   └── sql/
├── data-service/
├── docs/
├── rapor/
│   ├── ara_rapor_1/
│   └── diagramlar/
├── scripts/
├── sql/
├── tests/
├── web/
│   └── BistAnalytics/
├── .gitignore
└── README.md
```

## Geliştirme Durumu

- [x] Proje planlaması
- [x] İlişkisel veritabanı tasarımı
- [x] ER diyagramı
- [x] Normalizasyon
- [x] DDL ve DML sorguları
- [x] Örnek veri seti
- [x] ASP.NET proje kurulumu
- [ ] Gerçek veri entegrasyonu
- [ ] Backend geliştirme
- [ ] Frontend geliştirme
- [ ] İleri SQL işlemleri
- [ ] Entegrasyon testleri
- [ ] Final raporu

## Proje Ekibi

- Serra Tanış
- Kadir Berkay Gök
- Hüda Nur Çiçek

## Akademik Bilgiler

- Üniversite: Marmara Üniversitesi
- Fakülte: Teknoloji Fakültesi
- Bölüm: Bilgisayar Mühendisliği
- Ders: BLM3001 Veritabanı Yönetim Sistemleri

## Sorumluluk Reddi

Bu proje akademik ve eğitim amaçlı geliştirilmektedir.
Üretilen teknik analiz sinyalleri yatırım tavsiyesi
niteliğinde değildir. Sanal portföy işlemlerinde
gerçek para kullanılmaz. Piyasa verileri gecikmeli
olabilir.

---

BIST Analytics | 2026
