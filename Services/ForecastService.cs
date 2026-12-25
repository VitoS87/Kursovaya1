using FurnitureSales.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace FurnitureSales.Services;

public class ForecastService
{
    public (double a, double b, double forecast, double r2) Forecast(
        IReadOnlyList<decimal> monthlySales, int monthsAhead = 3)
    {
        int n = monthlySales.Count;
        if (n == 0) return (0, 0, 0, 0);
        if (n == 1) return ((double)monthlySales[0], 0, (double)monthlySales[0], 0);

        double sx = 0, sy = 0, sxy = 0, sxx = 0;
        for (int i = 0; i < n; i++)
        {
            double x = i + 1, y = (double)monthlySales[i];
            sx += x; sy += y; sxy += x * y; sxx += x * x;
        }
        double b = (n * sxy - sx * sy) / (n * sxx - sx * sx);
        double a = (sy - b * sx) / n;

        double yAvg = sy / n, ssTot = 0, ssRes = 0;
        for (int i = 0; i < n; i++)
        {
            double x = i + 1, y = (double)monthlySales[i];
            ssTot += (y - yAvg) * (y - yAvg);
            ssRes += (y - (a + b * x)) * (y - (a + b * x));
        }
        double r2 = ssTot == 0 ? 1 : 1 - ssRes / ssTot;

        return (a, b, Math.Max(0, a + b * (n + monthsAhead)), r2);
    }

    public double ForecastModel(AppDbContext db, long modelId, int monthsAhead = 3)
    {
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
            SELECT strftime('%Y-%m', ct.SignedDate) AS M, SUM(s.Quantity)
            FROM Sales s JOIN Contracts ct ON ct.ContractId = s.ContractId
            WHERE s.ModelId = $id
            GROUP BY M ORDER BY M";
        cmd.Parameters.AddWithValue("$id", modelId);
        var values = new List<decimal>();
        using var r = cmd.ExecuteReader();
        while (r.Read()) values.Add(r.GetInt32(0));
        return Forecast(values, monthsAhead).forecast;
    }
}