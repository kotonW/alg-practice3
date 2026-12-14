using System.Globalization;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.Domain.Lists;

public enum ListOperation
{
    Reverse,
    MoveLastToFront,
    MoveFirstToEnd,
    CountDistinct,
    RemoveNonUnique,
    InsertSelfAfter,
    InsertSorted,
    RemoveAll,
    InsertBefore,
    Append,
    SplitByFirst,
    Double,
    SwapPositions,
}

/// <summary>Параметры операций над списком. Позиции — с единицы (как в интерфейсе).</summary>
public sealed record ListOperationArgs(
    int X = 0,
    int E = 0,
    int F = 0,
    int Value = 0,
    int FirstPosition = 1,
    int SecondPosition = 2,
    IReadOnlyList<int>? Second = null);

/// <summary>Одна ячейка (узел) списка на рисунке. <see cref="Next"/> — индекс ячейки, на которую указывает ссылка, или -1.</summary>
public sealed record ListCellViz(int Uid, string Text, int Next, CellRole Role, IReadOnlyList<string> Pointers);

/// <summary>Один ряд узлов (один список). <see cref="HeadIndex"/> = -1, если head указывает в null.</summary>
public sealed record ListRowViz(string Title, IReadOnlyList<ListCellViz> Cells, int HeadIndex);

public sealed record ListStepState(IReadOnlyList<ListRowViz> Rows, IReadOnlyList<LinearView> Strips);

/// <summary>
/// Пошаговые версии 13 алгоритмов над односвязным списком. Работают на модели из узлов и ссылок
/// (<c>Next</c>), поэтому на рисунке видно, как именно перестраиваются ссылки.
/// </summary>
public static class ListStepper
{
    private sealed class SNode
    {
        public int Uid;
        public int Value;
        public SNode? Next;
    }

    private sealed class Ctx
    {
        private int _next = 1;

        public SNode New(int value) => new() { Uid = _next++, Value = value };
    }

    private sealed class Row
    {
        private readonly Ctx _ctx;

        public Row(Ctx ctx, string title, IEnumerable<int> values)
        {
            _ctx = ctx;
            Title = title;
            foreach (var value in values)
            {
                Append(value);
            }
        }

        public string Title { get; }

        public List<SNode> Layout { get; private set; } = [];

        public SNode? Head { get; set; }

        public SNode? Tail { get; set; }

        public SNode Append(int value)
        {
            var node = _ctx.New(value);
            if (Tail is null)
            {
                Head = node;
            }
            else
            {
                Tail.Next = node;
            }

            Tail = node;
            Layout.Add(node);
            return node;
        }

        public List<SNode> Order()
        {
            var result = new List<SNode>();
            var seen = new HashSet<SNode>();
            for (var node = Head; node is not null && seen.Add(node); node = node.Next)
            {
                result.Add(node);
            }

            return result;
        }

        public void Relayout() => Layout = Order();

        public int InsertLayoutAfter(SNode anchor, SNode node)
        {
            var index = Layout.IndexOf(anchor);
            Layout.Insert(index + 1, node);
            return index + 1;
        }
    }

    private sealed class Run
    {
        public Ctx Ctx { get; } = new();

        public List<Row> Rows { get; } = [];

        public StepRecorder<ListStepState> Rec { get; } = new();

        public List<LinearView> Strips { get; } = [];

        public Row Main => Rows[0];

        public ListStepState State(Dictionary<SNode, CellRole>? roles, (string Name, SNode? Node)[] pointers) =>
            new(Rows.Select(row => Render(row, roles, pointers)).ToList(), Strips.ToList());

        public void Add(
            StepKind kind,
            string title,
            string explanation,
            Dictionary<SNode, CellRole>? roles = null,
            params (string Name, SNode? Node)[] pointers) =>
            Rec.Add(kind, title, explanation, State(roles, pointers));
    }

    private static string Num(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static Dictionary<SNode, CellRole> Roles(params (SNode? Node, CellRole Role)[] marks)
    {
        var roles = new Dictionary<SNode, CellRole>();
        foreach (var (node, role) in marks)
        {
            if (node is not null)
            {
                roles[node] = role;
            }
        }

        return roles;
    }

    private static ListRowViz Render(Row row, Dictionary<SNode, CellRole>? roles, (string Name, SNode? Node)[] pointers)
    {
        var index = new Dictionary<SNode, int>();
        for (var i = 0; i < row.Layout.Count; i++)
        {
            index[row.Layout[i]] = i;
        }

        var labels = new Dictionary<SNode, List<string>>();

        void Put(string name, SNode? node)
        {
            if (node is null || !index.ContainsKey(node))
            {
                return;
            }

            if (!labels.TryGetValue(node, out var list))
            {
                list = [];
                labels[node] = list;
            }

            list.Add(name);
        }

        Put("head", row.Head);
        Put("tail", row.Tail);
        foreach (var (name, node) in pointers)
        {
            Put(name, node);
        }

        var cells = new List<ListCellViz>();
        foreach (var node in row.Layout)
        {
            var next = node.Next is { } follower && index.TryGetValue(follower, out var j) ? j : -1;
            var role = roles is not null && roles.TryGetValue(node, out var r) ? r : CellRole.Normal;
            cells.Add(new ListCellViz(node.Uid, Num(node.Value), next, role, labels.TryGetValue(node, out var l) ? l : []));
        }

        var head = row.Head is { } h && index.TryGetValue(h, out var hi) ? hi : -1;
        return new ListRowViz(row.Title, cells, head);
    }

    private static Run Start(IReadOnlyList<int> values, string title = "Список")
    {
        var run = new Run();
        run.Rows.Add(new Row(run.Ctx, title, values));
        return run;
    }

    private const string Glossary =
        "Список состоит из узлов: у каждого есть значение и ссылка Next на следующий узел. "
        + "Указатель head показывает на первый узел, tail — на последний. Стрелка «∅» означает null — ссылки в никуда.";

    /// <summary>Снимок списка без подсветки — для начального экрана и состояния «между операциями».</summary>
    public static ListStepState Snapshot(IReadOnlyList<int> values, string title = "Список")
    {
        ArgumentNullException.ThrowIfNull(values);
        return Start(values, title).State(null, []);
    }

    // ================================================================== вход

    public static IReadOnlyList<AlgoStep<ListStepState>> Steps(
        ListOperation operation,
        IReadOnlyList<int> values,
        ListOperationArgs args)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(args);
        return operation switch
        {
            ListOperation.Reverse => Reverse(values),
            ListOperation.MoveLastToFront => MoveLastToFront(values),
            ListOperation.MoveFirstToEnd => MoveFirstToEnd(values),
            ListOperation.CountDistinct => CountDistinct(values),
            ListOperation.RemoveNonUnique => RemoveNonUnique(values),
            ListOperation.InsertSelfAfter => InsertSelfAfter(values, args.X),
            ListOperation.InsertSorted => InsertSorted(values, args.Value),
            ListOperation.RemoveAll => RemoveAll(values, args.E),
            ListOperation.InsertBefore => InsertBefore(values, args.E, args.F),
            ListOperation.Append => AppendList(values, args.Second ?? []),
            ListOperation.SplitByFirst => Split(values, args.X),
            ListOperation.Double => DoubleList(values),
            ListOperation.SwapPositions => Swap(values, args.FirstPosition - 1, args.SecondPosition - 1),
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null),
        };
    }

    /// <summary>Применяет операцию к настоящему списку (после показа шагов). Возвращает true, если список изменился.</summary>
    public static bool Apply(IntLinkedList list, ListOperation operation, ListOperationArgs args)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(args);
        switch (operation)
        {
            case ListOperation.Reverse:
                return list.ReverseInPlace();
            case ListOperation.MoveLastToFront:
                return list.MoveLastToFront();
            case ListOperation.MoveFirstToEnd:
                return list.MoveFirstToEnd();
            case ListOperation.CountDistinct:
                return false;
            case ListOperation.RemoveNonUnique:
                return list.RemoveNonUnique() > 0;
            case ListOperation.InsertSelfAfter:
                return list.InsertSelfAfter(args.X) > 0;
            case ListOperation.InsertSorted:
                return list.InsertSorted(args.Value);
            case ListOperation.RemoveAll:
                return list.RemoveAll(args.E) > 0;
            case ListOperation.InsertBefore:
                return list.InsertBefore(args.E, args.F);
            case ListOperation.Append:
                return list.Append(IntLinkedList.FromValues(args.Second ?? [])) > 0;
            case ListOperation.SplitByFirst:
                return false;
            case ListOperation.Double:
                return list.Double();
            case ListOperation.SwapPositions:
                return list.SwapPositions(args.FirstPosition - 1, args.SecondPosition - 1);
            default:
                throw new ArgumentOutOfRangeException(nameof(operation), operation, null);
        }
    }

    // ================================================================ 1. разворот

    private static IReadOnlyList<AlgoStep<ListStepState>> Reverse(IReadOnlyList<int> values)
    {
        var run = Start(values);
        var row = run.Main;
        run.Add(
            StepKind.Info,
            "Исходный список",
            Glossary + " Разворот — это не «переписать значения наоборот», а перенаправить все ссылки Next в обратную сторону.");

        if (values.Count < 2)
        {
            run.Add(StepKind.Result, "Разворачивать нечего", "В списке меньше двух узлов — он и так «развёрнут».");
            return run.Rec.ToList();
        }

        SNode? previous = null;
        var current = row.Head;
        var oldHead = row.Head;
        run.Add(
            StepKind.Info,
            "Заводим три указателя: prev, cur, next",
            "prev («предыдущий») пока null, cur («текущий») стоит на голове. Для каждого узла мы развернём его ссылку "
            + "так, чтобы она смотрела на prev. Указатель next нужен, чтобы не потерять остаток списка: после "
            + "разворота ссылки старый путь вперёд исчезнет.",
            Roles((current, CellRole.Active)),
            ("cur", current));

        var number = 0;
        while (current is not null)
        {
            number++;
            var next = current.Next;
            current.Next = previous;
            run.Add(
                StepKind.Action,
                $"Узел {current.Value}: ссылка теперь смотрит назад",
                $"Запоминаем next = {(next is null ? "null" : Num(next.Value))} (иначе мы потеряем остаток списка), "
                + $"затем перенаправляем cur.Next: узел {current.Value} теперь указывает на "
                + $"{(previous is null ? "null (он станет хвостом)" : Num(previous.Value))}. "
                + "Стрелка развернулась.",
                Roles((current, CellRole.Active), (previous, CellRole.Done)),
                ("prev", previous),
                ("cur", current),
                ("next", next));
            previous = current;
            current = next;
            if (current is not null)
            {
                run.Add(
                    StepKind.Action,
                    $"Сдвигаем указатели: prev → {Num(previous.Value)}, cur → {Num(current.Value)}",
                    $"Узел {previous.Value} обработан и становится «предыдущим» (prev). Текущим (cur) становится запомненный "
                    + $"узел {current.Value}. Остаётся повторить то же самое.",
                    Roles((current, CellRole.Active), (previous, CellRole.Done)),
                    ("prev", previous),
                    ("cur", current));
            }
        }

        row.Tail = oldHead;
        row.Head = previous;
        run.Add(
            StepKind.Action,
            "Переставляем head и tail",
            "Все ссылки развёрнуты. Бывший последний узел теперь первый, поэтому head переносим на него, "
            + "а tail — на бывшую голову (его ссылка теперь null).",
            Roles((row.Head, CellRole.Done), (row.Tail, CellRole.Done)));

        row.Relayout();
        run.Add(
            StepKind.Result,
            "Список развёрнут",
            $"Перерисуем узлы слева направо в порядке ссылок. Мы прошли по списку один раз ({number} узл(а/ов)) "
            + "и использовали три указателя — время O(n), дополнительная память O(1).");
        return run.Rec.ToList();
    }

    // ============================================================ 2. последний → начало

    private static IReadOnlyList<AlgoStep<ListStepState>> MoveLastToFront(IReadOnlyList<int> values)
    {
        var run = Start(values);
        var row = run.Main;
        run.Add(
            StepKind.Info,
            "Исходный список",
            Glossary + " Задача: сделать последний узел первым, не создавая новых узлов — только перестроить ссылки.");

        if (values.Count < 2)
        {
            run.Add(StepKind.Result, "Список не изменился", "Для переноса нужно хотя бы два узла.");
            return run.Rec.ToList();
        }

        var current = row.Head!;
        var tail = row.Tail!;
        run.Add(
            StepKind.Action,
            "Ищем предпоследний узел",
            "Чтобы отцепить хвост, нужно знать узел перед ним — у хвоста нет ссылки «назад». Идём от головы и ищем узел, "
            + "чья ссылка Next указывает на tail.",
            Roles((current, CellRole.Active), (tail, CellRole.Done)),
            ("cur", current));

        while (!ReferenceEquals(current.Next, tail))
        {
            var from = current;
            current = current.Next!;
            run.Add(
                StepKind.Action,
                $"cur: {from.Value} → {current.Value}",
                $"Next узла {from.Value} — это {current.Value}, а не хвост. Идём дальше.",
                Roles((current, CellRole.Active), (tail, CellRole.Done)),
                ("cur", current));
        }

        var beforeTail = current;
        run.Add(
            StepKind.Visit,
            $"Предпоследний найден: {beforeTail.Value}",
            $"Ссылка Next узла {beforeTail.Value} указывает на tail ({tail.Value}). Это и есть предпоследний узел (beforeTail).",
            Roles((beforeTail, CellRole.Active), (tail, CellRole.Done)),
            ("beforeTail", beforeTail));

        beforeTail.Next = null;
        run.Add(
            StepKind.Action,
            "Отцепляем хвост: beforeTail.Next = null",
            $"Теперь список заканчивается на узле {beforeTail.Value}. Хвост {tail.Value} временно висит сам по себе.",
            Roles((beforeTail, CellRole.Active), (tail, CellRole.Done)),
            ("beforeTail", beforeTail));

        var oldHead = row.Head;
        tail.Next = oldHead;
        run.Add(
            StepKind.Action,
            "Прицепляем хвост к голове: tail.Next = head",
            $"Бывший хвост {tail.Value} теперь указывает на бывшую голову {oldHead!.Value}.",
            Roles((tail, CellRole.Done), (beforeTail, CellRole.Active)),
            ("beforeTail", beforeTail));

        row.Head = tail;
        row.Tail = beforeTail;
        run.Add(
            StepKind.Action,
            "Переставляем head и tail",
            $"head = {tail.Value} (бывший хвост стал головой), tail = {beforeTail.Value} (предпоследний стал хвостом).",
            Roles((tail, CellRole.Done), (beforeTail, CellRole.Active)));

        row.Relayout();
        run.Add(
            StepKind.Result,
            "Последний узел стал первым",
            "Перерисуем список слева направо. Нужно было пройти до предпоследнего узла, поэтому время O(n); память O(1).");
        return run.Rec.ToList();
    }

    // ============================================================ 3. первый → конец

    private static IReadOnlyList<AlgoStep<ListStepState>> MoveFirstToEnd(IReadOnlyList<int> values)
    {
        var run = Start(values);
        var row = run.Main;
        run.Add(
            StepKind.Info,
            "Исходный список",
            Glossary + " Задача: переставить первый узел в конец. Узлы не создаём и не копируем — меняем только ссылки.");

        if (values.Count < 2)
        {
            run.Add(StepKind.Result, "Список не изменился", "Для переноса нужно хотя бы два узла.");
            return run.Rec.ToList();
        }

        var first = row.Head!;
        run.Add(
            StepKind.Action,
            "Запоминаем первый узел: first = head",
            $"Указатель first запоминает узел {first.Value}, который собираемся переносить.",
            Roles((first, CellRole.Active)),
            ("first", first));

        row.Head = first.Next;
        run.Add(
            StepKind.Action,
            $"Сдвигаем head: head = head.Next ({row.Head!.Value})",
            $"Головой списка теперь становится второй узел {row.Head.Value}. Узел {first.Value} всё ещё ссылается на него, "
            + "но из списка уже не достижим от головы.",
            Roles((first, CellRole.Active)),
            ("first", first));

        first.Next = null;
        run.Add(
            StepKind.Action,
            "Отцепляем: first.Next = null",
            $"Первый узел {first.Value} больше не указывает на остаток списка — он готов стать хвостом.",
            Roles((first, CellRole.Active)),
            ("first", first));

        row.Tail!.Next = first;
        run.Add(
            StepKind.Action,
            "Прицепляем в конец: tail.Next = first",
            $"Прежний хвост {row.Tail.Value} теперь указывает на {first.Value}. Благодаря указателю tail искать конец не пришлось.",
            Roles((first, CellRole.Active)),
            ("first", first));

        row.Tail = first;
        row.Relayout();
        run.Add(
            StepKind.Result,
            "Первый узел стал последним",
            "tail = first, и список перерисован слева направо. Всего четыре присваивания, цикла нет — "
            + "по факту O(1) (хотя на странице и указано O(n) для общности).");
        return run.Rec.ToList();
    }

    // ============================================================ 4. различные значения

    private static IReadOnlyList<AlgoStep<ListStepState>> CountDistinct(IReadOnlyList<int> values)
    {
        var run = Start(values);
        var row = run.Main;
        var seen = new List<int>();
        run.Strips.Add(LinearView.SequenceOf("Множество увиденных значений", seen.Select(Num), null, CellRole.Done, "пока пусто"));

        void UpdateSet()
        {
            run.Strips.Clear();
            run.Strips.Add(LinearView.SequenceOf("Множество увиденных значений", seen.Select(Num), seen.Count - 1, CellRole.New, "пока пусто"));
        }

        run.Add(
            StepKind.Info,
            "Исходный список",
            Glossary + " Чтобы посчитать различные значения, будем идти по списку и складывать значения в «множество» — "
            + "структуру, которая не хранит повторов (HashSet). Размер множества в конце и есть ответ.");

        var done = new List<SNode>();
        for (var node = row.Head; node is not null; node = node.Next)
        {
            var isNew = !seen.Contains(node.Value);
            if (isNew)
            {
                seen.Add(node.Value);
            }

            UpdateSet();
            var roles = Roles((node, isNew ? CellRole.New : CellRole.Removed));
            foreach (var passed in done)
            {
                roles.TryAdd(passed, CellRole.Muted);
            }

            run.Add(
                isNew ? StepKind.Visit : StepKind.Skip,
                isNew ? $"{node.Value} — новое значение" : $"{node.Value} — уже было",
                isNew
                    ? $"Значения {node.Value} в множестве ещё нет — добавляем. Различных значений пока: {seen.Count}."
                    : $"Значение {node.Value} уже есть в множестве, повторно оно не добавляется. Различных значений по-прежнему {seen.Count}.",
                roles,
                ("cur", node));
            done.Add(node);
        }

        run.Add(
            StepKind.Result,
            $"Различных значений: {seen.Count}",
            $"Прошли по всему списку один раз ({values.Count} узл(а/ов)). Список не менялся. Проверка «есть ли значение "
            + "в множестве» у хеш-таблицы выполняется в среднем за O(1), поэтому всё вместе O(n).",
            Roles(done.Select(n => ((SNode?)n, CellRole.Muted)).ToArray()));
        return run.Rec.ToList();
    }

    // ============================================================ 5. удалить неуникальные

    private static IReadOnlyList<AlgoStep<ListStepState>> RemoveNonUnique(IReadOnlyList<int> values)
    {
        var run = Start(values);
        var row = run.Main;
        var seen = new List<int>();
        run.Add(
            StepKind.Info,
            "Исходный список",
            Glossary + " Оставим в списке только первое вхождение каждого значения. Идём по списку; "
            + "уже встреченные значения запоминаем в множестве. Если значение уже было — узел вырезаем.");

        SNode? previous = null;
        var current = row.Head;
        var removedNodes = new List<SNode>();
        var removed = 0;
        while (current is not null)
        {
            var next = current.Next;
            if (!seen.Contains(current.Value))
            {
                seen.Add(current.Value);
                run.Strips.Clear();
                run.Strips.Add(LinearView.SequenceOf("Множество увиденных значений", seen.Select(Num), seen.Count - 1, CellRole.New));
                var roles = Roles((current, CellRole.Done));
                foreach (var gone in removedNodes)
                {
                    roles[gone] = CellRole.Removed;
                }

                run.Add(
                    StepKind.Visit,
                    $"{current.Value} встретилось впервые — оставляем",
                    $"Значения {current.Value} в множестве не было, добавляем его и оставляем узел на месте. "
                    + "Теперь «предыдущим» узлом (prev) становится этот.",
                    roles,
                    ("prev", previous),
                    ("cur", current));
                previous = current;
            }
            else
            {
                if (previous is null)
                {
                    row.Head = next;
                }
                else
                {
                    previous.Next = next;
                }

                if (ReferenceEquals(row.Tail, current))
                {
                    row.Tail = previous;
                }

                removed++;
                removedNodes.Add(current);
                var roles = new Dictionary<SNode, CellRole>();
                foreach (var gone in removedNodes)
                {
                    roles[gone] = CellRole.Removed;
                }

                run.Add(
                    StepKind.Skip,
                    $"{current.Value} уже было — вырезаем узел",
                    $"Значение {current.Value} уже встречалось, этот узел — повтор. Чтобы его удалить, ссылку у предыдущего узла "
                    + $"{(previous is null ? "(голову списка)" : $"({previous.Value})")} направляем мимо него — прямо на "
                    + $"{(next is null ? "null" : Num(next.Value))}. Красный узел больше не входит в список.",
                    roles,
                    ("prev", previous),
                    ("cur", current),
                    ("next", next));
            }

            current = next;
        }

        row.Relayout();
        run.Strips.Clear();
        run.Add(
            StepKind.Result,
            removed == 0 ? "Повторов не было — список не изменился" : $"Удалено повторов: {removed}",
            "Удалённые узлы убраны с рисунка. Каждое значение осталось в списке один раз, в порядке первого появления. "
            + "Один проход: время O(n), память O(n) на множество.");
        return run.Rec.ToList();
    }

    // ============================================================ 6. вставить список в себя

    private static IReadOnlyList<AlgoStep<ListStepState>> InsertSelfAfter(IReadOnlyList<int> values, int x)
    {
        var run = Start(values);
        var row = run.Main;
        run.Add(
            StepKind.Info,
            $"Исходный список. Ищем x = {x}",
            Glossary + $" Задача: после первого узла со значением {x} вставить копию всего списка целиком.");

        var anchor = row.Head;
        while (anchor is not null && anchor.Value != x)
        {
            run.Add(
                StepKind.Action,
                $"{anchor.Value} ≠ {x} — идём дальше",
                $"Значение узла {anchor.Value} не равно {x}. Переходим к следующему узлу.",
                Roles((anchor, CellRole.Active)),
                ("cur", anchor));
            anchor = anchor.Next;
        }

        if (anchor is null)
        {
            run.Add(
                StepKind.Skip,
                $"Значение {x} не найдено",
                $"Прошли весь список и не нашли {x}. Вставлять не после чего — список остаётся без изменений.");
            return run.Rec.ToList();
        }

        run.Add(
            StepKind.Visit,
            $"Нашли {x}",
            $"Узел со значением {x} найден — это anchor («якорь»). Копию списка вставим сразу после него.",
            Roles((anchor, CellRole.Done)),
            ("anchor", anchor));

        // Копия размещается в раскладке сразу после якоря.
        var copyNodes = new List<SNode>();
        var layoutAnchor = anchor;
        foreach (var node in row.Order())
        {
            var copy = run.Ctx.New(node.Value);
            if (copyNodes.Count > 0)
            {
                copyNodes[^1].Next = copy;
            }

            copyNodes.Add(copy);
            row.InsertLayoutAfter(layoutAnchor, copy);
            layoutAnchor = copy;
        }

        var roles = Roles(copyNodes.Select(n => ((SNode?)n, CellRole.New)).ToArray());
        roles[anchor] = CellRole.Done;
        run.Add(
            StepKind.Action,
            $"Делаем копию списка ({copyNodes.Count} новых узлов)",
            "Создаём новые узлы с теми же значениями и связываем их друг с другом (зелёные). Пока они не подключены "
            + "к основному списку — это отдельная цепочка со своей «головой» и «хвостом».",
            roles,
            ("anchor", anchor),
            ("copyHead", copyNodes[0]),
            ("copyTail", copyNodes[^1]));

        var oldNext = anchor.Next;
        run.Add(
            StepKind.Action,
            "Запоминаем oldNext = anchor.Next",
            $"Прежде чем менять ссылку якоря, сохраняем, куда он указывал: "
            + $"{(oldNext is null ? "в null (якорь был хвостом)" : $"на узел {oldNext.Value}")}. Иначе остаток списка потеряется.",
            roles,
            ("anchor", anchor),
            ("oldNext", oldNext),
            ("copyHead", copyNodes[0]),
            ("copyTail", copyNodes[^1]));

        anchor.Next = copyNodes[0];
        run.Add(
            StepKind.Action,
            "anchor.Next = copyHead",
            $"Теперь якорь {anchor.Value} указывает на начало копии. Остаток списка пока «отрезан» — он сохранён в oldNext.",
            roles,
            ("anchor", anchor),
            ("oldNext", oldNext),
            ("copyTail", copyNodes[^1]));

        copyNodes[^1].Next = oldNext;
        var wasTail = ReferenceEquals(row.Tail, anchor);
        if (wasTail)
        {
            row.Tail = copyNodes[^1];
        }

        run.Add(
            StepKind.Action,
            "copyTail.Next = oldNext",
            "Хвост копии подключаем к сохранённому остатку списка. "
            + (wasTail ? "Якорь был хвостом, поэтому tail переехал на конец копии." : "Цепочка снова целая."),
            roles,
            ("anchor", anchor),
            ("oldNext", oldNext),
            ("copyTail", copyNodes[^1]));

        row.Relayout();
        run.Add(
            StepKind.Result,
            $"Копия вставлена: добавлено {copyNodes.Count} узлов",
            "Список стал длиннее на свою длину. Чтобы найти якорь, нужен проход O(n), чтобы скопировать — ещё O(n).");
        return run.Rec.ToList();
    }

    // ============================================================ 7. вставка по порядку

    private static IReadOnlyList<AlgoStep<ListStepState>> InsertSorted(IReadOnlyList<int> values, int value)
    {
        var run = Start(values);
        var row = run.Main;
        var sorted = true;
        for (var i = 1; i < values.Count; i++)
        {
            if (values[i] < values[i - 1])
            {
                sorted = false;
            }
        }

        run.Add(
            StepKind.Info,
            $"Вставляем {value} в упорядоченный список",
            Glossary + " Алгоритм рассчитан на список, упорядоченный по неубыванию: идём, пока следующий узел не больше "
            + "вставляемого значения, и вставляем после текущего."
            + (sorted ? string.Empty : " ВНИМАНИЕ: сейчас список не упорядочен, поэтому результат будет «по правилу поиска», а не по порядку."));

        var head = row.Head;
        if (head is null || value <= head.Value)
        {
            var node = run.Ctx.New(value);
            row.Layout.Insert(0, node);
            run.Add(
                StepKind.Action,
                head is null ? "Список пуст — создаём голову" : $"{value} ≤ {head.Value}: значение идёт в самое начало",
                "Новое значение не больше первого, поэтому место ему — перед головой. Создаём узел.",
                Roles((node, CellRole.New)),
                ("new", node));

            node.Next = head;
            run.Add(
                StepKind.Action,
                "new.Next = head",
                "Новый узел указывает на бывшую голову.",
                Roles((node, CellRole.New)),
                ("new", node));

            row.Head = node;
            row.Tail ??= node;
            row.Relayout();
            run.Add(
                StepKind.Result,
                "Вставлено в начало",
                "head переключён на новый узел. Это O(1): сравнили только с головой.");
            return run.Rec.ToList();
        }

        var current = head;
        run.Add(
            StepKind.Action,
            $"{value} > {head.Value}: значит, место дальше",
            $"Первый узел меньше вставляемого значения, значит, вставка будет где-то дальше. Идём с cur от головы.",
            Roles((current, CellRole.Active)),
            ("cur", current));

        while (current.Next is not null && current.Next.Value <= value)
        {
            var from = current;
            current = current.Next;
            run.Add(
                StepKind.Action,
                $"Следующий узел ({current.Value}) ≤ {value} — идём дальше",
                $"Узел после {from.Value} равен {current.Value} и не больше {value}, поэтому вставляемое значение должно стоять "
                + "ещё дальше. Сдвигаем cur.",
                Roles((current, CellRole.Active)),
                ("cur", current));
        }

        var after = current.Next;
        run.Add(
            StepKind.Visit,
            after is null
                ? "Дошли до конца списка"
                : $"Следующий узел ({after.Value}) больше {value} — место найдено",
            after is null
                ? $"Больше узлов нет, значит {value} станет новым хвостом: его место после {current.Value}."
                : $"{value} должно встать между {current.Value} и {after.Value}.",
            Roles((current, CellRole.Done)),
            ("cur", current));

        var inserted = run.Ctx.New(value);
        row.InsertLayoutAfter(current, inserted);
        inserted.Next = after;
        run.Add(
            StepKind.Action,
            "Создаём узел и связываем его с продолжением: new.Next = cur.Next",
            "Сначала новый узел подключаем к тому, что будет после него. Пока основной список его не видит — "
            + "поэтому ничего не ломается.",
            Roles((inserted, CellRole.New), (current, CellRole.Done)),
            ("cur", current),
            ("new", inserted));

        current.Next = inserted;
        if (after is null)
        {
            row.Tail = inserted;
        }

        run.Add(
            StepKind.Action,
            "cur.Next = new",
            "Теперь предыдущий узел указывает на новый. Узел вставлен — остальные ссылки трогать не пришлось."
            + (after is null ? " Он стал хвостом, tail переехал на него." : string.Empty),
            Roles((inserted, CellRole.New), (current, CellRole.Done)),
            ("cur", current),
            ("new", inserted));

        row.Relayout();
        run.Add(
            StepKind.Result,
            $"{value} вставлено с сохранением порядка",
            "Поиск места — O(n), сама вставка — O(1): в отличие от массива, сдвигать остальные элементы не нужно.");
        return run.Rec.ToList();
    }

    // ============================================================ 8. удалить все E

    private static IReadOnlyList<AlgoStep<ListStepState>> RemoveAll(IReadOnlyList<int> values, int e)
    {
        var run = Start(values);
        var row = run.Main;
        run.Add(
            StepKind.Info,
            $"Удаляем все вхождения E = {e}",
            Glossary + " Идём по списку с двумя указателями: cur (текущий узел) и prev (узел перед ним). "
            + "Чтобы удалить cur, достаточно перенаправить prev.Next мимо него.");

        SNode? previous = null;
        var current = row.Head;
        var removed = new List<SNode>();
        while (current is not null)
        {
            var next = current.Next;
            var roles = new Dictionary<SNode, CellRole>();
            foreach (var gone in removed)
            {
                roles[gone] = CellRole.Removed;
            }

            if (current.Value == e)
            {
                if (previous is null)
                {
                    row.Head = next;
                }
                else
                {
                    previous.Next = next;
                }

                if (ReferenceEquals(row.Tail, current))
                {
                    row.Tail = previous;
                }

                removed.Add(current);
                roles[current] = CellRole.Removed;
                run.Add(
                    StepKind.Skip,
                    $"{current.Value} = E — удаляем узел",
                    previous is null
                        ? $"Это голова списка: просто переключаем head на следующий узел "
                          + $"({(next is null ? "список опустеет" : Num(next.Value))}). prev остаётся пустым."
                        : $"Перенаправляем ссылку узла {previous.Value} мимо удаляемого: prev.Next = cur.Next "
                          + $"({(next is null ? "null" : Num(next.Value))}). prev остаётся на месте — вдруг следующий узел тоже надо удалить.",
                    roles,
                    ("prev", previous),
                    ("cur", current),
                    ("next", next));
            }
            else
            {
                roles[current] = CellRole.Active;
                run.Add(
                    StepKind.Action,
                    $"{current.Value} ≠ E — оставляем",
                    $"Значение {current.Value} не равно {e}. Узел остаётся, prev сдвигается на него.",
                    roles,
                    ("prev", previous),
                    ("cur", current));
                previous = current;
            }

            current = next;
        }

        row.Relayout();
        run.Add(
            removed.Count == 0 ? StepKind.Skip : StepKind.Result,
            removed.Count == 0 ? $"Значение {e} не встречалось" : $"Удалено узлов: {removed.Count}",
            removed.Count == 0
                ? "Список не изменился."
                : "Красные узлы исчезли из списка. Один проход, время O(n), память O(1).");
        return run.Rec.ToList();
    }

    // ============================================================ 9. вставить F перед E

    private static IReadOnlyList<AlgoStep<ListStepState>> InsertBefore(IReadOnlyList<int> values, int e, int f)
    {
        var run = Start(values);
        var row = run.Main;
        run.Add(
            StepKind.Info,
            $"Вставляем F = {f} перед первым E = {e}",
            Glossary + " В односвязном списке нельзя «шагнуть назад», поэтому, чтобы вставить узел перед нужным, "
            + "надо остановиться на узле ПЕРЕД ним и смотреть на его Next.");

        var head = row.Head;
        if (head is null)
        {
            run.Add(StepKind.Skip, "Список пуст", $"Значения {e} в пустом списке нет — вставка не выполнена.");
            return run.Rec.ToList();
        }

        if (head.Value == e)
        {
            var node = run.Ctx.New(f);
            row.Layout.Insert(0, node);
            run.Add(
                StepKind.Visit,
                $"Голова равна E ({e}) — вставляем в начало",
                $"Первый узел уже содержит {e}, перед ним нужно поставить {f}. Создаём новый узел.",
                Roles((node, CellRole.New), (head, CellRole.Done)),
                ("new", node));
            node.Next = head;
            run.Add(
                StepKind.Action,
                "new.Next = head",
                "Новый узел указывает на бывшую голову.",
                Roles((node, CellRole.New), (head, CellRole.Done)),
                ("new", node));
            row.Head = node;
            row.Relayout();
            run.Add(StepKind.Result, "Вставлено в начало", "head переключён на новый узел. Это O(1).");
            return run.Rec.ToList();
        }

        var current = head;
        run.Add(
            StepKind.Action,
            $"Голова ({head.Value}) ≠ E — ищем дальше",
            "cur стоит на голове; будем сравнивать значение следующего узла (cur.Next) с E.",
            Roles((current, CellRole.Active)),
            ("cur", current));

        while (current.Next is not null)
        {
            if (current.Next.Value == e)
            {
                var target = current.Next;
                run.Add(
                    StepKind.Visit,
                    $"cur.Next = {target.Value} = E — нашли место",
                    $"Следующий за {current.Value} узел содержит {e}. Новое значение {f} нужно вставить между ними.",
                    Roles((current, CellRole.Active), (target, CellRole.Done)),
                    ("cur", current));

                var node = run.Ctx.New(f);
                row.InsertLayoutAfter(current, node);
                node.Next = target;
                run.Add(
                    StepKind.Action,
                    "Создаём узел: new.Next = cur.Next",
                    $"Новый узел {f} подключаем к узлу {target.Value}, который должен идти после него.",
                    Roles((node, CellRole.New), (current, CellRole.Active), (target, CellRole.Done)),
                    ("cur", current),
                    ("new", node));

                current.Next = node;
                row.Relayout();
                run.Add(
                    StepKind.Result,
                    $"{f} вставлено перед {e}",
                    "Теперь cur.Next указывает на новый узел. Две перестановки ссылок — и всё; поиск места занял O(n).",
                    Roles((node, CellRole.New)));
                return run.Rec.ToList();
            }

            run.Add(
                StepKind.Action,
                $"cur.Next = {current.Next.Value} ≠ E — идём дальше",
                $"Следующий узел ({current.Next.Value}) не равен {e}. Сдвигаем cur вперёд.",
                Roles((current, CellRole.Active)),
                ("cur", current));
            current = current.Next;
        }

        run.Add(
            StepKind.Skip,
            $"Значение {e} не найдено",
            $"Дошли до конца списка и не встретили {e}. Вставка не выполнена, список не изменился.",
            Roles((current, CellRole.Active)),
            ("cur", current));
        return run.Rec.ToList();
    }

    // ============================================================ 10. дописать второй список

    private static IReadOnlyList<AlgoStep<ListStepState>> AppendList(IReadOnlyList<int> values, IReadOnlyList<int> second)
    {
        var run = Start(values, "Основной список");
        var row = run.Main;
        var other = new Row(run.Ctx, "Второй список (остаётся без изменений)", second);
        run.Rows.Add(other);
        run.Add(
            StepKind.Info,
            "Два списка",
            Glossary + " Дописываем значения второго списка в конец основного. Благодаря указателю tail конец искать не нужно: "
            + "каждое добавление — это создание узла, tail.Next = новый узел и сдвиг tail.");

        foreach (var node in other.Order())
        {
            var added = row.Append(node.Value);
            run.Add(
                StepKind.Action,
                $"Добавляем {node.Value} в конец",
                $"Создаём узел {node.Value}, прежний хвост получает ссылку на него (tail.Next = новый узел), и tail переезжает на новый узел.",
                Roles((added, CellRole.New), (node, CellRole.Done)),
                ("src", node));
        }

        run.Add(
            StepKind.Result,
            $"Дописано узлов: {second.Count}",
            "Число действий пропорционально длине второго списка: O(m). Длина основного списка роли не играет.");
        return run.Rec.ToList();
    }

    // ============================================================ 11. разбить по x

    private static IReadOnlyList<AlgoStep<ListStepState>> Split(IReadOnlyList<int> values, int x)
    {
        var run = Start(values, "Исходный список (не меняется)");
        var row = run.Main;
        run.Add(
            StepKind.Info,
            $"Разбиваем список по x = {x}",
            Glossary + $" Получим два новых списка: в первом — все узлы до первого вхождения {x}, во втором — начиная с него. "
            + "Исходный список остаётся нетронутым.");

        var index = 0;
        var current = row.Head;
        while (current is not null && current.Value != x)
        {
            run.Add(
                StepKind.Action,
                $"{current.Value} ≠ {x} — этот узел попадёт в первый список",
                $"Пока значение не равно {x}, узлы относятся к первой части.",
                Roles((current, CellRole.Active)),
                ("cur", current));
            current = current.Next;
            index++;
        }

        if (current is null)
        {
            run.Add(
                StepKind.Skip,
                $"Значение {x} не найдено",
                $"Дошли до конца и не встретили {x}: первый список — весь исходный, второй — пустой.");
            return run.Rec.ToList();
        }

        run.Add(
            StepKind.Visit,
            $"Нашли {x} на позиции {index + 1}",
            $"С этого узла начинается второй список. Всё, что слева от него, — первый.",
            Roles((current, CellRole.Done)),
            ("cur", current));

        var firstRow = new Row(run.Ctx, "Первый список (до x)", values.Take(index));
        run.Rows.Add(firstRow);
        run.Add(
            StepKind.Action,
            $"Строим первый список: {index} узл(а/ов)",
            "Копируем узлы до x в новый список со своими head и tail.",
            Roles(firstRow.Layout.Select(n => ((SNode?)n, CellRole.New)).ToArray()));

        var secondRow = new Row(run.Ctx, "Второй список (начиная с x)", values.Skip(index));
        run.Rows.Add(secondRow);
        run.Add(
            StepKind.Result,
            $"Готово: {index} + {values.Count - index} узлов",
            "Теперь есть два новых списка. Исходный список не изменился — разбиение построило копии. "
            + "Время O(n).",
            Roles(
                firstRow.Layout.Select(n => ((SNode?)n, CellRole.New))
                    .Concat(secondRow.Layout.Select(n => ((SNode?)n, CellRole.New)))
                    .ToArray()));
        return run.Rec.ToList();
    }

    // ============================================================ 12. удвоить список

    private static IReadOnlyList<AlgoStep<ListStepState>> DoubleList(IReadOnlyList<int> values)
    {
        var run = Start(values);
        var row = run.Main;
        run.Add(
            StepKind.Info,
            "Исходный список",
            Glossary + " Удвоение: в конец дописывается копия всех значений. Копировать будем по узлу, идя по исходной части.");

        if (values.Count == 0)
        {
            run.Add(StepKind.Skip, "Список пуст", "Удваивать нечего.");
            return run.Rec.ToList();
        }

        var originals = row.Order();
        foreach (var node in originals)
        {
            var added = row.Append(node.Value);
            run.Add(
                StepKind.Action,
                $"Копируем {node.Value} в конец",
                $"Создаём копию узла {node.Value}, tail.Next указывает на неё, tail сдвигается. Исходные узлы не затрагиваются.",
                Roles((added, CellRole.New), (node, CellRole.Done)),
                ("src", node));
        }

        run.Add(
            StepKind.Result,
            $"Список удвоен: {values.Count} + {values.Count} = {values.Count * 2}",
            "Обошли исходные узлы ровно по одному разу (чтобы не гоняться за бесконечно растущим концом) — время O(n).");
        return run.Rec.ToList();
    }

    // ============================================================ 13. поменять местами

    private static IReadOnlyList<AlgoStep<ListStepState>> Swap(IReadOnlyList<int> values, int first, int second)
    {
        var run = Start(values);
        var row = run.Main;
        run.Add(
            StepKind.Info,
            $"Меняем местами узлы на позициях {first + 1} и {second + 1}",
            Glossary + " Меняем не значения, а сами узлы — перестраиваем ссылки. Для этого нужны не только оба узла, "
            + "но и узлы ПЕРЕД ними: именно их ссылки придётся переписать.");

        if (first == second || first < 0 || second < 0 || first >= values.Count || second >= values.Count)
        {
            run.Add(
                StepKind.Skip,
                "Операция невозможна",
                "Позиции совпадают или выходят за границы списка — менять нечего.");
            return run.Rec.ToList();
        }

        if (first > second)
        {
            (first, second) = (second, first);
        }

        var nodes = row.Order();
        var current = row.Head!;
        for (var i = 0; i < second; i++)
        {
            run.Add(
                StepKind.Action,
                $"Проходим: позиция {i + 1}",
                i == first
                    ? $"Это первый нужный узел (позиция {first + 1})."
                    : "Идём по списку, считая позиции.",
                Roles((current, i == first ? CellRole.Done : CellRole.Active)),
                ("cur", current));
            current = current.Next!;
        }

        var previousFirst = first == 0 ? null : nodes[first - 1];
        var firstNode = nodes[first];
        var secondNode = nodes[second];
        var previousSecond = second == first + 1 ? firstNode : nodes[second - 1];
        var firstWasTail = ReferenceEquals(firstNode, row.Tail);
        var secondWasTail = ReferenceEquals(secondNode, row.Tail);
        var afterFirst = firstNode.Next;
        var afterSecond = secondNode.Next;

        run.Add(
            StepKind.Visit,
            "Нашли оба узла и их соседей",
            $"A = узел {firstNode.Value} (позиция {first + 1}), B = узел {secondNode.Value} (позиция {second + 1}). "
            + $"Запоминаем: перед A стоит {(previousFirst is null ? "ничего (A — голова)" : Num(previousFirst.Value))}, "
            + $"после A — {(afterFirst is null ? "null" : Num(afterFirst.Value))}, "
            + $"после B — {(afterSecond is null ? "null" : Num(afterSecond.Value))}.",
            Roles((firstNode, CellRole.Active), (secondNode, CellRole.Done)),
            ("A", firstNode),
            ("B", secondNode),
            ("prevA", previousFirst),
            ("prevB", previousSecond == firstNode ? null : previousSecond),
            ("afterA", afterFirst == secondNode ? null : afterFirst),
            ("afterB", afterSecond));

        var roles = Roles((firstNode, CellRole.Active), (secondNode, CellRole.Done));
        if (ReferenceEquals(firstNode.Next, secondNode))
        {
            firstNode.Next = afterSecond;
            run.Add(
                StepKind.Action,
                "A.Next = afterB",
                "Узлы соседние (A сразу перед B). A теперь будет стоять после B, поэтому его ссылка должна вести туда, "
                + "куда раньше вела ссылка B.",
                roles,
                ("A", firstNode),
                ("B", secondNode));
            secondNode.Next = firstNode;
            run.Add(
                StepKind.Action,
                "B.Next = A",
                "B теперь указывает на A: они поменялись местами «внутри» своей пары.",
                roles,
                ("A", firstNode),
                ("B", secondNode));
        }
        else
        {
            firstNode.Next = afterSecond;
            run.Add(
                StepKind.Action,
                "A.Next = afterB",
                "A займёт место B, поэтому его ссылка должна вести туда, куда раньше вела ссылка B.",
                roles,
                ("A", firstNode),
                ("B", secondNode));
            secondNode.Next = afterFirst;
            run.Add(
                StepKind.Action,
                "B.Next = afterA",
                "B займёт место A, поэтому его ссылка должна вести туда, куда раньше вела ссылка A.",
                roles,
                ("A", firstNode),
                ("B", secondNode));
            previousSecond.Next = firstNode;
            run.Add(
                StepKind.Action,
                "prevB.Next = A",
                "Узел перед B теперь должен вести на A — A встаёт на место B.",
                roles,
                ("A", firstNode),
                ("B", secondNode));
        }

        if (previousFirst is null)
        {
            row.Head = secondNode;
        }
        else
        {
            previousFirst.Next = secondNode;
        }

        run.Add(
            StepKind.Action,
            previousFirst is null ? "head = B" : "prevA.Next = B",
            previousFirst is null
                ? "A был головой, поэтому теперь голова списка — B."
                : $"Узел перед A ({previousFirst.Value}) теперь должен вести на B — B встаёт на место A.",
            roles,
            ("A", firstNode),
            ("B", secondNode));

        if (secondWasTail)
        {
            row.Tail = firstNode;
        }

        if (firstWasTail)
        {
            row.Tail = secondNode;
        }

        row.Relayout();
        run.Add(
            StepKind.Result,
            "Узлы поменялись местами",
            "Значения внутри узлов никто не копировал — переписаны только ссылки Next. "
            + (secondWasTail ? "B был хвостом, поэтому tail теперь указывает на A. " : string.Empty)
            + "Чтобы дойти до позиций, пришлось пройти по списку: время O(n).",
            Roles((firstNode, CellRole.Active), (secondNode, CellRole.Done)));
        return run.Rec.ToList();
    }
}
