using System;
using System.Collections.Generic;
using System.Linq;
using FurnitureSales.Data;

namespace FurnitureSales.Services;

public class ReportService
{
    private readonly AppDbContext _db;
    public ReportService(AppDbContext db) => _db = db;

    private List<object[]> Query(string sql)
    {
        var rows = new List<object[]>();
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var row = new object[r.FieldCount];
            r.GetValues(row);
            rows.Add(row);
        }
        return rows;
    }

    public List<object[]> CustomersSummary() => Query(@"
        SELECT cu.Name,
               COUNT(DISTINCT ct.ContractId),
               COALESCE(SUM(s.Quantity), 0),
               COALESCE(SUM(s.Quantity * m.Price), 0)
        FROM Customers cu
        LEFT JOIN Contracts ct ON ct.CustomerId = cu.CustomerId
        LEFT JOIN Sales s      ON s.ContractId  = ct.ContractId
        LEFT JOIN Models m     ON m.ModelId     = s.ModelId
        GROUP BY cu.CustomerId
        ORDER BY 4 DESC");

    public List<object[]> ModelsSummary() => Query(@"
        SELECT m.Name || ' (' || m.Article || ')', m.Price,
               COALESCE(SUM(s.Quantity), 0),
               COALESCE(SUM(s.Quantity * m.Price), 0)
        FROM Models m
        LEFT JOIN Sales s ON s.ModelId = m.ModelId
        GROUP BY m.ModelId
        ORDER BY 4 DESC");

    public List<object[]> UnsoldModels() => Query(@"
        SELECT m.Name || ' (' || m.Article || ')', m.Price
        FROM Models m
        WHERE m.ModelId NOT IN (SELECT ModelId FROM Sales)
        ORDER BY m.Name");

    public List<object[]> ContractsExecution() => Query(@"
        SELECT ct.Number, cu.Name, ct.SignedDate, ct.ExecutionDate, ct.Status,
               COALESCE(SUM(s.Quantity * m.Price), 0)
        FROM Contracts ct
        JOIN Customers cu ON cu.CustomerId = ct.CustomerId
        LEFT JOIN Sales s  ON s.ContractId = ct.ContractId
        LEFT JOIN Models m ON m.ModelId = s.ModelId
        GROUP BY ct.ContractId
        ORDER BY ct.SignedDate");

    public List<object[]> Top5Models()
    {
        var rows = Query(@"
            SELECT m.Name || ' (' || m.Article || ')',
                   SUM(s.Quantity * m.Price) AS Revenue
            FROM Sales s JOIN Models m ON m.ModelId = s.ModelId
            GROUP BY m.ModelId
            ORDER BY Revenue DESC
            LIMIT 5");

        double total = 0;
        foreach (var row in rows) total += Convert.ToDouble(row[1]);

        // нельзя передавать переменную foreach по ref — перебираем индексами
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            Array.Resize(ref r, 3);
            r[2] = total == 0 ? 0d : Convert.ToDouble(r[1]) / total;
            rows[i] = r;
        }
        return rows;
    }

    public Dictionary<string, decimal> MonthlyRevenue()
    {
        var dict = new Dictionary<string, decimal>();
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
            SELECT strftime('%Y-%m', ct.SignedDate) AS M, SUM(s.Quantity * m.Price)
            FROM Sales s
            JOIN Contracts ct ON ct.ContractId = s.ContractId
            JOIN Models m     ON m.ModelId     = s.ModelId
            GROUP BY M ORDER BY M";
        using var r = cmd.ExecuteReader();
        while (r.Read()) dict[r.GetString(0)] = r.GetDecimal(1);
        return dict;
    }
}