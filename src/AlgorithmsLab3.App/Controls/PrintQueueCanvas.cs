using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AlgorithmsLab3.Domain.Part3;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.App.Controls;

/// <summary>Очередь печати: карточки заданий (цвет — приоритет), ссылки Next и указатели head / tail / cur / prev.</summary>
public sealed class PrintQueueCanvas : Control
{
    public static readonly StyledProperty<PrintQueueState?> StateProperty =
        AvaloniaProperty.Register<PrintQueueCanvas, PrintQueueState?>(nameof(State));

    private static readonly IBrush Urgent = CanvasKit.Brush("#E8743B");
    private static readonly IBrush Normal = CanvasKit.Brush("#4C8DFF");
    private static readonly IBrush Low = CanvasKit.Brush("#6C7A93");

    public PrintQueueState? State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    static PrintQueueCanvas()
    {
        AffectsRender<PrintQueueCanvas>(StateProperty);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width < 200 || height < 160)
        {
            return;
        }

        var legend = new List<(IBrush, IBrush, string)>
        {
            (Urgent, Urgent, "срочно (3)"),
            (Normal, Normal, "обычный (2)"),
            (Low, Low, "низкий (1)"),
            (CanvasKit.FillNew, CanvasKit.RingNew, "новое"),
            (CanvasKit.FillCurrent, CanvasKit.Warn, "печатается / сравнивается"),
            (CanvasKit.FillRemoved, CanvasKit.Bad, "отменяется"),
        };
        var legendHeight = CanvasKit.DrawLegend(context, legend, 14, height - 6, width - 28);

        var state = State;
        if (state is null)
        {
            return;
        }

        var cells = state.Cells;
        var count = cells.Count;
        var area = height - legendHeight - 10;
        if (count == 0)
        {
            CanvasKit.DrawCentered(context, "Очередь пуста — head = tail = null", width / 2, area / 2, CanvasKit.Muted, 14);
            return;
        }

        const double margin = 30;
        const double gap = 30;
        var cardWidth = Math.Clamp((width - (margin * 2) - (gap * (count - 1))) / count, 58, 130);
        const double cardHeight = 86;
        var total = (cardWidth * count) + (gap * (count - 1));
        var startX = Math.Max(14, (width - total) / 2);
        var cardTop = Math.Max(50, (area - cardHeight) / 2);
        var midY = cardTop + (cardHeight / 2);

        double Left(int index) => startX + (index * (cardWidth + gap));

        var arrowPen = new Pen(CanvasKit.Accent, 2);
        var mutedPen = new Pen(CanvasKit.RingMuted, 1.6);

        for (var i = 0; i < count; i++)
        {
            var cell = cells[i];
            var removed = cell.Role == CellRole.Removed;
            var pen = removed ? mutedPen : arrowPen;
            var head = removed ? CanvasKit.RingMuted : CanvasKit.Accent;
            if (cell.Next < 0)
            {
                if (i == count - 1)
                {
                    var end = new Point(Left(i) + cardWidth + 24, midY);
                    CanvasKit.DrawArrow(context, pen, head, new Point(Left(i) + cardWidth, midY), end);
                    CanvasKit.DrawCentered(context, "∅", end.X + 9, midY, CanvasKit.Muted, 13);
                }
                else
                {
                    CanvasKit.DrawCentered(context, "∅", Left(i) + cardWidth + (gap / 2), midY, CanvasKit.Muted, 13);
                }
            }
            else if (cell.Next == i + 1)
            {
                CanvasKit.DrawArrow(context, pen, head, new Point(Left(i) + cardWidth, midY), new Point(Left(i + 1) - 1, midY));
            }
            else if (cell.Next != i)
            {
                var from = new Point(Left(i) + (cardWidth / 2), cardTop + cardHeight);
                var to = new Point(Left(cell.Next) + (cardWidth / 2), cardTop + cardHeight + 1);
                var depth = Math.Min(60, 18 + (Math.Abs(cell.Next - i) * 10));
                CanvasKit.DrawArc(context, pen, head, from, to, new Point((from.X + to.X) / 2, cardTop + cardHeight + (depth * 2)));
            }
        }

        for (var i = 0; i < count; i++)
        {
            var cell = cells[i];
            var look = CanvasKit.ForCell(cell.Role);
            var rect = new Rect(Left(i), cardTop, cardWidth, cardHeight);
            var priorityBrush = cell.Priority >= 3 ? Urgent : cell.Priority == 2 ? Normal : Low;

            context.DrawRectangle(look.Fill, new Pen(look.Ring, cell.Role == CellRole.Normal ? 1.6 : look.Width), rect, 10, 10);
            var band = new Rect(rect.X + 1.5, rect.Y + 1.5, rect.Width - 3, 24);
            context.DrawRectangle(priorityBrush, null, band, 8, 8);
            CanvasKit.DrawLeft(context, "#" + cell.JobId.ToString(CultureInfo.InvariantCulture), band.X + 8, band.Center.Y, CanvasKit.Text, 12, true);
            CanvasKit.DrawLeft(
                context,
                "P" + cell.Priority.ToString(CultureInfo.InvariantCulture),
                band.Right - 26,
                band.Center.Y,
                CanvasKit.Text,
                11,
                true);

            CanvasKit.DrawLeft(context, CanvasKit.Fit(cell.Name, 12, rect.Width - 14, true), rect.X + 8, rect.Y + 44, look.TextBrush, 12, true);
            CanvasKit.DrawLeft(
                context,
                cell.Pages.ToString(CultureInfo.InvariantCulture) + " стр.",
                rect.X + 8,
                rect.Y + 66,
                CanvasKit.Muted,
                11);

            for (var p = 0; p < cell.Pointers.Count; p++)
            {
                var name = cell.Pointers[p];
                var brush = name switch
                {
                    "head" => CanvasKit.Accent,
                    "tail" => CanvasKit.Violet,
                    "cur" => CanvasKit.Warn,
                    _ => CanvasKit.Good,
                };
                var label = name == "head" ? "head · печатается" : name;
                CanvasKit.DrawCentered(context, label, rect.X + (cardWidth / 2), rect.Y - 14 - (p * 14), brush, 10.5, true);
            }
        }
    }
}
