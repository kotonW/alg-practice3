using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.App.Controls;

/// <summary>Рисует одну или несколько «полос» ячеек: стек, очередь, вывод алгоритма.</summary>
public sealed class LinearStripsCanvas : Control
{
    public static readonly StyledProperty<IReadOnlyList<LinearView>?> StripsProperty =
        AvaloniaProperty.Register<LinearStripsCanvas, IReadOnlyList<LinearView>?>(nameof(Strips));

    private const double BaseStripHeight = 84;

    public IReadOnlyList<LinearView>? Strips
    {
        get => GetValue(StripsProperty);
        set => SetValue(StripsProperty, value);
    }

    static LinearStripsCanvas()
    {
        AffectsRender<LinearStripsCanvas>(StripsProperty);
        AffectsMeasure<LinearStripsCanvas>(StripsProperty);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var count = Strips?.Count ?? 0;
        var width = double.IsInfinity(availableSize.Width) ? 200 : availableSize.Width;
        return new Size(width, count * BaseStripHeight);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var strips = Strips;
        if (strips is null || strips.Count == 0 || Bounds.Width < 80)
        {
            return;
        }

        var stripHeight = Math.Max(BaseStripHeight, Math.Min(190, Bounds.Height / strips.Count));
        var scale = Math.Clamp(stripHeight / BaseStripHeight, 1, 2.1);
        var verticalOffset = Math.Max(0, (Bounds.Height - (stripHeight * strips.Count)) / 2);

        for (var index = 0; index < strips.Count; index++)
        {
            DrawStrip(context, strips[index], verticalOffset + (index * stripHeight), stripHeight, scale);
        }
    }

    private void DrawStrip(DrawingContext context, LinearView view, double top, double stripHeight, double scale)
    {
        const double margin = 14;
        var width = Bounds.Width - (margin * 2);
        CanvasKit.DrawLeft(context, view.Title, margin, top + 10, CanvasKit.Muted, 11.5, true);

        var cellHeight = 38 * scale;
        var cellTop = top + 24;
        var fontSize = 13 * Math.Min(scale, 1.5);
        var cells = view.Cells;

        if (cells.Count == 0)
        {
            var rect = new Rect(margin, cellTop, Math.Min(width, 180 * scale), cellHeight);
            context.DrawRectangle(null, new Pen(CanvasKit.RingMuted, 1.2), rect, 8, 8);
            CanvasKit.DrawCentered(context, view.EmptyText, rect.X + (rect.Width / 2), rect.Y + (rect.Height / 2), CanvasKit.Muted, 12);
            return;
        }

        const double gap = 6;
        var natural = cells.Select(cell => Math.Max(44 * scale, CanvasKit.Width(cell.Text, fontSize, true) + 22)).ToList();
        var from = 0;
        var to = cells.Count;
        var hiddenLeft = false;
        var hiddenRight = false;

        double Total(int a, int b)
        {
            var sum = 0.0;
            for (var i = a; i < b; i++)
            {
                sum += natural[i] + gap;
            }

            return sum - gap;
        }

        var cellWidths = natural.ToList();
        if (Total(0, cells.Count) > width)
        {
            // Сначала сжимаем ячейки равномерно.
            var uniform = (width - (gap * (cells.Count - 1))) / cells.Count;
            if (uniform >= 30)
            {
                fontSize = Math.Max(9, fontSize * Math.Min(1, uniform / 54));
                for (var i = 0; i < cellWidths.Count; i++)
                {
                    cellWidths[i] = Math.Min(natural[i], uniform);
                }
            }
            else
            {
                // Не помещается даже сжатым: показываем часть. Для стека — вершину, для остальных — начало.
                var keepRight = view.Kind == LinearKind.Stack;
                const double reserve = 36;
                if (keepRight)
                {
                    from = cells.Count;
                    while (from > 0 && Total(from - 1, cells.Count) + reserve <= width)
                    {
                        from--;
                    }

                    hiddenLeft = from > 0;
                }
                else
                {
                    to = 0;
                    while (to < cells.Count && Total(0, to + 1) + reserve <= width)
                    {
                        to++;
                    }

                    hiddenRight = to < cells.Count;
                }
            }
        }

        var x = margin;
        if (hiddenLeft)
        {
            CanvasKit.DrawLeft(context, $"…+{from}", x, cellTop + (cellHeight / 2), CanvasKit.Muted, 12);
            x += 40;
        }

        double firstX = x;
        double lastRight = x;
        for (var i = from; i < to; i++)
        {
            var cell = cells[i];
            var look = CanvasKit.ForCell(cell.Role);
            var cellWidth = cellWidths[i];
            var rect = new Rect(x, cellTop, cellWidth, cellHeight);
            context.DrawRectangle(look.Fill, new Pen(look.Ring, look.Width), rect, 8, 8);
            var label = CanvasKit.Fit(cell.Text, fontSize, cellWidth - 10, true);
            CanvasKit.DrawCentered(context, label, x + (cellWidth / 2), cellTop + (cellHeight / 2), look.TextBrush, fontSize, true);
            lastRight = x + cellWidth;
            x += cellWidth + gap;
        }

        if (hiddenRight)
        {
            CanvasKit.DrawLeft(context, $"…ещё {cells.Count - to}", x, cellTop + (cellHeight / 2), CanvasKit.Muted, 12);
        }

        var hintY = cellTop + cellHeight + 11;
        switch (view.Kind)
        {
            case LinearKind.Stack:
                CanvasKit.DrawLeft(context, "основание", firstX, hintY, CanvasKit.Muted, 10.5);
                var topLabel = "вершина ↑";
                CanvasKit.DrawLeft(context, topLabel, lastRight - CanvasKit.Width(topLabel, 10.5), hintY, CanvasKit.Accent, 10.5, true);
                break;
            case LinearKind.Queue:
                CanvasKit.DrawLeft(context, "← выход (начало)", firstX, hintY, CanvasKit.Accent, 10.5, true);
                var back = "вход (конец) →";
                CanvasKit.DrawLeft(context, back, Math.Max(firstX + 130, lastRight - CanvasKit.Width(back, 10.5)), hintY, CanvasKit.Muted, 10.5);
                break;
        }
    }
}
