namespace AlgorithmsLab3.Domain.Steps;

/// <summary>Как рисовать линейную структуру.</summary>
public enum LinearKind
{
    /// <summary>Стек: основание слева, вершина справа.</summary>
    Stack,

    /// <summary>Очередь: начало (выход) слева, конец (вход) справа.</summary>
    Queue,

    /// <summary>Просто последовательность ячеек.</summary>
    Sequence,
}

/// <summary>Подсветка ячейки.</summary>
public enum CellRole
{
    Normal,
    Active,
    New,
    Removed,
    Done,
    Muted,
}

public sealed record LinearCell(string Text, CellRole Role = CellRole.Normal);

/// <summary>Снимок линейной структуры (стек, очередь, список токенов, вывод) для рисования полосой ячеек.</summary>
public sealed record LinearView(string Title, LinearKind Kind, IReadOnlyList<LinearCell> Cells, string EmptyText = "пусто")
{
    /// <summary>Строит ячейки из текстов; ячейка с индексом <paramref name="highlight"/> получает роль <paramref name="role"/>.</summary>
    public static IReadOnlyList<LinearCell> MakeCells(
        IEnumerable<string> items,
        int? highlight = null,
        CellRole role = CellRole.Active)
    {
        var result = new List<LinearCell>();
        var index = 0;
        foreach (var item in items)
        {
            result.Add(new LinearCell(item, highlight == index ? role : CellRole.Normal));
            index++;
        }

        return result;
    }

    /// <summary>Стек: элементы передаются от основания к вершине.</summary>
    public static LinearView StackOf(
        string title,
        IEnumerable<string> bottomToTop,
        int? highlight = null,
        CellRole role = CellRole.Active) =>
        new(title, LinearKind.Stack, MakeCells(bottomToTop, highlight, role), "стек пуст");

    /// <summary>Очередь: элементы передаются от начала к концу.</summary>
    public static LinearView QueueOf(
        string title,
        IEnumerable<string> frontToBack,
        int? highlight = null,
        CellRole role = CellRole.Active) =>
        new(title, LinearKind.Queue, MakeCells(frontToBack, highlight, role), "очередь пуста");

    public static LinearView SequenceOf(
        string title,
        IEnumerable<string> items,
        int? highlight = null,
        CellRole role = CellRole.Active,
        string emptyText = "пусто") =>
        new(title, LinearKind.Sequence, MakeCells(items, highlight, role), emptyText);
}

/// <summary>Состояние шага, которое состоит только из полос-структур (стек, очередь, вывод).</summary>
public sealed record StripsState(IReadOnlyList<LinearView> Strips);
