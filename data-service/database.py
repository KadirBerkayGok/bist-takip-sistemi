
import os
import pyodbc
from pathlib import Path
from dotenv import load_dotenv

load_dotenv(Path(__file__).parent / ".env")


def get_connection():
    password = os.environ["DB_PASSWORD"]
    password = "{" + password.replace("}", "}}") + "}"

    connection_string = (
        "DRIVER={ODBC Driver 18 for SQL Server};"
        "SERVER=127.0.0.1,1433;"
        "DATABASE=BistDB;"
        "UID=sa;"
        f"PWD={password};"
        "Encrypt=yes;"
        "TrustServerCertificate=yes;"
    )

    return pyodbc.connect(
        connection_string,
        timeout=15
    )


def get_stocks():
    connection = get_connection()

    try:
        cursor = connection.cursor()

        cursor.execute("""
            SELECT HisseId, Sembol
            FROM dbo.Hisse
            ORDER BY Sembol
        """)

        return cursor.fetchall()

    finally:
        connection.close()


if __name__ == "__main__":
    stocks = get_stocks()

    print(f"SQL Server baglantisi basarili.")
    print(f"Toplam hisse: {len(stocks)}")

    for stock in stocks:
        print(stock.HisseId, stock.Sembol)
