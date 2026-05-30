using ITInventorySystem.Models;

namespace ITInventorySystem.Repositories.Interfaces;

public interface IEmployeeRepository : IRepository<Employee>
{
    Task<IEnumerable<Employee>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Employee>> GetByDepartmentAsync(int departmentId, CancellationToken cancellationToken = default);
    Task<Employee?> GetByEmailAsync(string email, int companyId, CancellationToken cancellationToken = default);
}
