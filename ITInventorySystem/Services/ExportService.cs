using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using ITInventorySystem.Helpers;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;

namespace ITInventorySystem.Services;

public class ExportService : IExportService
{
    public async Task ExportToCsvAsync(IEnumerable<Asset> assets, string filePath, CancellationToken cancellationToken = default)
    {
        var sb = new StringBuilder();
        sb.AppendLine("CodigoInterno,Nombre,Marca,Modelo,NumeroSerie,Familia,Estado,Ubicacion,Area,Responsable,FechaCompra,VencimientoGarantia");

        foreach (var asset in assets)
        {
            var line = $"{EscapeCsv(asset.InternalCode)}," +
                      $"{EscapeCsv(asset.Name)}," +
                      $"{EscapeCsv(asset.Brand ?? "")}," +
                      $"{EscapeCsv(asset.Model ?? "")}," +
                      $"{EscapeCsv(asset.SerialNumber ?? "")}," +
                      $"{EscapeCsv(EnumHelper.GetDisplayName(asset.Category))}," +
                      $"{EscapeCsv(EnumHelper.GetDisplayName(asset.Status))}," +
                      $"{EscapeCsv(asset.Location ?? "")}," +
                      $"{EscapeCsv(asset.Department?.Name ?? "")}," +
                      $"{EscapeCsv(asset.AssignedEmployee?.FullName ?? "")}," +
                      $"{(asset.PurchaseDate?.ToString("yyyy-MM-dd") ?? "")}," +
                      $"{(asset.WarrantyExpiration?.ToString("yyyy-MM-dd") ?? "")}";
            sb.AppendLine(line);
        }

        await File.WriteAllTextAsync(filePath, sb.ToString(), cancellationToken).ConfigureAwait(false);
    }

    public async Task ExportToJsonAsync(IEnumerable<Asset> assets, string filePath, CancellationToken cancellationToken = default)
    {
        var exportData = assets.Select(a => new
        {
            a.InternalCode,
            a.Name,
            a.Brand,
            a.Model,
            a.SerialNumber,
            Category = EnumHelper.GetDisplayName(a.Category),
            Status = EnumHelper.GetDisplayName(a.Status),
            a.Location,
            Department = a.Department?.Name,
            AssignedEmployee = a.AssignedEmployee?.FullName,
            PurchaseDate = a.PurchaseDate?.ToString("yyyy-MM-dd"),
            WarrantyExpiration = a.WarrantyExpiration?.ToString("yyyy-MM-dd"),
            a.Notes
        }).ToList();

        var options = new JsonSerializerOptions { WriteIndented = true };
        var json = JsonSerializer.Serialize(exportData, options);
        await File.WriteAllTextAsync(filePath, json, cancellationToken).ConfigureAwait(false);
    }

    public async Task ExportToExcelAsync(IEnumerable<Asset> assets, string filePath, CancellationToken cancellationToken = default)
    {
        var assetRows = assets.Select(asset => new[]
        {
            asset.InternalCode,
            asset.Name,
            asset.Brand ?? string.Empty,
            asset.Model ?? string.Empty,
            asset.SerialNumber ?? string.Empty,
            EnumHelper.GetDisplayName(asset.Category),
            EnumHelper.GetDisplayName(asset.Status),
            asset.Site?.Name ?? string.Empty,
            asset.Location ?? string.Empty,
            asset.Department?.Name ?? string.Empty,
            asset.AssignedEmployee?.FullName ?? string.Empty,
            asset.CostCenter ?? string.Empty,
            asset.AcquisitionCost?.ToString("N0", CultureInfo.InvariantCulture) ?? string.Empty,
            asset.PurchaseDate?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? string.Empty,
            asset.WarrantyExpiration?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? string.Empty,
            asset.VendorName ?? string.Empty,
            asset.Specifications ?? string.Empty,
            asset.Notes ?? string.Empty
        }).ToList();

        var headers = new[]
        {
            "Codigo interno",
            "Nombre",
            "Marca",
            "Modelo",
            "Numero de serie",
            "Familia",
            "Estado",
            "Sede",
            "Ubicacion",
            "Area",
            "Responsable",
            "Centro de costo",
            "Costo compra",
            "Fecha compra",
            "Garantia vence",
            "Proveedor",
            "Especificaciones",
            "Notas"
        };

        var tempPath = Path.GetTempFileName();
        File.Delete(tempPath);

        await using var fileStream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        using (var archive = new ZipArchive(fileStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            AddZipEntry(archive, "[Content_Types].xml", BuildContentTypesXml());
            AddZipEntry(archive, "_rels/.rels", BuildRootRelationshipsXml());
            AddZipEntry(archive, "docProps/app.xml", BuildAppPropertiesXml());
            AddZipEntry(archive, "docProps/core.xml", BuildCorePropertiesXml());
            AddZipEntry(archive, "xl/workbook.xml", BuildWorkbookXml());
            AddZipEntry(archive, "xl/_rels/workbook.xml.rels", BuildWorkbookRelationshipsXml());
            AddZipEntry(archive, "xl/styles.xml", BuildStylesXml());
            AddZipEntry(archive, "xl/worksheets/sheet1.xml", BuildWorksheetXml(headers, assetRows));
        }

        fileStream.Position = 0;
        await using var output = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
        await fileStream.CopyToAsync(output, cancellationToken).ConfigureAwait(false);
    }

    public async Task BackupDatabaseAsync(string destinationPath, CancellationToken cancellationToken = default)
    {
        var appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ITInventorySystem");
        var sourcePath = Path.Combine(appDataPath, "itinventory.db");

        if (File.Exists(sourcePath))
        {
            await Task.Run(() => File.Copy(sourcePath, destinationPath, overwrite: true), cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task RestoreDatabaseAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        var appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ITInventorySystem");
        var destPath = Path.Combine(appDataPath, "itinventory.db");

        if (!Directory.Exists(appDataPath))
        {
            Directory.CreateDirectory(appDataPath);
        }

        await Task.Run(() => File.Copy(sourcePath, destPath, overwrite: true), cancellationToken).ConfigureAwait(false);
    }

    private static string EscapeCsv(string field)
    {
        if (string.IsNullOrEmpty(field))
            return "\"\"";

        if (field.Contains("\"") || field.Contains(",") || field.Contains("\n"))
        {
            return "\"" + field.Replace("\"", "\"\"") + "\"";
        }

        return field;
    }

    private static void AddZipEntry(ZipArchive archive, string entryPath, string content)
    {
        var entry = archive.CreateEntry(entryPath, CompressionLevel.Optimal);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        writer.Write(content);
    }

    private static string BuildWorksheetXml(IReadOnlyList<string> headers, IReadOnlyList<string[]> rows)
    {
        var sb = new StringBuilder();
        sb.Append("""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
              <sheetViews>
                <sheetView workbookViewId="0"/>
              </sheetViews>
              <sheetFormatPr defaultRowHeight="15"/>
              <cols>
            """);

        for (var i = 0; i < headers.Count; i++)
        {
            var width = i switch
            {
                0 => 18,
                1 => 28,
                6 => 16,
                7 => 18,
                8 => 22,
                9 => 18,
                10 => 24,
                16 => 36,
                17 => 36,
                _ => 18
            };

            sb.Append($"""<col min="{i + 1}" max="{i + 1}" width="{width}" customWidth="1"/>""");
        }

        sb.Append("""
              </cols>
              <sheetData>
            """);

        AppendRow(sb, 1, headers, isHeader: true);
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            AppendRow(sb, rowIndex + 2, rows[rowIndex], isHeader: false);
        }

        sb.Append("""
              </sheetData>
            </worksheet>
            """);

        return sb.ToString();
    }

    private static void AppendRow(StringBuilder sb, int rowNumber, IReadOnlyList<string> values, bool isHeader)
    {
        sb.Append($"""<row r="{rowNumber}">""");
        for (var columnIndex = 0; columnIndex < values.Count; columnIndex++)
        {
            var cellReference = $"{GetExcelColumnName(columnIndex + 1)}{rowNumber}";
            var styleIndex = isHeader ? "1" : "0";
            sb.Append($"""<c r="{cellReference}" t="inlineStr" s="{styleIndex}"><is><t xml:space="preserve">{EscapeXml(values[columnIndex] ?? string.Empty)}</t></is></c>""");
        }

        sb.Append("</row>");
    }

    private static string GetExcelColumnName(int columnNumber)
    {
        var dividend = columnNumber;
        var columnName = string.Empty;

        while (dividend > 0)
        {
            var modulo = (dividend - 1) % 26;
            columnName = Convert.ToChar(65 + modulo) + columnName;
            dividend = (dividend - modulo) / 26;
        }

        return columnName;
    }

    private static string EscapeXml(string value)
    {
        return System.Security.SecurityElement.Escape(value) ?? string.Empty;
    }

    private static string BuildContentTypesXml()
    {
        return """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
              <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
              <Default Extension="xml" ContentType="application/xml"/>
              <Override PartName="/docProps/app.xml" ContentType="application/vnd.openxmlformats-officedocument.extended-properties+xml"/>
              <Override PartName="/docProps/core.xml" ContentType="application/vnd.openxmlformats-package.core-properties+xml"/>
              <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
              <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
              <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
            </Types>
            """;
    }

    private static string BuildRootRelationshipsXml()
    {
        return """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
              <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
              <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties" Target="docProps/core.xml"/>
              <Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties" Target="docProps/app.xml"/>
            </Relationships>
            """;
    }

    private static string BuildAppPropertiesXml()
    {
        return """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <Properties xmlns="http://schemas.openxmlformats.org/officeDocument/2006/extended-properties"
                        xmlns:vt="http://schemas.openxmlformats.org/officeDocument/2006/docPropsVTypes">
              <Application>IT Inventory System</Application>
              <DocSecurity>0</DocSecurity>
              <ScaleCrop>false</ScaleCrop>
              <HeadingPairs>
                <vt:vector size="2" baseType="variant">
                  <vt:variant><vt:lpstr>Worksheets</vt:lpstr></vt:variant>
                  <vt:variant><vt:i4>1</vt:i4></vt:variant>
                </vt:vector>
              </HeadingPairs>
              <TitlesOfParts>
                <vt:vector size="1" baseType="lpstr">
                  <vt:lpstr>Inventario</vt:lpstr>
                </vt:vector>
              </TitlesOfParts>
              <Company>EWC</Company>
            </Properties>
            """;
    }

    private static string BuildCorePropertiesXml()
    {
        var now = DateTime.UtcNow.ToString("s", CultureInfo.InvariantCulture) + "Z";
        return $"""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <cp:coreProperties xmlns:cp="http://schemas.openxmlformats.org/package/2006/metadata/core-properties"
                               xmlns:dc="http://purl.org/dc/elements/1.1/"
                               xmlns:dcterms="http://purl.org/dc/terms/"
                               xmlns:dcmitype="http://purl.org/dc/dcmitype/"
                               xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <dc:title>Inventario de activos TI</dc:title>
              <dc:creator>IT Inventory System</dc:creator>
              <cp:lastModifiedBy>IT Inventory System</cp:lastModifiedBy>
              <dcterms:created xsi:type="dcterms:W3CDTF">{now}</dcterms:created>
              <dcterms:modified xsi:type="dcterms:W3CDTF">{now}</dcterms:modified>
            </cp:coreProperties>
            """;
    }

    private static string BuildWorkbookXml()
    {
        return """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"
                      xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
              <sheets>
                <sheet name="Inventario" sheetId="1" r:id="rId1"/>
              </sheets>
            </workbook>
            """;
    }

    private static string BuildWorkbookRelationshipsXml()
    {
        return """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
              <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
              <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
            </Relationships>
            """;
    }

    private static string BuildStylesXml()
    {
        return """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
              <fonts count="2">
                <font>
                  <sz val="11"/>
                  <color theme="1"/>
                  <name val="Calibri"/>
                  <family val="2"/>
                </font>
                <font>
                  <b/>
                  <sz val="11"/>
                  <color rgb="FFFFFFFF"/>
                  <name val="Calibri"/>
                  <family val="2"/>
                </font>
              </fonts>
              <fills count="3">
                <fill><patternFill patternType="none"/></fill>
                <fill><patternFill patternType="gray125"/></fill>
                <fill>
                  <patternFill patternType="solid">
                    <fgColor rgb="FF1F4E78"/>
                    <bgColor indexed="64"/>
                  </patternFill>
                </fill>
              </fills>
              <borders count="2">
                <border>
                  <left/><right/><top/><bottom/><diagonal/>
                </border>
                <border>
                  <left style="thin"><color rgb="FFD9E2F1"/></left>
                  <right style="thin"><color rgb="FFD9E2F1"/></right>
                  <top style="thin"><color rgb="FFD9E2F1"/></top>
                  <bottom style="thin"><color rgb="FFD9E2F1"/></bottom>
                  <diagonal/>
                </border>
              </borders>
              <cellStyleXfs count="1">
                <xf numFmtId="0" fontId="0" fillId="0" borderId="0"/>
              </cellStyleXfs>
              <cellXfs count="2">
                <xf numFmtId="0" fontId="0" fillId="0" borderId="1" xfId="0" applyBorder="1"/>
                <xf numFmtId="0" fontId="1" fillId="2" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1"/>
              </cellXfs>
              <cellStyles count="1">
                <cellStyle name="Normal" xfId="0" builtinId="0"/>
              </cellStyles>
            </styleSheet>
            """;
    }
}
