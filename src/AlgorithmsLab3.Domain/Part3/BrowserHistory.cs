using AlgorithmsLab3.Domain.Stacks;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.Domain.Part3;

/// <summary>Снимок истории браузера: два стека (оба — от основания к вершине) и текущая страница.</summary>
public sealed record BrowserState(
    IReadOnlyList<string> Back,
    string? Current,
    IReadOnlyList<string> Forward,
    CellRole BackTopRole,
    CellRole CurrentRole,
    CellRole ForwardTopRole,
    bool ForwardRemoved,
    string Caption);

/// <summary>
/// Пример применения стека: история браузера на ДВУХ стеках. «Назад» хранит посещённые раньше страницы,
/// «Вперёд» — страницы, с которых мы вернулись. Текущая страница лежит отдельно.
/// </summary>
public sealed class BrowserHistory
{
    private readonly LinkedStack<string> _back = new();
    private readonly LinkedStack<string> _forward = new();
    private string? _current;

    public string? Current => _current;

    public bool CanGoBack => !_back.IsEmpty;

    public bool CanGoForward => !_forward.IsEmpty;

    public IReadOnlyList<string> BackPages => _back.Snapshot().Reverse().ToList();

    public IReadOnlyList<string> ForwardPages => _forward.Snapshot().Reverse().ToList();

    public BrowserState Snapshot() => Snap();

    private BrowserState Snap(
        bool showCurrent = true,
        CellRole backTop = CellRole.Normal,
        CellRole currentRole = CellRole.Normal,
        CellRole forwardTop = CellRole.Normal,
        bool forwardRemoved = false,
        string caption = "") =>
        new(
            _back.Snapshot().Reverse().ToList(),
            showCurrent ? _current : null,
            _forward.Snapshot().Reverse().ToList(),
            backTop,
            currentRole,
            forwardTop,
            forwardRemoved,
            caption);

    private static AlgoStep<BrowserState> Step(StepKind kind, string title, string text, BrowserState state) =>
        new(kind, title, text, state);

    public IReadOnlyList<AlgoStep<BrowserState>> Visit(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            throw new ArgumentException("Введите адрес страницы.", nameof(url));
        }

        url = url.Trim();
        var steps = new List<AlgoStep<BrowserState>>();
        var previous = _current;

        steps.Add(Step(
            StepKind.Info,
            $"Переход по ссылке: {url}",
            "Когда вы открываете НОВУЮ страницу, браузер делает три вещи: убирает текущую страницу в историю «Назад», "
            + "очищает «Вперёд» (прежняя ветка истории больше не имеет смысла) и показывает новую страницу.",
            Snap(true, CellRole.Normal, CellRole.Active, CellRole.Normal, false, "новая страница")));

        if (previous is not null)
        {
            _back.Push(previous);
            steps.Add(Step(
                StepKind.Action,
                $"«{previous}» → в стек «Назад»",
                $"Push: текущая страница «{previous}» ложится на вершину стека «Назад». Чтобы вернуться, мы просто снимем её "
                + "оттуда (последней посещённой — первой возвращаемся: это и есть правило LIFO).",
                Snap(false, CellRole.New, CellRole.Normal, CellRole.Normal, false, "страница ушла в «Назад»")));
        }

        if (!_forward.IsEmpty)
        {
            var forwardBefore = _forward.Count;
            steps.Add(Step(
                StepKind.Skip,
                $"Очищаем «Вперёд» ({forwardBefore} стр.)",
                "Раз вы пошли по новой ссылке, ветка «вперёд» исчезает: если вернуться назад и открыть другую страницу, "
                + "прежние «вперёд»-страницы стали бы недостижимыми. Поэтому стек «Вперёд» опустошается — Pop, пока не опустеет.",
                Snap(false, CellRole.Normal, CellRole.Normal, CellRole.Removed, true, "«Вперёд» сбрасывается")));
            while (_forward.TryPop(out _))
            {
            }
        }

        _current = url;
        steps.Add(Step(
            StepKind.Result,
            $"Открыта страница {url}",
            $"Новая страница стала текущей. Теперь в «Назад» — {_back.Count} стр., в «Вперёд» — {_forward.Count} стр. "
            + "Каждая операция стека — O(1), поэтому переход не замедляется, сколько бы страниц ни было в истории.",
            Snap(true, CellRole.Normal, CellRole.New, CellRole.Normal, false, string.Empty)));
        return steps;
    }

    public IReadOnlyList<AlgoStep<BrowserState>> GoBack()
    {
        if (_current is null || _back.IsEmpty)
        {
            return
            [
                Step(
                    StepKind.Skip,
                    "Назад нельзя",
                    "Стек «Назад» пуст: до текущей страницы вы нигде не были. В браузере в таком случае кнопка «Назад» неактивна. "
                    + "Pop из пустого стека — ошибка, поэтому перед ним проверяют isEmpty().",
                    Snap()),
            ];
        }

        var steps = new List<AlgoStep<BrowserState>>();
        var leaving = _current;
        _forward.Push(leaving);
        steps.Add(Step(
            StepKind.Action,
            $"«{leaving}» → в стек «Вперёд»",
            $"Страницу, с которой уходим, нужно запомнить, чтобы можно было вернуться «вперёд»: Push в стек «Вперёд» "
            + $"(сейчас «{leaving}» на его вершине).",
            Snap(false, CellRole.Normal, CellRole.Normal, CellRole.New, false, "уходим со страницы")));

        _back.TryPop(out var page);
        _current = page;
        steps.Add(Step(
            StepKind.Result,
            $"Назад: открыта {page}",
            $"Pop из «Назад» вернул «{page}» — это была последняя посещённая раньше страница. Она стала текущей. "
            + $"Теперь в «Назад» — {_back.Count} стр., в «Вперёд» — {_forward.Count} стр.",
            Snap(true, CellRole.Normal, CellRole.New, CellRole.Normal, false, string.Empty)));
        return steps;
    }

    public IReadOnlyList<AlgoStep<BrowserState>> GoForward()
    {
        if (_current is null || _forward.IsEmpty)
        {
            return
            [
                Step(
                    StepKind.Skip,
                    "Вперёд нельзя",
                    "Стек «Вперёд» пуст: вы не возвращались назад (или после возврата открыли новую страницу, и «Вперёд» очистился). "
                    + "Кнопка «Вперёд» неактивна.",
                    Snap()),
            ];
        }

        var steps = new List<AlgoStep<BrowserState>>();
        var leaving = _current;
        _back.Push(leaving);
        steps.Add(Step(
            StepKind.Action,
            $"«{leaving}» → в стек «Назад»",
            $"Текущую страницу «{leaving}» кладём в «Назад»: к ней можно будет снова вернуться.",
            Snap(false, CellRole.New, CellRole.Normal, CellRole.Normal, false, "уходим со страницы")));

        _forward.TryPop(out var page);
        _current = page;
        steps.Add(Step(
            StepKind.Result,
            $"Вперёд: открыта {page}",
            $"Pop из «Вперёд» вернул «{page}» — страницу, с которой мы раньше вернулись назад. Она снова текущая. "
            + $"В «Назад» — {_back.Count} стр., в «Вперёд» — {_forward.Count} стр.",
            Snap(true, CellRole.Normal, CellRole.New, CellRole.Normal, false, string.Empty)));
        return steps;
    }
}
