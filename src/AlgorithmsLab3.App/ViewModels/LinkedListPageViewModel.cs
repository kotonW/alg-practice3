using System.Globalization;
using System.Text.RegularExpressions;
using AlgorithmsLab3.App.Theory;
using AlgorithmsLab3.Domain.Lists;
using AlgorithmsLab3.Domain.Steps;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlgorithmsLab3.App.ViewModels;

/// <summary>Описание одной операции над списком: название, какие параметры нужны и справочник.</summary>
public sealed record ListOperationOption(
    ListOperation Operation,
    string Title,
    string Hint,
    TheoryInfo Theory,
    bool UsesX = false,
    bool UsesE = false,
    bool UsesF = false,
    bool UsesValue = false,
    bool UsesPositions = false,
    bool UsesSecond = false);

public partial class LinkedListPageViewModel : StepPageViewModelBase
{
    private const int MaxListSize = 24;
    private const int MaxSecondSize = 12;

    private readonly IntLinkedList _list = new();

    [ObservableProperty]
    private string _valuesText = "4 7 2 7 9 2 5";

    [ObservableProperty]
    private string _xText = "7";

    [ObservableProperty]
    private string _eText = "2";

    [ObservableProperty]
    private string _fText = "10";

    [ObservableProperty]
    private string _valueText = "6";

    [ObservableProperty]
    private string _firstPositionText = "2";

    [ObservableProperty]
    private string _secondPositionText = "5";

    [ObservableProperty]
    private string _secondListText = "100 200 300";

    [ObservableProperty]
    private string _currentListText = string.Empty;

    [ObservableProperty]
    private ListOperationOption _selectedOperation;

    [ObservableProperty]
    private ListStepState? _listState;

    [ObservableProperty]
    private IReadOnlyList<LinearView>? _strips;

    public LinkedListPageViewModel()
    {
        Operations =
        [
            new ListOperationOption(
                ListOperation.Reverse,
                "Развернуть список",
                "Параметры не нужны.",
                TheoryLibrary.ListReverse),
            new ListOperationOption(
                ListOperation.MoveLastToFront,
                "Последний узел → в начало",
                "Параметры не нужны.",
                TheoryLibrary.ListMoveLast),
            new ListOperationOption(
                ListOperation.MoveFirstToEnd,
                "Первый узел → в конец",
                "Параметры не нужны.",
                TheoryLibrary.ListMoveFirst),
            new ListOperationOption(
                ListOperation.CountDistinct,
                "Сколько различных значений",
                "Параметры не нужны. Список не меняется.",
                TheoryLibrary.ListDistinct),
            new ListOperationOption(
                ListOperation.RemoveNonUnique,
                "Удалить повторы (оставить первые)",
                "Параметры не нужны.",
                TheoryLibrary.ListRemoveNonUnique),
            new ListOperationOption(
                ListOperation.InsertSelfAfter,
                "Вставить копию списка после первого x",
                "Нужно значение x.",
                TheoryLibrary.ListInsertSelf,
                UsesX: true),
            new ListOperationOption(
                ListOperation.InsertSorted,
                "Вставить в упорядоченный список",
                "Нужно вставляемое значение. Список должен быть упорядочен по неубыванию.",
                TheoryLibrary.ListInsertSorted,
                UsesValue: true),
            new ListOperationOption(
                ListOperation.RemoveAll,
                "Удалить все вхождения E",
                "Нужно значение E.",
                TheoryLibrary.ListRemoveAll,
                UsesE: true),
            new ListOperationOption(
                ListOperation.InsertBefore,
                "Вставить F перед первым E",
                "Нужны значения E (перед чем) и F (что вставить).",
                TheoryLibrary.ListInsertBefore,
                UsesE: true,
                UsesF: true),
            new ListOperationOption(
                ListOperation.Append,
                "Дописать второй список в конец",
                "Нужен второй список значений.",
                TheoryLibrary.ListAppend,
                UsesSecond: true),
            new ListOperationOption(
                ListOperation.SplitByFirst,
                "Разбить на два списка по x",
                "Нужно значение x. Исходный список не меняется.",
                TheoryLibrary.ListSplit,
                UsesX: true),
            new ListOperationOption(
                ListOperation.Double,
                "Удвоить список",
                "Параметры не нужны.",
                TheoryLibrary.ListDouble),
            new ListOperationOption(
                ListOperation.SwapPositions,
                "Поменять местами два узла",
                "Нужны две позиции (нумерация с 1).",
                TheoryLibrary.ListSwap,
                UsesPositions: true),
        ];
        _selectedOperation = Operations[0];
        Theory = _selectedOperation.Theory;
        Player.IdleTitle = "Выберите операцию";
        Player.IdleText = "Задайте список, выберите алгоритм из выпадающего списка и нажмите «Показать по шагам».";

        _list.Replace(ParseValues(ValuesText));
        Refresh();
        Status = "Список задан. Выберите операцию и запустите.";
    }

    public IReadOnlyList<ListOperationOption> Operations { get; }

    public bool ShowX => SelectedOperation.UsesX;

    public bool ShowE => SelectedOperation.UsesE;

    public bool ShowF => SelectedOperation.UsesF;

    public bool ShowValue => SelectedOperation.UsesValue;

    public bool ShowPositions => SelectedOperation.UsesPositions;

    public bool ShowSecond => SelectedOperation.UsesSecond;

    public string OperationHint => SelectedOperation.Hint;

    protected override void OnStepChanged(IAlgoStep? step)
    {
        if (StateOf<ListStepState>(step) is { } state)
        {
            ListState = state;
            Strips = state.Strips;
        }
    }

    partial void OnSelectedOperationChanged(ListOperationOption value)
    {
        Theory = value.Theory;
        OnPropertyChanged(nameof(ShowX));
        OnPropertyChanged(nameof(ShowE));
        OnPropertyChanged(nameof(ShowF));
        OnPropertyChanged(nameof(ShowValue));
        OnPropertyChanged(nameof(ShowPositions));
        OnPropertyChanged(nameof(ShowSecond));
        OnPropertyChanged(nameof(OperationHint));
    }

    [RelayCommand]
    private void ApplyValues()
    {
        try
        {
            var values = ParseValues(ValuesText);
            _list.Replace(values);
            Refresh();
            Status = values.Count == 0 ? "Список пуст." : $"Список задан: {values.Count} узл(а/ов).";
        }
        catch (Exception exception)
        {
            Status = "Ошибка: " + exception.Message;
        }
    }

    [RelayCommand]
    private void LoadSample()
    {
        ValuesText = "4 7 2 7 9 2 5";
        ApplyValues();
    }

    [RelayCommand]
    private void RandomList()
    {
        var random = new Random();
        var count = random.Next(6, 11);
        ValuesText = string.Join(' ', Enumerable.Range(0, count).Select(_ => random.Next(1, 10)));
        ApplyValues();
    }

    [RelayCommand]
    private void ClearList()
    {
        ValuesText = string.Empty;
        ApplyValues();
    }

    [RelayCommand]
    private void RunOperation()
    {
        try
        {
            var values = _list.ToList();
            if (values.Count > MaxListSize)
            {
                throw new FormatException(
                    $"Для пошаговой визуализации возьмите не больше {MaxListSize} узлов (сейчас {values.Count}).");
            }

            var option = SelectedOperation;
            var args = BuildArgs(option, values.Count);
            var steps = ListStepper.Steps(option.Operation, values, args);
            Player.Load(steps);
            var changed = ListStepper.Apply(_list, option.Operation, args);
            Refresh(keepSteps: true);
            Status = changed
                ? $"Операция показана за {steps.Count} шагов. Список обновлён."
                : $"Операция показана за {steps.Count} шагов. Список не изменился.";
        }
        catch (Exception exception)
        {
            Status = "Ошибка: " + exception.Message;
        }
    }

    public void LoadValuesFromFile(string text, string fileName)
    {
        // Для «дописать список E» файл может содержать два списка: первая строка — L, вторая — E.
        var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        if (SelectedOperation.Operation == ListOperation.Append && lines.Length >= 2)
        {
            SecondListText = lines[1];
            ValuesText = lines[0];
            ApplyValues();
            Status = $"Из файла «{fileName}» прочитаны оба списка: L ({_list.Count} узл.) и E.";
            return;
        }

        ValuesText = text;
        ApplyValues();
        Status = $"Загружен файл «{fileName}»: {_list.Count} узл(а/ов).";
    }

    public void LoadSecondListFromFile(string text, string fileName)
    {
        try
        {
            var values = ParseValues(text);
            if (values.Count == 0)
            {
                throw new FormatException("В файле нет целых чисел.");
            }

            SecondListText = string.Join(' ', values);
            Status = $"Второй список (E) прочитан из файла «{fileName}»: {values.Count} знач.";
        }
        catch (Exception exception)
        {
            Status = "Ошибка чтения файла: " + exception.Message;
        }
    }

    private ListOperationArgs BuildArgs(ListOperationOption option, int count)
    {
        var args = new ListOperationArgs();
        if (option.UsesX)
        {
            args = args with { X = ParseInt(XText, "x") };
        }

        if (option.UsesE)
        {
            args = args with { E = ParseInt(EText, "E") };
        }

        if (option.UsesF)
        {
            args = args with { F = ParseInt(FText, "F") };
        }

        if (option.UsesValue)
        {
            args = args with { Value = ParseInt(ValueText, "значение") };
        }

        if (option.UsesPositions)
        {
            var first = ParseInt(FirstPositionText, "позиция 1");
            var second = ParseInt(SecondPositionText, "позиция 2");
            if (first < 1 || second < 1 || first > count || second > count)
            {
                throw new FormatException($"Позиции должны быть от 1 до {count}.");
            }

            if (first == second)
            {
                throw new FormatException("Позиции должны быть разными.");
            }

            args = args with { FirstPosition = first, SecondPosition = second };
        }

        if (option.UsesSecond)
        {
            var second = ParseValues(SecondListText);
            if (second.Count == 0)
            {
                throw new FormatException("Второй список пуст — дописывать нечего.");
            }

            if (second.Count > MaxSecondSize)
            {
                throw new FormatException($"Во втором списке не больше {MaxSecondSize} значений.");
            }

            args = args with { Second = second };
        }

        return args;
    }

    private void Refresh(bool keepSteps = false)
    {
        var values = _list.ToList();
        ValuesText = string.Join(' ', values);
        CurrentListText = _list.Describe();
        if (!keepSteps)
        {
            Player.Clear();
            ListState = ListStepper.Snapshot(values);
            Strips = null;
        }
    }

    private static int ParseInt(string text, string name)
    {
        if (!int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var value))
        {
            throw new FormatException($"Параметр «{name}» должен быть целым числом.");
        }

        return value;
    }

    private static IReadOnlyList<int> ParseValues(string text)
    {
        var matches = Regex.Matches(text ?? string.Empty, @"-?\d+");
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
