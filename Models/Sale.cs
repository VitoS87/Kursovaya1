namespace FurnitureSales.Models;

public class Sale
{
    public long SaleId { get; set; }
    public long ContractId { get; set; }
    public long ModelId { get; set; }
    public int Quantity { get; set; }

    public string ContractNumber { get; set; } = "";
    public string ModelName { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public decimal Sum => UnitPrice * Quantity;
}