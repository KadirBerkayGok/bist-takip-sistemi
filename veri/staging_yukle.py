# =====================================================================
# staging_yukle.py : fiyatlar.csv dosyasini StagingFiyat tablosuna yukler (adim 10)
# BULK INSERT'e alternatif: sql server servisinin dosyaya erisim izni
# olmadiginda bu script ile yukluyorum. orm yok, duz sql + pyodbc.
# kullanim: python staging_yukle.py [csv_yolu]
# sonra SSMS'te sql/02b_fiyat_yukleme.sql (MERGE kismi) veya
# EXEC dbo.sp_GunlukYukleme calistirilir.
# baglanti: BIST_DB ortam degiskeni yoksa guvenli BistDB_Arkadas + windows auth
# =====================================================================

import csv
import os
import sys
from pathlib import Path

import pyodbc

BAGLANTI = os.environ.get(
    "BIST_DB",
    r"DRIVER={ODBC Driver 17 for SQL Server};SERVER=localhost\SQLEXPRESS;"
    r"DATABASE=BistDB_Arkadas;Trusted_Connection=yes;",
)


def bos_ise_none(deger: str):
    return deger if deger != "" else None   # csv'deki bos hucreleri NULL yapiyorum


def main() -> None:
    # arguman verilmediyse scriptin yanindaki fiyatlar.csv
    csv_yolu = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).with_name("fiyatlar.csv")

    with csv_yolu.open(encoding="utf-8") as f:
        okuyucu = csv.DictReader(f)                    # ilk satirdaki basliklari anahtar olarak kullanir
        satirlar = [                                   # her csv satiri -> INSERT'e gidecek bir demet (tuple)
            (
                r["Sembol"], r["Tarih"],
                bos_ise_none(r["Acilis"]), bos_ise_none(r["Yuksek"]),
                bos_ise_none(r["Dusuk"]), bos_ise_none(r["Kapanis"]),
                bos_ise_none(r["Hacim"]),
            )
            for r in okuyucu
        ]

    baglanti = pyodbc.connect(BAGLANTI, autocommit=False)   # commit'i elle yapiyorum (transaction)
    try:
        cur = baglanti.cursor()                    # sql calistiran nesne
        cur.fast_executemany = True   # binlerce satiri tek seferde gonderiyor
        cur.execute("DELETE FROM StagingFiyat;")   # onceki yuklemeden kalanlari temizliyorum
        cur.executemany(
            "INSERT INTO StagingFiyat (Sembol, Tarih, Acilis, Yuksek, Dusuk, Kapanis, Hacim) "
            "VALUES (?, ?, ?, ?, ?, ?, ?);",
            satirlar,
        )
        baglanti.commit()
        print(f"{len(satirlar)} satir StagingFiyat tablosuna yuklendi")
    except Exception:
        baglanti.rollback()   # yarim yukleme kalmasin
        raise
    finally:
        baglanti.close()


if __name__ == "__main__":
    main()
