namespace Quest.Dal.Contexts.Quest.Entities;

public class DailyStock
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    /// <summary>День по Москве (только дата).</summary>
    public DateOnly Date { get; set; }

    /// <summary>Квота на день.</summary>
    public int Quota { get; set; }

    /// <summary>Зарезервировано (активные брони).</summary>
    public int Reserved { get; set; }

    /// <summary>Выдано.</summary>
    public int Issued { get; set; }

    public List<Reservation> Reservations { get; set; } = [];
}