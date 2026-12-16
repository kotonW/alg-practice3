using System.Globalization;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.Domain.Part3;

public sealed record Track(string Title, string Artist, int Seconds)
{
    public string Duration => $"{Seconds / 60}:{(Seconds % 60).ToString("D2", CultureInfo.InvariantCulture)}";
}

/// <summary>Карточка трека на рисунке. <see cref="Next"/> и <see cref="Prev"/> — индексы соседей по ссылкам (или -1).</summary>
public sealed record PlaylistCell(
    int Uid,
    string Title,
    string Artist,
    string Duration,
    int Next,
    int Prev,
    CellRole Role,
    IReadOnlyList<string> Pointers);

public sealed record PlaylistState(
    IReadOnlyList<PlaylistCell> Cells,
    int CurrentIndex,
    string NowPlaying,
    IReadOnlyList<LinearView> Strips);

/// <summary>
/// Пример применения двусвязного списка: плейлист. Переходы Prev/Next — это шаг по ссылке,
/// удаление текущего трека — перенаправление ссылок двух соседей, без сдвига остальных элементов.
/// </summary>
public sealed class Playlist
{
    private readonly DoublyLinkedList<Track> _list = new();
    private readonly Dictionary<DoublyNode<Track>, int> _uids = [];
    private DoublyNode<Track>? _current;
    private int _nextUid = 1;

    public Playlist(IEnumerable<Track>? initial = null)
    {
        foreach (var track in initial ?? [])
        {
            var node = _list.AddLast(track);
            _uids[node] = _nextUid++;
        }

        _current = _list.Head;
    }

    public int Count => _list.Count;

    public Track? Current => _current?.Value;

    public IReadOnlyList<string> TitlesForward() => _list.ToList().Select(track => track.Title).ToList();

    public IReadOnlyList<string> TitlesBackward() => _list.ToListBackward().Select(track => track.Title).ToList();

    public PlaylistState Snapshot() => Snap();

    private PlaylistState Snap(
        IReadOnlyList<DoublyNode<Track>>? layout = null,
        Dictionary<DoublyNode<Track>, CellRole>? roles = null,
        params (string Name, DoublyNode<Track>? Node)[] pointers)
    {
        var order = layout ?? _list.Nodes();
        var index = new Dictionary<DoublyNode<Track>, int>();
        for (var i = 0; i < order.Count; i++)
        {
            index[order[i]] = i;
        }

        var labels = new Dictionary<DoublyNode<Track>, List<string>>();

        void Put(string name, DoublyNode<Track>? node)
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

        Put("head", _list.Head);
        Put("tail", _list.Tail);
        foreach (var (name, node) in pointers)
        {
            Put(name, node);
        }

        var cells = new List<PlaylistCell>();
        foreach (var node in order)
        {
            var role = roles is not null && roles.TryGetValue(node, out var given)
                ? given
                : ReferenceEquals(node, _current) ? CellRole.Active : CellRole.Normal;
            cells.Add(new PlaylistCell(
                _uids[node],
                node.Value.Title,
                node.Value.Artist,
                node.Value.Duration,
                node.Next is { } next && index.TryGetValue(next, out var n) ? n : -1,
                node.Prev is { } prev && index.TryGetValue(prev, out var p) ? p : -1,
                role,
                labels.TryGetValue(node, out var l) ? l : []));
        }

        var current = _current is not null && index.TryGetValue(_current, out var ci) ? ci : -1;
        var now = _current is null ? "Плейлист пуст" : $"{_current.Value.Title} — {_current.Value.Artist}";
        return new PlaylistState(
            cells,
            current,
            now,
            [
                LinearView.SequenceOf(
                    "Порядок по ссылкам Next (от head к tail)",
                    _list.ToList().Select(track => track.Title),
                    null,
                    CellRole.Active,
                    "пусто"),
                LinearView.SequenceOf(
                    "Порядок по ссылкам Prev (от tail к head)",
                    _list.ToListBackward().Select(track => track.Title),
                    null,
                    CellRole.Active,
                    "пусто"),
            ]);
    }

    private static Dictionary<DoublyNode<Track>, CellRole> Roles(params (DoublyNode<Track>? Node, CellRole Role)[] marks)
    {
        var roles = new Dictionary<DoublyNode<Track>, CellRole>();
        foreach (var (node, role) in marks)
        {
            if (node is not null)
            {
                roles[node] = role;
            }
        }

        return roles;
    }

    private static AlgoStep<PlaylistState> Step(StepKind kind, string title, string text, PlaylistState state) =>
        new(kind, title, text, state);

    // --------------------------------------------------------------- переходы

    public IReadOnlyList<AlgoStep<PlaylistState>> MoveNext()
    {
        if (_current is null)
        {
            return [Step(StepKind.Skip, "Плейлист пуст", "Переходить некуда: в списке нет ни одного трека.", Snap())];
        }

        if (_current.Next is null)
        {
            return
            [
                Step(
                    StepKind.Skip,
                    "Это последний трек — дальше нет",
                    "У текущего узла Next = null (∅): хвост списка. Переходить некуда, поэтому текущий трек не меняется. "
                    + "(Чтобы плейлист зацикливался, хвост нужно было бы замкнуть на голову.)",
                    Snap(null, null, ("cur", _current))),
            ];
        }

        var from = _current;
        _current = _current.Next;
        return
        [
            Step(
                StepKind.Visit,
                $"Следующий: {_current.Value.Title}",
                $"Переход «вперёд» — это один шаг по ссылке: cur = cur.Next. Был узел «{from.Value.Title}», стал "
                + $"«{_current.Value.Title}». Ничего не копируется и не сдвигается — O(1).",
                Snap(null, null, ("prev", from))),
        ];
    }

    public IReadOnlyList<AlgoStep<PlaylistState>> MovePrevious()
    {
        if (_current is null)
        {
            return [Step(StepKind.Skip, "Плейлист пуст", "Переходить некуда: в списке нет ни одного трека.", Snap())];
        }

        if (_current.Prev is null)
        {
            return
            [
                Step(
                    StepKind.Skip,
                    "Это первый трек — раньше нет",
                    "У текущего узла Prev = null (∅): это голова списка. Вернуться назад нельзя. "
                    + "В ОДНОСВЯЗНОМ списке этот переход вообще был бы невозможен без прохода от головы — "
                    + "именно ради него и нужна ссылка Prev.",
                    Snap(null, null, ("cur", _current))),
            ];
        }

        var from = _current;
        _current = _current.Prev;
        return
        [
            Step(
                StepKind.Visit,
                $"Предыдущий: {_current.Value.Title}",
                $"Переход «назад» — один шаг по ссылке: cur = cur.Prev. Был «{from.Value.Title}», стал "
                + $"«{_current.Value.Title}». Благодаря двусвязности это O(1), а не проход от головы за O(n).",
                Snap(null, null, ("next", from))),
        ];
    }

    // --------------------------------------------------------------- добавление

    public IReadOnlyList<AlgoStep<PlaylistState>> AddToEnd(Track track)
    {
        ArgumentNullException.ThrowIfNull(track);
        var steps = new List<AlgoStep<PlaylistState>>();
        var oldTail = _list.Tail;
        var layoutBefore = _list.Nodes();

        var node = _list.AddLast(track);
        _uids[node] = _nextUid++;
        if (oldTail is null)
        {
            _current = node;
            steps.Add(Step(
                StepKind.Visit,
                $"Первый трек: {track.Title}",
                "Список был пуст: новый узел становится и головой (head), и хвостом (tail). Обе его ссылки — null.",
                Snap(null, Roles((node, CellRole.New)))));
            return steps;
        }

        // Показываем состояние до связывания: узел создан, но ещё не подключён.
        oldTail.Next = null;
        node.Prev = null;
        _list.Tail = oldTail;
        var withNew = layoutBefore.Append(node).ToList();
        steps.Add(Step(
            StepKind.Action,
            $"Создаём узел «{track.Title}»",
            "Сначала создаётся новый узел с пустыми ссылками Prev и Next. Он ещё не связан со списком.",
            Snap(withNew, Roles((node, CellRole.New)))));

        oldTail.Next = node;
        node.Prev = oldTail;
        _list.Tail = node;
        steps.Add(Step(
            StepKind.Visit,
            "Связываем с хвостом в обе стороны",
            $"Две ссылки: tail.Next = новый узел и новый.Prev = прежний хвост «{oldTail.Value.Title}». "
            + "Затем tail переключается на новый узел. Список двусвязный, поэтому связь нужно установить с обеих сторон — "
            + "иначе «назад» работать не будет.",
            Snap(null, Roles((node, CellRole.New)))));
        return steps;
    }

    public IReadOnlyList<AlgoStep<PlaylistState>> AddNext(Track track)
    {
        ArgumentNullException.ThrowIfNull(track);
        if (_current is null)
        {
            return AddToEnd(track);
        }

        var steps = new List<AlgoStep<PlaylistState>>();
        var anchor = _current;
        var oldNext = anchor.Next;
        var layoutBefore = _list.Nodes();

        var node = _list.AddAfter(anchor, track);
        _uids[node] = _nextUid++;

        // Откатываем связывание, чтобы показать его по шагам.
        anchor.Next = oldNext;
        if (oldNext is null)
        {
            _list.Tail = anchor;
        }
        else
        {
            oldNext.Prev = anchor;
        }

        node.Prev = null;
        node.Next = null;
        var layout = layoutBefore.ToList();
        layout.Insert(layout.IndexOf(anchor) + 1, node);

        steps.Add(Step(
            StepKind.Action,
            $"Создаём узел «{track.Title}» после текущего",
            $"Трек нужно поставить сразу после «{anchor.Value.Title}». Создаём новый узел — пока без связей.",
            Snap(layout, Roles((node, CellRole.New)), ("cur", anchor))));

        node.Next = oldNext;
        node.Prev = anchor;
        steps.Add(Step(
            StepKind.Action,
            "Настраиваем ссылки нового узла",
            $"new.Prev = «{anchor.Value.Title}» и new.Next = {(oldNext is null ? "null" : "«" + oldNext.Value.Title + "»")}. "
            + "Пока соседи о новом узле «не знают» — остальной список не изменился.",
            Snap(layout, Roles((node, CellRole.New)), ("cur", anchor))));

        anchor.Next = node;
        if (oldNext is null)
        {
            _list.Tail = node;
        }
        else
        {
            oldNext.Prev = node;
        }

        steps.Add(Step(
            StepKind.Visit,
            "Подключаем соседей к новому узлу",
            "cur.Next = новый узел и (если справа кто-то есть) next.Prev = новый узел. Теперь цепочка цела в обе стороны. "
            + (oldNext is null ? "Узел встал в конец, поэтому tail тоже переехал на него. " : string.Empty)
            + "Вставка в известное место списка — O(1).",
            Snap(layout, Roles((node, CellRole.New)), ("cur", anchor))));
        return steps;
    }

    // ---------------------------------------------------------------- удаление

    public IReadOnlyList<AlgoStep<PlaylistState>> RemoveCurrent()
    {
        if (_current is null)
        {
            return [Step(StepKind.Skip, "Плейлист пуст", "Удалять нечего.", Snap())];
        }

        var steps = new List<AlgoStep<PlaylistState>>();
        var node = _current;
        var previous = node.Prev;
        var next = node.Next;
        var layout = _list.Nodes();
        var title = node.Value.Title;

        steps.Add(Step(
            StepKind.Info,
            $"Удаляем текущий трек «{title}»",
            "Чтобы вырезать узел из двусвязного списка, нужно знать двух его соседей — а они уже известны через ссылки "
            + $"Prev и Next самого узла. Слева: {(previous is null ? "никого (это голова)" : "«" + previous.Value.Title + "»")}, "
            + $"справа: {(next is null ? "никого (это хвост)" : "«" + next.Value.Title + "»")}.",
            Snap(layout, Roles((node, CellRole.Removed)), ("cur", node), ("prev", previous), ("next", next))));

        if (previous is null)
        {
            _list.Head = next;
        }
        else
        {
            previous.Next = next;
        }

        if (next is null)
        {
            _list.Tail = previous;
        }
        else
        {
            next.Prev = previous;
        }

        steps.Add(Step(
            StepKind.Action,
            "Перенаправляем ссылки соседей",
            (previous is null ? "Узел был головой: head = next. " : "prev.Next = next. ")
            + (next is null ? "Узел был хвостом: tail = prev." : "next.Prev = prev.")
            + " Соседи теперь ссылаются друг на друга в обход удаляемого. Красный узел больше не достижим ни слева направо, ни справа налево.",
            Snap(layout, Roles((node, CellRole.Removed)), ("cur", node), ("prev", previous), ("next", next))));

        _current = next ?? previous;
        _uids.Remove(node);
        node.Prev = null;
        node.Next = null;
        steps.Add(Step(
            StepKind.Result,
            _current is null ? "Плейлист стал пустым" : $"Теперь играет: {_current.Value.Title}",
            _current is null
                ? "Это был единственный трек. Теперь head = tail = null."
                : $"Текущим становится ближайший сосед: {(next is not null ? "следующий" : "предыдущий (удалённый узел был хвостом)")}. "
                  + "Остальные элементы никуда не сдвигались — в массиве пришлось бы сдвигать всё, что правее: O(n) против O(1) здесь.",
            Snap()));
        return steps;
    }
}
