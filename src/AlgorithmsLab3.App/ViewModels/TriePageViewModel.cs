using AlgorithmsLab3.App.Theory;
using AlgorithmsLab3.Domain.Part3;
using AlgorithmsLab3.Domain.Steps;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlgorithmsLab3.App.ViewModels;

/// <summary>Часть 3, пример для дерева: префиксное дерево (Trie) и автодополнение.</summary>
public partial class TriePageViewModel : StepPageViewModelBase
{
    private TrieDemo _demo = new(Part3Examples.SampleWords);

    [ObservableProperty]
    private string _prefixText = string.Empty;

    [ObservableProperty]
    private string _wordText = "кофе";

    [ObservableProperty]
    private TrieState? _state;

    [ObservableProperty]
    private IReadOnlyList<LinearView>? _strips;

    [ObservableProperty]
    private string _info = string.Empty;

    public TriePageViewModel()
    {
        Theory = TheoryLibrary.Trie;
        Player.IdleTitle = "Автодополнение на префиксном дереве";
        Player.IdleText = "Начните вводить буквы в поле «Префикс»: дерево подсветит путь по буквам и поддерево, "
            + "из которого берутся подсказки.";
        Status = "Словарь загружен. Введите начало слова, например «ко».";
        ShowPlain();
    }

    protected override void OnStepChanged(IAlgoStep? step)
    {
        if (StateOf<TrieState>(step) is { } state)
        {
            State = state;
            Strips = state.Strips;
        }
    }

    partial void OnPrefixTextChanged(string value)
    {
        try
        {
            var step = _demo.Autocomplete(value);
            Player.Append([step]);
            Status = "Подсказки обновляются при каждом введённом символе.";
        }
        catch (ArgumentException exception)
        {
            Status = exception.Message;
        }
    }

    [RelayCommand]
    private void AddWord() => Run(() => _demo.Insert(WordText), "добавлено");

    [RelayCommand]
    private void FindWord() => Run(() => _demo.Search(WordText), "поиск");

    [RelayCommand]
    private void RemoveWord() => Run(() => _demo.Remove(WordText), "удаление");

    [RelayCommand]
    private void Reset()
    {
        _demo = new TrieDemo(Part3Examples.SampleWords);
        Player.Clear();
        ShowPlain();
        Status = "Словарь сброшен к исходному.";
    }

    private void Run(Func<IReadOnlyList<AlgoStep<TrieState>>> action, string verb)
    {
        try
        {
            var steps = action();
            Player.Append(steps);
            UpdateInfo();
            Status = $"Действие «{verb}» показано за {steps.Count} шаг(а/ов).";
        }
        catch (ArgumentException exception)
        {
            Status = exception.Message;
        }
    }

    private void ShowPlain()
    {
        State = _demo.Snapshot();
        Strips = null;
        UpdateInfo();
    }

    private void UpdateInfo() => Info = $"Слов в словаре: {_demo.Trie.WordCount} · узлов в дереве: {_demo.Trie.NodeCount}";
}
