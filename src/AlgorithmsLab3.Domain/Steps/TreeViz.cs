namespace AlgorithmsLab3.Domain.Steps;

/// <summary>Роль узла дерева на текущем шаге.</summary>
public enum NodeRole
{
    Normal,

    /// <summary>Узел, который сейчас обрабатывается.</summary>
    Current,

    /// <summary>Узел на пройденном пути или «открытый» узел.</summary>
    Path,

    /// <summary>Найденный узел.</summary>
    Found,

    /// <summary>Только что созданный узел.</summary>
    New,

    /// <summary>Узел, который будет удалён.</summary>
    Removed,

    /// <summary>Узел, с которым уже всё сделано.</summary>
    Done,
}

/// <summary>Неизменяемый узел дерева для рисования. <see cref="Id"/> однозначно определяет узел.</summary>
public sealed record VizNode(int Id, string Label, VizNode? Left, VizNode? Right);

/// <summary>Снимок дерева на шаге: само дерево, подсветка узлов и вспомогательные полосы.</summary>
public sealed record TreeStepState(
    VizNode? Root,
    IReadOnlyDictionary<int, NodeRole> Roles,
    IReadOnlyList<LinearView> Strips,
    string Caption)
{
    public static readonly IReadOnlyDictionary<int, NodeRole> NoRoles = new Dictionary<int, NodeRole>();

    public int NodeCount => Count(Root);

    private static int Count(VizNode? node) => node is null ? 0 : 1 + Count(node.Left) + Count(node.Right);
}
