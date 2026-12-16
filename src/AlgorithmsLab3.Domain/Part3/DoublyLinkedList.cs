namespace AlgorithmsLab3.Domain.Part3;

/// <summary>Узел двусвязного списка: знает и следующий, и предыдущий узел.</summary>
public sealed class DoublyNode<T>
{
    internal DoublyNode(T value) => Value = value;

    public T Value { get; }

    public DoublyNode<T>? Prev { get; internal set; }

    public DoublyNode<T>? Next { get; internal set; }
}

/// <summary>
/// Собственный двусвязный список (head, tail, ссылки Prev и Next у каждого узла).
/// Вставка и удаление известного узла выполняются за O(1).
/// </summary>
public sealed class DoublyLinkedList<T>
{
    public DoublyNode<T>? Head { get; internal set; }

    public DoublyNode<T>? Tail { get; internal set; }

    public int Count => Nodes().Count;

    public bool IsEmpty => Head is null;

    public DoublyNode<T> AddLast(T value)
    {
        var node = new DoublyNode<T>(value) { Prev = Tail };
        if (Tail is null)
        {
            Head = node;
        }
        else
        {
            Tail.Next = node;
        }

        Tail = node;
        return node;
    }

    public DoublyNode<T> AddFirst(T value)
    {
        var node = new DoublyNode<T>(value) { Next = Head };
        if (Head is null)
        {
            Tail = node;
        }
        else
        {
            Head.Prev = node;
        }

        Head = node;
        return node;
    }

    /// <summary>Вставляет значение сразу после <paramref name="anchor"/>.</summary>
    public DoublyNode<T> AddAfter(DoublyNode<T> anchor, T value)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        var node = new DoublyNode<T>(value) { Prev = anchor, Next = anchor.Next };
        if (anchor.Next is null)
        {
            Tail = node;
        }
        else
        {
            anchor.Next.Prev = node;
        }

        anchor.Next = node;
        return node;
    }

    /// <summary>Удаляет узел, перенаправив ссылки его соседей друг на друга.</summary>
    public void Remove(DoublyNode<T> node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node.Prev is null)
        {
            Head = node.Next;
        }
        else
        {
            node.Prev.Next = node.Next;
        }

        if (node.Next is null)
        {
            Tail = node.Prev;
        }
        else
        {
            node.Next.Prev = node.Prev;
        }

        node.Prev = null;
        node.Next = null;
    }

    public void Clear()
    {
        Head = null;
        Tail = null;
    }

    /// <summary>Узлы от головы к хвосту (по ссылкам Next).</summary>
    public List<DoublyNode<T>> Nodes()
    {
        var result = new List<DoublyNode<T>>();
        var seen = new HashSet<DoublyNode<T>>();
        for (var node = Head; node is not null && seen.Add(node); node = node.Next)
        {
            result.Add(node);
        }

        return result;
    }

    public List<T> ToList() => Nodes().Select(node => node.Value).ToList();

    /// <summary>Значения от хвоста к голове (по ссылкам Prev) — проверка корректности обратных ссылок.</summary>
    public List<T> ToListBackward()
    {
        var result = new List<T>();
        var seen = new HashSet<DoublyNode<T>>();
        for (var node = Tail; node is not null && seen.Add(node); node = node.Prev)
        {
            result.Add(node.Value);
        }

        return result;
    }
}
