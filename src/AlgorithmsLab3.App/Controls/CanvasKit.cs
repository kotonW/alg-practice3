using System.Globalization;
using Avalonia;
using Avalonia.Media;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.App.Controls;

/// <summary>Палитра и мелкие помощники рисования, общие для всех холстов.</summary>
internal static class CanvasKit
{
    public static readonly IBrush Text = Brush("#F2F5FA");
    public static readonly IBrush Muted = Brush("#8E98AA");
    public static readonly IBrush Edge = Brush("#7486A0");
    public static readonly IBrush Accent = Brush("#5B9CFF");
    public static readonly IBrush Good = Brush("#54D18C");
    public static readonly IBrush Warn = Brush("#F2B84B");
    public static readonly IBrush Bad = Brush("#F06A6A");
    public static readonly IBrush Violet = Brush("#B58CFF");

    public static readonly IBrush FillNormal = Brush("#22304A");
    public static readonly IBrush FillCurrent = Brush("#6A4A1F");
    public static readonly IBrush FillDone = Brush("#214C3A");
    public static readonly IBrush FillNew = Brush("#1F6B45");
    public static readonly IBrush FillRemoved = Brush("#5A2430");
    public static readonly IBrush FillPath = Brush("#2F4A7A");
    public static readonly IBrush FillMuted = Brush("#1A2233");
    public static readonly IBrush FillFound = Brush("#2D5A3C");

    public static readonly IBrush RingNormal = Brush("#5B9CFF");
    public static readonly IBrush RingPath = Brush("#9CC2FF");
    public static readonly IBrush RingMuted = Brush("#3A4A66");
    public static readonly IBrush RingNew = Brush("#7BE0A8");

    public readonly record struct Look(IBrush Fill, IBrush Ring, double Width, IBrush TextBrush);

    public static IBrush Brush(string color) => new SolidColorBrush(Color.Parse(color));

    public static Look ForCell(CellRole role) => role switch
    {
        CellRole.Active => new Look(FillCurrent, Warn, 2.4, Text),
        CellRole.New => new Look(FillNew, RingNew, 2.2, Text),
        CellRole.Removed => new Look(FillRemoved, Bad, 2.2, Text),
        CellRole.Done => new Look(FillDone, Good, 1.8, Text),
        CellRole.Muted => new Look(FillMuted, RingMuted, 1.4, Muted),
        _ => new Look(FillNormal, RingNormal, 1.6, Text),
    };

    public static Look ForNode(NodeRole role) => role switch
    {
        NodeRole.Current => new Look(FillCurrent, Warn, 2.6, Text),
        NodeRole.Path => new Look(FillPath, RingPath, 2.0, Text),
        NodeRole.Found => new Look(FillFound, Good, 2.6, Text),
        NodeRole.New => new Look(FillNew, RingNew, 2.6, Text),
        NodeRole.Removed => new Look(FillRemoved, Bad, 2.6, Text),
        NodeRole.Done => new Look(FillDone, Good, 1.8, Text),
        _ => new Look(FillNormal, RingNormal, 1.6, Text),
    };

    public static FormattedText Format(string text, double size, IBrush brush, bool bold = false) =>
        new(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface("Segoe UI", FontStyle.Normal, bold ? FontWeight.SemiBold : FontWeight.Normal),
            size,
            brush);

    public static double Width(string text, double size, bool bold = false) => Format(text, size, Text, bold).Width;

    public static void DrawCentered(
        DrawingContext context,
        string text,
        double x,
        double y,
        IBrush brush,
        double size,
        bool bold = false)
    {
        var formatted = Format(text, size, brush, bold);
        context.DrawText(formatted, new Point(x - (formatted.Width / 2), y - (formatted.Height / 2)));
    }

    public static void DrawLeft(DrawingContext context, string text, double x, double y, IBrush brush, double size, bool bold = false)
    {
        var formatted = Format(text, size, brush, bold);
        context.DrawText(formatted, new Point(x, y - (formatted.Height / 2)));
    }

    /// <summary>Усекает текст так, чтобы он помещался в заданную ширину.</summary>
    public static string Fit(string text, double size, double maxWidth, bool bold = false)
    {
        if (Width(text, size, bold) <= maxWidth || text.Length <= 1)
        {
            return text;
        }

        var cut = text;
        while (cut.Length > 1 && Width(cut + "…", size, bold) > maxWidth)
        {
            cut = cut[..^1];
        }

        return cut + "…";
    }

    public static void DrawArrowHead(DrawingContext context, IBrush brush, Point tip, Point from, double size = 7)
    {
        var dx = tip.X - from.X;
        var dy = tip.Y - from.Y;
        var length = Math.Sqrt((dx * dx) + (dy * dy));
        if (length < 0.001)
        {
            return;
        }

        var ux = dx / length;
        var uy = dy / length;
        var left = new Point(tip.X - (ux * size) - (uy * size * 0.55), tip.Y - (uy * size) + (ux * size * 0.55));
        var right = new Point(tip.X - (ux * size) + (uy * size * 0.55), tip.Y - (uy * size) - (ux * size * 0.55));
        var geometry = new StreamGeometry();
        using (var geometryContext = geometry.Open())
        {
            geometryContext.BeginFigure(tip, true);
            geometryContext.LineTo(left);
            geometryContext.LineTo(right);
            geometryContext.EndFigure(true);
        }

        context.DrawGeometry(brush, null, geometry);
    }

    /// <summary>Стрелка между двумя точками (линия и наконечник).</summary>
    public static void DrawArrow(DrawingContext context, Pen pen, IBrush head, Point from, Point to)
    {
        context.DrawLine(pen, from, to);
        DrawArrowHead(context, head, to, from);
    }

    /// <summary>Дуга-«мостик» между двумя точками через промежуточную точку (квадратичная кривая Безье отрезками).</summary>
    public static void DrawArc(DrawingContext context, Pen pen, IBrush head, Point from, Point to, Point control)
    {
        const int segments = 18;
        var geometry = new StreamGeometry();
        Point previous = from;
        Point last = from;
        using (var geometryContext = geometry.Open())
        {
            geometryContext.BeginFigure(from, false);
            for (var i = 1; i <= segments; i++)
            {
                var t = (double)i / segments;
                var u = 1 - t;
                var point = new Point(
                    (u * u * from.X) + (2 * u * t * control.X) + (t * t * to.X),
                    (u * u * from.Y) + (2 * u * t * control.Y) + (t * t * to.Y));
                geometryContext.LineTo(point);
                previous = last;
                last = point;
            }

            geometryContext.EndFigure(false);
        }

        context.DrawGeometry(null, pen, geometry);
        DrawArrowHead(context, head, to, previous);
    }

    /// <summary>Рисует легенду (цветные кружки с подписями) с переносом строк, прижатую к низу области.</summary>
    public static double DrawLegend(
        DrawingContext context,
        IReadOnlyList<(IBrush Fill, IBrush Ring, string Label)> items,
        double left,
        double bottom,
        double maxWidth)
    {
        const double size = 11;
        const double dot = 10;
        const double gap = 14;
        const double lineHeight = 18;

        var lines = new List<List<(IBrush Fill, IBrush Ring, string Label, double Width)>> { new() };
        var currentWidth = 0.0;
        foreach (var (fill, ring, label) in items)
        {
            var width = dot + 5 + Width(label, size);
            if (currentWidth > 0 && currentWidth + width > maxWidth)
            {
                lines.Add([]);
                currentWidth = 0;
            }

            lines[^1].Add((fill, ring, label, width));
            currentWidth += width + gap;
        }

        var top = bottom - (lines.Count * lineHeight);
        for (var row = 0; row < lines.Count; row++)
        {
            var x = left;
            var y = top + (row * lineHeight) + (lineHeight / 2);
            foreach (var (fill, ring, label, width) in lines[row])
            {
                context.DrawEllipse(fill, new Pen(ring, 1.6), new Point(x + (dot / 2), y), dot / 2, dot / 2);
                DrawLeft(context, label, x + dot + 5, y, Muted, size);
                x += width + gap;
            }
        }

        return lines.Count * lineHeight;
    }
}
