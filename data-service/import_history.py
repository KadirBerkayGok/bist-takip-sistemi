
import argparse
import pandas as pd

from pathlib import Path
from datetime import datetime
from zoneinfo import ZoneInfo
from database import get_connection, get_stocks

BASE_DIR = Path(__file__).parent
CSV_PATH = BASE_DIR / "downloads" / "market_history.csv"


def import_history(replace_demo=False):
    df = pd.read_csv(CSV_PATH)

    df["Tarih"] = pd.to_datetime(df["Tarih"]).dt.date

    today = datetime.now(
        ZoneInfo("Europe/Istanbul")
    ).date()

    # Tamamlanmamis gunluk mumlari dahil etme
    df = df[df["Tarih"] < today].copy()

    df = df.drop_duplicates(
        subset=["Sembol", "Tarih"]
    )

    expected = {stock.Sembol for stock in get_stocks()}

    if set(df["Sembol"]) != expected:
        raise RuntimeError("Eksik veya hatali hisse verisi.")

    rows = [
        (
            str(r.Sembol),
            r.Tarih,
            float(r.Acilis),
            float(r.Yuksek),
            float(r.Dusuk),
            float(r.Kapanis),
            int(r.Hacim)
        )
        for r in df.itertuples(index=False)
    ]

    if not rows:
        raise ValueError("Aktarilacak veri bulunamadi.")

    conn = get_connection()

    try:
        cursor = conn.cursor()

        cursor.execute("SET XACT_ABORT ON;")

        cursor.execute("""
            SELECT COUNT(*)
            FROM dbo.FiyatGecmisi
        """)

        existing = cursor.fetchone()[0]

        if replace_demo:

            backup = (
                BASE_DIR.parent
                / "backups"
                / "BistDB_demo.bak"
            )

            if not backup.is_file():
                raise RuntimeError("Yedek bulunamadi.")

            if existing != 6:
                raise RuntimeError(
                    "Beklenen ornek veri sayisi farkli."
                )

            cursor.execute("""
                DELETE FROM dbo.Sinyal;
                DELETE FROM dbo.TeknikGosterge;
                DELETE FROM dbo.AnlikFiyat;
                DELETE FROM dbo.FiyatGecmisi;
            """)

        elif existing <= 6:
            raise RuntimeError(
                "Ilk aktarim icin --replace-demo gerekli."
            )

        cursor.execute("""
            DELETE FROM dbo.StagingFiyat
            WITH (TABLOCKX);
        """)

        cursor.executemany("""
            INSERT INTO dbo.StagingFiyat
            (
                Sembol, Tarih, Acilis,
                Yuksek, Dusuk, Kapanis, Hacim
            )
            VALUES (?, ?, ?, ?, ?, ?, ?)
        """, rows)

        cursor.execute("""
            UPDATE f
            SET
                f.Acilis = s.Acilis,
                f.Yuksek = s.Yuksek,
                f.Dusuk = s.Dusuk,
                f.Kapanis = s.Kapanis,
                f.Hacim = s.Hacim

            FROM dbo.FiyatGecmisi f
            JOIN dbo.Hisse h
                ON f.HisseId = h.HisseId
            JOIN dbo.StagingFiyat s
                ON h.Sembol = s.Sembol
                AND f.Tarih = s.Tarih;
        """)

        updated = cursor.rowcount

        cursor.execute("""
            INSERT INTO dbo.FiyatGecmisi
            (
                HisseId, Tarih, Acilis,
                Yuksek, Dusuk, Kapanis, Hacim
            )
            SELECT
                h.HisseId,
                s.Tarih,
                s.Acilis,
                s.Yuksek,
                s.Dusuk,
                s.Kapanis,
                s.Hacim

            FROM dbo.StagingFiyat s
            JOIN dbo.Hisse h
                ON s.Sembol = h.Sembol

            WHERE NOT EXISTS
            (
                SELECT 1
                FROM dbo.FiyatGecmisi f
                WHERE f.HisseId = h.HisseId
                  AND f.Tarih = s.Tarih
            );
        """)

        inserted = cursor.rowcount

        cursor.execute("""
            SELECT COUNT(*)
            FROM dbo.FiyatGecmisi
        """)

        total = cursor.fetchone()[0]

        cursor.execute("""
            INSERT INTO dbo.IslemLog (Mesaj)
            VALUES (?)
        """, f"Gunluk veri aktarimi: {inserted} yeni kayit.")

        conn.commit()

        print("=" * 45)
        print("BIST ANALYTICS | HISTORY IMPORT")
        print("=" * 45)
        print(f"Yeni kayit  : {inserted}")
        print(f"Guncellenen : {updated}")
        print(f"Toplam      : {total}")
        print("Transaction : COMMIT")

    except Exception:
        conn.rollback()
        print("Transaction: ROLLBACK")
        raise

    finally:
        conn.close()


if __name__ == "__main__":
    parser = argparse.ArgumentParser()

    parser.add_argument(
        "--replace-demo",
        action="store_true"
    )

    args = parser.parse_args()

    import_history(args.replace_demo)
