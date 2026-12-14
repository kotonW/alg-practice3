using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AlgorithmsLab3.Domain.Applications;

namespace AlgorithmsLab3.App.Controls;

/// <summary>Рисует односвязный список (возможно с замкнутым хвостом) и указатели алгоритма Флойда.</summary>
public sealed class CycleListCanvas : Control
{
    public static readonly StyledProperty<FloydStepState?> StateProperty =
        AvaloniaProperty.Register<CycleListCanvas, FloydStepState?>(nameof(State));

    public FloydStepState? State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    static CycleListCanvas()
    {
        AffectsRender<CycleListCanvas>(StateProperty);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width < 120 || height < 120)
        {
            return;
        }

        var legend = new List<(IBrush, IBrush, string)>
        {
            (CanvasKit.FillPath, CanvasKit.RingPath, "черепаха"),
            (CanvasKit.FillCurrent, CanvasKit.Warn, "заяц / место встречи"),
            (CanvasKit.FillNew, CanvasKit.RingNew, "указатели A и B (фаза 2)"),
            (CanvasKit.FillDone, CanvasKit.Good, "узлы цикла"),
        };
        var legendHeight = CanvasKit.DrawLegend(context, legend, 14, height - 6, width - 28);

        var state = State;
        if (state is null || state.Values.Count == 0)
        {
            CanvasKit.DrawCentered(context, "Постройте список и запустите алгоритм", width / 2, (height - legendHeight) / 2, CanvasKit.Muted, 13);
            return;
        }

        var values = state.Values;
        var count = values.Count;
        const double margin = 40;
        var usable = Math.Max(1, width - (margin * 2) - 40);
        var step = count <= 1 ? 0 : Math.Min(104, usable / (count - 1));
        var nodeRadius = Math.Clamp((step * 0.38), 10, 21);
        if (count == 1)
        {
            nodeRadius = 21;
        }

        var rowWidth = step * (count - 1);
        var startX = Math.Max(margin, (width - rowWidth - 40) / 2);
        var areaHeight = height - legendHeight - 10;
        var top = Math.Max(110, areaHeight * 0.4);

        var centers = new Point[count];
        for (var i = 0; i < count; i++)
        {
            centers[i] = new Point(startX + (step * i), top);
        }

        var edgePen = new Pen(CanvasKit.Edge, 1.8);
        for (var i = 0; i < count - 1; i++)
        {
            Arrow(context, edgePen, CanvasKit.Accent, centers[i], centers[i + 1], nodeRadius);
        }

        var tail = centers[^1];
        if (state.LoopTarget is { } target && target >= 0 && target < count)
        {
            var targetPoint = centers[target];
            var loopY = Math.Min(areaHeight - 6, top + Math.Max(70, nodeRadius * 3.2));
            var loopPen = new Pen(CanvasKit.Good, 2);
            if (target == count - 1)
            {
                context.DrawEllipse(null, loopPen, new Point(tail.X + 26, tail.Y + nodeRadius + 8), 22, 17);
            }
            else
            {
                var geometry = new StreamGeometry();
                using (var geometryContext = geometry.Open())
                {
                    geometryContext.BeginFigure(new Point(tail.X, tail.Y + nodeRadius), false);
                    geometryContext.LineTo(new Point(tail.X, loopY));
                    geometryContext.LineTo(new Point(targetPoint.X, loopY));
                    geometryContext.LineTo(new Point(targetPoint.X, targetPoint.Y + nodeRadius + 6));
                }

                context.DrawGeometry(null, loopPen, geometry);
                CanvasKit.DrawArrowHead(
                    context,
                    CanvasKit.Good,
                    new Point(targetPoint.X, targetPoint.Y + nodeRadius + 4),
                    new Point(targetPoint.X, targetPoint.Y + nodeRadius + 14));
            }

            CanvasKit.DrawCentered(
                context,
                $"хвост замкнут на #{target.ToString(CultureInfo.InvariantCulture)}",
                (tail.X + targetPoint.X) / 2,
                loopY + 12,
                CanvasKit.Good,
                11);
        }
        else
        {
            var end = new Point(Math.Min(width - 24, tail.X + 46), tail.Y);
            Arrow(context, edgePen, CanvasKit.Muted, tail, end, nodeRadius, 0);
            CanvasKit.DrawCentered(
                context,
                state.HareAtNull ? "null ← заяц здесь" : "null",
                end.X + (state.HareAtNull ? -6 : 14),
                end.Y - 22,
                state.HareAtNull ? CanvasKit.Warn : CanvasKit.Muted,
                11,
                state.HareAtNull);
        }

        var cycleNodes = new HashSet<int>(state.CycleNodes);
        for (var i = 0; i < count; i++)
        {
            var center = centers[i];
            CanvasKit.Look look;
            if (state.Hare == i || state.Meeting == i)
            {
                look = new CanvasKit.Look(CanvasKit.FillCurrent, CanvasKit.Warn, 3, CanvasKit.Text);
            }
            else if (state.Tortoise == i)
            {
                look = new CanvasKit.Look(CanvasKit.FillPath, CanvasKit.RingPath, 3, CanvasKit.Text);
            }
            else if (state.PointerA == i || state.PointerB == i)
            {
                look = new CanvasKit.Look(CanvasKit.FillNew, CanvasKit.RingNew, 3, CanvasKit.Text);
            }
            else if (cycleNodes.Contains(i) || state.CycleStart == i)
            {
                look = new CanvasKit.Look(CanvasKit.FillDone, CanvasKit.Good, 2.4, CanvasKit.Text);
            }
            else
            {
                look = new CanvasKit.Look(CanvasKit.FillNormal, CanvasKit.RingNormal, 1.8, CanvasKit.Text);
            }

            context.DrawEllipse(look.Fill, new Pen(look.Ring, look.Width), center, nodeRadius, nodeRadius);
            CanvasKit.DrawCentered(
                context,
                values[i].ToString(CultureInfo.InvariantCulture),
                center.X,
                center.Y,
                look.TextBrush,
                nodeRadius >= 16 ? 13 : 10,
                true);
            CanvasKit.DrawCentered(context, "#" + i.ToString(CultureInfo.InvariantCulture), center.X, center.Y + nodeRadius + 12, CanvasKit.Muted, 10);
        }


        // Подписи указателей над узлами. Каждая следующая подпись в той же точке — выше.
        var stacks = new Dictionary<int, int>();

        void Label(int? index, string text, IBrush brush)
        {
            if (index is not { } i || i < 0 || i >= count)
            {
                return;
            }

            stacks.TryGetValue(i, out var level);
            stacks[i] = level + 1;
            var y = top - nodeRadius - 14 - (level * 16);
            CanvasKit.DrawCentered(context, text, centers[i].X, y, brush, 11, true);
        }

        Label(0, "голова", CanvasKit.Muted);
        Label(state.Tortoise, "черепаха", CanvasKit.RingPath);
        Label(state.Hare, "заяц", CanvasKit.Warn);
        Label(state.Meeting, "встреча", CanvasKit.Warn);
        Label(state.PointerA, "A", CanvasKit.RingNew);
        Label(state.PointerB, "B", CanvasKit.RingNew);
        Label(state.CycleStart, "вход в цикл", CanvasKit.Good);
    }

    private static void Arrow(DrawingContext context, Pen pen, IBrush head, Point from, Point to, double radius, double toRadius = -1)
    {
        var endRadius = toRadius < 0 ? radius : toRadius;
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        var length = Math.Sqrt((dx * dx) + (dy * dy));
        if (length <= radius + endRadius + 4)
        {
            return;
        }

        var ux = dx / length;
        var uy = dy / length;
        var start = new Point(from.X + (ux * radius), from.Y + (uy * radius));
        var end = new Point(to.X - (ux * (endRadius + 6)), to.Y - (uy * (endRadius + 6)));
        context.DrawLine(pen, start, end);
        CanvasKit.DrawArrowHead(context, head, end, start);
    }
}
