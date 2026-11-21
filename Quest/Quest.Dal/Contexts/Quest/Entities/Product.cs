namespace Quest.Dal.Contexts.Quest.Entities;

public class Product
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public string? PhotoUrl { get; set; }

    public int ProductTypeId { get; set; }

    public ProductType ProductType { get; set; } = null!;

    public required string Sku { get; set; }

    public List<DailyStock> DailyStocks { get; set; } = [];

    public List<Issuance> Issuances { get; set; } = [];
}
