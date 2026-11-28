namespace VanBan.Repositories;

/// <summary>Repositories share one serializable transaction per application operation.</summary>
public interface IUnitOfWork : IDisposable
{
    IAccountsRepository Accounts { get; }
    ITemplatesRepository Templates { get; }
    ICatalogRepository Catalog { get; }
    IStateRepository State { get; }
    IAuditRepository Audit { get; }
    void CheckSchema();
    void Commit();
}

public interface IUnitOfWorkFactory
{
    IUnitOfWork Create();
}

public sealed class SqlUnitOfWorkFactory(IConfiguration configuration) : IUnitOfWorkFactory
{
    public IUnitOfWork Create() => new Db(configuration);
}
