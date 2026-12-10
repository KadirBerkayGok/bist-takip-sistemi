# =====================================================================
# canli_fiyat.py : yahoo'dan guncel fiyatlari cekip AnlikFiyat tablosuna
#                  yazan script (adim 21). orm yok, duz sql + pyodbc.
# kullanim: python canli_fiyat.py              -> her 60 sn'de bir calisir (Ctrl+C ile durur)
#           python canli_fiyat.py 30           -> her 30 sn'de bir
#           python canli_fiyat.py --bir-kez    -> tek sefer calisip cikar
# hisse listesini veritabanindaki Hisse tablosundan aliyorum.
# not: yahoo bist verisi ~15 dk gecikmeli; seans disinda son kapanis gelir.
# =====================================================================

import os
import sys
import time
from datetime import datetime

import pyodbc
import yfinance as yf

BAGLANTI = os.environ.get(
    "BIST_DB",
    r"DRIVER={ODBC Driver 17 for SQL Server};SERVER=localhost\SQLEXPRESS;"
    r"DATABASE=BistDB;Trusted_Connection=yes;",
)

# hisse yoksa ekler, varsa gunceller (tek komutta)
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
    cur = baglanti.cursor()
    cur.execute("SELECT Sembol, HisseId FROM Hisse")
    return {sembol: hisse_id for sembol, hisse_id in cur.fetchall()}


def fiyatlari_cek(semboller: list[str]) -> dict[str, tuple[float, float | None]]:
    # son 5 gunluk gunluk mumlar: son satir = bugunun (anlik) fiyati, bir onceki = onceki kapanis
    veri = yf.download([s + ".IS" for s in semboller], period="5d", interval="1d",
                       group_by="ticker", auto_adjust=False, progress=False, threads=False)
    sonuc = {}
    for sembol in semboller:
        kod = sembol + ".IS"
        if kod not in veri.columns.get_level_values(0):
            continue
        kapanislar = veri[kod]["Close"].dropna()
        if kapanislar.empty:
            continue
        son = float(kapanislar.iloc[-1])
        onceki = float(kapanislar.iloc[-2]) if len(kapanislar) > 1 else None
        sonuc[sembol] = (round(son, 4), round(onceki, 4) if onceki else None)
    return sonuc


def bir_tur(baglanti) -> None:
    hisseler = hisseleri_oku(baglanti)
    fiyatlar = fiyatlari_cek(list(hisseler))
    cur = baglanti.cursor()
    try:
        for sembol, (son, onceki) in fiyatlar.items():
            cur.execute(MERGE_SQL, hisseler[sembol], son, onceki)
        baglanti.commit()
    except Exception as hata:
        baglanti.rollback()
        # hatayi IslemLog'a da yaziyorum
        cur.execute("INSERT INTO IslemLog (Mesaj, Hata) VALUES (?, ?)",
                    "canli_fiyat.py hata", str(hata)[:500])
        baglanti.commit()
        raise
    eksik = sorted(set(hisseler) - set(fiyatlar))
    print(f"{datetime.now():%H:%M:%S}  {len(fiyatlar)} hisse guncellendi"
          + (f"  (veri gelmeyen: {', '.join(eksik)})" if eksik else ""))


def main() -> None:
    bir_kez = "--bir-kez" in sys.argv
    sayilar = [a for a in sys.argv[1:] if a.isdigit()]
    aralik = int(sayilar[0]) if sayilar else 60

    baglanti = pyodbc.connect(BAGLANTI, autocommit=False)
    try:
        while True:
            try:
                bir_tur(baglanti)
            except Exception as hata:   # internet koparsa script olmesin, sonraki turda tekrar denesin
                print(f"{datetime.now():%H:%M:%S}  hata: {hata}")
            if bir_kez:
                break
            time.sleep(aralik)
    except KeyboardInterrupt:
        print("durduruldu")
    finally:
        baglanti.close()


if __name__ == "__main__":
    main()
