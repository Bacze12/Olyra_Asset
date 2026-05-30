using ITInventorySystem.Models;

namespace ITInventorySystem.Repositories.Interfaces;

public interface ISiteRepository : IRepository<Site>
{
    Task<IEnumerable<Site>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default);
    Task<Site?> GetByNameAsync(string name, int companyId, CancellationToken cancellationToken = default);
}
