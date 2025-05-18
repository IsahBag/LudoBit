import pymssql
import os
from dotenv import load_dotenv

load_dotenv()

try:
    conn = pymssql.connect(
        server=os.getenv("DB_SERVER"),
        user=os.getenv("DB_USERNAME"),
        password=os.getenv("DB_PASSWORD"),
        database=os.getenv("DB_NAME")
    )
    print("Conexão bem-sucedida!")
    conn.close()
except pymssql.OperationalError as e:
    print("Erro ao conectar:")
    print(e)