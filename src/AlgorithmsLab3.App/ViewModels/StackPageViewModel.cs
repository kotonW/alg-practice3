using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using AlgorithmsLab3.App.Theory;
using AlgorithmsLab3.Domain.Benchmarks;
using AlgorithmsLab3.Domain.Execution;
using AlgorithmsLab3.Domain.Expressions;
using AlgorithmsLab3.Domain.Steps;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlgorithmsLab3.App.ViewModels;

public enum StackMode
{
    Commands,
    Postfix,
    Infix,
    Benchmarks,
}

public sealed record StackModeOption(StackMode Mode, string Title);

public partial class StackPageViewModel : StepPageViewModelBase
{
    private static readonly string[] Words = ["cat", "dog", "apple", "tree", "stack", "queue", "node", "data"];

    [ObservableProperty]
    private StackModeOption _selectedMode;

    [ObservableProperty]
    private string _commandInput = "3 4 1,56 1,7 1,cat 2 5 4";

    [ObservableProperty]
    private string _postfixInput = "7 8 + 3 2 + /";

    [ObservableProperty]
    private string _infixInput = "2 + 2 * (3 - 1) ^ 2 + sqrt(16)";

    [ObservableProperty]
    private string _resultText = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<LinearView>? _strips;

    [ObservableProperty]
    private string _benchmarkStatus = "Замеры ещё не выполнялись. Будут созданы разные по размеру и составу наборы команд.";

    [ObservableProperty]
    private bool _isBusy;

    public StackPageViewModel()
    {
        Modes =
        [
            new StackModeOption(StackMode.Commands, "Команды стека (input.txt)"),
            new StackModeOption(StackMode.Postfix, "Вычисление постфиксной записи"),
            new StackModeOption(StackMode.Infix, "Инфикс → постфикс (сортировочная станция)"),
            new StackModeOption(StackMode.Benchmarks, "Замеры времени"),
        ];
        _selectedMode = Modes[0];
        Theory = TheoryLibrary.StackCommands;
        RunCurrent();
    }

    public IReadOnlyList<StackModeOption> Modes { get; }

    public ObservableCollection<StackBenchmarkRow> BenchmarkRows { get; } = [];

    public bool IsStepMode => SelectedMode.Mode != StackMode.Benchmarks;

    public bool IsBenchMode => SelectedMode.Mode == StackMode.Benchmarks;

    public bool ShowCommands => SelectedMode.Mode == StackMode.Commands;

    public bool ShowPostfix => SelectedMode.Mode == StackMode.Postfix;

    public bool ShowInfix => SelectedMode.Mode == StackMode.Infix;

    protected override void OnStepChanged(IAlgoStep? step)
    {
        if (StateOf<StripsState>(step) is { } state)
        {
            Strips = state.Strips;
        }
    }

    partial void OnSelectedModeChanged(StackModeOption value)
    {
        OnPropertyChanged(nameof(IsStepMode));
        OnPropertyChanged(nameof(IsBenchMode));
        OnPropertyChanged(nameof(ShowCommands));
        OnPropertyChanged(nameof(ShowPostfix));
        OnPropertyChanged(nameof(ShowInfix));
        RunCurrent();
    }

    [RelayCommand]
    private void RunCurrent()
    {
        switch (SelectedMode.Mode)
        {
            case StackMode.Commands:
                Theory = TheoryLibrary.StackCommands;
                Player.IdleTitle = "Введите команды стека";
                Player.IdleText = "Команды: 1,значение — Push; 2 — Pop; 3 — Top; 4 — isEmpty; 5 — Print.";
                var commandSteps = CommandStepper.Stack(CommandInput, out var hidden);
                ResultText = commandSteps.Count > 0 ? commandSteps[^1].Explanation : string.Empty;
                Status = hidden > 0
                    ? $"Показаны первые {CommandStepper.MaxCommands} команд, ещё {hidden} не показаны пошагово."
                    : $"Готово: {commandSteps.Count} шагов.";
                Player.Load(commandSteps);
                break;

            case StackMode.Postfix:
                Theory = TheoryLibrary.PostfixEvaluation;
                Player.IdleTitle = "Введите постфиксную запись";
                Player.IdleText = "Например: 7 8 + 3 2 + /";
                var postfixSteps = ExpressionStepper.EvaluatePostfix(PostfixInput, out var postfixResult);
                ResultText = postfixResult is null ? "Ошибка в записи — последний шаг объясняет причину." : "Результат: " + postfixResult;
                Status = $"Готово: {postfixSteps.Count} шагов.";
                Player.Load(postfixSteps);
                if (postfixResult is null)
                {
                    Player.GoTo(postfixSteps.Count - 1);
                }

                break;

            case StackMode.Infix:
                Theory = TheoryLibrary.InfixToPostfix;
                Player.IdleTitle = "Введите выражение";
                Player.IdleText = "Например: 2 + 2 * (3 - 1) ^ 2 + sqrt(16)";
                var infixSteps = ExpressionStepper.InfixToResult(InfixInput, out var postfix, out var infixResult);
                ResultText = postfix is null
                    ? "Ошибка в выражении — последний шаг объясняет причину."
                    : $"Постфикс: {postfix}" + (infixResult is null ? string.Empty : $"\nЗначение: {infixResult}");
                Status = $"Готово: {infixSteps.Count} шагов.";
                Player.Load(infixSteps);
                if (postfix is null || infixResult is null)
                {
                    Player.GoTo(infixSteps.Count - 1);
                }

                break;

            default:
                Theory = TheoryLibrary.StackCommands;
                break;
        }
    }

    [RelayCommand]
    private void LoadSample()
    {
        CommandInput = "3 4 1,56 1,7 1,cat 2 5 4";
        SelectedMode = Modes[0];
        RunCurrent();
        Status = "Загружен пример из задания.";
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
        BenchmarkStatus = "Выполняются замеры: создаются файлы, читаются и обрабатываются наборы команд…";
        try
        {
            var rows = await Task.Run(() => BenchmarkRunner.RunStackBenchmarks());
            BenchmarkRows.Clear();
            foreach (var row in rows)
            {
                BenchmarkRows.Add(row);
            }

            BenchmarkStatus =
                $"Готово: {rows.Count} наборов. "
                + "В таблице отдельно показаны чтение файла, выполнение и суммарное время.";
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
        builder.AppendLine("Набор;Описание;Операций;Чтение, мс;Выполнение, мс;Итого, мс;мкс/операция;В стеке;Ошибок");
        foreach (var row in BenchmarkRows)
        {
            builder.Append(Escape(row.Name)).Append(';')
                .Append(Escape(row.Description)).Append(';')
                .Append(row.Operations).Append(';')
                .Append(row.ReadMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(';')
                .Append(row.ExecuteMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(';')
                .Append(row.TotalMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(';')
                .Append(row.MicrosecondsPerOperation.ToString("F3", CultureInfo.InvariantCulture)).Append(';')
                .Append(row.FinalCount).Append(';')
                .Append(row.Errors).AppendLine();
        }

        return builder.ToString();
    }

    private static string Escape(string value) => value.Replace(';', ',');
}
