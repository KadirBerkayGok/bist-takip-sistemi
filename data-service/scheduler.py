
import time

from datetime import datetime, timedelta
from zoneinfo import ZoneInfo
from database import get_connection
from fetch_live import fetch_live

TIMEZONE = ZoneInfo("Europe/Istanbul")
UPDATE_INTERVAL = 60


def update_status(
    status,
    successful=0,
    failed=0,
    records=0,
    error=None
):
    now = datetime.now(TIMEZONE)

    next_run = now + timedelta(
        seconds=UPDATE_INTERVAL
    )

    conn = get_connection()

    try:
        cursor = conn.cursor()

        cursor.execute("""
            UPDATE dbo.VeriServisDurumu
            SET
                Durum = ?,
                SonCalisma =
                    CONVERT(DATETIMEOFFSET, ?),
                SonrakiCalisma =
                    CONVERT(DATETIMEOFFSET, ?),
                BasariliHisseSayisi = ?,
                BasarisizHisseSayisi = ?,
                IslenenKayitSayisi = ?,
                HataMesaji = ?,

                SonBasariliCalisma =
                    CASE
                        WHEN ? = 'AKTIF'
                        THEN CONVERT(DATETIMEOFFSET, ?)
                        ELSE SonBasariliCalisma
                    END

            WHERE ServisAdi = 'MarketDataService';
        """,
            status,
            now.isoformat(),
            next_run.isoformat(),
            successful,
            failed,
            records,
            error,
            status,
            now.isoformat()
        )

        conn.commit()

    finally:
        conn.close()


def session_window():
    now = datetime.now(TIMEZONE)

    minutes = now.hour * 60 + now.minute

    return (
        now.weekday() < 5
        and 10 * 60 <= minutes < 18 * 60 + 30
    )


def main():

    print("=" * 45)
    print("BIST ANALYTICS | MARKET DATA SERVICE")
    print("Otomatik guncelleme: 60 saniye")
    print("=" * 45)

    try:
        while True:

            started = time.monotonic()
            now = datetime.now(TIMEZONE)

            try:
                if session_window():

                    print(
                        f"\n[{now:%H:%M:%S}] "
                        "Fiyatlar guncelleniyor..."
                    )

                    success, failed, records = fetch_live()

                    status = (
                        "AKTIF" if failed == 0
                        else "KISMI" if success > 0
                        else "HATA"
                    )

                    update_status(
                        status,
                        success,
                        failed,
                        records
                    )

                else:

                    update_status("BEKLIYOR")

                    print(
                        "Planlanan seans disi. Bekleniyor."
                    )

            except Exception as error:

                print(f"Servis hatasi: {error}")

                try:
                    update_status(
                        "HATA",
                        error=str(error)[:1000]
                    )
                except Exception:
                    pass

            elapsed = time.monotonic() - started

            time.sleep(
                max(5, UPDATE_INTERVAL - elapsed)
            )

    except KeyboardInterrupt:

        update_status("DURDURULDU")
        print("\nVeri servisi durduruldu.")


if __name__ == "__main__":
    main()
