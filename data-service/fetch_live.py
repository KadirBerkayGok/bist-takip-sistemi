
import time
import math
import yfinance as yf

from database import get_connection, get_stocks


def fetch_live():
    stocks = get_stocks()

    successful = 0
    failed = 0
    records = 0

    for stock in stocks:

        symbol = stock.Sembol

        ticker = (
            symbol if symbol.endswith(".IS")
            else symbol + ".IS"
        )

        conn = None

        try:
            df = yf.Ticker(ticker).history(
                period="1d",
                interval="1m",
                auto_adjust=False,
                actions=False,
                timeout=15
            )

            df = df.dropna(
                subset=[
                    "Open", "High",
                    "Low", "Close", "Volume"
                ]
            ).sort_index()

            if df.empty:
                raise ValueError("Dakikalik veri yok.")

            rows = []

            for stamp, row in df.iterrows():

                o = float(row["Open"])
                h = float(row["High"])
                l = float(row["Low"])
                c = float(row["Close"])
                v = float(row["Volume"])

                if not all(
                    math.isfinite(x)
                    for x in [o, h, l, c, v]
                ):
                    continue

                if not (
                    0 < l <= min(o, c)
                    and h >= max(o, c)
                    and v >= 0
                ):
                    continue

                rows.append((
                    stamp.isoformat(),
                    o, h, l, c, int(v)
                ))

            if not rows:
                raise ValueError("Gecerli fiyat yok.")

            conn = get_connection()
            cursor = conn.cursor()

            cursor.execute("SET XACT_ABORT ON;")

            cursor.execute("""
                DROP TABLE IF EXISTS #Dakika;
                CREATE TABLE #Dakika
                (
                    Zaman DATETIMEOFFSET PRIMARY KEY,
                    Acilis DECIMAL(12,4),
                    Yuksek DECIMAL(12,4),
                    Dusuk DECIMAL(12,4),
                    Kapanis DECIMAL(12,4),
                    Hacim BIGINT
                );
            """)

            cursor.executemany("""
                INSERT INTO #Dakika
                VALUES (
                    CONVERT(DATETIMEOFFSET, ?),
                    ?, ?, ?, ?, ?
                )
            """, rows)

            cursor.execute("""
                UPDATE g
                SET
                    g.Acilis = d.Acilis,
                    g.Yuksek = d.Yuksek,
                    g.Dusuk = d.Dusuk,
                    g.Kapanis = d.Kapanis,
                    g.Hacim = d.Hacim
                FROM dbo.GunIciFiyat g
                JOIN #Dakika d
                    ON g.Zaman = d.Zaman
                WHERE g.HisseId = ?;
            """, stock.HisseId)

            cursor.execute("""
                INSERT INTO dbo.GunIciFiyat
                (
                    HisseId, Zaman, Acilis,
                    Yuksek, Dusuk, Kapanis, Hacim
                )
                SELECT
                    ?, d.Zaman, d.Acilis,
                    d.Yuksek, d.Dusuk,
                    d.Kapanis, d.Hacim
                FROM #Dakika d
                WHERE NOT EXISTS
                (
                    SELECT 1
                    FROM dbo.GunIciFiyat g
                    WHERE g.HisseId = ?
                      AND g.Zaman = d.Zaman
                );
            """, stock.HisseId, stock.HisseId)

            latest = rows[-1]

            market_time = latest[0]
            price = latest[4]

            opening = rows[0][1]
            highest = max(r[2] for r in rows)
            lowest = min(r[3] for r in rows)
            volume = sum(r[5] for r in rows)

            market_date = market_time[:10]

            cursor.execute("""
                SELECT TOP 1 Kapanis
                FROM dbo.FiyatGecmisi
                WHERE HisseId = ?
                  AND Tarih < ?
                ORDER BY Tarih DESC;
            """, stock.HisseId, market_date)

            previous = cursor.fetchone()

            previous_close = (
                previous[0] if previous else None
            )

            cursor.execute("""
                UPDATE dbo.AnlikFiyat
                SET
                    SonFiyat = ?,
                    OncekiKapanis = ?,
                    PiyasaZamani =
                        CONVERT(DATETIMEOFFSET, ?),
                    GunlukAcilis = ?,
                    GunlukYuksek = ?,
                    GunlukDusuk = ?,
                    GunlukHacim = ?,
                    GuncellemeZamani = GETDATE()
                WHERE HisseId = ?
                  AND (
                    PiyasaZamani IS NULL OR
                    PiyasaZamani <=
                        CONVERT(DATETIMEOFFSET, ?)
                  );
            """,
                price, previous_close, market_time,
                opening, highest, lowest, volume,
                stock.HisseId, market_time
            )

            cursor.execute("""
                IF NOT EXISTS
                (
                    SELECT 1
                    FROM dbo.AnlikFiyat
                    WHERE HisseId = ?
                )
                INSERT INTO dbo.AnlikFiyat
                (
                    HisseId, SonFiyat,
                    OncekiKapanis, PiyasaZamani,
                    GunlukAcilis, GunlukYuksek,
                    GunlukDusuk, GunlukHacim,
                    GuncellemeZamani
                )
                VALUES (
                    ?, ?, ?,
                    CONVERT(DATETIMEOFFSET, ?),
                    ?, ?, ?, ?, GETDATE()
                );
            """,
                stock.HisseId, stock.HisseId,
                price, previous_close, market_time,
                opening, highest, lowest, volume
            )
            cursor.execute("DROP TABLE IF EXISTS #Dakika;")
            conn.commit()

            successful += 1
            records += len(rows)

            print(
                f"[OK] {symbol}: "
                f"{price:.2f} TL | "
                f"{market_time}"
            )

        except Exception as error:

            if conn is not None:
                conn.rollback()

            failed += 1
            print(f"[ERROR] {symbol}: {error}")

        finally:
            if conn is not None:
                conn.close()

        time.sleep(0.5)

    print("=" * 45)
    print(f"Basarili hisse  : {successful}")
    print(f"Basarisiz hisse : {failed}")
    print(f"Islenen kayit   : {records}")

    return successful, failed, records


if __name__ == "__main__":
    fetch_live()
