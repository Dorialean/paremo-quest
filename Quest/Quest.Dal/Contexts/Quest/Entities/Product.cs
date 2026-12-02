namespace Quest.Dal.Contexts.Quest.Entities;

public class Product
{
    public int Id { get; set; }

    public required string Name { get; set; }

    /// <summary>Устаревшее одиночное фото. Оставлено для обратной совместимости.</summary>
    public string? PhotoUrl { get; set; }

    /// <summary>
    /// Галерея вариантов дизайна (относительные пути вида /gifts/badges/1.jpg).
    /// Хранится как text[], пустой массив по умолчанию.
    /// </summary>
    public string[] Images { get; set; } = [];

    public int ProductTypeId { get; set; }

    public ProductType ProductType { get; set; } = null!;

    public required string Sku { get; set; }

    public List<DailyStock> DailyStocks { get; set; } = [];

    public List<Issuance> Issuances { get; set; } = [];
}
