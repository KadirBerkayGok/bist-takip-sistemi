# =====================================================================
# canli_fiyat.py : yahoo'dan guncel fiyatlari cekip AnlikFiyat tablosuna
#                  yazan script (adim 21). orm yok, duz sql + pyodbc.
# kullanim: python canli_fiyat.py              -> her 60 sn'de bir calisir (Ctrl+C ile durur)
#           python canli_fiyat.py 30           -> her 30 sn'de bir
#           python canli_fiyat.py --bir-kez    -> tek sefer calisip cikar
# hisse listesini veritabanindaki Hisse tablosundan aliyorum.
# not: yahoo bist verisi ~15 dk gecikmeli; seans disinda son kapanis gelir.
# =====================================================================

import os                    # ortam degiskeninden baglanti cumlesi okumak icin
import sys                   # komut satiri argumanlari
import time                  # turlar arasi bekleme
from datetime import datetime

import pyodbc                # sql server'a baglanan surucu (orm degil, duz sql)
import yfinance as yf        # yahoo finance verisi

# BIST_DB ortam degiskeni varsa onu, yoksa yerel SQLEXPRESS + windows girisini kullaniyorum
BAGLANTI = os.environ.get(
    "BIST_DB",
    r"DRIVER={ODBC Driver 17 for SQL Server};SERVER=localhost\SQLEXPRESS;"
    r"DATABASE=BistDB;Trusted_Connection=yes;",
)

# hisse yoksa ekler, varsa gunceller (tek komutta)
# ? isaretleri parametre: degerler ayri gonderiliyor, sql injection olmuyor
MERGE_SQL = """
MERGE AnlikFiyat AS hedef
USING (SELECT ? AS HisseId, ? AS SonFiyat, ? AS OncekiKapanis) AS kaynak
    ON hedef.HisseId = kaynak.HisseId
WHEN MATCHED THEN
    UPDATE SET SonFiyat = kaynak.SonFiyat,
               OncekiKapanis = kaynak.OncekiKapanis,
               GuncellemeZamani = GETDATE()
WHEN NOT MATCHED THEN
    INSERT (HisseId, SonFiyat, OncekiKapanis, GuncellemeZamani)
    VALUES (kaynak.HisseId, kaynak.SonFiyat, kaynak.OncekiKapanis, GETDATE());
"""


def hisseleri_oku(baglanti) -> dict[str, int]:
    """Hisse tablosundaki tum hisseler: {"THYAO": 28, ...}"""
    cur = baglanti.cursor()
    cur.execute("SELECT Sembol, HisseId FROM Hisse")
    return {sembol: hisse_id for sembol, hisse_id in cur.fetchall()}   # sembolden id'ye sozluk


def fiyatlari_cek(semboller: list[str]) -> dict[str, tuple[float, float | None]]:
    """yahoo'dan her hissenin son fiyatini ve onceki kapanisini getirir."""
    # son 5 gunluk gunluk mumlar: son satir = bugunun (anlik) fiyati, bir onceki = onceki kapanis
    veri = yf.download([s + ".IS" for s in semboller], period="5d", interval="1d",
                       group_by="ticker", auto_adjust=False, progress=False, threads=False)
    sonuc = {}
    for sembol in semboller:
        kod = sembol + ".IS"                                   # yahoo kodu: THYAO.IS
        if kod not in veri.columns.get_level_values(0):        # bu hisse icin hic veri gelmediyse atla
            continue
        kapanislar = veri[kod]["Close"].dropna()               # bos gunleri at
        if kapanislar.empty:
            continue
        son = float(kapanislar.iloc[-1])                       # en son deger = guncel fiyat
        onceki = float(kapanislar.iloc[-2]) if len(kapanislar) > 1 else None   # bir onceki gunun kapanisi
        sonuc[sembol] = (round(son, 4), round(onceki, 4) if onceki else None)  # tablo DECIMAL(..,4)
    return sonuc


def bir_tur(baglanti) -> None:
    """tum hisselerin fiyatini bir kez cekip AnlikFiyat'a yazar (tek transaction)."""
    hisseler = hisseleri_oku(baglanti)
    fiyatlar = fiyatlari_cek(list(hisseler))
    cur = baglanti.cursor()
    try:
        for sembol, (son, onceki) in fiyatlar.items():
            cur.execute(MERGE_SQL, hisseler[sembol], son, onceki)   # her hisse icin MERGE
        baglanti.commit()                                           # hepsi basariliysa kalici yap
    except Exception as hata:
        baglanti.rollback()                                         # yarim guncelleme kalmasin
        # hatayi IslemLog'a da yaziyorum (web'de "Hatalar" sekmesinde gorunur)
        cur.execute("INSERT INTO IslemLog (Mesaj, Hata) VALUES (?, ?)",
                    "canli_fiyat.py hata", str(hata)[:500])         # Hata kolonu 500 karakter
        baglanti.commit()
        raise
    eksik = sorted(set(hisseler) - set(fiyatlar))                   # veri gelmeyen hisseler
    print(f"{datetime.now():%H:%M:%S}  {len(fiyatlar)} hisse guncellendi"
          + (f"  (veri gelmeyen: {', '.join(eksik)})" if eksik else ""))


def main() -> None:
    bir_kez = "--bir-kez" in sys.argv                          # tek tur calisip cik
    sayilar = [a for a in sys.argv[1:] if a.isdigit()]         # "30" gibi sayi verildiyse aralik o
    aralik = int(sayilar[0]) if sayilar else 60                # varsayilan 60 sn

    baglanti = pyodbc.connect(BAGLANTI, autocommit=False)      # commit'i kendim yapiyorum
    try:
        while True:
            try:
                bir_tur(baglanti)
            except Exception as hata:   # internet koparsa script olmesin, sonraki turda tekrar denesin
                print(f"{datetime.now():%H:%M:%S}  hata: {hata}")
            if bir_kez:
                break
            time.sleep(aralik)                                 # bir sonraki tura kadar bekle
    except KeyboardInterrupt:                                  # Ctrl+C
        print("durduruldu")
    finally:
        baglanti.close()                                       # baglantiyi her durumda kapat


if __name__ == "__main__":
    main()
