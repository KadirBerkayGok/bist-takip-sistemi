
import time
import logging
import pandas as pd
import yfinance as yf

from pathlib import Path
from database import get_stocks

BASE_DIR = Path(__file__).parent
DOWNLOAD_DIR = BASE_DIR / "downloads"
LOG_DIR = BASE_DIR / "logs"

DOWNLOAD_DIR.mkdir(exist_ok=True)
LOG_DIR.mkdir(exist_ok=True)

logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s | %(levelname)s | %(message)s",
    handlers=[
        logging.FileHandler(LOG_DIR / "data_service.log"),
        logging.StreamHandler()
    ]
)


def fetch_stock(symbol):
    ticker = symbol

    if not ticker.endswith(".IS"):
        ticker += ".IS"

    df = yf.Ticker(ticker).history(
        period="1y",
        interval="1d",
        auto_adjust=False,
        actions=False,
        timeout=20
    )

    if df.empty:
        raise ValueError("Fiyat verisi bulunamadi.")

    df = df[[
        "Open", "High", "Low",
        "Close", "Volume"
    ]].copy()

    df = df.reset_index()

    df = df.rename(columns={
        "Date": "Tarih",
        "Open": "Acilis",
        "High": "Yuksek",
        "Low": "Dusuk",
        "Close": "Kapanis",
        "Volume": "Hacim"
    })

    df["Sembol"] = symbol
    df["Tarih"] = pd.to_datetime(df["Tarih"]).dt.date

    df = df.dropna()

    df = df[
        (df["Acilis"] > 0) &
        (df["Kapanis"] > 0) &
        (df["Dusuk"] > 0) &
        (df["Yuksek"] >= df["Dusuk"]) &
        (df["Yuksek"] >= df["Acilis"]) &
        (df["Yuksek"] >= df["Kapanis"]) &
        (df["Dusuk"] <= df["Acilis"]) &
        (df["Dusuk"] <= df["Kapanis"]) &
        (df["Hacim"] >= 0)
    ].copy()

    df["Hacim"] = df["Hacim"].astype("int64")

    df = df[[
        "Sembol", "Tarih", "Acilis",
        "Yuksek", "Dusuk", "Kapanis", "Hacim"
    ]]

    df = df.drop_duplicates(
        subset=["Sembol", "Tarih"]
    )

    return df.sort_values("Tarih")


def main():
    stocks = get_stocks()

    frames = []
    failed = []
    successful = 0

    logging.info("Veri indirme baslatildi.")
    logging.info(f"Toplam hisse: {len(stocks)}")

    for index, stock in enumerate(stocks, 1):
        symbol = stock.Sembol

        try:
            df = fetch_stock(symbol)

            if df.empty:
                raise ValueError("Gecerli kayit yok.")

            frames.append(df)
            successful += 1

            logging.info(
                f"[{index}/{len(stocks)}] "
                f"{symbol}: {len(df)} kayit"
            )

        except Exception as error:
            failed.append(symbol)

            logging.error(
                f"{symbol}: {error}"
            )

        time.sleep(1)

    if not frames:
        logging.error("Hicbir veri indirilemedi.")
        return

    result = pd.concat(
        frames,
        ignore_index=True
    )

    result = result.drop_duplicates(
        subset=["Sembol", "Tarih"]
    )

    result = result.sort_values(
        ["Sembol", "Tarih"]
    )

    output = DOWNLOAD_DIR / "market_history.csv"

    result.to_csv(
        output,
        index=False,
        encoding="utf-8",
        float_format="%.4f"
    )

    print("\n" + "=" * 50)
    print("BIST ANALYTICS - VERI INDIRME RAPORU")
    print("=" * 50)

    print(f"Toplam hisse    : {len(stocks)}")
    print(f"Basarili hisse  : {successful}")
    print(f"Basarisiz hisse : {len(failed)}")
    print(f"Toplam kayit    : {len(result)}")
    print(f"Ilk tarih       : {result['Tarih'].min()}")
    print(f"Son tarih       : {result['Tarih'].max()}")
    print(f"Dosya           : {output}")

    if failed:
        print("Basarisiz hisseler:", ", ".join(failed))


if __name__ == "__main__":
    main()
