namespace FurnitureSales.Models;

public class Customer
{
    public long CustomerId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string Phone { get; set; } = "";

    public override string ToString() => $"{Code} — {Name}";
}