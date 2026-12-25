using System;

namespace FurnitureSales.Models;

public class Contract
{
    public long ContractId { get; set; }
    public string Number { get; set; } = "";
    public long CustomerId { get; set; }
    public DateTime SignedDate { get; set; }
    public DateTime ExecutionDate { get; set; }
    public string Status { get; set; } = "В работе";

    public string CustomerName { get; set; } = "";
    public decimal Total { get; set; }

    public override string ToString() => $"{Number} — {CustomerName}";
}