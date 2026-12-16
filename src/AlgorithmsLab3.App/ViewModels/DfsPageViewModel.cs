using AlgorithmsLab3.App.Theory;
using AlgorithmsLab3.Domain.Applications;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.App.ViewModels;

public sealed class DfsPageViewModel : GraphPageViewModelBase
{
    public DfsPageViewModel()
    {
        Theory = TheoryLibrary.Dfs;
        Initialize();
    }

    public override string PartLabel => "ДОПОЛНИТЕЛЬНО · СТЕК";

    public override string PageTitle => "Обход графа в глубину (DFS)";

    public override string PendingName => "лежит в стеке";

    public override string RunText => "Запустить DFS";

    public override string Hint =>
        "Рёбра — по одному в строке: «1 2» или «1-2». Одиночное число добавляет изолированную вершину.";

    protected override IReadOnlyList<AlgoStep<GraphStepState>> BuildSteps(Graph graph, int start) =>
        GraphStepper.Dfs(graph, start);
}
