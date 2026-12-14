using System.Globalization;
using AlgorithmsLab3.Domain.Applications;
using AlgorithmsLab3.Domain.Steps;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlgorithmsLab3.App.ViewModels;

/// <summary>Общая часть страниц обхода графа (DFS и BFS): ввод графа, запуск, шаги.</summary>
public abstract partial class GraphPageViewModelBase : StepPageViewModelBase
{
    private const string SampleEdges = "1 2\n1 3\n2 4\n2 5\n3 6\n4 7\n5 7\n6 8\n7 8";

    [ObservableProperty]
    private string _edgesText = SampleEdges;

    [ObservableProperty]
    private string _startText = "1";

    [ObservableProperty]
    private bool _directed;

    [ObservableProperty]
    private string _graphInfo = string.Empty;

    [ObservableProperty]
    private GraphStepState? _graphState;

    [ObservableProperty]
    private IReadOnlyList<LinearView>? _strips;

    public abstract string PartLabel { get; }

    public abstract string PageTitle { get; }

    public abstract string PendingName { get; }

    public abstract string RunText { get; }

    public abstract string Hint { get; }

    protected abstract IReadOnlyList<AlgoStep<GraphStepState>> BuildSteps(Graph graph, int start);

    protected void Initialize()
    {
        Player.IdleTitle = "Запустите обход";
        Player.IdleText = "Задайте список рёбер и стартовую вершину, затем нажмите кнопку запуска — "
            + "здесь появится подробное объяснение каждого шага.";
        Run();
    }

    protected override void OnStepChanged(IAlgoStep? step)
    {
        if (StateOf<GraphStepState>(step) is { } state)
        {
            GraphState = state;
            Strips = state.Strips;
        }
    }

    [RelayCommand]
    private void Run()
    {
        try
        {
            var graph = Graph.Parse(EdgesText, Directed);
            if (graph.Vertices.Count == 0)
            {
                throw new FormatException("Добавьте хотя бы одно ребро или вершину.");
            }

            if (graph.Vertices.Count > 40)
            {
                throw new FormatException("Для пошаговой визуализации возьмите не больше 40 вершин.");
            }

            if (!int.TryParse(StartText, NumberStyles.Integer, CultureInfo.CurrentCulture, out var start))
            {
                throw new FormatException("Стартовая вершина должна быть целым числом.");
            }

            if (!graph.ContainsVertex(start))
            {
                throw new FormatException($"Вершины {start} нет в графе.");
            }

            GraphInfo = graph.Describe();
            var steps = BuildSteps(graph, start);
            Status = $"Готово: {steps.Count} шагов. Листайте кнопками «Вперёд / Назад» или включите «Авто».";
            Player.Load(steps);
        }
        catch (Exception exception)
        {
            Status = "Ошибка: " + exception.Message;
        }
    }

    [RelayCommand]
    private void RandomGraph()
    {
        var random = new Random();
        var vertexCount = random.Next(7, 13);
        var graph = Graph.CreateRandom(vertexCount, random.Next(vertexCount, vertexCount + (vertexCount / 2) + 1), directed: false);
        EdgesText = string.Join("\n", graph.Edges.Select(edge => $"{edge.From} {edge.To}"));
        Directed = false;
        StartText = graph.Vertices[0].ToString(CultureInfo.CurrentCulture);
        Run();
    }

    [RelayCommand]
    private void LoadSample()
    {
        EdgesText = SampleEdges;
        StartText = "1";
        Directed = false;
        Run();
    }
}
