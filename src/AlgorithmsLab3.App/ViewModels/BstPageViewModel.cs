using System.Globalization;
using AlgorithmsLab3.App.Theory;
using AlgorithmsLab3.Domain.Applications;
using AlgorithmsLab3.Domain.Steps;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlgorithmsLab3.App.ViewModels;

public sealed record TraversalOption(TreeTraversal Value, string Title);

public partial class BstPageViewModel : StepPageViewModelBase
{
    private readonly BinarySearchTree _tree = new();

    [ObservableProperty]
    private string _valueText = "45";

    [ObservableProperty]
    private string _stats = string.Empty;

    [ObservableProperty]
    private TraversalOption _selectedTraversalOption;

    [ObservableProperty]
    private TreeStepState? _treeState;

    [ObservableProperty]
    private IReadOnlyList<LinearView>? _strips;

    public BstPageViewModel()
    {
        TraversalOptions =
        [
            new TraversalOption(TreeTraversal.InOrder, "Симметричный (in-order)"),
            new TraversalOption(TreeTraversal.PreOrder, "Прямой (pre-order)"),
            new TraversalOption(TreeTraversal.PostOrder, "Обратный (post-order)"),
            new TraversalOption(TreeTraversal.LevelOrder, "По уровням (в ширину)"),
        ];
        _selectedTraversalOption = TraversalOptions[0];

        _tree.InsertRange([50, 30, 70, 20, 40, 60, 80, 35, 65]);
        Theory = TheoryLibrary.BstInsert;
        Player.IdleTitle = "Дерево готово к работе";
        Player.IdleText = "Введите число и выберите операцию: вставить, удалить, найти. "
            + "Каждая операция будет показана по шагам: куда мы идём и почему.";
        Status = "Загружено демонстрационное дерево. Дубликаты в множество не добавляются.";
        ShowPlain();
    }

    public IReadOnlyList<TraversalOption> TraversalOptions { get; }

    protected override void OnStepChanged(IAlgoStep? step)
    {
        if (StateOf<TreeStepState>(step) is { } state)
        {
            TreeState = state;
            Strips = state.Strips;
        }
    }

    [RelayCommand]
    private void Insert()
    {
        if (!TryParseValue(out var value))
        {
            return;
        }

        Theory = TheoryLibrary.BstInsert;
        var steps = BstStepper.Insert(_tree, value);
        Run(steps, () => _tree.Insert(value));
    }

    [RelayCommand]
    private void Remove()
    {
        if (!TryParseValue(out var value))
        {
            return;
        }

        Theory = TheoryLibrary.BstRemove;
        var steps = BstStepper.Remove(_tree, value);
        Run(steps, () => _tree.Remove(value));
    }

    [RelayCommand]
    private void Search()
    {
        if (!TryParseValue(out var value))
        {
            return;
        }

        Theory = TheoryLibrary.BstSearch;
        Run(BstStepper.Search(_tree, value), () => { });
    }

    [RelayCommand]
    private void Min()
    {
        Theory = TheoryLibrary.BstMinMax;
        Run(BstStepper.Extreme(_tree, true), () => { });
    }

    [RelayCommand]
    private void Max()
    {
        Theory = TheoryLibrary.BstMinMax;
        Run(BstStepper.Extreme(_tree, false), () => { });
    }

    [RelayCommand]
    private void Traverse()
    {
        Theory = TheoryLibrary.BstTraversals;
        Run(BstStepper.Traverse(_tree, SelectedTraversalOption.Value), () => { });
    }

    [RelayCommand]
    private void RandomTree()
    {
        var random = new Random();
        var values = new HashSet<int>();
        var target = random.Next(9, 15);
        while (values.Count < target)
        {
            values.Add(random.Next(1, 100));
        }

        _tree.Clear();
        _tree.InsertRange(values);
        ShowPlain();
        Status = $"Построено случайное дерево из {values.Count} различных значений.";
    }

    [RelayCommand]
    private void Clear()
    {
        _tree.Clear();
        ShowPlain();
        Status = "Множество очищено.";
    }

    private void Run(IReadOnlyList<AlgoStep<TreeStepState>> steps, Action apply)
    {
        Player.Load(steps);
        apply();
        UpdateStats();
        Status = $"Операция показана за {steps.Count} шагов.";
    }

    private void ShowPlain()
    {
        Player.Clear();
        TreeState = BstStepper.Snapshot(_tree);
        Strips = null;
        UpdateStats();
    }

    private bool TryParseValue(out int value)
    {
        if (!int.TryParse(ValueText.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out value))
        {
            Status = "Введите целое число.";
            return false;
        }

        return true;
    }

    private void UpdateStats() =>
        Stats = _tree.Count == 0
            ? "Дерево пусто."
            : $"Узлов: {_tree.Count} · высота: {_tree.Height()} · минимум: {_tree.Min()} · максимум: {_tree.Max()} · "
              + $"инвариант BST: {(_tree.IsValid() ? "выполняется" : "нарушен")}";
}
