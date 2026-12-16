using AlgorithmsLab3.App.Theory;
using AlgorithmsLab3.Domain.Applications;
using AlgorithmsLab3.Domain.Steps;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlgorithmsLab3.App.ViewModels;

public partial class PostfixTreePageViewModel : StepPageViewModelBase
{
    private static readonly string[] Examples =
    [
        "ABD*G***CE**FH**J**",
        "5 3 1 * * 4 * * 8 * *",
        "K A * * B * *",
        "корень левое * * правое * *",
        "10 5 2 * * 7 * * 15 * 20 * *",
    ];

    private int _exampleIndex = 1;

    [ObservableProperty]
    private string _recordText = "ABD*G***CE**FH**J**";

    [ObservableProperty]
    private TreeStepState? _treeState;

    [ObservableProperty]
    private IReadOnlyList<LinearView>? _strips;

    public PostfixTreePageViewModel()
    {
        Theory = TheoryLibrary.PostfixTree;
        Player.IdleTitle = "Введите запись дерева";
        Player.IdleText = "Каждый символ — узел, звёздочка * — «потомка нет». Пример из задания: ABD*G***CE**FH**J**. Нажмите «Построить», и дерево будет расти по символам.";
        Build();
    }

    protected override void OnStepChanged(IAlgoStep? step)
    {
        if (StateOf<TreeStepState>(step) is { } state)
        {
            TreeState = state;
            Strips = state.Strips;
        }
    }

    [RelayCommand]
    private void Build()
    {
        var steps = PostfixTreeStepper.Run(RecordText);
        var failed = steps.Count > 0 && steps[^1].Kind == StepKind.Error;
        Status = failed
            ? "Запись содержит ошибку — последний шаг объясняет, какую."
            : $"Готово: {steps.Count} шагов. Листайте кнопками или включите «Авто».";
        Player.Load(steps);
        if (failed)
        {
            Player.GoTo(steps.Count - 1);
        }
    }

    [RelayCommand]
    private void Example()
    {
        RecordText = Examples[_exampleIndex % Examples.Length];
        _exampleIndex++;
        Build();
    }

    [RelayCommand]
    private void Clear()
    {
        RecordText = string.Empty;
        Player.Clear();
        TreeState = null;
        Strips = null;
        Status = "Поле очищено.";
    }
}
