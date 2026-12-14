namespace AlgorithmsLab3.Domain.Steps;

/// <summary>Снимок обхода графа на шаге DFS или BFS.</summary>
public sealed record GraphStepState(
    IReadOnlyList<int> Vertices,
    IReadOnlyList<(int From, int To)> Edges,
    bool Directed,
    int Start,
    int? Current,
    IReadOnlyList<int> Visited,
    IReadOnlyList<int> Pending,
    IReadOnlyList<(int From, int To)> ActiveEdges,
    IReadOnlyDictionary<int, int>? Levels,
    IReadOnlyList<LinearView> Strips);
