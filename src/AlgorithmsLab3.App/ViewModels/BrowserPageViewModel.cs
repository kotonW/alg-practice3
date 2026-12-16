using AlgorithmsLab3.App.Theory;
using AlgorithmsLab3.Domain.Part3;
using AlgorithmsLab3.Domain.Steps;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlgorithmsLab3.App.ViewModels;

/// <summary>Часть 3, пример для стека: история браузера на двух стеках.</summary>
public partial class BrowserPageViewModel : StepPageViewModelBase
{
    private BrowserHistory _history = new();

    [ObservableProperty]
    private string _urlText = "example.com";

    [ObservableProperty]
    private BrowserState? _state;

    [ObservableProperty]
    private string _info = string.Empty;

    public BrowserPageViewModel()
    {
        Theory = TheoryLibrary.BrowserHistory;
        Player.IdleTitle = "История браузера на двух стеках";
        Player.IdleText = "Откройте несколько страниц, затем нажимайте «Назад» и «Вперёд» — будет видно, как страницы "
            + "перекладываются из одного стека в другой.";
        Status = "Откройте первую страницу — введите адрес или нажмите на одну из кнопок сайтов.";
        _history.Visit("yandex.ru");
        _history.Visit("wikipedia.org");
        _history.Visit("github.com");
        ShowPlain();
    }

    protected override void OnStepChanged(IAlgoStep? step)
    {
        if (StateOf<BrowserState>(step) is { } state)
        {
            State = state;
        }
    }

    [RelayCommand]
    private void Visit()
    {
        try
        {
            Apply(_history.Visit(UrlText));
        }
        catch (ArgumentException exception)
        {
            Status = exception.Message;
        }
    }

    [RelayCommand]
    private void VisitPreset(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        UrlText = url;
        Apply(_history.Visit(url));
    }

    [RelayCommand]
    private void Back() => Apply(_history.GoBack());

    [RelayCommand]
    private void Forward() => Apply(_history.GoForward());

    [RelayCommand]
    private void Reset()
    {
        _history = new BrowserHistory();
        Player.Clear();
        ShowPlain();
        Status = "История очищена. Откройте первую страницу.";
    }

    private void Apply(IReadOnlyList<AlgoStep<BrowserState>> steps)
    {
        Player.Append(steps);
        UpdateInfo();
        Status = $"Действие показано за {steps.Count} шаг(а/ов).";
    }

    private void ShowPlain()
    {
        State = _history.Snapshot();
        UpdateInfo();
    }

    private void UpdateInfo() =>
        Info = $"Назад: {_history.BackPages.Count} · сейчас: {_history.Current ?? "—"} · вперёд: {_history.ForwardPages.Count}";
}
