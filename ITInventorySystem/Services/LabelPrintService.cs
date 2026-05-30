using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;

namespace ITInventorySystem.Services;

public class LabelPrintService : ILabelPrintService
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

    public Task PrintAssetLabelAsync(Asset asset, CancellationToken cancellationToken = default)
    {
        return Application.Current.Dispatcher.InvokeAsync(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            var dialog = new PrintDialog();
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            var labelVisual = BuildLabelVisual(asset);
            labelVisual.Measure(new Size(420, 260));
            labelVisual.Arrange(new Rect(0, 0, 420, 260));
            labelVisual.UpdateLayout();

            dialog.PrintVisual(labelVisual, $"Etiqueta {asset.InternalCode}");
        }).Task;
    }

    private static FrameworkElement BuildLabelVisual(Asset asset)
    {
        var sanitizedCode = SanitizeForCode39(asset.InternalCode);
        var barcode = BuildBarcodeCanvas(sanitizedCode);

        var root = new Border
        {
            Width = 420,
            Height = 260,
            Background = Brushes.White,
            BorderBrush = Brushes.Black,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(18)
        };

        var stack = new StackPanel();
        root.Child = stack;

        stack.Children.Add(new TextBlock
        {
            Text = "ETIQUETA DE INVENTARIO TI",
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.Black
        });

        stack.Children.Add(new TextBlock
        {
            Text = asset.Name,
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.Black,
            Margin = new Thickness(0, 8, 0, 2),
            TextTrimming = TextTrimming.CharacterEllipsis
        });

        stack.Children.Add(new TextBlock
        {
            Text = asset.InternalCode,
            FontSize = 14,
            Foreground = Brushes.Black
        });

        stack.Children.Add(new TextBlock
        {
            Text = $"{asset.Brand} {asset.Model}".Trim(),
            FontSize = 12,
            Foreground = Brushes.DimGray,
            Margin = new Thickness(0, 2, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis
        });

        stack.Children.Add(barcode);

        stack.Children.Add(new TextBlock
        {
            Text = $"Serie: {asset.SerialNumber ?? "-"}",
            FontSize = 11,
            Foreground = Brushes.Black,
            Margin = new Thickness(0, 8, 0, 0)
        });

        stack.Children.Add(new TextBlock
        {
            Text = $"Ubicacion: {asset.Location ?? "-"}",
            FontSize = 11,
            Foreground = Brushes.Black
        });

        stack.Children.Add(new TextBlock
        {
            Text = $"Centro costo: {asset.CostCenter ?? "-"}",
            FontSize = 11,
            Foreground = Brushes.Black
        });

        return root;
    }

    private static Canvas BuildBarcodeCanvas(string value)
    {
        var encodedValue = $"*{value}*";
        const double narrow = 2;
        const double wide = 5;
        const double barHeight = 72;

        var canvas = new Canvas
        {
            Height = 110,
            Margin = new Thickness(0, 14, 0, 0)
        };

        double x = 0;

        foreach (var ch in encodedValue)
        {
            if (!Code39Patterns.TryGetValue(ch, out var pattern))
            {
                continue;
            }

            for (var i = 0; i < pattern.Length; i++)
            {
                var width = pattern[i] == 'w' ? wide : narrow;
                var isBar = i % 2 == 0;

                if (isBar)
                {
                    var rect = new Rectangle
                    {
                        Width = width,
                        Height = barHeight,
                        Fill = Brushes.Black
                    };
                    Canvas.SetLeft(rect, x);
                    Canvas.SetTop(rect, 0);
                    canvas.Children.Add(rect);
                }

                x += width;
            }

            x += narrow;
        }

        canvas.Width = x;
        canvas.Children.Add(new TextBlock
        {
            Text = value,
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.Black,
            Width = x,
            TextAlignment = TextAlignment.Center
        });
        Canvas.SetTop(canvas.Children[^1], 78);

        return canvas;
    }

    private static string SanitizeForCode39(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "SIN-CODIGO";
        }

        var validChars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%";
        return new string(value
            .Trim()
            .ToUpperInvariant()
            .Select(ch => validChars.Contains(ch) ? ch : '-')
            .ToArray());
    }
}
