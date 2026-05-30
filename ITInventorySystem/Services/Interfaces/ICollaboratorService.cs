using ITInventorySystem.Models;

namespace ITInventorySystem.Services.Interfaces;

public interface ICollaboratorService
{
    Task<IEnumerable<Employee>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Department>> GetDepartmentsAsync(int companyId, CancellationToken cancellationToken = default);
    Task<Department> CreateDepartmentAsync(int companyId, string departmentName, CancellationToken cancellationToken = default);
    Task<IEnumerable<Asset>> GetAssetsAsync(int companyId, CancellationToken cancellationToken = default);
    Task<IEnumerable<SoftwareLicense>> GetLicensesAsync(int companyId, CancellationToken cancellationToken = default);
    Task<Employee> SaveAsync(Employee employee, CancellationToken cancellationToken = default);
    Task<AccessAccount> SaveAccessAccountAsync(AccessAccount account, CancellationToken cancellationToken = default);
    Task DeleteAccessAccountAsync(int accessAccountId, CancellationToken cancellationToken = default);
    Task DeleteAsync(int employeeId, CancellationToken cancellationToken = default);
    Task SetActiveAsync(int employeeId, bool isActive, CancellationToken cancellationToken = default);
    Task<CollaboratorProfile?> GetProfileAsync(int employeeId, CancellationToken cancellationToken = default);
}
