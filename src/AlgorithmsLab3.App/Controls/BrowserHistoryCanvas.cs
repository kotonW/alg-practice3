using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AlgorithmsLab3.Domain.Part3;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.App.Controls;

/// <summary>История браузера: слева стек «Назад», в центре текущая страница, справа стек «Вперёд».</summary>
public sealed class BrowserHistoryCanvas : Control
{
    public static readonly StyledProperty<BrowserState?> StateProperty =
        AvaloniaProperty.Register<BrowserHistoryCanvas, BrowserState?>(nameof(State));

    public BrowserState? State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    static BrowserHistoryCanvas()
    {
        AffectsRender<BrowserHistoryCanvas>(StateProperty);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width < 360 || height < 220)
        {
            return;
        }

        var legend = new List<(IBrush, IBrush, string)>
        {
            (CanvasKit.FillNew, CanvasKit.RingNew, "только что положили / открыли"),
            (CanvasKit.FillRemoved, CanvasKit.Bad, "очищается"),
            (CanvasKit.FillNormal, CanvasKit.Accent, "в стеке"),
        };
        var legendHeight = CanvasKit.DrawLegend(context, legend, 14, height - 6, width - 28);

        var state = State;
        if (state is null)
        {
            return;
        }

        const double margin = 18;
        const double gap = 46;
        var panelHeight = height - legendHeight - 24;
        var panelWidth = Math.Clamp((width - (margin * 2) - (gap * 2)) / 3.1, 130, 240);
        var centerWidth = width - (margin * 2) - (gap * 2) - (panelWidth * 2);
        centerWidth = Math.Max(centerWidth, panelWidth);
        var totalWidth = (panelWidth * 2) + centerWidth + (gap * 2);
        var startX = Math.Max(margin, (width - totalWidth) / 2);
        var top = 10.0;

        var leftRect = new Rect(startX, top, panelWidth, panelHeight);
        var centerRect = new Rect(leftRect.Right + gap, top, centerWidth, panelHeight);
        var rightRect = new Rect(centerRect.Right + gap, top, panelWidth, panelHeight);

        DrawStack(context, leftRect, "Стек «Назад»", state.Back, state.BackTopRole, false);
        DrawStack(context, rightRect, "Стек «Вперёд»", state.Forward, state.ForwardTopRole, state.ForwardRemoved);
        DrawBrowser(context, centerRect, state);

        var arrowPen = new Pen(CanvasKit.Edge, 2);
        var midY = top + (panelHeight / 2);
        CanvasKit.DrawArrow(context, arrowPen, CanvasKit.Accent, new Point(centerRect.X - 4, midY - 10), new Point(leftRect.Right + 4, midY - 10));
        CanvasKit.DrawArrow(context, arrowPen, CanvasKit.Accent, new Point(leftRect.Right + 4, midY + 14), new Point(centerRect.X - 4, midY + 14));
        CanvasKit.DrawArrow(context, arrowPen, CanvasKit.Accent, new Point(centerRect.Right + 4, midY - 10), new Point(rightRect.X - 4, midY - 10));
        CanvasKit.DrawArrow(context, arrowPen, CanvasKit.Accent, new Point(rightRect.X - 4, midY + 14), new Point(centerRect.Right + 4, midY + 14));
    }

    private static void DrawStack(
        DrawingContext context,
        Rect rect,
        string title,
        IReadOnlyList<string> items,
        CellRole topRole,
        bool allRemoved)
    {
        context.DrawRectangle(CanvasKit.FillMuted, new Pen(CanvasKit.RingMuted, 1.4), rect, 14, 14);
        CanvasKit.DrawCentered(context, title, rect.X + (rect.Width / 2), rect.Y + 20, CanvasKit.Text, 13, true);
        CanvasKit.DrawCentered(context, $"страниц: {items.Count}", rect.X + (rect.Width / 2), rect.Y + 38, CanvasKit.Muted, 10.5);

        const double itemHeight = 34;
        const double itemGap = 6;
        var innerTop = rect.Y + 54;
        var innerBottom = rect.Bottom - 14;
        var capacity = Math.Max(1, (int)((innerBottom - innerTop + itemGap) / (itemHeight + itemGap)));
        var shown = Math.Min(capacity, items.Count);

        if (items.Count == 0)
        {
            CanvasKit.DrawCentered(context, "стек пуст", rect.X + (rect.Width / 2), innerBottom - 20, CanvasKit.Muted, 12);
            return;
        }

        var hidden = items.Count - shown;
        for (var i = 0; i < shown; i++)
        {
            // i = 0 — самый нижний из показанных; последний показанный — вершина.
            var itemIndex = hidden + i;
            var isTop = itemIndex == items.Count - 1;
            var role = allRemoved ? CellRole.Removed : isTop ? topRole : CellRole.Normal;
            var look = CanvasKit.ForCell(role);
            var y = innerBottom - itemHeight - (i * (itemHeight + itemGap));
            var box = new Rect(rect.X + 12, y, rect.Width - 24, itemHeight);
            context.DrawRectangle(look.Fill, new Pen(look.Ring, look.Width), box, 8, 8);
            CanvasKit.DrawCentered(
                context,
                CanvasKit.Fit(items[itemIndex], 12, box.Width - 16, true),
                box.X + (box.Width / 2),
                box.Y + (box.Height / 2),
                look.TextBrush,
                12,
                true);
            if (isTop)
            {
                CanvasKit.DrawLeft(context, "вершина", box.X + 2, y - 8, CanvasKit.Accent, 10, true);
            }
        }

        if (hidden > 0)
        {
            CanvasKit.DrawCentered(context, $"…ещё {hidden} внизу", rect.X + (rect.Width / 2), innerTop - 4, CanvasKit.Muted, 10.5);
        }
    }

    private static void DrawBrowser(DrawingContext context, Rect rect, BrowserState state)
    {
        var look = CanvasKit.ForCell(state.CurrentRole);
        context.DrawRectangle(CanvasKit.FillNormal, new Pen(look.Ring, state.CurrentRole == CellRole.Normal ? 1.6 : 2.6), rect, 14, 14);

        // Строка адреса.
        var bar = new Rect(rect.X + 14, rect.Y + 14, rect.Width - 28, 32);
        context.DrawRectangle(CanvasKit.FillMuted, new Pen(CanvasKit.RingMuted, 1.2), bar, 16, 16);
        CanvasKit.DrawLeft(context, "◀", bar.X + 12, bar.Center.Y, CanvasKit.Muted, 11);
        CanvasKit.DrawLeft(context, "▶", bar.X + 32, bar.Center.Y, CanvasKit.Muted, 11);
        var address = state.Current ?? "…";
        CanvasKit.DrawLeft(context, CanvasKit.Fit(address, 12.5, bar.Width - 70, true), bar.X + 56, bar.Center.Y, CanvasKit.Text, 12.5, true);

        CanvasKit.DrawCentered(context, "ТЕКУЩАЯ СТРАНИЦА", rect.X + (rect.Width / 2), rect.Y + 66, CanvasKit.Muted, 10.5, true);

        if (state.Current is null)
        {
            CanvasKit.DrawCentered(
                context,
                "переход…",
                rect.X + (rect.Width / 2),
                rect.Y + (rect.Height / 2) + 10,
                CanvasKit.Warn,
                18,
                true);
        }
        else
        {
            CanvasKit.DrawCentered(
                context,
                CanvasKit.Fit(state.Current, 20, rect.Width - 40, true),
                rect.X + (rect.Width / 2),
                rect.Y + (rect.Height / 2) - 6,
                look.TextBrush,
                20,
                true);

            // «Заглушки» строк страницы.
            var lines = Math.Max(0, (int)((rect.Bottom - 30 - (rect.Y + (rect.Height / 2) + 22)) / 16));
            for (var i = 0; i < Math.Min(lines, 5); i++)
            {
                var w = (rect.Width - 60) * (i % 2 == 0 ? 0.9 : 0.65);
                context.DrawRectangle(
                    CanvasKit.FillMuted,
                    null,
                    new Rect(rect.X + 30, rect.Y + (rect.Height / 2) + 22 + (i * 16), w, 7),
                    3,
                    3);
            }
        }

        if (!string.IsNullOrEmpty(state.Caption))
        {
            CanvasKit.DrawCentered(context, state.Caption, rect.X + (rect.Width / 2), rect.Bottom - 18, CanvasKit.Warn, 12, true);
        }
    }
}
