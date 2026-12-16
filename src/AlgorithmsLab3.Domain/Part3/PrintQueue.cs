using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.Domain.Part3;

/// <summary>Задание печати. Приоритет: 3 — срочно, 2 — обычный, 1 — низкий.</summary>
public sealed record PrintJob(int Id, string Name, int Pages, int Priority)
{
    public string PriorityName => Priority switch
    {
        >= 3 => "срочно",
        2 => "обычный",
        _ => "низкий",
    };
}

/// <summary>Карточка задания на рисунке. <see cref="Next"/> — индекс следующей карточки по ссылке (или -1).</summary>
public sealed record JobCell(
    int Uid,
    int JobId,
    string Name,
    int Pages,
    int Priority,
    int Next,
    CellRole Role,
    IReadOnlyList<string> Pointers);

public sealed record PrintQueueState(IReadOnlyList<JobCell> Cells, IReadOnlyList<LinearView> Strips);

/// <summary>
/// Пример применения очереди: очередь печати с приоритетами на односвязном списке. Печатает всегда голова очереди.
/// Новое задание вставляется по приоритету (среди равных — в конец группы, чтобы сохранялся порядок поступления),
/// а отмена задания из середины — это перенаправление одной ссылки.
/// </summary>
public sealed class PrintQueue
{
    private sealed class JobNode
    {
        public JobNode(PrintJob job, int uid)
        {
            Job = job;
            Uid = uid;
        }

        public PrintJob Job { get; }

        public int Uid { get; }

        public JobNode? Next { get; set; }
    }

    private readonly List<PrintJob> _printed = [];
    private readonly List<PrintJob> _cancelled = [];
    private JobNode? _head;
    private JobNode? _tail;
    private int _nextUid = 1;
    private int _nextJobId = 1;

    public PrintQueue(IEnumerable<(string Name, int Pages, int Priority)>? initial = null)
    {
        foreach (var (name, pages, priority) in initial ?? [])
        {
            Enqueue(name, pages, priority);
        }
    }

    public int Count => Order().Count;

    public IReadOnlyList<PrintJob> Jobs => Order().Select(node => node.Job).ToList();

    public IReadOnlyList<PrintJob> Printed => _printed;

    public IReadOnlyList<PrintJob> Cancelled => _cancelled;

    public PrintQueueState Snapshot() => Snap();

    private List<JobNode> Order()
    {
        var result = new List<JobNode>();
        var seen = new HashSet<JobNode>();
        for (var node = _head; node is not null && seen.Add(node); node = node.Next)
        {
            result.Add(node);
        }

        return result;
    }

    private PrintQueueState Snap(
        IReadOnlyList<JobNode>? layout = null,
        Dictionary<JobNode, CellRole>? roles = null,
        params (string Name, JobNode? Node)[] pointers)
    {
        var order = layout ?? Order();
        var index = new Dictionary<JobNode, int>();
        for (var i = 0; i < order.Count; i++)
        {
            index[order[i]] = i;
        }

        var labels = new Dictionary<JobNode, List<string>>();

        void Put(string name, JobNode? node)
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

        Put("head", _head);
        Put("tail", _tail);
        foreach (var (name, node) in pointers)
        {
            Put(name, node);
        }

        var cells = new List<JobCell>();
        foreach (var node in order)
        {
            cells.Add(new JobCell(
                node.Uid,
                node.Job.Id,
                node.Job.Name,
                node.Job.Pages,
                node.Job.Priority,
                node.Next is { } next && index.TryGetValue(next, out var n) ? n : -1,
                roles is not null && roles.TryGetValue(node, out var role) ? role : CellRole.Normal,
                labels.TryGetValue(node, out var l) ? l : []));
        }

        return new PrintQueueState(
            cells,
            [
                LinearView.SequenceOf("Напечатано", _printed.Select(job => $"#{job.Id} {job.Name}"), null, CellRole.Done, "пока ничего"),
                LinearView.SequenceOf("Отменено", _cancelled.Select(job => $"#{job.Id} {job.Name}"), null, CellRole.Removed, "ничего"),
            ]);
    }

    private static Dictionary<JobNode, CellRole> Roles(params (JobNode? Node, CellRole Role)[] marks)
    {
        var roles = new Dictionary<JobNode, CellRole>();
        foreach (var (node, role) in marks)
        {
            if (node is not null)
            {
                roles[node] = role;
            }
        }

        return roles;
    }

    private static AlgoStep<PrintQueueState> Step(StepKind kind, string title, string text, PrintQueueState state) =>
        new(kind, title, text, state);

    private void Enqueue(string name, int pages, int priority) => EnqueueWithSteps(name, pages, priority);

    // ------------------------------------------------------------- добавление

    public IReadOnlyList<AlgoStep<PrintQueueState>> EnqueueWithSteps(string name, int pages, int priority)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Введите название документа.", nameof(name));
        }

        if (pages < 1)
        {
            throw new ArgumentException("Число страниц должно быть положительным.", nameof(pages));
        }

        priority = Math.Clamp(priority, 1, 3);
        var job = new PrintJob(_nextJobId++, name.Trim(), pages, priority);
        var node = new JobNode(job, _nextUid++);
        var steps = new List<AlgoStep<PrintQueueState>>();
        var order = Order();

        steps.Add(Step(
            StepKind.Info,
            $"Новое задание #{job.Id}: «{job.Name}», приоритет «{job.PriorityName}»",
            "Обычная очередь добавляет в конец. Очередь ПЕЧАТИ с приоритетами ставит задание на своё место: после всех заданий "
            + "с таким же или более высоким приоритетом и перед менее важными. Печатается всегда голова очереди. "
            + "Чтобы найти место, идём от головы и сравниваем приоритеты.",
            Snap(order, null)));

        if (_head is null)
        {
            _head = node;
            _tail = node;
            steps.Add(Step(
                StepKind.Visit,
                "Очередь пуста — задание становится головой",
                "Сравнивать не с чем: head = tail = новое задание.",
                Snap(null, Roles((node, CellRole.New)))));
            return steps;
        }

        if (job.Priority > _head.Job.Priority)
        {
            var layout = new List<JobNode> { node };
            layout.AddRange(order);
            steps.Add(Step(
                StepKind.Action,
                $"Приоритет {job.Priority} выше, чем у головы ({_head.Job.Priority})",
                "Новое задание важнее того, что стоит первым, поэтому оно «перепрыгнет» всю очередь и встанет в начало. "
                + "Создаём узел.",
                Snap(layout, Roles((node, CellRole.New)))));
            node.Next = _head;
            steps.Add(Step(
                StepKind.Action,
                "new.Next = head",
                "Новый узел указывает на бывшую голову.",
                Snap(layout, Roles((node, CellRole.New)))));
            _head = node;
            steps.Add(Step(
                StepKind.Visit,
                "head = новое задание",
                "Голова переключена на новый узел — теперь оно напечатается первым. Остальных пришлось только «подвинуть» ссылкой.",
                Snap(null, Roles((node, CellRole.New)))));
            return steps;
        }

        var current = _head;
        steps.Add(Step(
            StepKind.Action,
            $"Приоритет {job.Priority} не выше головы ({_head.Job.Priority}) — ищем место дальше",
            "Новое задание не важнее головы, так что в начало оно не попадёт. Идём по очереди: cur стартует с головы, "
            + "и пока приоритет следующего задания не ниже нашего, двигаемся дальше.",
            Snap(order, null, ("cur", current))));

        while (current.Next is not null && current.Next.Job.Priority >= job.Priority)
        {
            var from = current;
            current = current.Next;
            steps.Add(Step(
                StepKind.Action,
                $"Следующее (#{current.Job.Id}, приоритет {current.Job.Priority}) ≥ {job.Priority} — идём дальше",
                $"У задания #{current.Job.Id} приоритет {current.Job.Priority}, он не ниже {job.Priority}. Значит, оно должно "
                + $"напечататься раньше нового (при равных приоритетах побеждает пришедшее раньше). Сдвигаем cur: "
                + $"#{from.Job.Id} → #{current.Job.Id}.",
                Snap(order, null, ("cur", current))));
        }

        var after = current.Next;
        var layoutInserted = order.ToList();
        layoutInserted.Insert(layoutInserted.IndexOf(current) + 1, node);
        steps.Add(Step(
            StepKind.Visit,
            after is null
                ? "Дошли до конца: ставим в хвост"
                : $"Следующее (#{after.Job.Id}, приоритет {after.Job.Priority}) ниже — место найдено",
            after is null
                ? "Все задания важнее или равны новому, поэтому оно встанет в самый конец. Создаём узел."
                : $"Задание #{after.Job.Id} менее важное, чем новое. Новое встанет между #{current.Job.Id} и #{after.Job.Id}. Создаём узел.",
            Snap(layoutInserted, Roles((node, CellRole.New)), ("cur", current))));

        node.Next = after;
        steps.Add(Step(
            StepKind.Action,
            "new.Next = cur.Next",
            "Сначала подключаем новый узел к «хвосту» очереди — тому, что будет после него. Основная очередь пока не затронута.",
            Snap(layoutInserted, Roles((node, CellRole.New)), ("cur", current))));

        current.Next = node;
        if (after is null)
        {
            _tail = node;
        }

        steps.Add(Step(
            StepKind.Result,
            $"Задание #{job.Id} встало на позицию {layoutInserted.IndexOf(node) + 1}",
            "cur.Next = новый узел — и очередь снова целая. "
            + (after is null ? "Узел стал последним, поэтому tail переехал на него. " : string.Empty)
            + "Поиск места занял O(n), сама вставка — O(1).",
            Snap(null, Roles((node, CellRole.New)))));
        return steps;
    }

    // ----------------------------------------------------------------- печать

    public IReadOnlyList<AlgoStep<PrintQueueState>> PrintNext()
    {
        if (_head is null)
        {
            return [Step(StepKind.Skip, "Очередь пуста", "Печатать нечего: ни одного задания в очереди нет.", Snap())];
        }

        var steps = new List<AlgoStep<PrintQueueState>>();
        var node = _head;
        var order = Order();
        steps.Add(Step(
            StepKind.Action,
            $"Принтер берёт голову: #{node.Job.Id} «{node.Job.Name}»",
            "Печатается всегда первое задание очереди — то, на которое указывает head. Благодаря сортировке по приоритету "
            + "это самое важное из ожидающих, а среди равных — пришедшее раньше. Искать ничего не нужно: O(1).",
            Snap(order, Roles((node, CellRole.Active)))));

        _head = node.Next;
        if (_head is null)
        {
            _tail = null;
        }

        _printed.Add(node.Job);
        steps.Add(Step(
            StepKind.Result,
            $"Напечатано: #{node.Job.Id} ({node.Job.Pages} стр.)",
            "head сдвигается на следующее задание"
            + (_head is null ? ", и очередь опустела — tail тоже обнуляется" : string.Empty)
            + ". Узел выходит из очереди, а документ попадает в список напечатанных.",
            Snap()));
        return steps;
    }

    // ----------------------------------------------------------------- отмена

    public IReadOnlyList<AlgoStep<PrintQueueState>> Cancel(int jobId)
    {
        var steps = new List<AlgoStep<PrintQueueState>>();
        var order = Order();
        steps.Add(Step(
            StepKind.Info,
            $"Отменяем задание #{jobId}",
            "Отменить можно любое задание, не только первое. В односвязном списке, чтобы вырезать узел, надо знать узел ПЕРЕД ним, "
            + "поэтому идём от головы с двумя указателями: prev (предыдущий) и cur (текущий).",
            Snap(order, null)));

        JobNode? previous = null;
        var current = _head;
        while (current is not null && current.Job.Id != jobId)
        {
            steps.Add(Step(
                StepKind.Action,
                $"#{current.Job.Id} ≠ #{jobId} — идём дальше",
                "Это не то задание. Сдвигаем prev и cur на один узел вперёд.",
                Snap(order, Roles((current, CellRole.Active)), ("prev", previous), ("cur", current))));
            previous = current;
            current = current.Next;
        }

        if (current is null)
        {
            steps.Add(Step(
                StepKind.Skip,
                $"Задания #{jobId} нет в очереди",
                "Дошли до конца и не нашли такого номера: его уже напечатали, отменили или такого не было. Очередь не изменилась.",
                Snap(order, null)));
            return steps;
        }

        steps.Add(Step(
            StepKind.Visit,
            $"Нашли #{current.Job.Id} «{current.Job.Name}»",
            previous is null
                ? "Это голова очереди. Отмена головы — частный случай: просто head = head.Next."
                : $"Предыдущее задание — #{previous.Job.Id}. Его ссылку Next придётся направить в обход найденного.",
            Snap(order, Roles((current, CellRole.Removed)), ("prev", previous), ("cur", current))));

        if (previous is null)
        {
            _head = current.Next;
        }
        else
        {
            previous.Next = current.Next;
        }

        if (ReferenceEquals(_tail, current))
        {
            _tail = previous;
        }

        steps.Add(Step(
            StepKind.Action,
            previous is null ? "head = cur.Next" : "prev.Next = cur.Next",
            "Ссылка направлена мимо отменяемого узла: красное задание больше не входит в очередь. "
            + (ReferenceEquals(_tail, previous) && current.Next is null ? "Оно было последним, поэтому tail = prev. " : string.Empty)
            + "Остальные задания не сдвигались.",
            Snap(order, Roles((current, CellRole.Removed)), ("prev", previous), ("cur", current))));

        _cancelled.Add(current.Job);
        steps.Add(Step(
            StepKind.Result,
            $"Задание #{current.Job.Id} отменено",
            "Узел убран из очереди и записан в список отменённых. Поиск — O(n), перенаправление ссылки — O(1).",
            Snap()));
        return steps;
    }
}
