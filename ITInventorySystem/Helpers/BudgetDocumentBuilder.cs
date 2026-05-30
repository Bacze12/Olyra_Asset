using System.Net;
using System.Text;
using ITInventorySystem.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ITInventorySystem.Helpers;

public static class BudgetDocumentBuilder
{
    public static string BuildHtml(BudgetRequest request)
    {
        var itemsHtml = string.Join(Environment.NewLine, request.Items.Select(item => $"""
            <tr>
              <td>{WebUtility.HtmlEncode(EnumHelper.GetDisplayName(item.ItemType))}</td>
              <td>{WebUtility.HtmlEncode(item.Description)}</td>
              <td>{item.Quantity:N0}</td>
              <td>{item.UnitPrice:N0}</td>
              <td>{item.GetLineTotal():N0}</td>
            </tr>
            """));

        var providerSummary = BuildProviderSummary(request);
        var costCenterSummary = request.CostCenterAccount?.DisplayLabel ?? "-";

        return $$"""
        <!doctype html>
        <html lang="es">
        <head>
          <meta charset="utf-8" />
          <title>Presupuesto TI - {{request.Title}}</title>
          <style>
            body { font-family: "Segoe UI", Arial, sans-serif; margin: 0; background: #ffffff; color: #16212f; }
            .page { width: 1000px; margin: 0 auto; padding: 36px 44px 40px; box-sizing: border-box; }
            .top-rule { height: 6px; background: #163a63; margin-bottom: 24px; }
            .header { border-bottom: 1px solid #cfd8e3; padding-bottom: 18px; margin-bottom: 26px; }
            .eyebrow { font-size: 11px; letter-spacing: 0.12em; text-transform: uppercase; color: #5f7389; margin-bottom: 10px; }
            h1 { margin: 0; font-size: 28px; line-height: 1.15; font-weight: 700; color: #122238; }
            .subtitle { margin-top: 6px; font-size: 13px; color: #607386; }
            .section { margin-bottom: 26px; }
            .meta { width: 100%; border-collapse: collapse; table-layout: fixed; }
            .meta td { width: 33.33%; border: 1px solid #d7dee7; padding: 12px 14px 14px; vertical-align: top; }
            .meta strong { display: block; font-size: 10px; color: #607386; text-transform: uppercase; letter-spacing: 0.08em; margin-bottom: 6px; }
            .meta span { font-size: 14px; color: #132435; font-weight: 600; line-height: 1.35; }
            .label { font-size: 10px; color: #607386; text-transform: uppercase; letter-spacing: 0.1em; margin-bottom: 8px; }
            .narrative { border: 1px solid #d7dee7; padding: 16px 18px; line-height: 1.6; font-size: 14px; }
            table.items { width: 100%; border-collapse: collapse; margin-top: 12px; }
            table.items th, table.items td { border: 1px solid #d7dee7; padding: 10px 12px; text-align: left; }
            table.items th { font-size: 10px; color: #607386; text-transform: uppercase; letter-spacing: 0.08em; background: #f5f7fa; }
            table.items td { font-size: 13px; }
            .total-row { margin-top: 14px; border: 2px solid #163a63; padding: 14px 18px; text-align: right; }
            .total-row strong { display: block; font-size: 10px; color: #607386; text-transform: uppercase; letter-spacing: 0.08em; margin-bottom: 4px; }
            .total-row span { font-size: 28px; font-weight: 700; color: #163a63; }
            .footer { margin-top: 34px; padding-top: 14px; border-top: 1px solid #cfd8e3; color: #66798d; font-size: 11px; text-align: right; }
          </style>
        </head>
        <body>
          <div class="page">
            <div class="top-rule"></div>
            <div class="header">
              <div class="eyebrow">Solicitud / Cotizacion TI</div>
              <h1>{{WebUtility.HtmlEncode(request.Title)}}</h1>
              <div class="subtitle">Documento formal para evaluacion, aprobacion y gestion de compra.</div>
            </div>

            <div class="section">
              <table class="meta">
                <tr>
                  <td><strong>Empresa</strong><span>{{WebUtility.HtmlEncode(request.Company.Name)}}</span></td>
                  <td><strong>Solicitado por</strong><span>{{WebUtility.HtmlEncode(request.RequestedBy)}}</span></td>
                  <td><strong>Estado</strong><span>{{WebUtility.HtmlEncode(EnumHelper.GetDisplayName(request.Status))}}</span></td>
                </tr>
                <tr>
                  <td><strong>Proveedor(es)</strong><span>{{WebUtility.HtmlEncode(providerSummary)}}</span></td>
                  <td><strong>Centro de costo</strong><span>{{WebUtility.HtmlEncode(costCenterSummary)}}</span></td>
                  <td><strong>Fecha objetivo</strong><span>{{request.NeededBy?.ToString("dd/MM/yyyy") ?? "-"}}</span></td>
                </tr>
              </table>
            </div>

            <div class="section">
              <div class="label">Motivo / justificacion</div>
              <div class="narrative">{{WebUtility.HtmlEncode(request.Description ?? "Sin justificacion registrada.")}}</div>
            </div>

            <div class="section">
              <div class="label">Detalle de items</div>
              <table class="items">
                <thead>
                  <tr>
                    <th>Tipo</th>
                    <th>Descripcion</th>
                    <th>Cantidad</th>
                    <th>Valor unitario</th>
                    <th>Total</th>
                  </tr>
                </thead>
                <tbody>
                  {{itemsHtml}}
                </tbody>
              </table>

              <div class="total-row">
                <strong>Total estimado</strong>
                <span>{{request.CurrencyCode}} {{request.EstimatedTotal:N0}}</span>
              </div>
            </div>

            <div class="footer">
              Generado el {{DateTime.Now:dd/MM/yyyy HH:mm}}
            </div>
          </div>
        </body>
        </html>
        """;
    }

    public static byte[] BuildPdf(BudgetRequest request)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var providerSummary = BuildProviderSummary(request);
        var costCenterSummary = request.CostCenterAccount?.DisplayLabel ?? "-";

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(28);
                page.Size(PageSizes.A4);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor("#142033"));

                page.Header().Column(column =>
                {
                    column.Item().Background("#FFFFFF").Column(hero =>
                    {
                        hero.Item().Height(5).Background("#163A63");
                        hero.Item().PaddingTop(18).Text("SOLICITUD / COTIZACION TI").FontSize(10).SemiBold().FontColor("#607386");
                        hero.Item().PaddingTop(8).Text(request.Title).FontSize(22).Bold().FontColor("#122238");
                        hero.Item().PaddingTop(4).Text("Documento formal para evaluacion, aprobacion y gestion de compra.").FontSize(10).FontColor("#607386");
                        hero.Item().PaddingTop(14).LineHorizontal(1).LineColor("#CFD8E3");
                    });
                });

                page.Content().PaddingVertical(18).Column(column =>
                {
                    column.Spacing(14);

                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });

                        var metaItems = new[]
                        {
                            ("Empresa", request.Company.Name),
                            ("Solicitado por", request.RequestedBy),
                            ("Estado", EnumHelper.GetDisplayName(request.Status)),
                            ("Proveedor(es)", providerSummary),
                            ("Centro de costo", costCenterSummary),
                            ("Fecha objetivo", request.NeededBy?.ToString("dd/MM/yyyy") ?? "-")
                        };

                        foreach (var (label, value) in metaItems)
                        {
                            table.Cell().Padding(4).Element(SectionCard).Column(card =>
                            {
                                card.Item().Text(label).FontSize(9).SemiBold().FontColor("#5A708C");
                                card.Item().PaddingTop(4).Text(value).FontSize(11).SemiBold();
                            });
                        }
                    });

                    column.Item().Element(SectionCard).Column(section =>
                    {
                        section.Item().Text("Motivo / justificacion").FontSize(11).SemiBold().FontColor("#34506F");
                        section.Item().PaddingTop(6).Text(request.Description ?? "Sin justificacion registrada.").FontSize(11);
                    });

                    column.Item().Element(SectionCard).Column(section =>
                    {
                        section.Item().Text("Detalle de items").FontSize(11).SemiBold().FontColor("#34506F");
                        section.Item().PaddingTop(8).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(1.2f);
                                columns.RelativeColumn(3.2f);
                                columns.RelativeColumn(0.9f);
                                columns.RelativeColumn(1.2f);
                                columns.RelativeColumn(1.2f);
                            });

                            table.Header(header =>
                            {
                                AddHeaderCell(header, "Tipo");
                                AddHeaderCell(header, "Descripcion");
                                AddHeaderCell(header, "Cant.");
                                AddHeaderCell(header, "Unitario");
                                AddHeaderCell(header, "Total");
                            });

                            foreach (var item in request.Items)
                            {
                                AddBodyCell(table, EnumHelper.GetDisplayName(item.ItemType));
                                AddBodyCell(table, item.Description);
                                AddBodyCell(table, item.Quantity.ToString("N0"));
                                AddBodyCell(table, item.UnitPrice.ToString("N0"));
                                AddBodyCell(table, item.GetLineTotal().ToString("N0"));
                            }
                        });
                    });

                    column.Item().AlignRight().Width(220).Border(2).BorderColor("#163A63").Background("#FFFFFF").Padding(16).Column(total =>
                    {
                        total.Item().Text("Total estimado").FontSize(10).FontColor("#607386");
                        total.Item().PaddingTop(4).Text($"{request.CurrencyCode} {request.EstimatedTotal:N0}").FontSize(22).Bold().FontColor("#163A63");
                    });
                });

                page.Footer().AlignRight().Text(text =>
                {
                    text.Span($"Generado el {DateTime.Now:dd/MM/yyyy HH:mm}").FontColor("#66798D");
                });
            });
        }).GeneratePdf();
    }

    private static string BuildProviderSummary(BudgetRequest request)
    {
        var providers = new List<string>();
        if (!string.IsNullOrWhiteSpace(request.Vendor?.Name))
            providers.Add(request.Vendor.Name);
        if (!string.IsNullOrWhiteSpace(request.SecondaryVendor?.Name))
            providers.Add(request.SecondaryVendor.Name);

        return providers.Count == 0 ? "Sin definir" : string.Join(" / ", providers.Distinct(StringComparer.OrdinalIgnoreCase));
    }

    private static QuestPDF.Infrastructure.IContainer SectionCard(QuestPDF.Infrastructure.IContainer container) =>
        container.Border(1).BorderColor("#D9E2EE").Background("#F8FAFC").Padding(16);

    private static void AddHeaderCell(TableCellDescriptor descriptor, string text)
    {
        descriptor.Cell().Background("#EEF4FB").BorderBottom(1).BorderColor("#D9E2EE").Padding(8)
            .Text(text).FontSize(9).SemiBold().FontColor("#4B6684");
    }

    private static void AddBodyCell(TableDescriptor table, string text)
    {
        table.Cell().BorderBottom(1).BorderColor("#E2E8F0").Padding(8).Text(text).FontSize(10);
    }
}
