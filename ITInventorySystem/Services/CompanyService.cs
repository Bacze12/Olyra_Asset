using ITInventorySystem.Models;
using ITInventorySystem.Repositories.Interfaces;
using ITInventorySystem.Services.Interfaces;

namespace ITInventorySystem.Services;

public class CompanyService : ICompanyService
{
    private readonly ICompanyRepository _companyRepository;

    public CompanyService(ICompanyRepository companyRepository)
    {
        _companyRepository = companyRepository;
    }

    public async Task<IEnumerable<Company>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _companyRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<Company?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _companyRepository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Company> AddAsync(Company company, CancellationToken cancellationToken = default)
    {
        return await _companyRepository.AddAsync(company, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Company> UpdateAsync(Company company, CancellationToken cancellationToken = default)
    {
        return await _companyRepository.UpdateAsync(company, cancellationToken).ConfigureAwait(false);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var company = await _companyRepository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (company != null)
        {
            await _companyRepository.DeleteAsync(company, cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task<Company?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _companyRepository.GetByCodeAsync(code, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IEnumerable<Company>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        return await _companyRepository.GetActiveAsync(cancellationToken).ConfigureAwait(false);
    }
}
