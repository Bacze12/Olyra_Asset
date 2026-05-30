using ITInventorySystem.Models;

namespace ITInventorySystem.Repositories.Interfaces;

public interface ICompanyRepository : IRepository<Company>
{
    Task<Company?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<IEnumerable<Company>> GetActiveAsync(CancellationToken cancellationToken = default);
}
