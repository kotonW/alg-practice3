using System.Collections.ObjectModel;
using AlgorithmsLab3.Domain.Steps;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlgorithmsLab3.App.ViewModels;

/// <summary>Строка журнала шагов.</summary>
public sealed class StepItem
{
    public StepItem(int number, IAlgoStep source)
    {
        Number = number;
        Source = source;
    }

    public int Number { get; }

    public IAlgoStep Source { get; }

    public string Title => Source.Title;

    public string Explanation => Source.Explanation;

    public bool IsError => Source.Kind == StepKind.Error;

    public bool IsGood => Source.Kind is StepKind.Visit or StepKind.Result;

    public bool IsSkip => Source.Kind == StepKind.Skip;
}

/// <summary>
/// Проигрыватель шагов алгоритма: кнопки «назад / вперёд / авто», перемотка и текущее объяснение.
/// Сами шаги (и снимки состояния) создаёт страница.
/// </summary>
public sealed partial class StepPlayerViewModel : ObservableObject
{
    private readonly DispatcherTimer _timer;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Current))]
    [NotifyPropertyChangedFor(nameof(HasPrevious))]
    [NotifyPropertyChangedFor(nameof(HasNext))]
    [NotifyPropertyChangedFor(nameof(CounterText))]
    [NotifyPropertyChangedFor(nameof(StepTitle))]
    [NotifyPropertyChangedFor(nameof(StepText))]
    [NotifyPropertyChangedFor(nameof(KindText))]
    [NotifyPropertyChangedFor(nameof(CurrentIsGood))]
    [NotifyPropertyChangedFor(nameof(CurrentIsBad))]
    [NotifyPropertyChangedFor(nameof(CurrentIsWarn))]
    [NotifyPropertyChangedFor(nameof(SliderValue))]
    private int _currentIndex = -1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlayLabel))]
    private bool _isPlaying;

    [ObservableProperty]
    private double _speed = 1.5;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StepTitle))]
    private string _idleTitle = "Выберите действие";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StepText))]
    private string _idleText = "Задайте данные и запустите алгоритм — здесь появится подробное объяснение каждого шага.";

    public StepPlayerViewModel()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(IntervalFor(Speed)) };
        _timer.Tick += (_, _) => OnTick();
    }

    /// <summary>Срабатывает при каждой смене текущего шага (в том числе при загрузке нового набора).</summary>
    public event EventHandler? StepChanged;

    public ObservableCollection<StepItem> Steps { get; } = [];

    public StepItem? Current => CurrentIndex >= 0 && CurrentIndex < Steps.Count ? Steps[CurrentIndex] : null;

    public bool HasSteps => Steps.Count > 0;

    public bool HasPrevious => CurrentIndex > 0;

    public bool HasNext => CurrentIndex >= 0 && CurrentIndex < Steps.Count - 1;

    public string CounterText => Steps.Count == 0 ? "нет шагов" : $"Шаг {CurrentIndex + 1} из {Steps.Count}";

    public string PlayLabel => IsPlaying ? "⏸ Пауза" : "▶ Авто";

    public string StepTitle => Current?.Title ?? IdleTitle;

    public string StepText => Current?.Explanation ?? IdleText;

    public string KindText => Current?.Source.Kind switch
    {
        StepKind.Info => "ПОЯСНЕНИЕ",
        StepKind.Action => "ДЕЙСТВИЕ",
        StepKind.Visit => "УСПЕХ",
        StepKind.Skip => "ПРОПУСК",
        StepKind.Result => "ИТОГ",
        StepKind.Error => "ОШИБКА",
        _ => "ЧТО ПРОИСХОДИТ СЕЙЧАС",
    };

    public bool CurrentIsGood => Current?.IsGood == true;

    public bool CurrentIsBad => Current?.IsError == true;

    public bool CurrentIsWarn => Current?.IsSkip == true;

    public double SliderMax => Math.Max(1, Steps.Count - 1);

    public double SliderValue
    {
        get => Math.Max(0, CurrentIndex);
        set => GoTo((int)Math.Round(value));
    }

    /// <summary>Загружает новый набор шагов и показывает первый.</summary>
    public void Load(IEnumerable<IAlgoStep> steps)
    {
        Pause();
        CurrentIndex = -1;
        Steps.Clear();
        var number = 1;
        foreach (var step in steps)
        {
            Steps.Add(new StepItem(number++, step));
        }

        OnPropertyChanged(nameof(HasSteps));
        OnPropertyChanged(nameof(SliderMax));
        OnPropertyChanged(nameof(CounterText));
        CurrentIndex = Steps.Count > 0 ? 0 : -1;
    }

    /// <summary>
    /// Дописывает шаги нового действия в конец журнала и переходит к первому из них.
    /// Прежние шаги остаются, поэтому историю действий можно пролистать назад.
    /// </summary>
    public void Append(IEnumerable<IAlgoStep> steps)
    {
        Pause();
        var first = Steps.Count;
        var number = Steps.Count + 1;
        foreach (var step in steps)
        {
            Steps.Add(new StepItem(number++, step));
        }

        OnPropertyChanged(nameof(HasSteps));
        OnPropertyChanged(nameof(SliderMax));
        OnPropertyChanged(nameof(CounterText));
        if (Steps.Count > first)
        {
            CurrentIndex = first;
        }
    }

    /// <summary>Убирает все шаги (страница возвращается в состояние «между операциями»).</summary>
    public void Clear()
    {
        Pause();
        CurrentIndex = -1;
        Steps.Clear();
        OnPropertyChanged(nameof(HasSteps));
        OnPropertyChanged(nameof(SliderMax));
        OnPropertyChanged(nameof(CounterText));
    }

    public void GoTo(int index)
    {
        if (Steps.Count == 0)
        {
            return;
        }

        CurrentIndex = Math.Clamp(index, 0, Steps.Count - 1);
    }

    partial void OnCurrentIndexChanged(int value) => StepChanged?.Invoke(this, EventArgs.Empty);

    partial void OnSpeedChanged(double value) => _timer.Interval = TimeSpan.FromMilliseconds(IntervalFor(value));

    [RelayCommand]
    private void First()
    {
        Pause();
        GoTo(0);
    }

    [RelayCommand]
    private void Previous()
    {
        Pause();
        GoTo(CurrentIndex - 1);
    }

    [RelayCommand]
    private void Next()
    {
        Pause();
        GoTo(CurrentIndex + 1);
    }

    [RelayCommand]
    private void Last()
    {
        Pause();
        GoTo(Steps.Count - 1);
    }

    [RelayCommand]
    private void TogglePlay()
    {
        if (IsPlaying)
        {
            Pause();
            return;
        }

        if (Steps.Count == 0)
        {
            return;
        }

        if (CurrentIndex >= Steps.Count - 1)
        {
            GoTo(0);
        }

        IsPlaying = true;
        _timer.Start();
    }

    private static double IntervalFor(double speed) => 1000.0 / Math.Max(0.2, speed);

    private void Pause()
    {
        _timer.Stop();
        IsPlaying = false;
    }

    private void OnTick()
    {
        if (CurrentIndex >= Steps.Count - 1)
        {
            Pause();
            return;
        }

        GoTo(CurrentIndex + 1);
        if (CurrentIndex >= Steps.Count - 1)
        {
            Pause();
        }
    }
}
