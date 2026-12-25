namespace FurnitureSales.Models;

public class FurnitureModel
{
    public long ModelId { get; set; }
    public string Name { get; set; } = "";
    public string Article { get; set; } = "";
    public string Characteristics { get; set; } = "";
    public decimal Price { get; set; }

    public override string ToString() => $"{Name} ({Article}) — {Price:N2} ₽";
}