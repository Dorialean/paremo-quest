namespace Quest.Dal.Contexts.Quest.Entities;

public class ProductType
{
    public int Id { get; set; }

    public required string Name { get; set; }

    /// <summary>Порог баллов для доступа к данной категории подарков.</summary>
    public int RequiredLevel { get; set; }

    public List<Product> Products { get; set; } = [];
}