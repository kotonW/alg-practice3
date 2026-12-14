using AlgorithmsLab3.Domain.Queues;
using AlgorithmsLab3.Domain.Stacks;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.Domain.Execution;

/// <summary>
/// Пошаговое выполнение команд из input.txt для стека и очереди. Логика команд та же, что у
/// <see cref="StackCommandRunner"/> и <see cref="QueueCommandRunner"/>, но каждая команда превращается в шаг
/// с объяснением того, что происходит внутри связного списка.
/// </summary>
public static class CommandStepper
{
    /// <summary>Максимум команд, для которых строятся шаги (остальные просто не показываются).</summary>
    public const int MaxCommands = 300;

    private static string Show(string value) => value;

    public static IReadOnlyList<AlgoStep<StripsState>> Stack(string? input, out int hiddenCommands)
    {
        var rec = new StepRecorder<StripsState>();
        var tokens = CommandInput.Tokenize(input);
        var stack = new LinkedStack<string>();
        hiddenCommands = Math.Max(0, tokens.Count - MaxCommands);

        StripsState Snap(string? returned = null, int? highlight = null, CellRole role = CellRole.Active)
        {
            var bottomToTop = stack.Snapshot().Reverse().ToList();
            var strips = new List<LinearView>
            {
                LinearView.StackOf("Стек (основание — слева, вершина — справа)", bottomToTop, highlight ?? (bottomToTop.Count - 1), role),
            };
            if (returned is not null)
            {
                strips.Add(LinearView.SequenceOf("Результат команды", [returned], 0, CellRole.New));
            }

            return new StripsState(strips);
        }

        rec.Add(
            StepKind.Info,
            "Стек: «последним пришёл — первым вышел»",
            "Стек — как стопка тарелок: положить можно только сверху и взять тоже только сверху. "
            + "Наш стек хранится в цепочке узлов (связном списке): каждый узел знает значение и ссылку на узел под собой, "
            + "а сам стек помнит только верхний узел. Команды: 1,значение — Push, 2 — Pop, 3 — Top, 4 — isEmpty, 5 — Print.",
            Snap());

        var shown = 0;
        foreach (var command in tokens)
        {
            if (shown >= MaxCommands)
            {
                break;
            }

            shown++;
            var prefix = $"Команда {shown}: «{command}» — ";

            if (command.StartsWith("1,", StringComparison.Ordinal))
            {
                var value = command[2..];
                if (value.Length == 0)
                {
                    rec.Add(StepKind.Error, prefix + "Push без значения", "После «1,» должно стоять значение, которое нужно положить в стек.", Snap());
                    continue;
                }

                stack.Push(value);
                rec.Add(
                    StepKind.Action,
                    prefix + $"Push({Show(value)})",
                    $"Кладём «{value}» на вершину. Внутри: создаётся новый узел со значением «{value}», его ссылка Next "
                    + "указывает на прежний верхний узел, а вершина стека теперь указывает на новый узел. "
                    + $"Размер стека — {stack.Count}. Операция выполняется за O(1): ничего не сдвигается.",
                    Snap(null, null, CellRole.New));
            }
            else if (command == "1")
            {
                rec.Add(StepKind.Error, prefix + "Push без значения", "Для Push значение пишется через запятую: 1,56.", Snap());
            }
            else if (command == "2")
            {
                if (stack.TryPop(out var value))
                {
                    rec.Add(
                        StepKind.Action,
                        prefix + $"Pop() → {Show(value)}",
                        $"Снимаем верхний элемент «{value}» и возвращаем его. Внутри: вершина стека переходит на следующий "
                        + $"узел (тот, что лежал под снятым). В стеке осталось {stack.Count}. Это тоже O(1).",
                        Snap(value));
                }
                else
                {
                    rec.Add(
                        StepKind.Error,
                        prefix + "Pop() на пустом стеке",
                        "Снимать нечего: стек пуст. Хороший стек должен сообщить об этом, а не «упасть». Команда пропущена.",
                        Snap());
                }
            }
            else if (command == "3")
            {
                if (stack.TryTop(out var value))
                {
                    rec.Add(
                        StepKind.Info,
                        prefix + $"Top() → {Show(value)}",
                        $"Смотрим на верхний элемент «{value}», не снимая его. Стек не изменился.",
                        Snap(value));
                }
                else
                {
                    rec.Add(StepKind.Error, prefix + "Top() на пустом стеке", "Смотреть не на что: стек пуст.", Snap());
                }
            }
            else if (command == "4")
            {
                rec.Add(
                    StepKind.Info,
                    prefix + $"isEmpty() → {(stack.IsEmpty ? "true" : "false")}",
                    stack.IsEmpty
                        ? "Вершины нет (ссылка на верхний узел пуста) — стек пуст."
                        : $"У стека есть верхний узел — он не пуст, элементов: {stack.Count}.",
                    Snap());
            }
            else if (command == "5")
            {
                rec.Add(
                    StepKind.Info,
                    prefix + $"Print() → {stack.Print()}",
                    "Печать идёт от вершины к основанию: проходим цепочку узлов по ссылкам Next. Стек при этом не меняется.",
                    Snap());
            }
            else
            {
                rec.Add(
                    StepKind.Error,
                    prefix + "неизвестная команда",
                    "Допустимые команды: 1,значение; 2; 3; 4; 5. Эту команду пропускаем.",
                    Snap());
            }
        }

        rec.Add(
            StepKind.Result,
            "Все команды выполнены",
            $"Итоговое состояние стека (от вершины к основанию): {stack.Print()}."
            + (hiddenCommands > 0
                ? $" Ещё {hiddenCommands} команд(ы) во входных данных не показаны пошагово, чтобы журнал оставался читаемым."
                : string.Empty),
            Snap());
        return rec.ToList();
    }

    public static IReadOnlyList<AlgoStep<StripsState>> Queue(string? input, out int hiddenCommands)
    {
        var rec = new StepRecorder<StripsState>();
        var tokens = CommandInput.Tokenize(input);
        var own = new LinkedQueue<string>();
        var standard = new StandardQueueAdapter<string>();
        hiddenCommands = Math.Max(0, tokens.Count - MaxCommands);

        StripsState Snap(string? returned = null, bool grew = false)
        {
            var ownItems = own.Snapshot();
            var standardItems = standard.Snapshot();
            var strips = new List<LinearView>
            {
                LinearView.QueueOf(
                    "Своя очередь на связном списке (слева — голова, справа — хвост)",
                    ownItems,
                    grew && ownItems.Count > 0 ? ownItems.Count - 1 : ownItems.Count > 0 ? 0 : null,
                    grew ? CellRole.New : CellRole.Active),
                LinearView.QueueOf(
                    "Стандартный Queue<T> (для сравнения)",
                    standardItems,
                    grew && standardItems.Count > 0 ? standardItems.Count - 1 : standardItems.Count > 0 ? 0 : null,
                    grew ? CellRole.New : CellRole.Active),
            };
            if (returned is not null)
            {
                strips.Add(LinearView.SequenceOf("Результат команды", [returned], 0, CellRole.New));
            }

            return new StripsState(strips);
        }

        rec.Add(
            StepKind.Info,
            "Очередь: «первым пришёл — первым вышел»",
            "Очередь — как очередь в кассу: встают в конец, обслуживают с начала. Наша очередь — цепочка узлов с двумя "
            + "указателями: head (начало, откуда берём) и tail (конец, куда добавляем). Благодаря tail добавление не "
            + "требует обхода всей цепочки. Каждую команду выполняем сразу в двух реализациях и сравниваем результаты.",
            Snap());

        var shown = 0;
        foreach (var command in tokens)
        {
            if (shown >= MaxCommands)
            {
                break;
            }

            shown++;
            var prefix = $"Команда {shown}: «{command}» — ";

            if (command.StartsWith("1,", StringComparison.Ordinal))
            {
                var value = command[2..];
                if (value.Length == 0)
                {
                    rec.Add(StepKind.Error, prefix + "Enqueue без значения", "После «1,» должно стоять значение.", Snap());
                    continue;
                }

                var wasEmpty = own.IsEmpty;
                own.Enqueue(value);
                standard.Enqueue(value);
                rec.Add(
                    StepKind.Action,
                    prefix + $"Enqueue({Show(value)})",
                    wasEmpty
                        ? $"Очередь была пуста: новый узел «{value}» становится и началом (head), и концом (tail)."
                        : $"Создаём узел «{value}». Ссылка Next прежнего хвоста указывает на него, и tail переходит на "
                          + $"новый узел. В очереди элементов: {own.Count}. Всё за O(1).",
                    Snap(null, true));
            }
            else if (command == "1")
            {
                rec.Add(StepKind.Error, prefix + "Enqueue без значения", "Значение пишется через запятую: 1,56.", Snap());
            }
            else if (command == "2")
            {
                var ownOk = own.TryDequeue(out var ownValue);
                var standardOk = standard.TryDequeue(out var standardValue);
                if (ownOk && standardOk)
                {
                    var same = ownValue == standardValue;
                    rec.Add(
                        same ? StepKind.Action : StepKind.Error,
                        prefix + $"Dequeue() → {Show(ownValue)}",
                        $"Забираем элемент с начала очереди: «{ownValue}». Внутри head переходит на следующий узел; "
                        + "если элементов не осталось, tail тоже сбрасывается в пусто. "
                        + (same
                            ? "Стандартная очередь вернула то же самое."
                            : $"ВНИМАНИЕ: стандартная очередь вернула «{standardValue}» — реализации разошлись!"),
                        Snap(ownValue));
                }
                else
                {
                    rec.Add(
                        StepKind.Error,
                        prefix + "Dequeue() на пустой очереди",
                        "Забирать нечего: очередь пуста. Обе реализации сообщили об этом.",
                        Snap());
                }
            }
            else if (command == "3")
            {
                var ownOk = own.TryPeek(out var ownValue);
                standard.TryPeek(out _);
                if (ownOk)
                {
                    rec.Add(
                        StepKind.Info,
                        prefix + $"Peek() → {Show(ownValue)}",
                        $"Смотрим на первый элемент «{ownValue}», не извлекая его. Очередь не меняется.",
                        Snap(ownValue));
                }
                else
                {
                    rec.Add(StepKind.Error, prefix + "Peek() на пустой очереди", "Смотреть не на что: очередь пуста.", Snap());
                }
            }
            else if (command == "4")
            {
                rec.Add(
                    StepKind.Info,
                    prefix + $"isEmpty() → {(own.IsEmpty ? "true" : "false")}",
                    own.IsEmpty ? "Указателя на начало нет — очередь пуста." : $"Начало очереди есть — она не пуста ({own.Count}).",
                    Snap());
            }
            else if (command == "5")
            {
                rec.Add(
                    StepKind.Info,
                    prefix + $"Print() → {own.Print()}",
                    "Печать идёт от начала к концу по ссылкам Next. Очередь не меняется.",
                    Snap());
            }
            else
            {
                rec.Add(StepKind.Error, prefix + "неизвестная команда", "Допустимые команды: 1,значение; 2; 3; 4; 5.", Snap());
            }
        }

        var match = own.Print() == standard.Print();
        rec.Add(
            match ? StepKind.Result : StepKind.Error,
            "Все команды выполнены",
            $"Итог очереди (от начала к концу): {own.Print()}. "
            + (match ? "Обе реализации пришли к одинаковому состоянию." : "Состояния реализаций различаются!")
            + (hiddenCommands > 0
                ? $" Ещё {hiddenCommands} команд(ы) не показаны пошагово."
                : string.Empty),
            Snap());
        return rec.ToList();
    }
}
