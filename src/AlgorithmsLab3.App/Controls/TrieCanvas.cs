using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AlgorithmsLab3.Domain.Part3;

namespace AlgorithmsLab3.App.Controls;

/// <summary>Префиксное дерево: буквы в узлах, двойное кольцо — конец слова, подсветка пути и поддерева префикса.</summary>
public sealed class TrieCanvas : Control
{
    public static readonly StyledProperty<TrieState?> StateProperty =
        AvaloniaProperty.Register<TrieCanvas, TrieState?>(nameof(State));

    private static readonly IBrush FillSubtree = CanvasKit.Brush("#1B4552");
    private static readonly IBrush RingSubtree = CanvasKit.Brush("#5EE0E0");

    public TrieState? State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    static TrieCanvas()
    {
        AffectsRender<TrieCanvas>(StateProperty);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width < 200 || height < 140)
        {
            return;
        }

        var legend = new List<(IBrush, IBrush, string)>
        {
            (CanvasKit.FillPath, CanvasKit.RingPath, "путь префикса"),
            (CanvasKit.FillCurrent, CanvasKit.Warn, "конец префикса / текущий"),
            (FillSubtree, RingSubtree, "поддерево — все подсказки"),
            (CanvasKit.FillNew, CanvasKit.RingNew, "новый"),
            (CanvasKit.FillRemoved, CanvasKit.Bad, "удаляется / нет такого пути"),
            (CanvasKit.FillNormal, CanvasKit.Good, "◎ двойное кольцо — здесь слово кончается"),
        };
        var legendHeight = CanvasKit.DrawLegend(context, legend, 14, height - 6, width - 28);

        var state = State;
        if (state is null)
        {
            return;
        }

        var layout = new Dictionary<int, (double Slot, int Depth, TrieViz Node)>();
        var nextSlot = 0;
        var maxDepth = 0;
        Place(state.Root, 0, layout, ref nextSlot, ref maxDepth);
        var slots = Math.Max(1, nextSlot);

        const double margin = 22;
        var slotWidth = Math.Clamp((width - (margin * 2)) / Math.Max(1, slots - 0.0), 15, 52);
        var radius = Math.Clamp(slotWidth * 0.42, 8, 15);
        var area = height - legendHeight - 24;
        var levelGap = Math.Clamp((area - 50) / Math.Max(1, maxDepth), 30, 64);
        var totalWidth = slotWidth * (slots - 1);
        var startX = (width - totalWidth) / 2;
        const double top = 30;

        Point PositionOf(int id)
        {
            var item = layout[id];
            return new Point(startX + (item.Slot * slotWidth), top + (item.Depth * levelGap));
        }

        var dimOthers = state.Roles.Count > 0;
        var edgePen = new Pen(CanvasKit.Edge, 1.4);
        var activePen = new Pen(CanvasKit.RingPath, 2.4);
        foreach (var (id, item) in layout)
        {
            var from = PositionOf(id);
            foreach (var child in item.Node.Children)
            {
                var role = state.Roles.TryGetValue(child.Id, out var found) ? found : TrieRole.Normal;
                var highlighted = role is TrieRole.Path or TrieRole.Prefix or TrieRole.Subtree or TrieRole.Current
                    or TrieRole.Found or TrieRole.New;
                context.DrawLine(highlighted ? activePen : edgePen, from, PositionOf(child.Id));
            }
        }

        foreach (var (id, item) in layout)
        {
            var point = PositionOf(id);
            var role = state.Roles.TryGetValue(id, out var found) ? found : TrieRole.Normal;
            CanvasKit.Look look;
            switch (role)
            {
                case TrieRole.Path:
                    look = new CanvasKit.Look(CanvasKit.FillPath, CanvasKit.RingPath, 2.4, CanvasKit.Text);
                    break;
                case TrieRole.Prefix:
                case TrieRole.Current:
                    look = new CanvasKit.Look(CanvasKit.FillCurrent, CanvasKit.Warn, 3, CanvasKit.Text);
                    break;
                case TrieRole.Subtree:
                    look = new CanvasKit.Look(FillSubtree, RingSubtree, 2, CanvasKit.Text);
                    break;
                case TrieRole.Found:
                    look = new CanvasKit.Look(CanvasKit.FillFound, CanvasKit.Good, 3, CanvasKit.Text);
                    break;
                case TrieRole.New:
                    look = new CanvasKit.Look(CanvasKit.FillNew, CanvasKit.RingNew, 3, CanvasKit.Text);
                    break;
                case TrieRole.Removed:
                    look = new CanvasKit.Look(CanvasKit.FillRemoved, CanvasKit.Bad, 3, CanvasKit.Text);
                    break;
                default:
                    look = dimOthers
                        ? new CanvasKit.Look(CanvasKit.FillMuted, CanvasKit.RingMuted, 1.4, CanvasKit.Muted)
                        : new CanvasKit.Look(CanvasKit.FillNormal, CanvasKit.RingNormal, 1.6, CanvasKit.Text);
                    break;
            }

            if (item.Node.IsEnd)
            {
                context.DrawEllipse(null, new Pen(CanvasKit.Good, 2), point, radius + 4, radius + 4);
            }

            context.DrawEllipse(look.Fill, new Pen(look.Ring, look.Width), point, radius, radius);
            CanvasKit.DrawCentered(
                context,
                item.Node.Label,
                point.X,
                point.Y,
                look.TextBrush,
                radius >= 12 ? 13 : 10,
                true);
        }

        CanvasKit.DrawLeft(
            context,
            $"слов: {state.WordCount} · узлов: {state.NodeCount}",
            14,
            10,
            CanvasKit.Muted,
            11);
    }

    private static void Place(
        TrieViz node,
        int depth,
        Dictionary<int, (double Slot, int Depth, TrieViz Node)> layout,
        ref int nextSlot,
        ref int maxDepth)
    {
        maxDepth = Math.Max(maxDepth, depth);
        double slot;
        if (node.Children.Count == 0)
        {
            slot = nextSlot++;
        }
        else
        {
            foreach (var child in node.Children)
            {
                Place(child, depth + 1, layout, ref nextSlot, ref maxDepth);
            }

            slot = (layout[node.Children[0].Id].Slot + layout[node.Children[^1].Id].Slot) / 2;
        }

        layout[node.Id] = (slot, depth, node);
    }
}
