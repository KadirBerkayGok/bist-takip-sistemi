# =====================================================================
# fiyat_cek.py : yahoo finance'tan hisselerin gecmis gunluk fiyatlarini
#                cekip fiyatlar.csv dosyasina yazan script (adim 9)
# kullanim: python fiyat_cek.py            -> son 2 yil
#           python fiyat_cek.py 1y         -> son 1 yil (yfinance period degeri)
# gerekli paketler: pip install -r requirements.txt
# =====================================================================

import csv
import sys
from pathlib import Path

import yfinance as yf

# 02_ornek_veri.sql icindeki 30 hisse ile ayni liste
# yahoo'da bist hisseleri ".IS" ekiyle duruyor, veritabaninda ise eksiz tutuyorum
SEMBOLLER = [
    "GARAN", "AKBNK", "ISCTR", "YKBNK", "VAKBN", "HALKB",
    "THYAO", "PGSUS", "TAVHL",
    "ASELS",
    "TUPRS", "ENJSA", "AKSEN",
    "EREGL", "KRDMD",
    "KCHOL", "SAHOL",
    "BIMAS", "MGROS", "SOKM",
    "FROTO", "TOASO",
    "TCELL", "TTKOM",
    "ULKER", "AEFES", "CCOLA",
    "ARCLK",
    "PETKM",
    "SISE",
]

# csv'yi scriptin yanina yaziyorum
CSV_YOLU = Path(__file__).with_name("fiyatlar.csv")


def main() -> None:
    period = sys.argv[1] if len(sys.argv) > 1 else "2y"   # varsayilan 2 yillik veri
    yahoo_kodlari = [s + ".IS" for s in SEMBOLLER]        # THYAO -> THYAO.IS

    # tum hisseleri tek istekte cekiyorum, auto_adjust=False ile ham fiyatlari aliyorum
    veri = yf.download(
        yahoo_kodlari,
        period=period,           # ne kadar geriye gidilecek (2y = 2 yil)
        interval="1d",           # gunluk mum
        group_by="ticker",       # kolonlar hisse bazinda gruplansin: veri["THYAO.IS"]["Close"]
        auto_adjust=False,       # temettu/bolunme duzeltmesi yapma, ham fiyat
        progress=False,          # ilerleme cubugu basma
        threads=True,            # hisseleri paralel indir (hizli)
    )

    satir_sayisi = 0                                           # kac satir yazdigimizi sayiyorum
    with CSV_YOLU.open("w", newline="", encoding="utf-8") as f:   # newline="": windows'ta bos satir olmasin
        yazici = csv.writer(f)
        # basliklar StagingFiyat tablosunun sutunlariyla ayni sirada
        yazici.writerow(["Sembol", "Tarih", "Acilis", "Yuksek", "Dusuk", "Kapanis", "Hacim"])

        for sembol in SEMBOLLER:
            kod = sembol + ".IS"
            df = None
            if kod in veri.columns.get_level_values(0):
                df = veri[kod].dropna(subset=["Close"])   # kapanisi olmayan gunleri atliyorum

            # toplu istekte bazen tek tek hisseler bos donuyor, onlari bir kez tek basina tekrar deniyorum
            if df is None or df.empty:
                tekrar = yf.download(kod, period=period, interval="1d", group_by="ticker",
                                     auto_adjust=False, progress=False, threads=False)
                if kod in tekrar.columns.get_level_values(0):
                    df = tekrar[kod].dropna(subset=["Close"])

            if df is None or df.empty:
                print(f"uyari: {kod} icin veri gelmedi")
                continue

            for tarih, r in df.iterrows():                     # her gun bir satir
                yazici.writerow([
                    sembol,                                    # veritabanindaki gibi eksiz sembol
                    tarih.strftime("%Y-%m-%d"),                # sql server'in sorunsuz okudugu tarih bicimi
                    round(float(r["Open"]), 4),                # acilis
                    round(float(r["High"]), 4),                # gun ici en yuksek
                    round(float(r["Low"]), 4),                 # gun ici en dusuk
                    round(float(r["Close"]), 4),               # kapanis
                    int(r["Volume"]) if r["Volume"] == r["Volume"] else "",   # NaN ise bos birakiyorum
                ])
                satir_sayisi += 1

    print(f"{satir_sayisi} satir yazildi -> {CSV_YOLU}")


if __name__ == "__main__":
    main()
