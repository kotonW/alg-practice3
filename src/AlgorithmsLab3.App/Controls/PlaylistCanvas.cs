using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AlgorithmsLab3.Domain.Part3;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.App.Controls;

/// <summary>
/// Плейлист на двусвязном списке: карточки треков, ссылки Next (сверху, вправо) и Prev (снизу, влево),
/// плеер с текущим треком.
/// </summary>
public sealed class PlaylistCanvas : Control
{
    public static readonly StyledProperty<PlaylistState?> StateProperty =
        AvaloniaProperty.Register<PlaylistCanvas, PlaylistState?>(nameof(State));

    public PlaylistState? State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    static PlaylistCanvas()
    {
        AffectsRender<PlaylistCanvas>(StateProperty);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width < 200 || height < 200)
        {
            return;
        }

        var legend = new List<(IBrush, IBrush, string)>
        {
            (CanvasKit.FillCurrent, CanvasKit.Warn, "играет сейчас"),
            (CanvasKit.FillNew, CanvasKit.RingNew, "новый"),
            (CanvasKit.FillRemoved, CanvasKit.Bad, "удаляется"),
            (CanvasKit.FillNormal, CanvasKit.Accent, "→ ссылка Next"),
            (CanvasKit.FillNormal, CanvasKit.Violet, "← ссылка Prev"),
        };
        var legendHeight = CanvasKit.DrawLegend(context, legend, 14, height - 6, width - 28);

        var state = State;
        if (state is null)
        {
            return;
        }

        DrawPlayer(context, state, width);

        var cells = state.Cells;
        var count = cells.Count;
        var areaTop = 112.0;
        var areaHeight = height - legendHeight - areaTop - 10;
        if (count == 0)
        {
            CanvasKit.DrawCentered(context, "Плейлист пуст — head = tail = null", width / 2, areaTop + (areaHeight / 2), CanvasKit.Muted, 14);
            return;
        }

        const double margin = 40;
        const double gap = 30;
        var cardWidth = Math.Clamp(((width - (margin * 2)) - (gap * (count - 1))) / count, 56, 150);
        var cardHeight = 78.0;
        var total = (cardWidth * count) + (gap * (count - 1));
        var startX = Math.Max(14, (width - total) / 2);
        var cardTop = areaTop + Math.Max(40, (areaHeight - cardHeight) / 2) - 8;
        var midY = cardTop + (cardHeight / 2);

        double Left(int index) => startX + (index * (cardWidth + gap));

        var nextPen = new Pen(CanvasKit.Accent, 2);
        var prevPen = new Pen(CanvasKit.Violet, 2);
        var mutedNext = new Pen(CanvasKit.RingMuted, 1.6);

        for (var i = 0; i < count; i++)
        {
            var cell = cells[i];
            var removed = cell.Role == CellRole.Removed;

            if (cell.Next >= 0 && cell.Next != i)
            {
                var pen = removed ? mutedNext : nextPen;
                var head = removed ? CanvasKit.RingMuted : CanvasKit.Accent;
                if (cell.Next == i + 1)
                {
                    CanvasKit.DrawArrow(
                        context,
                        pen,
                        head,
                        new Point(Left(i) + cardWidth, midY - 11),
                        new Point(Left(i + 1) - 1, midY - 11));
                }
                else
                {
                    var from = new Point(Left(i) + (cardWidth / 2), cardTop);
                    var to = new Point(Left(cell.Next) + (cardWidth / 2), cardTop - 1);
                    var lift = Math.Min(58, 18 + (Math.Abs(cell.Next - i) * 10));
                    CanvasKit.DrawArc(context, pen, head, from, to, new Point((from.X + to.X) / 2, cardTop - (lift * 2)));
                }
            }

            if (cell.Prev >= 0 && cell.Prev != i)
            {
                var pen = removed ? mutedNext : prevPen;
                var head = removed ? CanvasKit.RingMuted : CanvasKit.Violet;
                if (cell.Prev == i - 1)
                {
                    CanvasKit.DrawArrow(
                        context,
                        pen,
                        head,
                        new Point(Left(i) - 1, midY + 11),
                        new Point(Left(i - 1) + cardWidth, midY + 11));
                }
                else
                {
                    var from = new Point(Left(i) + (cardWidth / 2), cardTop + cardHeight);
                    var to = new Point(Left(cell.Prev) + (cardWidth / 2), cardTop + cardHeight + 1);
                    var lift = Math.Min(58, 18 + (Math.Abs(cell.Prev - i) * 10));
                    CanvasKit.DrawArc(context, pen, head, from, to, new Point((from.X + to.X) / 2, cardTop + cardHeight + (lift * 2)));
                }
            }
        }

        // Концы списка: ссылки в null.
        var last = count - 1;
        if (cells[last].Next < 0)
        {
            var end = new Point(Left(last) + cardWidth + 24, midY - 11);
            CanvasKit.DrawArrow(context, nextPen, CanvasKit.Accent, new Point(Left(last) + cardWidth, midY - 11), end);
            CanvasKit.DrawCentered(context, "∅", end.X + 9, end.Y, CanvasKit.Muted, 13);
        }

        if (cells[0].Prev < 0)
        {
            var end = new Point(Left(0) - 24, midY + 11);
            CanvasKit.DrawArrow(context, prevPen, CanvasKit.Violet, new Point(Left(0), midY + 11), end);
            CanvasKit.DrawCentered(context, "∅", end.X - 9, end.Y, CanvasKit.Muted, 13);
        }

        for (var i = 0; i < count; i++)
        {
            var cell = cells[i];
            var look = CanvasKit.ForCell(cell.Role);
            var rect = new Rect(Left(i), cardTop, cardWidth, cardHeight);
            context.DrawRectangle(look.Fill, new Pen(look.Ring, look.Width), rect, 10, 10);

            var inner = cardWidth - 14;
            var titleSize = cardWidth >= 100 ? 12.5 : 10.5;
            CanvasKit.DrawLeft(context, CanvasKit.Fit(cell.Title, titleSize, inner, true), rect.X + 8, rect.Y + 18, look.TextBrush, titleSize, true);
            CanvasKit.DrawLeft(context, CanvasKit.Fit(cell.Artist, 10.5, inner), rect.X + 8, rect.Y + 38, CanvasKit.Muted, 10.5);
            CanvasKit.DrawLeft(context, cell.Duration, rect.X + 8, rect.Y + 58, look.TextBrush, 11);
            if (i == state.CurrentIndex)
            {
                CanvasKit.DrawLeft(context, "▶", rect.Right - 20, rect.Y + 58, CanvasKit.Warn, 13, true);
            }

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
                CanvasKit.DrawCentered(context, name, rect.X + (cardWidth / 2), rect.Y - 14 - (p * 14) - 36, brush, 10.5, true);
            }
        }
    }

    private static void DrawPlayer(DrawingContext context, PlaylistState state, double width)
    {
        const double margin = 18;
        var rect = new Rect(margin, 14, width - (margin * 2), 82);
        context.DrawRectangle(CanvasKit.FillNormal, new Pen(CanvasKit.RingMuted, 1.4), rect, 14, 14);
        CanvasKit.DrawLeft(context, "СЕЙЧАС ИГРАЕТ", rect.X + 16, rect.Y + 18, CanvasKit.Muted, 10.5, true);
        CanvasKit.DrawLeft(
            context,
            CanvasKit.Fit(state.NowPlaying, 17, rect.Width - 140, true),
            rect.X + 16,
            rect.Y + 42,
            CanvasKit.Text,
            17,
            true);

        var total = state.Cells.Count;
        var position = state.CurrentIndex >= 0 ? state.CurrentIndex + 1 : 0;
        CanvasKit.DrawLeft(context, $"трек {position} из {total}", rect.Right - 110, rect.Y + 18, CanvasKit.Muted, 11);

        var barLeft = rect.X + 16;
        var barWidth = rect.Width - 32;
        var barY = rect.Y + 66;
        context.DrawRectangle(CanvasKit.FillMuted, null, new Rect(barLeft, barY - 3, barWidth, 6), 3, 3);
        if (total > 0 && position > 0)
        {
            context.DrawRectangle(CanvasKit.Warn, null, new Rect(barLeft, barY - 3, barWidth * position / total, 6), 3, 3);
        }
    }
}
