using System.Collections.ObjectModel;
using System.Globalization;
using AlgorithmsLab3.App.Theory;
using AlgorithmsLab3.Domain.Part3;
using AlgorithmsLab3.Domain.Steps;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlgorithmsLab3.App.ViewModels;

public sealed record PriorityOption(int Value, string Title);

public sealed record JobOption(int Id, string Title);

/// <summary>Часть 3, пример для очереди: очередь печати с приоритетами.</summary>
public partial class PrintQueuePageViewModel : StepPageViewModelBase
{
    private const int MaxJobs = 12;

    private static readonly string[] SampleNames =
    [
        "Курсовая работа", "Чек", "Билеты", "Лабораторная", "Резюме", "Схема", "Справка", "Приказ",
    ];

    private PrintQueue _queue = new(Part3Examples.SampleJobs);
    private int _sampleIndex;

    [ObservableProperty]
    private string _nameText = "Новый документ";

    [ObservableProperty]
    private string _pagesText = "5";

    [ObservableProperty]
    private PriorityOption _selectedPriority;

    [ObservableProperty]
    private JobOption? _selectedJob;

    [ObservableProperty]
    private PrintQueueState? _state;

    [ObservableProperty]
    private IReadOnlyList<LinearView>? _strips;

    [ObservableProperty]
    private string _info = string.Empty;

    public PrintQueuePageViewModel()
    {
        Priorities =
        [
            new PriorityOption(3, "3 — срочно"),
            new PriorityOption(2, "2 — обычный"),
            new PriorityOption(1, "1 — низкий"),
        ];
        _selectedPriority = Priorities[1];

        Theory = TheoryLibrary.PrintQueue;
        Player.IdleTitle = "Очередь печати с приоритетами";
        Player.IdleText = "Добавьте документ с приоритетом: он встанет на своё место по важности. "
            + "Принтер всегда берёт голову очереди, а любое задание можно отменить.";
        Status = "В очереди 4 демонстрационных задания.";
        ShowPlain();
    }

    public IReadOnlyList<PriorityOption> Priorities { get; }

    public ObservableCollection<JobOption> Jobs { get; } = [];

    protected override void OnStepChanged(IAlgoStep? step)
    {
        if (StateOf<PrintQueueState>(step) is { } state)
        {
            State = state;
            Strips = state.Strips;
        }
    }

    [RelayCommand]
    private void Enqueue()
    {
        if (_queue.Count >= MaxJobs)
        {
            Status = $"Для наглядности в очереди не больше {MaxJobs} заданий. Напечатайте или отмените что-нибудь.";
            return;
        }

        if (!int.TryParse(PagesText.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var pages) || pages < 1)
        {
            Status = "Число страниц должно быть целым положительным числом.";
            return;
        }

        try
        {
            Apply(_queue.EnqueueWithSteps(NameText, pages, SelectedPriority.Value));
        }
        catch (ArgumentException exception)
        {
            Status = exception.Message;
        }
    }

    [RelayCommand]
    private void AddSample()
    {
        if (_queue.Count >= MaxJobs)
        {
            Status = $"Для наглядности в очереди не больше {MaxJobs} заданий.";
            return;
        }

        var random = new Random(_sampleIndex * 7919);
        var name = SampleNames[_sampleIndex % SampleNames.Length];
        _sampleIndex++;
        Apply(_queue.EnqueueWithSteps(name, random.Next(1, 30), random.Next(1, 4)));
    }

    [RelayCommand]
    private void PrintNext() => Apply(_queue.PrintNext());

    [RelayCommand]
    private void CancelSelected()
    {
        if (SelectedJob is null)
        {
            Status = "Выберите задание в списке «Отменить задание».";
            return;
        }

        Apply(_queue.Cancel(SelectedJob.Id));
    }

    [RelayCommand]
    private void Reset()
    {
        _queue = new PrintQueue(Part3Examples.SampleJobs);
        _sampleIndex = 0;
        Player.Clear();
        ShowPlain();
        Status = "Очередь сброшена к исходной.";
    }

    private void Apply(IReadOnlyList<AlgoStep<PrintQueueState>> steps)
    {
        Player.Append(steps);
        RefreshJobs();
        Status = $"Действие показано за {steps.Count} шаг(а/ов).";
    }

    private void ShowPlain()
    {
        var snapshot = _queue.Snapshot();
        State = snapshot;
        Strips = snapshot.Strips;
        RefreshJobs();
    }

    private void RefreshJobs()
    {
        var selectedId = SelectedJob?.Id;
        Jobs.Clear();
        foreach (var job in _queue.Jobs)
        {
            Jobs.Add(new JobOption(job.Id, $"#{job.Id} · {job.Name} · {job.Pages} стр. · {job.PriorityName}"));
        }

        SelectedJob = Jobs.FirstOrDefault(option => option.Id == selectedId) ?? Jobs.LastOrDefault();
        Info = $"В очереди: {_queue.Count} · напечатано: {_queue.Printed.Count} · отменено: {_queue.Cancelled.Count}";
    }
}
