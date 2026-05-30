using System.Text;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;

namespace ITInventorySystem.Tablet.Services;

public class MobileLabelPrintService : ILabelPrintService
{
    private static readonly Dictionary<char, string> Code39Patterns = new()
    {
        ['0'] = "nnnwwnwnn",
        ['1'] = "wnnwnnnnw",
        ['2'] = "nnwwnnnnw",
        ['3'] = "wnwwnnnnn",
        ['4'] = "nnnwwnnnw",
        ['5'] = "wnnwwnnnn",
        ['6'] = "nnwwwnnnn",
        ['7'] = "nnnwnnwnw",
        ['8'] = "wnnwnnwnn",
        ['9'] = "nnwwnnwnn",
        ['A'] = "wnnnnwnnw",
        ['B'] = "nnwnnwnnw",
        ['C'] = "wnwnnwnnn",
        ['D'] = "nnnnwwnnw",
        ['E'] = "wnnnwwnnn",
        ['F'] = "nnwnwwnnn",
        ['G'] = "nnnnnwwnw",
        ['H'] = "wnnnnwwnn",
        ['I'] = "nnwnnwwnn",
        ['J'] = "nnnnwwwnn",
        ['K'] = "wnnnnnnww",
        ['L'] = "nnwnnnnww",
        ['M'] = "wnwnnnnwn",
        ['N'] = "nnnnwnnww",
        ['O'] = "wnnnwnnwn",
        ['P'] = "nnwnwnnwn",
        ['Q'] = "nnnnnnwww",
        ['R'] = "wnnnnnwwn",
        ['S'] = "nnwnnnwwn",
        ['T'] = "nnnnwnwwn",
        ['U'] = "wwnnnnnnw",
        ['V'] = "nwwnnnnnw",
        ['W'] = "wwwnnnnnn",
        ['X'] = "nwnnwnnnw",
        ['Y'] = "wwnnwnnnn",
        ['Z'] = "nwwnwnnnn",
        ['-'] = "nwnnnnwnw",
        ['.'] = "wwnnnnwnn",
        [' '] = "nwwnnnwnn",
        ['$'] = "nwnwnwnnn",
        ['/'] = "nwnwnnnwn",
        ['+'] = "nwnnnwnwn",
        ['%'] = "nnnwnwnwn",
        ['*'] = "nwnnwnwnn"
    };

    public async Task PrintAssetLabelAsync(Asset asset, CancellationToken cancellationToken = default)
    {
        var safeName = string.IsNullOrWhiteSpace(asset.InternalCode) ? $"asset-{asset.Id}" : asset.InternalCode;
        var outputPath = Path.Combine(FileSystem.CacheDirectory, $"{safeName}.svg");
        var svg = BuildLabelSvg(asset);
        await File.WriteAllTextAsync(outputPath, svg, Encoding.UTF8, cancellationToken).ConfigureAwait(false);

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = $"Etiqueta {asset.InternalCode}",
            File = new ShareFile(outputPath)
        });
    }

    private static string BuildLabelSvg(Asset asset)
    {
        var sanitized = SanitizeForCode39(asset.InternalCode);
        var encoded = $"*{sanitized}*";
        const double narrow = 2;
        const double wide = 5;
        const double barHeight = 72;
        var x = 0d;
        var bars = new StringBuilder();

        foreach (var ch in encoded)
        {
            if (!Code39Patterns.TryGetValue(ch, out var pattern))
            {
                continue;
            }

            for (var i = 0; i < pattern.Length; i++)
            {
                var segmentWidth = pattern[i] == 'w' ? wide : narrow;
                var isBar = i % 2 == 0;
                if (isBar)
                {
                    bars.AppendLine($"<rect x=\"{x}\" y=\"0\" width=\"{segmentWidth}\" height=\"{barHeight}\" fill=\"#111827\" />");
                }

                x += segmentWidth;
            }

            x += narrow;
        }

        var finalWidth = Math.Max(320, x + 40);
        var safeText = System.Net.WebUtility.HtmlEncode(asset.Name);
        var safeCode = System.Net.WebUtility.HtmlEncode(asset.InternalCode);
        var safeSerial = System.Net.WebUtility.HtmlEncode(asset.SerialNumber ?? "-");
        var safeLocation = System.Net.WebUtility.HtmlEncode(asset.Location ?? "-");
        var safeCostCenter = System.Net.WebUtility.HtmlEncode(asset.CostCenter ?? "-");

        return $$"""
        <svg xmlns="http://www.w3.org/2000/svg" width="{{finalWidth}}" height="220" viewBox="0 0 {{finalWidth}} 220">
          <rect x="1" y="1" width="{{finalWidth - 2}}" height="218" fill="#ffffff" stroke="#111827" stroke-width="1" />
          <text x="18" y="26" font-size="16" font-family="Segoe UI, Arial" font-weight="700" fill="#111827">ETIQUETA INVENTARIO TI</text>
          <text x="18" y="50" font-size="14" font-family="Segoe UI, Arial" font-weight="600" fill="#111827">{{safeText}}</text>
          <text x="18" y="68" font-size="13" font-family="Segoe UI, Arial" fill="#111827">{{safeCode}}</text>
          <g transform="translate(18,82)">
            {{bars}}
            <text x="{{x / 2}}" y="94" text-anchor="middle" font-size="14" font-family="Segoe UI, Arial" font-weight="600" fill="#111827">{{System.Net.WebUtility.HtmlEncode(sanitized)}}</text>
          </g>
          <text x="18" y="182" font-size="12" font-family="Segoe UI, Arial" fill="#111827">Serie: {{safeSerial}}</text>
          <text x="18" y="198" font-size="12" font-family="Segoe UI, Arial" fill="#111827">Ubicación: {{safeLocation}}</text>
          <text x="18" y="214" font-size="12" font-family="Segoe UI, Arial" fill="#111827">Centro costo: {{safeCostCenter}}</text>
        </svg>
        """;
    }

    private static string SanitizeForCode39(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "SIN-CODIGO";
        }

        const string validChars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%";
        return new string(value
            .Trim()
            .ToUpperInvariant()
            .Select(ch => validChars.Contains(ch) ? ch : '-')
            .ToArray());
    }
}
