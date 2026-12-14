using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using AlgorithmsLab3.App.Theory;
using AlgorithmsLab3.Domain.Benchmarks;
using AlgorithmsLab3.Domain.Execution;
using AlgorithmsLab3.Domain.Steps;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlgorithmsLab3.App.ViewModels;

public enum QueueMode
{
    Commands,
    Benchmarks,
}

public sealed record QueueModeOption(QueueMode Mode, string Title);

public partial class QueuePageViewModel : StepPageViewModelBase
{
    private static readonly string[] Words = ["cat", "dog", "apple", "tree", "stack", "queue", "node", "data"];

    [ObservableProperty]
    private QueueModeOption _selectedMode;

    [ObservableProperty]
    private string _commandInput = "1,10 1,20 1,30 3 2 5 4 2 2 2 4";

    [ObservableProperty]
    private string _resultText = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<LinearView>? _strips;

    [ObservableProperty]
    private string _benchmarkStatus = "Замеры ещё не выполнялись. Для каждого набора команд сравниваются две реализации очереди.";

    [ObservableProperty]
    private bool _isBusy;

    public QueuePageViewModel()
    {
        Modes =
        [
            new QueueModeOption(QueueMode.Commands, "Команды очереди (input.txt)"),
            new QueueModeOption(QueueMode.Benchmarks, "Замеры: список и Queue<T>"),
        ];
        _selectedMode = Modes[0];
        Theory = TheoryLibrary.QueueCommands;
        RunCurrent();
    }

    public IReadOnlyList<QueueModeOption> Modes { get; }

    public ObservableCollection<QueueBenchmarkRow> BenchmarkRows { get; } = [];

    public bool IsStepMode => SelectedMode.Mode == QueueMode.Commands;

    public bool IsBenchMode => SelectedMode.Mode == QueueMode.Benchmarks;

    protected override void OnStepChanged(IAlgoStep? step)
    {
        if (StateOf<StripsState>(step) is { } state)
        {
            Strips = state.Strips;
        }
    }

    partial void OnSelectedModeChanged(QueueModeOption value)
    {
        OnPropertyChanged(nameof(IsStepMode));
        OnPropertyChanged(nameof(IsBenchMode));
        RunCurrent();
    }

    [RelayCommand]
    private void RunCurrent()
    {
        Theory = TheoryLibrary.QueueCommands;
        if (SelectedMode.Mode != QueueMode.Commands)
        {
            return;
        }

        Player.IdleTitle = "Введите команды очереди";
        Player.IdleText = "Команды: 1,значение — Enqueue; 2 — Dequeue; 3 — Peek; 4 — isEmpty; 5 — Print.";
        var steps = CommandStepper.Queue(CommandInput, out var hidden);
        ResultText = steps.Count > 0 ? steps[^1].Explanation : string.Empty;
        Status = hidden > 0
            ? $"Показаны первые {CommandStepper.MaxCommands} команд, ещё {hidden} не показаны пошагово."
            : $"Готово: {steps.Count} шагов.";
        Player.Load(steps);
    }

    [RelayCommand]
    private void LoadSample()
    {
        CommandInput = "1,10 1,20 1,30 3 2 5 4 2 2 2 4";
        SelectedMode = Modes[0];
        RunCurrent();
        Status = "Загружен пример.";
    }

    [RelayCommand]
    private void GenerateRandom()
    {
        var random = new Random();
        var builder = new StringBuilder("1,start 1,42 ");
        var count = random.Next(20, 40);
        for (var index = 0; index < count; index++)
        {
            var command = random.Next(1, 6);
            if (command == 1)
            {
                var value = random.Next(4) == 0
                    ? Words[random.Next(Words.Length)]
                    : random.Next(1, 1000).ToString(CultureInfo.InvariantCulture);
                builder.Append("1,").Append(value);
            }
            else
            {
                builder.Append(command.ToString(CultureInfo.InvariantCulture));
            }

            builder.Append(' ');
        }

        CommandInput = builder.ToString().TrimEnd();
        SelectedMode = Modes[0];
        RunCurrent();
        Status = "Сгенерирован случайный набор команд.";
    }

    [RelayCommand]
    private async Task RunBenchmarksAsync()
    {
        IsBusy = true;
        BenchmarkStatus = "Выполняются замеры для двух реализаций очереди…";
        try
        {
            var rows = await Task.Run(() => BenchmarkRunner.RunQueueBenchmarks());
            BenchmarkRows.Clear();
            foreach (var row in rows)
            {
                BenchmarkRows.Add(row);
            }

            BenchmarkStatus =
                $"Готово: {rows.Count} наборов. "
                + "Наборы 20 000 имеют одинаковую длину, но разный состав операций.";
        }
        catch (Exception exception)
        {
            BenchmarkStatus = "Ошибка замеров: " + exception.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void LoadCommandsFromFile(string text, string fileName)
    {
        CommandInput = text;
        SelectedMode = Modes[0];
        RunCurrent();
        Status = $"Загружен файл «{fileName}».";
    }

    public string BuildBenchmarkCsv()
    {
        var builder = new StringBuilder();
        builder.AppendLine(
            "Набор;Группа;Описание;Операций;Список: чтение, мс;Список: выполнение, мс;Список: итого, мс;"
            + "Queue: чтение, мс;Queue: выполнение, мс;Queue: итого, мс;Отношение;Разница, %;Совпадение");
        foreach (var row in BenchmarkRows)
        {
            builder.Append(Escape(row.Name)).Append(';')
                .Append(Escape(row.Group)).Append(';')
                .Append(Escape(row.Description)).Append(';')
                .Append(row.Operations).Append(';')
                .Append(row.LinkedReadMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(';')
                .Append(row.LinkedExecuteMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(';')
                .Append(row.LinkedTotalMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(';')
                .Append(row.StandardReadMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(';')
                .Append(row.StandardExecuteMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(';')
                .Append(row.StandardTotalMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(';')
                .Append(row.Ratio.ToString("F4", CultureInfo.InvariantCulture)).Append(';')
                .Append(row.DifferencePercent.ToString("F2", CultureInfo.InvariantCulture)).Append(';')
                .Append(row.ResultsMatch ? "да" : "нет").AppendLine();
        }

        return builder.ToString();
    }

    private static string Escape(string value) => value.Replace(';', ',');
}
