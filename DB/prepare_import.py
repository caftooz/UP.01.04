"""Prepare the local SQL seed and images from the supplied exam ZIP."""
import sys
import zipfile
import io
import datetime
from pathlib import Path
import openpyxl
from PIL import Image

root = Path(__file__).resolve().parents[1]
archive = zipfile.ZipFile(sys.argv[1])
files = {Path(n).name: n for n in archive.namelist() if not n.endswith("/")}
image_dir = root / "ShoeShop" / "Images"
image_dir.mkdir(parents=True, exist_ok=True)

def rows(name, skip=1):
    book = openpyxl.load_workbook(io.BytesIO(archive.read(files[name])), data_only=True)
    return [r for r in list(book.active.values)[skip:] if r[0] is not None]

products = rows("Tovar.xlsx")
users = rows("user_import.xlsx")
orders = rows("Заказ_import.xlsx")
points = rows("Пункты выдачи_import.xlsx", 0)

for name, path in files.items():
    if Path(name).suffix.lower() in (".png", ".jpg", ".ico"):
        (image_dir / name).write_bytes(archive.read(path))
for path in image_dir.iterdir():
    if path.stem.isdigit():
        with Image.open(path) as image:
            image.thumbnail((300, 200))
            image.save(path)

def literal(value):
    if value is None:
        return "NULL"
    if isinstance(value, datetime.datetime):
        return "'" + value.strftime("%Y%m%d") + "'"
    if isinstance(value, (int, float)):
        return str(value)
    return "N'" + str(value).replace("'", "''") + "'"

# Record actual table counts while generating inserts for the source data.
counts = {}
script = []

def insert(table, columns, data):
    data = list(data)
    counts[table] = len(data)
    script.append("SET IDENTITY_INSERT dbo." + table + " ON;")
    script.append("INSERT INTO dbo." + table + " (" + ", ".join("[" + c + "]" for c in columns) + ") VALUES\n" + ",\n".join("(" + ", ".join(map(literal, r)) + ")" for r in data) + ";")
    script.append("SET IDENTITY_INSERT dbo." + table + " OFF;")

def lookup(table, column, values):
    distinct = list(dict.fromkeys(values))
    insert(table, ["Id", column], enumerate(distinct, 1))
    return {value: i for i, value in enumerate(distinct, 1)}

roles = lookup("Roles", "Name", [r[0] for r in users])
people = lookup("People", "FullName", [r[1] for r in users] + [r[5] for r in orders])
insert("Users", ["Id", "RoleId", "PersonId", "Login", "Password"], [(i, roles[r[0]], people[r[1]], r[2], r[3]) for i, r in enumerate(users, 1)])
categories = lookup("Categories", "Name", [r[6] for r in products])
manufacturers = lookup("Manufacturers", "Name", [r[5] for r in products])
suppliers = lookup("Suppliers", "Name", [r[4] for r in products])
units = lookup("Units", "Name", [r[2] for r in products])
articles = {a: i for i, a in enumerate(dict.fromkeys(r[0] for r in products), 1)}
first = {}
stock = []
for r in products:
    first.setdefault(r[0], r)
    stock.append((len(stock) + 1, articles[r[0]], r[9], r[10]))
photos = {p.stem: p.name for p in image_dir.iterdir() if p.stem.isdigit()}
insert("Products", ["Id", "Article", "Name", "CategoryId", "ManufacturerId", "SupplierId", "UnitId", "Price", "Discount", "SizeRange", "Description", "Photo"], [(articles[a], a, r[1], categories[r[6]], manufacturers[r[5]], suppliers[r[4]], units[r[2]], r[3], r[7], r[8], r[11], photos.get(Path(r[12]).stem) if r[12] else None) for a, r in first.items()])
insert("Stocks", ["Id", "ProductId", "Size", "Quantity"], stock)
insert("PickupPoints", ["Id", "Address"], [(i, r[0].replace("\xa0", " ").strip()) for i, r in enumerate(points, 1)])
statuses = lookup("Statuses", "Name", [r[7].strip() for r in orders])
script.append("-- Order 7: invalid date 30.02.2025, stored as NULL pending clarification.")
insert("Orders", ["Id", "PersonId", "PickupPointId", "StatusId", "OrderDate", "DeliveryDate", "PickupCode"], [(r[0], people[r[5]], r[4], statuses[r[7].strip()], r[2] if isinstance(r[2], datetime.datetime) else None, r[3], r[6]) for r in orders])
items = []
for r in orders:
    parts = [v.strip() for v in r[1].split(",")]
    for article, quantity in zip(parts[::2], parts[1::2]):
        items.append((len(items) + 1, r[0], articles[article], int(quantity)))
insert("OrderItems", ["Id", "OrderId", "ProductId", "Quantity"], items)
empty_check = "\n        OR ".join(
    f"EXISTS (SELECT 1 FROM dbo.[{table}] WITH (UPDLOCK, HOLDLOCK))" for table in counts
)
count_check = "\n        OR ".join(
    f"(SELECT COUNT(*) FROM dbo.[{table}]) <> {count}" for table, count in counts.items()
)
summary = "\nUNION ALL\n".join(
    f"SELECT N'{table}' AS [TableName], COUNT(*) AS [ActualRows], {count} AS [ExpectedRows] FROM dbo.[{table}]"
    for table, count in counts.items()
) + ";"
header = [
    "-- Полный импорт исходных данных в существующую пустую БД ShoeShop.",
    "-- Не публиковать: содержит исходные учебные логины и пароли.",
    "USE [ShoeShop];", "GO", "SET NOCOUNT ON;", "SET XACT_ABORT ON;",
    "BEGIN TRY", "    BEGIN TRANSACTION;",
    "    IF " + empty_check,
    "        THROW 50001, N'Импорт отменён: таблицы не пустые. Существующие данные не изменены.', 1;",
]
footer = [
    "    IF " + count_check,
    "        THROW 50002, N'Импорт отменён: количество строк не соответствует исходным данным.', 1;",
    "    COMMIT TRANSACTION;",
    "    PRINT N'Импорт выполнен успешно.';",
    "END TRY", "BEGIN CATCH",
    "    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;",
    "    THROW;", "END CATCH;", "GO", summary,
]
(root / "DB" / "02_Import.local.sql").write_text(
    "\n".join(header + script + footer) + "\n", encoding="utf-8-sig"
)
print("Products:", len(first), "Stocks:", len(stock), "Users:", len(users), "Orders:", len(orders), "OrderItems:", len(items), "PickupPoints:", len(points))
