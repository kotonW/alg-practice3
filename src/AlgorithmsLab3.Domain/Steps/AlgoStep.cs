namespace AlgorithmsLab3.Domain.Steps;

/// <summary>Тип шага: нужен интерфейсу, чтобы раскрасить журнал.</summary>
public enum StepKind
{
    /// <summary>Пояснение или подготовка.</summary>
    Info,

    /// <summary>Обычное действие алгоритма.</summary>
    Action,

    /// <summary>Успешное «посещение», «вставка», «находка».</summary>
    Visit,

    /// <summary>Пропуск, отказ, «ничего не делаем».</summary>
    Skip,

    /// <summary>Итог работы алгоритма.</summary>
    Result,

    /// <summary>Ошибка во входных данных.</summary>
    Error,
}

/// <summary>Один шаг работы алгоритма, не зависящий от типа визуального состояния.</summary>
public interface IAlgoStep
{
    StepKind Kind { get; }

    string Title { get; }

    string Explanation { get; }

    object? StateObject { get; }
}

/// <summary>
/// Шаг алгоритма: что происходит (<see cref="Title"/>), подробное объяснение для новичка
/// (<see cref="Explanation"/>) и снимок состояния структуры после шага (<see cref="State"/>).
/// </summary>
public sealed record AlgoStep<TState>(StepKind Kind, string Title, string Explanation, TState State) : IAlgoStep
{
    object? IAlgoStep.StateObject => State;
}

/// <summary>Накопитель шагов.</summary>
public sealed class StepRecorder<TState>
{
    private readonly List<AlgoStep<TState>> _steps = [];

    public int Count => _steps.Count;

    public void Add(StepKind kind, string title, string explanation, TState state) =>
        _steps.Add(new AlgoStep<TState>(kind, title, explanation, state));

    public IReadOnlyList<AlgoStep<TState>> ToList() => _steps;
}
