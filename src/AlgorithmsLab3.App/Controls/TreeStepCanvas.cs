using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.App.Controls;

/// <summary>Рисует двоичное дерево (BST или дерево из постфиксной записи) с подсветкой узлов по ролям.</summary>
public sealed class TreeStepCanvas : Control
{
    public static readonly StyledProperty<TreeStepState?> StateProperty =
        AvaloniaProperty.Register<TreeStepCanvas, TreeStepState?>(nameof(State));

    public static readonly StyledProperty<string> EmptyTextProperty =
        AvaloniaProperty.Register<TreeStepCanvas, string>(nameof(EmptyText), "Дерево пусто");

    public TreeStepState? State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public string EmptyText
    {
        get => GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    static TreeStepCanvas()
    {
        AffectsRender<TreeStepCanvas>(StateProperty, EmptyTextProperty);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width < 120 || height < 100)
        {
            return;
        }

        var legend = new List<(IBrush, IBrush, string)>
        {
            (CanvasKit.FillCurrent, CanvasKit.Warn, "текущий"),
            (CanvasKit.FillPath, CanvasKit.RingPath, "пройденный путь / в ожидании"),
            (CanvasKit.FillFound, CanvasKit.Good, "найден"),
            (CanvasKit.FillNew, CanvasKit.RingNew, "новый"),
            (CanvasKit.FillRemoved, CanvasKit.Bad, "удаляется"),
            (CanvasKit.FillDone, CanvasKit.Good, "обработан"),
        };
        var legendHeight = CanvasKit.DrawLegend(context, legend, 14, height - 6, width - 28);

        var state = State;
        if (state?.Root is null)
        {
            CanvasKit.DrawCentered(context, EmptyText, width / 2, (height - legendHeight) / 2, CanvasKit.Muted, 14);
            return;
        }

        var layout = new List<NodeLayout>();
        var nextLeaf = 0;
        Layout(state.Root, 0, ref nextLeaf, layout);

        var count = layout.Count;
        var maxDepth = layout.Max(item => item.Depth) + 1;
        const double margin = 26;
        var usableWidth = Math.Max(10, width - (margin * 2));
        var span = Math.Max(1, count - 1);
        var naturalMax = layout.Max(item => Math.Max(38, CanvasKit.Width(item.Node.Label, 13, true) + 18));
        var step = Math.Min(naturalMax + 14, usableWidth / span);
        var startX = (width - (step * (count - 1))) / 2;

        var areaHeight = height - legendHeight - 24;
        var rowGap = maxDepth <= 1 ? 0 : Math.Min(84, (areaHeight - 50) / (maxDepth - 1));
        rowGap = Math.Max(40, rowGap);
        const double top = 34;
        const double boxHeight = 32;

        var positions = new Dictionary<int, Point>();
        foreach (var item in layout)
        {
            positions[item.Node.Id] = new Point(startX + (step * item.Index), top + (rowGap * item.Depth));
        }

        var edgePen = new Pen(CanvasKit.Edge, 1.6);
        foreach (var item in layout)
        {
            var from = positions[item.Node.Id];
            if (item.Node.Left is not null)
            {
                context.DrawLine(edgePen, from, positions[item.Node.Left.Id]);
            }

            if (item.Node.Right is not null)
            {
                context.DrawLine(edgePen, from, positions[item.Node.Right.Id]);
            }
        }

        foreach (var item in layout)
        {
            var point = positions[item.Node.Id];
            var role = state.Roles.TryGetValue(item.Node.Id, out var found) ? found : NodeRole.Normal;
            var look = CanvasKit.ForNode(role);
            var natural = Math.Max(38, CanvasKit.Width(item.Node.Label, 13, true) + 18);
            var boxWidth = Math.Min(natural, Math.Max(18, step - 4));
            var fontSize = natural > boxWidth ? Math.Max(7.5, 13 * boxWidth / natural) : 13;
            var rect = new Rect(point.X - (boxWidth / 2), point.Y - (boxHeight / 2), boxWidth, boxHeight);
            context.DrawRectangle(look.Fill, new Pen(look.Ring, look.Width), rect, 10, 10);
            CanvasKit.DrawCentered(context, item.Node.Label, point.X, point.Y, look.TextBrush, fontSize, true);
        }
    }

    private static void Layout(VizNode node, int depth, ref int nextLeaf, List<NodeLayout> result)
    {
        if (node.Left is not null)
        {
            Layout(node.Left, depth + 1, ref nextLeaf, result);
        }

        result.Add(new NodeLayout(node, nextLeaf, depth));
        nextLeaf++;

        if (node.Right is not null)
        {
            Layout(node.Right, depth + 1, ref nextLeaf, result);
        }
    }

    private readonly record struct NodeLayout(VizNode Node, int Index, int Depth);
}
