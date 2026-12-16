using AlgorithmsLab3.App.Theory;
using AlgorithmsLab3.Domain.Applications;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.App.ViewModels;

public sealed class BfsPageViewModel : GraphPageViewModelBase
{
    public BfsPageViewModel()
    {
        Theory = TheoryLibrary.Bfs;
        Initialize();
    }

    public override string PartLabel => "ДОПОЛНИТЕЛЬНО · ОЧЕРЕДЬ";

    public override string PageTitle => "Обход графа в ширину (BFS)";

    public override string PendingName => "стоит в очереди";

    public override string RunText => "Запустить BFS";

    public override string Hint =>
        "Рёбра — по одному в строке: «1 2» или «1-2». Подпись d=… у вершины — её расстояние от старта.";

    protected override IReadOnlyList<AlgoStep<GraphStepState>> BuildSteps(Graph graph, int start) =>
        GraphStepper.Bfs(graph, start);
}
