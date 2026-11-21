namespace Quest.Domain.Abstractions;

/// <summary>Доступ к сущностям DAL из сервисов Domain.
/// Единственное исключение из правила «сервисы не возвращают Entity» — метод GetQueryable.</summary>
public interface IRepository<TEntity>
    where TEntity : class
{
    IQueryable<TEntity> GetQueryable();

    Task<TEntity?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task AddAsync(TEntity entity, CancellationToken cancellationToken = default);

    void Update(TEntity entity);

    void Remove(TEntity entity);
}