using FurnitureSales.Data;
using FurnitureSales.Models;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
namespace FurnitureSales.Services;

public class ImportService
{
    private readonly AppDbContext _db;
    public List<ImportError> Errors { get; } = new();

    public ImportService(AppDbContext db) => _db = db;

    private void Log(int line, string reason) => Errors.Add(new ImportError(line, reason));

    public void ImportCsv(string path, string table)
    {
        if (!File.Exists(path)) { Log(0, "Файл не найден"); return; }
        var lines = File.ReadAllLines(path);
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            try
            {
                var f = lines[i].Split(';');
                using var c = _db.Open();
                using var cmd = c.CreateCommand();
                switch (table)
                {
                    case "Customers":
                        if (f.Length < 4) throw new Exception("Ожидается 4 столбца: код;название;адрес;телефон");
                        cmd.CommandText = "INSERT INTO Customers (Code, Name, Address, Phone) VALUES ($1,$2,$3,$4)";
                        cmd.Parameters.AddWithValue("$1", f[0].Trim());
                        cmd.Parameters.AddWithValue("$2", f[1].Trim());
                        cmd.Parameters.AddWithValue("$3", f[2]);
                        cmd.Parameters.AddWithValue("$4", f[3]);
                        break;

                    case "Models":
                        if (f.Length < 4) throw new Exception("Ожидается 4 столбца: название;артикул;характеристики;цена");
                        if (!decimal.TryParse(f[3], NumberStyles.Any, CultureInfo.InvariantCulture, out var price))
                            throw new Exception($"Некорректная цена: «{f[3]}»");
                        if (price <= 0) throw new Exception("Стоимость должна быть > 0");
                        cmd.CommandText = "INSERT INTO Models (Name, Article, Characteristics, Price) VALUES ($1,$2,$3,$4)";
                        cmd.Parameters.AddWithValue("$1", f[0].Trim());
                        cmd.Parameters.AddWithValue("$2", f[1].Trim());
                        cmd.Parameters.AddWithValue("$3", f[2]);
                        cmd.Parameters.AddWithValue("$4", price);
                        break;

                    case "Contracts":
                        if (f.Length < 4) throw new Exception("Ожидается 4 столбца: номер;id покупателя;дата оформления;дата исполнения");
                        var d1 = DateTime.Parse(f[2], CultureInfo.InvariantCulture);
                        var d2 = DateTime.Parse(f[3], CultureInfo.InvariantCulture);
                        if (d1 > d2) throw new Exception("Дата оформления позже даты исполнения");
                        cmd.CommandText = @"INSERT INTO Contracts (Number, CustomerId, SignedDate, ExecutionDate)
                                            VALUES ($1,$2,$3,$4)";
                        cmd.Parameters.AddWithValue("$1", f[0].Trim());
                        cmd.Parameters.AddWithValue("$2", long.Parse(f[1]));
                        cmd.Parameters.AddWithValue("$3", d1.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("$4", d2.ToString("yyyy-MM-dd"));
                        break;

                    default:
                        throw new Exception($"Неизвестная таблица: {table}");
                }
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex) { Log(i + 1, ex.Message); }
        }
    }

    public void ImportExcelSales(string path)
    {
        if (!File.Exists(path)) { Log(0, "Файл не найден"); return; }
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        using var pkg = new ExcelPackage(new FileInfo(path));
        var ws = pkg.Workbook.Worksheets["Продажи"];
        if (ws is null) { Log(0, "Лист «Продажи» не найден"); return; }

        for (int row = 2; row <= ws.Dimension!.End.Row; row++)
        {
            try
            {
                long contractId = long.Parse(ws.Cells[row, 1].Text);
                string article = ws.Cells[row, 2].Text.Trim();
                int qty = int.Parse(ws.Cells[row, 3].Text);
                if (qty <= 0) throw new Exception("Количество должно быть > 0");

                using var c = _db.Open();
                using var cmd = c.CreateCommand();
                cmd.CommandText = @"INSERT INTO Sales (ContractId, ModelId, Quantity)
                                    SELECT $c, ModelId, $q FROM Models WHERE Article = $a";
                cmd.Parameters.AddWithValue("$c", contractId);
                cmd.Parameters.AddWithValue("$a", article);
                cmd.Parameters.AddWithValue("$q", qty);
                if (cmd.ExecuteNonQuery() == 0)
                    throw new Exception($"Модель с артикулом «{article}» не найдена");
            }
            catch (Exception ex) { Log(row, ex.Message); }
        }
    }

    public void ImportJson(string path)
    {
        if (!File.Exists(path)) { Log(0, "Файл не найден"); return; }
        try
        {
            var root = JObject.Parse(File.ReadAllText(path));
            using var c = _db.Open();
            using var tx = c.BeginTransaction();
            foreach (var tbl in new[] { "Customers", "Models", "Contracts", "Sales" })
            {
                if (root[tbl] is not JArray arr) continue;
                int line = 1;
                foreach (var row in arr)
                {
                    line++;
                    try
                    {
                        var cols = ((JObject)row).Properties().Select(p => p.Name).ToList();
                        using var cmd = c.CreateCommand();
                        cmd.CommandText = $"INSERT INTO {tbl} ({string.Join(",", cols)}) " +
                                          $"VALUES ({string.Join(",", cols.Select(n => "$" + n))})";
                        foreach (var p in (JObject)row)
                            cmd.Parameters.AddWithValue("$" + p.Key, p.Value.ToString());
                        cmd.ExecuteNonQuery();
                    }
                    catch (Exception ex) { Log(line, $"{tbl}: {ex.Message}"); }
                }
            }
            tx.Commit();
        }
        catch (Exception ex) { Log(0, "JSON: " + ex.Message); }
    }

    public void ImportXml(string path)
    {
        if (!File.Exists(path)) { Log(0, "Файл не найден"); return; }
        try
        {
            var doc = System.Xml.Linq.XDocument.Load(path);
            int line = 1;
            using var c = _db.Open();
            foreach (var el in doc.Root!.Elements())
            {
                line++;
                try
                {
                    var cols = el.Attributes().Select(a => a.Name.LocalName).ToList();
                    using var cmd = c.CreateCommand();
                    cmd.CommandText = $"INSERT INTO {el.Name.LocalName} ({string.Join(",", cols)}) " +
                                      $"VALUES ({string.Join(",", cols.Select(n => "$" + n))})";
                    foreach (var a in el.Attributes())
                        cmd.Parameters.AddWithValue("$" + a.Name.LocalName, a.Value);
                    cmd.ExecuteNonQuery();
                }
                catch (Exception ex) { Log(line, ex.Message); }
            }
        }
        catch (Exception ex) { Log(0, "XML: " + ex.Message); }
    }
}