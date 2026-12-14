using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.App.Controls;

/// <summary>Рисует граф и текущее состояние обхода (DFS или BFS).</summary>
public sealed class GraphCanvas : Control
{
    public static readonly StyledProperty<GraphStepState?> StateProperty =
        AvaloniaProperty.Register<GraphCanvas, GraphStepState?>(nameof(State));

    public static readonly StyledProperty<string> PendingNameProperty =
        AvaloniaProperty.Register<GraphCanvas, string>(nameof(PendingName), "в стеке");

    public GraphStepState? State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public string PendingName
    {
        get => GetValue(PendingNameProperty);
        set => SetValue(PendingNameProperty, value);
    }

    static GraphCanvas()
    {
        AffectsRender<GraphCanvas>(StateProperty, PendingNameProperty);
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

        var state = State;
        if (state is null || state.Vertices.Count == 0)
        {
            CanvasKit.DrawCentered(context, "Задайте граф и запустите обход", width / 2, height / 2, CanvasKit.Muted, 13);
            return;
        }

        var legend = new List<(IBrush, IBrush, string)>
        {
            (CanvasKit.FillCurrent, CanvasKit.Warn, "текущая"),
            (CanvasKit.FillDone, CanvasKit.Good, "посещена"),
            (CanvasKit.FillPath, CanvasKit.RingPath, PendingName),
            (CanvasKit.FillNormal, CanvasKit.RingNormal, "не тронута"),
        };
        var legendHeight = CanvasKit.DrawLegend(context, legend, 14, height - 6, width - 28);

        var vertices = state.Vertices;
        var count = vertices.Count;
        var areaHeight = height - legendHeight - 30;
        var center = new Point(width / 2, 14 + (areaHeight / 2));
        var radius = Math.Max(40, (Math.Min(width, areaHeight) / 2) - 40);
        var nodeRadius = count <= 8 ? 22 : count <= 16 ? 19 : count <= 30 ? 14 : 10;
        var positions = new Dictionary<int, Point>();
        for (var index = 0; index < count; index++)
        {
            var angle = (-Math.PI / 2) + (2 * Math.PI * index / count);
            positions[vertices[index]] = new Point(
                center.X + (radius * Math.Cos(angle)),
                center.Y + (radius * Math.Sin(angle)));
        }

        var edgePen = new Pen(CanvasKit.Edge, 1.6);
        var activePen = new Pen(CanvasKit.Warn, 3.2);
        var active = new HashSet<(int, int)>(state.ActiveEdges);

        foreach (var (from, to) in state.Edges)
        {
            if (!positions.TryGetValue(from, out var fromPoint) || !positions.TryGetValue(to, out var toPoint))
            {
                continue;
            }

            var isActive = active.Contains((from, to)) || (!state.Directed && active.Contains((to, from)));
            if (from == to)
            {
                context.DrawEllipse(null, isActive ? activePen : edgePen, new Point(fromPoint.X + 24, fromPoint.Y - 10), 15, 13);
                continue;
            }

            DrawEdge(context, isActive ? activePen : edgePen, isActive ? CanvasKit.Warn : CanvasKit.Accent, fromPoint, toPoint, nodeRadius, state.Directed);
        }

        var order = new Dictionary<int, int>();
        for (var i = 0; i < state.Visited.Count; i++)
        {
            order[state.Visited[i]] = i + 1;
        }

        var pending = new HashSet<int>(state.Pending);
        var fontSize = count <= 16 ? 13 : count <= 30 ? 11 : 9;

        foreach (var vertex in vertices)
        {
            var point = positions[vertex];
            var visited = order.TryGetValue(vertex, out var visitNumber);
            CanvasKit.Look look;
            if (state.Current == vertex)
            {
                look = new CanvasKit.Look(CanvasKit.FillCurrent, CanvasKit.Warn, 3, CanvasKit.Text);
            }
            else if (visited)
            {
                look = new CanvasKit.Look(CanvasKit.FillDone, CanvasKit.Good, 2, CanvasKit.Text);
            }
            else if (pending.Contains(vertex))
            {
                look = new CanvasKit.Look(CanvasKit.FillPath, CanvasKit.RingPath, 2.4, CanvasKit.Text);
            }
            else
            {
                look = new CanvasKit.Look(CanvasKit.FillNormal, CanvasKit.RingNormal, 1.6, CanvasKit.Text);
            }

            context.DrawEllipse(look.Fill, new Pen(look.Ring, look.Width), point, nodeRadius, nodeRadius);
            CanvasKit.DrawCentered(context, vertex.ToString(CultureInfo.InvariantCulture), point.X, point.Y, look.TextBrush, fontSize, true);

            if (vertex == state.Start)
            {
                CanvasKit.DrawCentered(context, "старт", point.X, point.Y - nodeRadius - 9, CanvasKit.Warn, 10, true);
            }

            if (visited && count <= 30)
            {
                CanvasKit.DrawCentered(
                    context,
                    "№" + visitNumber.ToString(CultureInfo.InvariantCulture),
                    point.X,
                    point.Y + nodeRadius + 10,
                    CanvasKit.Good,
                    10,
                    true);
            }

            if (state.Levels is not null && state.Levels.TryGetValue(vertex, out var level) && count <= 30)
            {
                CanvasKit.DrawCentered(
                    context,
                    "d=" + level.ToString(CultureInfo.InvariantCulture),
                    point.X + nodeRadius + 14,
                    point.Y,
                    CanvasKit.Accent,
                    10);
            }
        }
    }

    private static void DrawEdge(
        DrawingContext context,
        Pen pen,
        IBrush headBrush,
        Point from,
        Point to,
        double nodeRadius,
        bool directed)
    {
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        var length = Math.Sqrt((dx * dx) + (dy * dy));
        if (length <= (nodeRadius * 2) + 2)
        {
            return;
        }

        var ux = dx / length;
        var uy = dy / length;
        var start = new Point(from.X + (ux * nodeRadius), from.Y + (uy * nodeRadius));
        var end = directed
            ? new Point(to.X - (ux * (nodeRadius + 8)), to.Y - (uy * (nodeRadius + 8)))
            : new Point(to.X - (ux * nodeRadius), to.Y - (uy * nodeRadius));

        context.DrawLine(pen, start, end);
        if (directed)
        {
            CanvasKit.DrawArrowHead(context, headBrush, end, start);
        }
    }
}
