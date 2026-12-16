using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.Domain.Part3;

/// <summary>Роль узла префиксного дерева на рисунке.</summary>
public enum TrieRole
{
    Normal,

    /// <summary>Узел на пути префикса.</summary>
    Path,

    /// <summary>Последний узел префикса (корень поддерева автодополнений).</summary>
    Prefix,

    /// <summary>Узел поддерева под префиксом — из него получаются подсказки.</summary>
    Subtree,

    /// <summary>Узел, который сейчас проверяется.</summary>
    Current,

    /// <summary>Найденное слово.</summary>
    Found,

    /// <summary>Только что созданный узел.</summary>
    New,

    /// <summary>Узел, который удаляется.</summary>
    Removed,
}

/// <summary>Неизменяемый узел дерева для рисования. <see cref="IsEnd"/> — здесь заканчивается слово.</summary>
public sealed record TrieViz(int Id, string Label, bool IsEnd, IReadOnlyList<TrieViz> Children);

public sealed record TrieState(
    TrieViz Root,
    IReadOnlyDictionary<int, TrieRole> Roles,
    IReadOnlyList<LinearView> Strips,
    int WordCount,
    int NodeCount);

/// <summary>
/// Префиксное дерево (Trie): слова с общими началами делят общие узлы. Каждый узел — одна буква,
/// путь от корня до узла читается как префикс. Автодополнение — это обход поддерева под узлом префикса.
/// </summary>
public sealed class Trie
{
    internal sealed class Node
    {
        public Node(int id, char letter, Node? parent)
        {
            Id = id;
            Letter = letter;
            Parent = parent;
        }

        public int Id { get; }

        public char Letter { get; }

        public Node? Parent { get; }

        public bool IsEnd { get; set; }

        public SortedDictionary<char, Node> Children { get; } = [];
    }

    private int _nextId = 1;

    public Trie() => Root = new Node(_nextId++, '\0', null);

    internal Node Root { get; }

    public int WordCount { get; private set; }

    public int NodeCount => Count(Root);

    public static string Normalize(string? word)
    {
        var text = (word ?? string.Empty).Trim().ToLowerInvariant();
        if (text.Any(symbol => !char.IsLetter(symbol)))
        {
            throw new ArgumentException("Слово должно состоять только из букв.");
        }

        return text;
    }

    private static int Count(Node node) => 1 + node.Children.Values.Sum(Count);

    internal Node CreateChild(Node parent, char letter)
    {
        var node = new Node(_nextId++, letter, parent);
        parent.Children[letter] = node;
        return node;
    }

    internal void MarkEnd(Node node)
    {
        if (!node.IsEnd)
        {
            node.IsEnd = true;
            WordCount++;
        }
    }

    internal void UnmarkEnd(Node node)
    {
        if (node.IsEnd)
        {
            node.IsEnd = false;
            WordCount--;
        }
    }

    internal Node? Find(string prefix)
    {
        var node = Root;
        foreach (var letter in prefix)
        {
            if (!node.Children.TryGetValue(letter, out var child))
            {
                return null;
            }

            node = child;
        }

        return node;
    }

    public bool Insert(string word)
    {
        word = Normalize(word);
        if (word.Length == 0)
        {
            return false;
        }

        var node = Root;
        foreach (var letter in word)
        {
            node = node.Children.TryGetValue(letter, out var child) ? child : CreateChild(node, letter);
        }

        if (node.IsEnd)
        {
            return false;
        }

        MarkEnd(node);
        return true;
    }

    public bool Contains(string word)
    {
        word = Normalize(word);
        return word.Length > 0 && Find(word) is { IsEnd: true };
    }

    public bool Remove(string word)
    {
        word = Normalize(word);
        if (word.Length == 0 || Find(word) is not { IsEnd: true } node)
        {
            return false;
        }

        UnmarkEnd(node);
        Prune(node);
        return true;
    }

    internal static void Prune(Node node)
    {
        var current = node;
        while (current.Parent is { } parent && current.Children.Count == 0 && !current.IsEnd)
        {
            parent.Children.Remove(current.Letter);
            current = parent;
        }
    }

    /// <summary>Слова с данным префиксом в алфавитном порядке (не больше <paramref name="limit"/>).</summary>
    public IReadOnlyList<string> WordsWithPrefix(string prefix, int limit = int.MaxValue)
    {
        prefix = Normalize(prefix);
        var result = new List<string>();
        if (Find(prefix) is { } node)
        {
            Collect(node, prefix, result, limit);
        }

        return result;
    }

    internal static void Collect(Node node, string text, List<string> result, int limit)
    {
        if (result.Count >= limit)
        {
            return;
        }

        if (node.IsEnd)
        {
            result.Add(text);
        }

        foreach (var (letter, child) in node.Children)
        {
            Collect(child, text + letter, result, limit);
        }
    }

    internal TrieViz ToViz(Node node) =>
        new(node.Id, node.Letter == '\0' ? "∅" : node.Letter.ToString(), node.IsEnd, node.Children.Values.Select(ToViz).ToList());
}

/// <summary>Пошаговая работа с Trie: вставка, поиск, удаление и автодополнение.</summary>
public sealed class TrieDemo
{
    private readonly Trie _trie = new();

    public TrieDemo(IEnumerable<string>? initial = null)
    {
        foreach (var word in initial ?? [])
        {
            _trie.Insert(word);
        }
    }

    public Trie Trie => _trie;

    public TrieState Snapshot() => Snap(null, null);

    private TrieState Snap(
        Dictionary<int, TrieRole>? roles,
        IReadOnlyList<LinearView>? strips,
        TrieViz? rootOverride = null) =>
        new(
            rootOverride ?? _trie.ToViz(_trie.Root),
            roles ?? [],
            strips ?? [],
            _trie.WordCount,
            _trie.NodeCount);

    private static AlgoStep<TrieState> Step(StepKind kind, string title, string text, TrieState state) =>
        new(kind, title, text, state);

    // ---------------------------------------------------------------- вставка

    public IReadOnlyList<AlgoStep<TrieState>> Insert(string rawWord)
    {
        var word = Trie.Normalize(rawWord);
        if (word.Length == 0)
        {
            throw new ArgumentException("Введите слово.");
        }

        var steps = new List<AlgoStep<TrieState>>();
        var path = new List<int>();
        var node = _trie.Root;
        steps.Add(Step(
            StepKind.Info,
            $"Вставляем слово «{word}»",
            "Идём от корня по буквам слова. Если для буквы уже есть узел-потомок — переходим по нему (общее начало слов хранится "
            + "один раз). Если нет — создаём новый узел. В конце отмечаем узел как «здесь слово заканчивается».",
            Snap(Roles(path, node.Id, TrieRole.Current), null)));

        var created = 0;
        for (var index = 0; index < word.Length; index++)
        {
            var letter = word[index];
            path.Add(node.Id);
            if (node.Children.TryGetValue(letter, out var child))
            {
                node = child;
                steps.Add(Step(
                    StepKind.Action,
                    $"Буква «{letter}»: узел уже есть — идём по нему",
                    $"От текущего узла уже ведёт ребро «{letter}». Значит, начало «{word[..(index + 1)]}» "
                    + "у нас уже хранится (общий префикс с другим словом), создавать ничего не нужно.",
                    Snap(Roles(path, node.Id, TrieRole.Current), null)));
            }
            else
            {
                node = _trie.CreateChild(node, letter);
                created++;
                steps.Add(Step(
                    StepKind.Visit,
                    $"Буква «{letter}»: узла нет — создаём",
                    $"От текущего узла нет ребра «{letter}», поэтому создаём новый узел (зелёный). Он хранит только одну букву, "
                    + $"а префикс «{word[..(index + 1)]}» читается как путь от корня.",
                    Snap(Roles(path, node.Id, TrieRole.New), null)));
            }
        }

        if (node.IsEnd)
        {
            steps.Add(Step(
                StepKind.Skip,
                $"Слово «{word}» уже есть в словаре",
                "Узел уже отмечен как конец слова, поэтому ничего не меняется.",
                Snap(Roles(path, node.Id, TrieRole.Found), null)));
            return steps;
        }

        _trie.MarkEnd(node);
        steps.Add(Step(
            StepKind.Result,
            $"«{word}» добавлено",
            $"Узел последней буквы отмечен как конец слова (двойное кольцо). Новых узлов создано: {created}, "
            + $"всего слов: {_trie.WordCount}. Время вставки — O(длина слова), от размера словаря оно не зависит.",
            Snap(Roles(path, node.Id, TrieRole.New), null)));
        return steps;
    }

    // ------------------------------------------------------------------ поиск

    public IReadOnlyList<AlgoStep<TrieState>> Search(string rawWord)
    {
        var word = Trie.Normalize(rawWord);
        if (word.Length == 0)
        {
            throw new ArgumentException("Введите слово.");
        }

        var steps = new List<AlgoStep<TrieState>>();
        var path = new List<int>();
        var node = _trie.Root;
        steps.Add(Step(
            StepKind.Info,
            $"Ищем слово «{word}»",
            "Идём от корня по буквам. Если нужного ребра нет — слова точно нет. Если дошли до конца — проверяем, "
            + "отмечен ли последний узел как конец слова (иначе это только начало другого слова).",
            Snap(Roles(path, node.Id, TrieRole.Current), null)));

        for (var index = 0; index < word.Length; index++)
        {
            path.Add(node.Id);
            if (!node.Children.TryGetValue(word[index], out var child))
            {
                steps.Add(Step(
                    StepKind.Result,
                    $"Слова «{word}» нет",
                    $"От текущего узла нет ребра «{word[index]}»: ни одного слова, начинающегося с «{word[..(index + 1)]}», в словаре нет.",
                    Snap(Roles(path, node.Id, TrieRole.Removed), null)));
                return steps;
            }

            node = child;
            steps.Add(Step(
                StepKind.Action,
                $"Буква «{word[index]}»: идём дальше",
                $"Ребро «{word[index]}» есть. Пройдено букв: {index + 1} из {word.Length}.",
                Snap(Roles(path, node.Id, TrieRole.Current), null)));
        }

        steps.Add(node.IsEnd
            ? Step(
                StepKind.Result,
                $"Слово «{word}» найдено",
                "Дошли до конца слова, и узел отмечен как конец слова. Сравнений букв — столько же, сколько букв в слове: O(длина слова).",
                Snap(Roles(path, node.Id, TrieRole.Found), null))
            : Step(
                StepKind.Result,
                $"«{word}» — только начало других слов",
                "Путь существует, но узел не отмечен как конец слова: «" + word + "» встречается лишь как префикс более длинных слов.",
                Snap(Roles(path, node.Id, TrieRole.Prefix), null)));
        return steps;
    }

    // ---------------------------------------------------------------- удаление

    public IReadOnlyList<AlgoStep<TrieState>> Remove(string rawWord)
    {
        var word = Trie.Normalize(rawWord);
        if (word.Length == 0)
        {
            throw new ArgumentException("Введите слово.");
        }

        var steps = new List<AlgoStep<TrieState>>();
        var path = new List<int>();
        var node = _trie.Root;
        steps.Add(Step(
            StepKind.Info,
            $"Удаляем слово «{word}»",
            "Сначала находим слово обычным поиском. Затем снимаем отметку «конец слова», а узлы, которые больше не нужны "
            + "ни одному слову (без потомков и не конец другого слова), удаляем снизу вверх.",
            Snap(Roles(path, node.Id, TrieRole.Current), null)));

        foreach (var letter in word)
        {
            path.Add(node.Id);
            if (!node.Children.TryGetValue(letter, out var child))
            {
                steps.Add(Step(
                    StepKind.Skip,
                    $"Слова «{word}» нет — удалять нечего",
                    $"Нет ребра «{letter}»: такого слова в словаре нет, дерево не меняется.",
                    Snap(Roles(path, node.Id, TrieRole.Removed), null)));
                return steps;
            }

            node = child;
        }

        if (!node.IsEnd)
        {
            steps.Add(Step(
                StepKind.Skip,
                $"«{word}» — не слово, а префикс",
                "Путь есть, но узел не отмечен как конец слова: это только начало других слов, удалять нечего.",
                Snap(Roles(path, node.Id, TrieRole.Prefix), null)));
            return steps;
        }

        steps.Add(Step(
            StepKind.Visit,
            $"Слово «{word}» найдено",
            "Нашли последний узел слова. Теперь снимем с него отметку конца слова.",
            Snap(Roles(path, node.Id, TrieRole.Found), null)));

        _trie.UnmarkEnd(node);
        var hasChildren = node.Children.Count > 0;
        steps.Add(Step(
            StepKind.Action,
            "Снимаем отметку «конец слова»",
            hasChildren
                ? "У узла есть потомки — значит, он нужен другим, более длинным словам. Узел остаётся, пропадает только отметка слова."
                : "У узла нет потомков: после снятия отметки он никому не нужен, и его можно удалить вместе с цепочкой лишних предков.",
            Snap(Roles(path, node.Id, TrieRole.Removed), null)));

        if (!hasChildren)
        {
            var removedIds = new List<int>();
            var current = node;
            while (current.Parent is { } parent && current.Children.Count == 0 && !current.IsEnd)
            {
                removedIds.Add(current.Id);
                parent.Children.Remove(current.Letter);
                current = parent;
            }

            steps.Add(Step(
                StepKind.Action,
                $"Удаляем лишние узлы: {removedIds.Count}",
                "Поднимаемся от последней буквы к корню и удаляем узлы, пока не встретим узел, который нужен другому слову "
                + "(у него есть другие потомки или он сам конец слова). Общий префикс с другими словами сохраняется.",
                Snap([], null)));
        }

        steps.Add(Step(
            StepKind.Result,
            $"«{word}» удалено",
            $"В словаре осталось слов: {_trie.WordCount}, узлов: {_trie.NodeCount}. Время — O(длина слова).",
            Snap(null, null)));
        return steps;
    }

    // ---------------------------------------------------------- автодополнение

    /// <summary>Подсказки по префиксу: подсвечивает путь префикса и всё поддерево под ним.</summary>
    public AlgoStep<TrieState> Autocomplete(string rawPrefix, int limit = 10)
    {
        var prefix = Trie.Normalize(rawPrefix);
        var path = new List<int>();
        var node = _trie.Root;
        for (var index = 0; index < prefix.Length; index++)
        {
            path.Add(node.Id);
            if (!node.Children.TryGetValue(prefix[index], out var child))
            {
                var roles = Roles(path, node.Id, TrieRole.Removed);
                return Step(
                    StepKind.Skip,
                    $"Префикс «{prefix}»: подсказок нет",
                    $"Путь по буквам оборвался на «{prefix[index]}»: от узла после «{prefix[..index]}» нет ребра «{prefix[index]}». "
                    + "Значит, ни одно слово словаря не начинается с этого префикса. Определили это за "
                    + $"{index + 1} шаг(а/ов) — не перебирая весь словарь.",
                    Snap(roles, [LinearView.SequenceOf("Подсказки", [], null, CellRole.Done, "ничего не найдено")]));
            }

            node = child;
        }

        var words = new List<string>();
        Trie.Collect(node, prefix, words, int.MaxValue);
        var shown = words.Take(limit).ToList();

        var roleMap = new Dictionary<int, TrieRole>();
        MarkSubtree(node, roleMap);
        foreach (var id in path)
        {
            roleMap[id] = TrieRole.Path;
        }

        roleMap[node.Id] = TrieRole.Prefix;

        var strips = new List<LinearView>
        {
            LinearView.SequenceOf(
                words.Count > limit ? $"Подсказки (показано {limit} из {words.Count})" : $"Подсказки ({words.Count})",
                shown,
                null,
                CellRole.Done,
                "в словаре нет слов с этим префиксом"),
        };

        if (prefix.Length == 0)
        {
            return Step(
                StepKind.Info,
                "Пустой префикс — подходят все слова",
                $"Пока ничего не введено, поддерево начинается от корня, то есть подходит весь словарь ({words.Count} слов). "
                + "Начните вводить буквы: подсвеченное поддерево будет сужаться.",
                Snap(roleMap, strips));
        }

        return Step(
            StepKind.Result,
            $"Префикс «{prefix}»: найдено слов — {words.Count}",
            $"Прошли по буквам «{prefix}» от корня — всего {prefix.Length} шаг(а/ов) (синий путь). Узел последней буквы "
            + "(жёлтый) — корень поддерева. Все слова с этим префиксом лежат ТОЛЬКО под ним (голубое поддерево), "
            + "поэтому достаточно обойти его, а не перебирать весь словарь. "
            + (words.Count > 0 ? "Подсказки в алфавитном порядке: " + string.Join(", ", shown) + "." : string.Empty),
            Snap(roleMap, strips));
    }

    private static void MarkSubtree(Trie.Node node, Dictionary<int, TrieRole> roles)
    {
        foreach (var child in node.Children.Values)
        {
            roles[child.Id] = TrieRole.Subtree;
            MarkSubtree(child, roles);
        }
    }

    private static Dictionary<int, TrieRole> Roles(IEnumerable<int> path, int current, TrieRole currentRole)
    {
        var roles = new Dictionary<int, TrieRole>();
        foreach (var id in path)
        {
            roles[id] = TrieRole.Path;
        }

        roles[current] = currentRole;
        return roles;
    }
}
