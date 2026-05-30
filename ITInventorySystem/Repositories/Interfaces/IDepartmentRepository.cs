using ITInventorySystem.Models;

namespace ITInventorySystem.Repositories.Interfaces;

public interface IDepartmentRepository : IRepository<Department>
{
    Task<IEnumerable<Department>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default);
    Task<Department?> GetByNameAsync(string name, int companyId, CancellationToken cancellationToken = default);
}
