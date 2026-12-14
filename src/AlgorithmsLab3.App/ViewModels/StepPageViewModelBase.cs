using AlgorithmsLab3.App.Theory;
using AlgorithmsLab3.Domain.Steps;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AlgorithmsLab3.App.ViewModels;

/// <summary>Общая часть страниц: проигрыватель шагов, справочник по теории и строка статуса.</summary>
public abstract partial class StepPageViewModelBase : ObservableObject
{
    [ObservableProperty]
    private TheoryInfo? _theory;

    [ObservableProperty]
    private string _status = string.Empty;

    protected StepPageViewModelBase()
    {
        Player = new StepPlayerViewModel();
        Player.StepChanged += (_, _) => OnStepChanged(Player.Current?.Source);
    }

    public StepPlayerViewModel Player { get; }

    /// <summary>Вызывается при смене текущего шага; <paramref name="step"/> = null, если шагов нет.</summary>
    protected abstract void OnStepChanged(IAlgoStep? step);

    protected static T? StateOf<T>(IAlgoStep? step)
        where T : class => step?.StateObject as T;
}
