using FurnitureSales.Data;
using System.Collections.Generic;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace FurnitureSales.Services;

public class NotificationService
{
    public List<string> GetOverdue(AppDbContext db)
    {
        var list = new List<string>();
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
            SELECT ct.Number, ct.ExecutionDate, cu.Name
            FROM Contracts ct JOIN Customers cu ON cu.CustomerId = ct.CustomerId
            WHERE ct.Status = 'В работе' AND ct.ExecutionDate < date('now')
            ORDER BY ct.ExecutionDate";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add($"⚠ Договор {r.GetString(0)} ({r.GetString(2)}) просрочен — срок был {r.GetString(1)}");
        return list;
    }
}