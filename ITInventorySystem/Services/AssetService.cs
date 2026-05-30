using ITInventorySystem.Data;
using ITInventorySystem.Helpers;
using ITInventorySystem.Models;
using ITInventorySystem.Repositories.Interfaces;
using ITInventorySystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ITInventorySystem.Services;

public class AssetService : IAssetService
{
    private readonly IAssetRepository _assetRepository;
    private readonly AppDbContext _context;
    private readonly IAuditService _auditService;

    public AssetService(IAssetRepository assetRepository, AppDbContext context, IAuditService auditService)
    {
        _assetRepository = assetRepository;
        _context = context;
        _auditService = auditService;
    }

    public async Task<IEnumerable<Asset>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _assetRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<Asset?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _assetRepository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Asset> AddAsync(Asset asset, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(asset.InternalCode))
        {
            var generated = await GenerateInternalCodeAsync(asset.CompanyId, asset.Category, cancellationToken).ConfigureAwait(false);
            asset.InternalCode = generated.InternalCode;
            asset.AssetSequenceNumber = generated.SequenceNumber;
        }

        var created = await _assetRepository.AddAsync(asset, cancellationToken).ConfigureAwait(false);
        await _auditService.RecordAsync(
            created.CompanyId,
            "Activo",
            "Crear",
            $"Se creo el activo {created.InternalCode}.",
            created.Id,
            $"{created.Name} en {created.Location ?? "sin ubicacion"}.",
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return created;
    }

    public async Task<Asset> UpdateAsync(Asset asset, CancellationToken cancellationToken = default)
    {
        var updated = await _assetRepository.UpdateAsync(asset, cancellationToken).ConfigureAwait(false);
        await _auditService.RecordAsync(
            updated.CompanyId,
            "Activo",
            "Actualizar",
            $"Se actualizo el activo {updated.InternalCode}.",
            updated.Id,
            $"{updated.Name} / estado {updated.Status}.",
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return updated;
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var asset = await _assetRepository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (asset != null)
        {
            await _assetRepository.DeleteAsync(asset, cancellationToken).ConfigureAwait(false);
            await _auditService.RecordAsync(
                asset.CompanyId,
                "Activo",
                "Eliminar",
                $"Se elimino el activo {asset.InternalCode}.",
                asset.Id,
                asset.Name,
                severity: "Alta",
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task<IEnumerable<Asset>> SearchAsync(string query, int companyId, CancellationToken cancellationToken = default)
    {
        return await _assetRepository.SearchAsync(query, companyId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IEnumerable<Asset>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _assetRepository.GetByCompanyAsync(companyId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IEnumerable<Asset>> GetByCategoryAsync(AssetCategory category, int companyId, CancellationToken cancellationToken = default)
    {
        return await _assetRepository.GetByCategoryAsync(category, companyId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IEnumerable<Asset>> GetByStatusAsync(AssetStatus status, int companyId, CancellationToken cancellationToken = default)
    {
        return await _assetRepository.GetByStatusAsync(status, companyId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<AssetDashboardStats> GetDashboardStatsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _assetRepository.GetDashboardStatsAsync(companyId, cancellationToken).ConfigureAwait(false);
    }

    private async Task<(string InternalCode, int SequenceNumber)> GenerateInternalCodeAsync(int companyId, AssetCategory category, CancellationToken cancellationToken)
    {
        var company = await _context.Companies.FindAsync([companyId], cancellationToken).ConfigureAwait(false);
        if (company == null)
        {
            throw new InvalidOperationException("No se encontro la empresa activa para generar el codigo interno.");
        }

        var rule = await _context.AssetCategoryRules
            .FirstOrDefaultAsync(r => r.CompanyId == companyId && r.Category == category && r.IsActive, cancellationToken)
            .ConfigureAwait(false);

        if (rule == null)
        {
            var existingSequences = await _context.Assets
                .AsNoTracking()
                .Where(a => a.CompanyId == companyId && a.Category == category)
                .Select(a => a.AssetSequenceNumber ?? 0)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var nextSequence = (existingSequences.Count == 0 ? 0 : existingSequences.Max()) + 1;

            rule = new AssetCategoryRule
            {
                CompanyId = companyId,
                Category = category,
                Prefix = EnumHelper.GetCategoryPrefix(category),
                NextSequence = nextSequence,
                IsActive = true
            };

            _context.AssetCategoryRules.Add(rule);
            await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        var sequence = rule.NextSequence;
        rule.NextSequence++;
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var prefix = string.IsNullOrWhiteSpace(rule.Prefix)
            ? EnumHelper.GetCategoryPrefix(category)
            : rule.Prefix.Trim().ToUpperInvariant();

        return ($"{company.Code.Trim().ToUpperInvariant()}-{prefix}-{sequence:D5}", sequence);
    }
}
