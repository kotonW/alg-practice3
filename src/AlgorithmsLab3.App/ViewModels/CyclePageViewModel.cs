using System.Globalization;
using System.Text.RegularExpressions;
using AlgorithmsLab3.App.Theory;
using AlgorithmsLab3.Domain.Applications;
using AlgorithmsLab3.Domain.Steps;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlgorithmsLab3.App.ViewModels;

public partial class CyclePageViewModel : StepPageViewModelBase
{
    [ObservableProperty]
    private string _valuesText = "3 1 4 1 5 9 2 6";

    [ObservableProperty]
    private bool _createCycle = true;

    [ObservableProperty]
    private string _cycleIndexText = "3";

    [ObservableProperty]
    private string _summary = string.Empty;

    [ObservableProperty]
    private FloydStepState? _state;

    public CyclePageViewModel()
    {
        Theory = TheoryLibrary.Floyd;
        Player.IdleTitle = "Постройте список";
        Player.IdleText = "Введите значения узлов, при желании замкните хвост на один из узлов и запустите алгоритм.";
        Run();
    }

    protected override void OnStepChanged(IAlgoStep? step)
    {
        if (StateOf<FloydStepState>(step) is { } state)
        {
            State = state;
        }
    }

    [RelayCommand]
    private void Run()
    {
        try
        {
            var values = ParseValues(ValuesText);
            if (values.Count == 0)
            {
                throw new FormatException("Нужно хотя бы одно целое число.");
            }

            if (values.Count > 30)
            {
                throw new FormatException("Для наглядной визуализации используйте не больше 30 узлов.");
            }

            int? cycleTo = null;
            if (CreateCycle)
            {
                if (!int.TryParse(CycleIndexText, NumberStyles.Integer, CultureInfo.CurrentCulture, out var index))
                {
                    throw new FormatException("Индекс узла для цикла должен быть целым числом.");
                }

                if (index < 0 || index >= values.Count)
                {
                    throw new FormatException($"Индекс должен быть от 0 до {values.Count - 1}.");
                }

                cycleTo = index;
            }

            var steps = FloydStepper.Run(values, cycleTo, out var result);
            Summary = result.HasCycle
                ? $"Цикл есть: вход в узел #{result.CycleStartIndex}, длина цикла {result.CycleLength}, "
                  + $"встреча в узле #{result.MeetingIndex} на итерации {result.Iterations}."
                : $"Цикла нет: заяц дошёл до конца списка за {result.Iterations} итераций.";
            Status = $"Готово: {steps.Count} шагов.";
            Player.Load(steps);
        }
        catch (Exception exception)
        {
            Status = "Ошибка: " + exception.Message;
        }
    }

    [RelayCommand]
    private void RandomExample()
    {
        var random = new Random();
        var count = random.Next(8, 15);
        ValuesText = string.Join(' ', Enumerable.Range(0, count).Select(_ => random.Next(1, 100)));
        CreateCycle = true;
        CycleIndexText = random.Next(0, count).ToString(CultureInfo.CurrentCulture);
        Run();
    }

    [RelayCommand]
    private void LinearExample()
    {
        ValuesText = "10 20 30 40 50 60 70 80";
        CreateCycle = false;
        Run();
    }

    private static IReadOnlyList<int> ParseValues(string text)
    {
        var matches = Regex.Matches(text, @"-?\d+");
        var values = new List<int>(matches.Count);
        foreach (Match match in matches)
        {
            if (!int.TryParse(match.Value, NumberStyles.Integer, CultureInfo.CurrentCulture, out var value))
            {
                throw new FormatException($"Не удалось прочитать число «{match.Value}».");
            }

            values.Add(value);
        }

        return values;
    }
}
