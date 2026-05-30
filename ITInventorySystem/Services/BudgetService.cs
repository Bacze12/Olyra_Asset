using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using ITInventorySystem.Data;
using ITInventorySystem.Helpers;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ITInventorySystem.Services;

public class BudgetService : IBudgetService
{
    private readonly AppDbContext _context;
    private readonly IAuditService _auditService;

    public BudgetService(AppDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    public async Task<IEnumerable<BudgetRequest>> GetBudgetRequestsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.BudgetRequests
            .AsNoTracking()
            .Include(b => b.Vendor)
            .Include(b => b.SecondaryVendor)
            .Include(b => b.CostCenterAccount)
            .Include(b => b.Items)
            .Where(b => b.CompanyId == companyId)
            .OrderByDescending(b => b.RequestedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<BudgetRequest?> GetBudgetRequestAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.BudgetRequests
            .AsNoTracking()
            .Include(b => b.Company)
            .Include(b => b.Vendor)
            .Include(b => b.SecondaryVendor)
            .Include(b => b.CostCenterAccount)
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<BudgetRequest> SaveBudgetRequestAsync(BudgetRequest request, CancellationToken cancellationToken = default)
    {
        var isNewRequest = request.Id == 0;
        request.EstimatedTotal = request.Items.Sum(i => i.GetLineTotal());

        if (isNewRequest)
        {
            _context.BudgetRequests.Add(request);
        }
        else
        {
            var existing = await _context.BudgetRequests
                .Include(b => b.Items)
                .FirstAsync(b => b.Id == request.Id, cancellationToken)
                .ConfigureAwait(false);

            existing.Title = request.Title;
            existing.RequestedBy = request.RequestedBy;
            existing.Description = request.Description;
            existing.NeededBy = request.NeededBy;
            existing.Status = request.Status;
            existing.CurrencyCode = request.CurrencyCode;
            existing.VendorId = request.VendorId;
            existing.SecondaryVendorId = request.SecondaryVendorId;
            existing.CostCenterAccountId = request.CostCenterAccountId;
            existing.Notes = request.Notes;
            existing.EstimatedTotal = request.EstimatedTotal;
            existing.ApprovedTotal = request.ApprovedTotal;

            _context.BudgetRequestItems.RemoveRange(existing.Items);
            existing.Items = request.Items;
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _auditService.RecordAsync(
            request.CompanyId,
            "Presupuesto",
            isNewRequest ? "Crear" : "Actualizar",
            $"Se guardo la solicitud {request.Title}.",
            request.Id,
            $"Estado {request.Status}, total estimado {request.CurrencyCode} {request.EstimatedTotal:N0}.",
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return request;
    }

    public async Task DeleteBudgetRequestAsync(int id, CancellationToken cancellationToken = default)
    {
        var existing = await _context.BudgetRequests
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro la solicitud de presupuesto.");

        _context.BudgetRequestItems.RemoveRange(existing.Items);
        _context.BudgetRequests.Remove(existing);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _auditService.RecordAsync(
            existing.CompanyId,
            "Presupuesto",
            "Eliminar",
            $"Se elimino la solicitud {existing.Title}.",
            existing.Id,
            $"Total estimado {existing.CurrencyCode} {existing.EstimatedTotal:N0}.",
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task<IEnumerable<Vendor>> GetVendorsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.Vendors
            .AsNoTracking()
            .Where(v => v.CompanyId == companyId)
            .OrderBy(v => v.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Vendor> SaveVendorAsync(Vendor vendor, CancellationToken cancellationToken = default)
    {
        var isNewVendor = vendor.Id == 0;
        if (isNewVendor)
            _context.Vendors.Add(vendor);
        else
            _context.Vendors.Update(vendor);

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _auditService.RecordAsync(
            vendor.CompanyId,
            "Proveedor",
            isNewVendor ? "Crear" : "Actualizar",
            $"Se guardo el proveedor {vendor.Name}.",
            vendor.Id,
            vendor.ContactEmail,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return vendor;
    }

    public async Task<IEnumerable<CostCenterAccount>> GetCostCentersAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.CostCenters
            .AsNoTracking()
            .Where(c => c.CompanyId == companyId)
            .OrderBy(c => c.Code)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<CostCenterAccount> SaveCostCenterAsync(CostCenterAccount account, CancellationToken cancellationToken = default)
    {
        var isNewCostCenter = account.Id == 0;
        if (isNewCostCenter)
            _context.CostCenters.Add(account);
        else
            _context.CostCenters.Update(account);

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _auditService.RecordAsync(
            account.CompanyId,
            "CentroCosto",
            isNewCostCenter ? "Crear" : "Actualizar",
            $"Se guardo el centro de costo {account.Code}.",
            account.Id,
            $"{account.Name} / presupuesto CLP {account.AnnualBudget:N0}.",
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return account;
    }

    public async Task ExportBudgetRequestHtmlAsync(int budgetRequestId, string outputPath, CancellationToken cancellationToken = default)
    {
        var request = await GetBudgetRequestAsync(budgetRequestId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro la solicitud de presupuesto.");

        var html = BudgetDocumentBuilder.BuildHtml(request);
        await File.WriteAllTextAsync(outputPath, html, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
    }

    public async Task ExportBudgetRequestPdfAsync(int budgetRequestId, string outputPath, CancellationToken cancellationToken = default)
    {
        var request = await GetBudgetRequestAsync(budgetRequestId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro la solicitud de presupuesto.");

        var folder = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(folder))
        {
            Directory.CreateDirectory(folder);
        }

        var pdfBytes = BudgetDocumentBuilder.BuildPdf(request);
        await File.WriteAllBytesAsync(outputPath, pdfBytes, cancellationToken).ConfigureAwait(false);
    }

    public async Task PrintBudgetRequestAsync(int budgetRequestId, CancellationToken cancellationToken = default)
    {
        var request = await GetBudgetRequestAsync(budgetRequestId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro la solicitud de presupuesto.");

        await Application.Current.Dispatcher.InvokeAsync(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            var dialog = new PrintDialog();
            if (dialog.ShowDialog() != true)
                return;

            var document = new FlowDocument
            {
                PagePadding = new Thickness(40),
                ColumnWidth = 700
            };

            document.Blocks.Add(new Paragraph(new Run("Solicitud / Presupuesto TI"))
            {
                FontSize = 24,
                FontWeight = FontWeights.Bold
            });

            document.Blocks.Add(new Paragraph(new Run(request.Title))
            {
                FontSize = 18,
                FontWeight = FontWeights.SemiBold
            });

            document.Blocks.Add(new Paragraph(new Run(
                $"Empresa: {request.Company.Name}\nSolicitado por: {request.RequestedBy}\nProveedor principal: {request.Vendor?.Name ?? "Sin definir"}\nProveedor referencia: {request.SecondaryVendor?.Name ?? "-"}\nCentro de costo: {request.CostCenterAccount?.DisplayLabel ?? "-"}\nFecha: {request.RequestedAt:yyyy-MM-dd}\nEstado: {EnumHelper.GetDisplayName(request.Status)}")));

            var table = new Table();
            table.Columns.Add(new TableColumn { Width = new GridLength(120) });
            table.Columns.Add(new TableColumn { Width = new GridLength(360) });
            table.Columns.Add(new TableColumn { Width = new GridLength(80) });
            table.Columns.Add(new TableColumn { Width = new GridLength(100) });
            table.Columns.Add(new TableColumn { Width = new GridLength(120) });

            var rowGroup = new TableRowGroup();
            table.RowGroups.Add(rowGroup);
            rowGroup.Rows.Add(new TableRow());
            rowGroup.Rows[0].Cells.Add(new TableCell(new Paragraph(new Run("Tipo"))) { FontWeight = FontWeights.Bold });
            rowGroup.Rows[0].Cells.Add(new TableCell(new Paragraph(new Run("Descripcion"))) { FontWeight = FontWeights.Bold });
            rowGroup.Rows[0].Cells.Add(new TableCell(new Paragraph(new Run("Cant."))) { FontWeight = FontWeights.Bold });
            rowGroup.Rows[0].Cells.Add(new TableCell(new Paragraph(new Run("Unit."))) { FontWeight = FontWeights.Bold });
            rowGroup.Rows[0].Cells.Add(new TableCell(new Paragraph(new Run("Total"))) { FontWeight = FontWeights.Bold });

            foreach (var item in request.Items)
            {
                var row = new TableRow();
                row.Cells.Add(new TableCell(new Paragraph(new Run(EnumHelper.GetDisplayName(item.ItemType)))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.Description))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.Quantity.ToString("N0")))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.UnitPrice.ToString("N0")))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.GetLineTotal().ToString("N0")))));
                rowGroup.Rows.Add(row);
            }

            document.Blocks.Add(table);
            document.Blocks.Add(new Paragraph(new Run($"Total estimado: {request.CurrencyCode} {request.EstimatedTotal:N0}"))
            {
                FontSize = 18,
                FontWeight = FontWeights.Bold
            });

            if (!string.IsNullOrWhiteSpace(request.Description))
                document.Blocks.Add(new Paragraph(new Run($"Justificacion: {request.Description}")));

            dialog.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, $"Presupuesto {request.Title}");
        }).Task;
    }
}
