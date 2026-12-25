using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace FurnitureSales.Data;

public static class DatabaseInitializer
{
    public static void EnsureCreated(AppDbContext db)
    {
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Customers (
    CustomerId INTEGER PRIMARY KEY AUTOINCREMENT,
    Code       TEXT    NOT NULL UNIQUE,
    Name       TEXT    NOT NULL,
    Address    TEXT,
    Phone      TEXT
);

CREATE TABLE IF NOT EXISTS Models (
    ModelId         INTEGER PRIMARY KEY AUTOINCREMENT,
    Name            TEXT    NOT NULL,
    Article         TEXT    NOT NULL UNIQUE,
    Characteristics TEXT,
    Price           REAL    NOT NULL CHECK (Price > 0)
);

CREATE TABLE IF NOT EXISTS Contracts (
    ContractId    INTEGER PRIMARY KEY AUTOINCREMENT,
    Number        TEXT    NOT NULL UNIQUE,
    CustomerId    INTEGER NOT NULL REFERENCES Customers(CustomerId) ON DELETE RESTRICT,
    SignedDate    TEXT    NOT NULL,
    ExecutionDate TEXT    NOT NULL,
    Status        TEXT    NOT NULL DEFAULT 'В работе',
    CHECK (SignedDate <= ExecutionDate)
);

CREATE TABLE IF NOT EXISTS Sales (
    SaleId     INTEGER PRIMARY KEY AUTOINCREMENT,
    ContractId INTEGER NOT NULL REFERENCES Contracts(ContractId) ON DELETE CASCADE,
    ModelId    INTEGER NOT NULL REFERENCES Models(ModelId)    ON DELETE RESTRICT,
    Quantity   INTEGER NOT NULL CHECK (Quantity > 0)
);

CREATE INDEX IF NOT EXISTS idx_sales_contract  ON Sales(ContractId);
CREATE INDEX IF NOT EXISTS idx_sales_model     ON Sales(ModelId);
CREATE INDEX IF NOT EXISTS idx_contracts_cust  ON Contracts(CustomerId);
CREATE INDEX IF NOT EXISTS idx_contracts_dates ON Contracts(SignedDate, ExecutionDate);";
        cmd.ExecuteNonQuery();
    }

    public static void Seed(AppDbContext db)
    {
        using var c = db.Open();

        using var check = c.CreateCommand();
        check.CommandText = "SELECT COUNT(*) FROM Models";
        if (Convert.ToInt64(check.ExecuteScalar()) > 0) return;

        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
INSERT INTO Models (Name, Article, Characteristics, Price) VALUES
 ('Диван угловой',  'DIV-01', 'Велюр, 240x170',       54900),
 ('Кресло мягкое',  'CHR-02', 'Кожа, 90x85',          21900),
 ('Стол обеденный', 'TBL-03', 'Массив дуба, 160x90',  38500),
 ('Шкаф-купе',      'WRD-04', 'ЛДСП, 220x240',        47200),
 ('Кровать двусп.','BED-05', 'Массив ясеня, 180x200', 52300);

INSERT INTO Customers (Code, Name, Address, Phone) VALUES
 ('C-001','ООО «МебельГрупп»','г. Москва, ул. Ленина, 1','+7 495 111-22-33'),
 ('C-002','ИП Иванов И.И.','г. Тула, пр. Ленина, 10','+7 900 222-33-44'),
 ('C-003','ООО «УютСервис»','г. Казань, ул. Баумана, 5','+7 843 333-44-55'),
 ('C-004','ООО «СтройДом»','г. Самара, ул. Мира, 12','+7 846 444-55-66'),
 ('C-005','ИП Петрова А.С.','г. Рязань, ул. Свободы, 3','+7 491 555-66-77');

INSERT INTO Contracts (Number, CustomerId, SignedDate, ExecutionDate, Status) VALUES
 ('Д-2024-001', 1, '2024-01-15', '2024-02-15', 'Исполнен'),
 ('Д-2024-002', 1, '2024-03-10', '2024-04-10', 'Исполнен'),
 ('Д-2024-003', 2, '2024-05-02', '2024-06-01', 'Исполнен'),
 ('Д-2024-004', 3, '2024-06-18', '2024-07-18', 'Исполнен'),
 ('Д-2024-005', 3, '2024-08-01', '2024-09-01', 'В работе'),
 ('Д-2024-006', 4, '2024-09-12', '2024-10-12', 'В работе'),
 ('Д-2024-007', 5, '2024-10-05', '2024-11-05', 'В работе'),
 ('Д-2024-008', 5, '2024-11-20', '2024-12-20', 'В работе');

INSERT INTO Sales (ContractId, ModelId, Quantity) VALUES
 (1,1,2),(1,3,1),(1,4,1),
 (2,2,4),(2,5,1),
 (3,1,1),(3,2,2),
 (4,3,3),(4,4,2),(4,5,1),
 (5,1,1),(5,5,2),
 (6,2,3),(7,3,2),(8,4,1);";
        cmd.ExecuteNonQuery();
    }
}