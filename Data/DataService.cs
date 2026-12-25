using FurnitureSales.Models;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace FurnitureSales.Data;

public class DataService
{
    private readonly AppDbContext _db;
    public DataService(AppDbContext db) => _db = db;

    // ============================== МОДЕЛИ ==============================

    public List<FurnitureModel> GetModels()
    {
        var list = new List<FurnitureModel>();
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT ModelId, Name, Article, Characteristics, Price FROM Models ORDER BY Name";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new FurnitureModel
            {
                ModelId = r.GetInt64(0),
                Name = r.GetString(1),
                Article = r.GetString(2),
                Characteristics = r.IsDBNull(3) ? "" : r.GetString(3),
                Price = r.GetDecimal(4)
            });
        return list;
    }

    public void AddModel(FurnitureModel m)
    {
        ValidateModel(m);
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"INSERT INTO Models (Name, Article, Characteristics, Price)
                            VALUES ($n, $a, $c, $p)";
        cmd.Parameters.AddWithValue("$n", m.Name.Trim());
        cmd.Parameters.AddWithValue("$a", m.Article.Trim());
        cmd.Parameters.AddWithValue("$c", m.Characteristics);
        cmd.Parameters.AddWithValue("$p", m.Price);
        try { cmd.ExecuteNonQuery(); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        { throw new InvalidOperationException($"Модель с артикулом «{m.Article}» уже существует"); }
    }

    public void UpdateModel(FurnitureModel m)
    {
        ValidateModel(m);
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"UPDATE Models SET Name=$n, Article=$a, Characteristics=$c, Price=$p
                            WHERE ModelId=$id";
        cmd.Parameters.AddWithValue("$n", m.Name.Trim());
        cmd.Parameters.AddWithValue("$a", m.Article.Trim());
        cmd.Parameters.AddWithValue("$c", m.Characteristics);
        cmd.Parameters.AddWithValue("$p", m.Price);
        cmd.Parameters.AddWithValue("$id", m.ModelId);
        cmd.ExecuteNonQuery();
    }

    public void DeleteModel(long modelId)
    {
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM Models WHERE ModelId = $id";
        cmd.Parameters.AddWithValue("$id", modelId);
        try { cmd.ExecuteNonQuery(); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 787)
        { throw new InvalidOperationException("Нельзя удалить модель: она участвует в продажах"); }
    }

    private static void ValidateModel(FurnitureModel m)
    {
        if (string.IsNullOrWhiteSpace(m.Name)) throw new ArgumentException("Не заполнено название мебели");
        if (string.IsNullOrWhiteSpace(m.Article)) throw new ArgumentException("Не заполнена модель (артикул)");
        if (m.Price <= 0) throw new ArgumentException("Стоимость модели должна быть больше 0");
    }

    // ============================ ПОКУПАТЕЛИ ============================

    public List<Customer> GetCustomers()
    {
        var list = new List<Customer>();
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT CustomerId, Code, Name, Address, Phone FROM Customers ORDER BY Name";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Customer
            {
                CustomerId = r.GetInt64(0),
                Code = r.GetString(1),
                Name = r.GetString(2),
                Address = r.IsDBNull(3) ? "" : r.GetString(3),
                Phone = r.IsDBNull(4) ? "" : r.GetString(4)
            });
        return list;
    }

    public void AddCustomer(Customer cu)
    {
        if (string.IsNullOrWhiteSpace(cu.Code)) throw new ArgumentException("Не заполнен код покупателя");
        if (string.IsNullOrWhiteSpace(cu.Name)) throw new ArgumentException("Не заполнено название покупателя");

        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO Customers (Code, Name, Address, Phone) VALUES ($1,$2,$3,$4)";
        cmd.Parameters.AddWithValue("$1", cu.Code.Trim());
        cmd.Parameters.AddWithValue("$2", cu.Name.Trim());
        cmd.Parameters.AddWithValue("$3", cu.Address);
        cmd.Parameters.AddWithValue("$4", cu.Phone);
        try { cmd.ExecuteNonQuery(); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        { throw new InvalidOperationException($"Покупатель с кодом «{cu.Code}» уже существует"); }
    }

    public void UpdateCustomer(Customer cu)
    {
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"UPDATE Customers SET Code=$1, Name=$2, Address=$3, Phone=$4 WHERE CustomerId=$id";
        cmd.Parameters.AddWithValue("$1", cu.Code.Trim());
        cmd.Parameters.AddWithValue("$2", cu.Name.Trim());
        cmd.Parameters.AddWithValue("$3", cu.Address);
        cmd.Parameters.AddWithValue("$4", cu.Phone);
        cmd.Parameters.AddWithValue("$id", cu.CustomerId);
        cmd.ExecuteNonQuery();
    }

    public void DeleteCustomer(long customerId)
    {
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM Customers WHERE CustomerId = $id";
        cmd.Parameters.AddWithValue("$id", customerId);
        try { cmd.ExecuteNonQuery(); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 787)
        { throw new InvalidOperationException("Нельзя удалить покупателя: у него есть договоры"); }
    }

    // ============================= ДОГОВОРЫ =============================

    public List<Contract> GetContracts(DateTime? from = null, DateTime? to = null, long? customerId = null)
    {
        var list = new List<Contract>();
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
SELECT ct.ContractId, ct.Number, ct.CustomerId, ct.SignedDate, ct.ExecutionDate, ct.Status,
       cu.Name,
       COALESCE((SELECT SUM(s.Quantity * m.Price)
                 FROM Sales s JOIN Models m ON m.ModelId = s.ModelId
                 WHERE s.ContractId = ct.ContractId), 0)
FROM Contracts ct
JOIN Customers cu ON cu.CustomerId = ct.CustomerId
WHERE ($f IS NULL OR ct.SignedDate >= $f)
  AND ($t IS NULL OR ct.SignedDate <= $t)
  AND ($c IS NULL OR ct.CustomerId = $c)
ORDER BY ct.SignedDate";
        cmd.Parameters.AddWithValue("$f", (object?)from?.ToString("yyyy-MM-dd") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$t", (object?)to?.ToString("yyyy-MM-dd") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$c", (object?)customerId ?? DBNull.Value);

        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Contract
            {
                ContractId = r.GetInt64(0),
                Number = r.GetString(1),
                CustomerId = r.GetInt64(2),
                SignedDate = DateTime.Parse(r.GetString(3)),
                ExecutionDate = DateTime.Parse(r.GetString(4)),
                Status = r.GetString(5),
                CustomerName = r.GetString(6),
                Total = r.GetDecimal(7)
            });
        return list;
    }

    public void AddContract(Contract ct)
    {
        ValidateContract(ct);
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"INSERT INTO Contracts (Number, CustomerId, SignedDate, ExecutionDate, Status)
                            VALUES ($n, $cu, $s, $e, $st)";
        cmd.Parameters.AddWithValue("$n", ct.Number.Trim());
        cmd.Parameters.AddWithValue("$cu", ct.CustomerId);
        cmd.Parameters.AddWithValue("$s", ct.SignedDate.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$e", ct.ExecutionDate.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$st", ct.Status);
        try { cmd.ExecuteNonQuery(); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        { throw new InvalidOperationException($"Договор «{ct.Number}» уже существует"); }
    }

    public void UpdateContract(Contract ct)
    {
        ValidateContract(ct);
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"UPDATE Contracts SET Number=$n, CustomerId=$cu, SignedDate=$s,
                            ExecutionDate=$e, Status=$st WHERE ContractId=$id";
        cmd.Parameters.AddWithValue("$n", ct.Number.Trim());
        cmd.Parameters.AddWithValue("$cu", ct.CustomerId);
        cmd.Parameters.AddWithValue("$s", ct.SignedDate.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$e", ct.ExecutionDate.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$st", ct.Status);
        cmd.Parameters.AddWithValue("$id", ct.ContractId);
        cmd.ExecuteNonQuery();
    }

    public void DeleteContract(long contractId)
    {
        using var c = _db.Open();

        long customerId;
        using (var q = c.CreateCommand())
        {
            q.CommandText = "SELECT CustomerId FROM Contracts WHERE ContractId=$id";
            q.Parameters.AddWithValue("$id", contractId);
            var res = q.ExecuteScalar();
            if (res is null) return;
            customerId = Convert.ToInt64(res);
        }

        using (var cnt = c.CreateCommand())
        {
            cnt.CommandText = "SELECT COUNT(*) FROM Contracts WHERE CustomerId=$cu AND ContractId<>$id";
            cnt.Parameters.AddWithValue("$cu", customerId);
            cnt.Parameters.AddWithValue("$id", contractId);
            if (Convert.ToInt64(cnt.ExecuteScalar()) == 0)
                throw new InvalidOperationException("У покупателя должен остаться хотя бы один договор (правило №7)");
        }

        using var del = c.CreateCommand();
        del.CommandText = "DELETE FROM Contracts WHERE ContractId=$id";
        del.Parameters.AddWithValue("$id", contractId);
        del.ExecuteNonQuery();
    }

    private static void ValidateContract(Contract ct)
    {
        if (string.IsNullOrWhiteSpace(ct.Number)) throw new ArgumentException("Не заполнен номер договора");
        if (ct.CustomerId <= 0) throw new ArgumentException("Не выбран покупатель");
        if (ct.SignedDate > ct.ExecutionDate)
            throw new ArgumentException("Дата оформления не может быть позже даты исполнения");
    }

    // ============================== ПРОДАЖИ ==============================

    public List<Sale> GetSales()
    {
        var list = new List<Sale>();
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
SELECT s.SaleId, s.ContractId, s.ModelId, s.Quantity,
       ct.Number, m.Name || ' (' || m.Article || ')', m.Price
FROM Sales s
JOIN Contracts ct ON ct.ContractId = s.ContractId
JOIN Models m     ON m.ModelId     = s.ModelId
ORDER BY s.SaleId";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Sale
            {
                SaleId = r.GetInt64(0),
                ContractId = r.GetInt64(1),
                ModelId = r.GetInt64(2),
                Quantity = r.GetInt32(3),
                ContractNumber = r.GetString(4),
                ModelName = r.GetString(5),
                UnitPrice = r.GetDecimal(6)
            });
        return list;
    }

    public void AddSale(long contractId, long modelId, int quantity)
    {
        if (quantity <= 0) throw new ArgumentException("Количество должно быть больше 0");
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO Sales (ContractId, ModelId, Quantity) VALUES ($c, $m, $q)";
        cmd.Parameters.AddWithValue("$c", contractId);
        cmd.Parameters.AddWithValue("$m", modelId);
        cmd.Parameters.AddWithValue("$q", quantity);
        try { cmd.ExecuteNonQuery(); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 787)
        { throw new InvalidOperationException("Нарушение внешнего ключа: проверьте договор и модель"); }
    }

    public void DeleteSale(long saleId)
    {
        using var c = _db.Open();

        long contractId;
        using (var q = c.CreateCommand())
        {
            q.CommandText = "SELECT ContractId FROM Sales WHERE SaleId=$id";
            q.Parameters.AddWithValue("$id", saleId);
            var res = q.ExecuteScalar();
            if (res is null) return;
            contractId = Convert.ToInt64(res);
        }

        using (var cnt = c.CreateCommand())
        {
            cnt.CommandText = "SELECT COUNT(*) FROM Sales WHERE ContractId=$c AND SaleId<>$id";
            cnt.Parameters.AddWithValue("$c", contractId);
            cnt.Parameters.AddWithValue("$id", saleId);
            if (Convert.ToInt64(cnt.ExecuteScalar()) == 0)
                throw new InvalidOperationException("По договору должна остаться хотя бы одна продажа (правило №11)");
        }

        using var del = c.CreateCommand();
        del.CommandText = "DELETE FROM Sales WHERE SaleId=$id";
        del.Parameters.AddWithValue("$id", saleId);
        del.ExecuteNonQuery();
    }
}