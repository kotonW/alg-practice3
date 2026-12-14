using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AlgorithmsLab3.Domain.Lists;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.App.Controls;

/// <summary>
/// Рисует один или несколько односвязных списков узлами со стрелками-ссылками.
/// Соседние ссылки — прямые стрелки, остальные — дуги под узлами; null — короткая стрелка с «∅».
/// </summary>
public sealed class LinkedListCanvas : Control
{
    public static readonly StyledProperty<ListStepState?> StateProperty =
        AvaloniaProperty.Register<LinkedListCanvas, ListStepState?>(nameof(State));

    public ListStepState? State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    static LinkedListCanvas()
    {
        AffectsRender<LinkedListCanvas>(StateProperty);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width < 140 || height < 100)
        {
            return;
        }

        var legend = new List<(IBrush, IBrush, string)>
        {
            (CanvasKit.FillCurrent, CanvasKit.Warn, "текущий"),
            (CanvasKit.FillNew, CanvasKit.RingNew, "новый"),
            (CanvasKit.FillRemoved, CanvasKit.Bad, "удалённый"),
            (CanvasKit.FillDone, CanvasKit.Good, "важный / обработанный"),
        };
        var legendHeight = CanvasKit.DrawLegend(context, legend, 14, height - 6, width - 28);

        var state = State;
        if (state is null || state.Rows.Count == 0)
        {
            CanvasKit.DrawCentered(context, "Задайте список", width / 2, (height - legendHeight) / 2, CanvasKit.Muted, 13);
            return;
        }

        var rows = state.Rows;
        var available = height - legendHeight - 12;
        var rowHeight = Math.Min(170, available / rows.Count);
        for (var index = 0; index < rows.Count; index++)
        {
            DrawRow(context, rows[index], index * rowHeight, rowHeight, width);
        }
    }

    private static void DrawRow(DrawingContext context, ListRowViz row, double top, double rowHeight, double width)
    {
        const double margin = 18;
        CanvasKit.DrawLeft(context, row.Title, margin, top + 12, CanvasKit.Muted, 11.5, true);

        var cells = row.Cells;
        var count = cells.Count;
        var cellTop = top + (rowHeight * 0.44);
        var cellHeight = Math.Clamp(rowHeight * 0.26, 24, 38);
        var centerY = cellTop + (cellHeight / 2);

        if (count == 0)
        {
            CanvasKit.DrawLeft(context, "head → ∅   (список пуст)", margin, centerY, CanvasKit.Muted, 13);
            return;
        }

        var usable = width - (margin * 2) - 36;
        var step = count == 1 ? 0 : Math.Min(100, (usable - 40) / (count - 1));
        step = Math.Max(step, 22);
        var cellWidth = Math.Clamp(step - 20, 18, 52);
        var fontSize = cellWidth >= 38 ? 13 : cellWidth >= 28 ? 11 : 9;
        var startX = margin + 16;
        var rowSpan = step * (count - 1);
        if (startX + rowSpan + cellWidth + 36 < width)
        {
            startX = Math.Max(startX, (width - rowSpan - cellWidth - 36) / 2);
        }

        double X(int index) => startX + (step * index);

        if (row.HeadIndex < 0)
        {
            CanvasKit.DrawLeft(context, "head → ∅", margin, top + (rowHeight * 0.3), CanvasKit.Warn, 11, true);
        }

        var arrowPen = new Pen(CanvasKit.Edge, 1.8);
        var mutedPen = new Pen(CanvasKit.RingMuted, 1.6);

        for (var i = 0; i < count; i++)
        {
            var cell = cells[i];
            var pen = cell.Role == CellRole.Removed ? mutedPen : arrowPen;
            var head = cell.Role == CellRole.Removed ? CanvasKit.RingMuted : CanvasKit.Accent;
            var fromRight = new Point(X(i) + (cellWidth / 2), centerY);

            if (cell.Next < 0)
            {
                var end = new Point(X(i) + (cellWidth / 2) + 22, centerY);
                CanvasKit.DrawArrow(context, pen, head, fromRight, end);
                CanvasKit.DrawCentered(context, "∅", end.X + 8, centerY, CanvasKit.Muted, 12);
            }
            else if (cell.Next == i + 1)
            {
                var to = new Point(X(i + 1) - (cellWidth / 2) - 1, centerY);
                CanvasKit.DrawArrow(context, pen, head, fromRight, to);
            }
            else if (cell.Next != i)
            {
                var distance = Math.Abs(cell.Next - i);
                var depth = Math.Min(rowHeight * 0.34, 14 + (distance * 6));
                var startPoint = new Point(X(i), cellTop + cellHeight);
                var endPoint = new Point(X(cell.Next), cellTop + cellHeight + 3);
                var control = new Point((startPoint.X + endPoint.X) / 2, cellTop + cellHeight + (depth * 2));
                CanvasKit.DrawArc(context, pen, head, startPoint, endPoint, control);
            }
        }

        for (var i = 0; i < count; i++)
        {
            var cell = cells[i];
            var look = CanvasKit.ForCell(cell.Role);
            var rect = new Rect(X(i) - (cellWidth / 2), cellTop, cellWidth, cellHeight);
            context.DrawRectangle(look.Fill, new Pen(look.Ring, look.Width), rect, 8, 8);
            CanvasKit.DrawCentered(context, cell.Text, X(i), centerY, look.TextBrush, fontSize, true);

            for (var p = 0; p < cell.Pointers.Count; p++)
            {
                var name = cell.Pointers[p];
                var brush = name switch
                {
                    "head" => CanvasKit.Accent,
                    "tail" => CanvasKit.Violet,
                    "cur" or "A" => CanvasKit.Warn,
                    _ => CanvasKit.Good,
                };
                var y = cellTop - 10 - (p * 14);
                CanvasKit.DrawCentered(context, name, X(i), y, brush, 10.5, true);
            }
        }
    }
}
