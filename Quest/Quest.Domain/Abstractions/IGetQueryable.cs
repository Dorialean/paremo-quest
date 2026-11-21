namespace Quest.Domain.Abstractions;

/// <summary>Позволяет сервисам Domain оперировать сущностями DAL через IQueryable.</summary>
public interface IGetQueryable<TEntity>
    where TEntity : class
{
    IQueryable<TEntity> GetQueryable();
}