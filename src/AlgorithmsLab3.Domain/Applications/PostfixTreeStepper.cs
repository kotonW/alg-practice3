using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.Domain.Applications;

/// <summary>
/// Пошаговое построение бинарного дерева из записи вида «5 3 1 * * 4 * * 8 * *».
/// Повторяет алгоритм <see cref="PostfixTree.Parse"/>: стек «незавершённых» узлов.
/// </summary>
public static class PostfixTreeStepper
{
    private sealed class SNode
    {
        public int Id;
        public string Label = string.Empty;
        public SNode? L;
        public SNode? R;
    }

    private sealed class Frame
    {
        public Frame(SNode node) => Node = node;

        public SNode Node { get; }

        public int Filled { get; set; }
    }

    private static VizNode? ToViz(SNode? node) =>
        node is null ? null : new VizNode(node.Id, node.Label, ToViz(node.L), ToViz(node.R));

    public static IReadOnlyList<AlgoStep<TreeStepState>> Run(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var rec = new StepRecorder<TreeStepState>();
        var tokens = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        SNode? root = null;
        var frames = new List<Frame>(); // последний — вершина стека
        var done = new HashSet<int>();
        var nextId = 1;

        TreeStepState Snap(int tokenIndex, SNode? current, NodeRole currentRole = NodeRole.Current)
        {
            var roles = new Dictionary<int, NodeRole>();
            foreach (var id in done)
            {
                roles[id] = NodeRole.Done;
            }

            foreach (var frame in frames)
            {
                roles[frame.Node.Id] = NodeRole.Path;
            }

            if (current is not null)
            {
                roles[current.Id] = currentRole;
            }

            var tokenCells = new List<LinearCell>();
            for (var i = 0; i < tokens.Length; i++)
            {
                var role = i < tokenIndex ? CellRole.Muted : i == tokenIndex ? CellRole.Active : CellRole.Normal;
                tokenCells.Add(new LinearCell(tokens[i], role));
            }

            return new TreeStepState(
                ToViz(root),
                roles,
                [
                    new LinearView("Запись (текущий токен подсвечен)", LinearKind.Sequence, tokenCells, "запись пуста"),
                    LinearView.StackOf(
                        "Стек незавершённых узлов (в скобках — сколько потомков уже определено из 2)",
                        frames.Select(f => $"{f.Node.Label} ({f.Filled}/2)"),
                        frames.Count - 1),
                ],
                string.Empty);
        }

        if (tokens.Length == 0)
        {
            rec.Add(StepKind.Error, "Запись пуста", "Введите запись дерева, например: 5 3 1 * * 4 * * 8 * *", Snap(-1, null));
            return rec.ToList();
        }

        rec.Add(
            StepKind.Info,
            "Как читать запись",
            "Запись описывает дерево обходом «узел → левое поддерево → правое поддерево». Значение — это узел, "
            + "а звёздочка * означает «потомка здесь нет». У каждого узла ровно два «слота»: левый и правый, "
            + "и каждый слот закрывается либо поддеревом, либо звёздочкой. Лист поэтому записывается как «значение * *». "
            + "Незавершённые узлы (те, у кого слоты ещё не заполнены) хранятся в стеке.",
            Snap(-1, null));

        void PopFull(List<string> notes)
        {
            while (frames.Count > 0 && frames[^1].Filled >= 2)
            {
                var finished = frames[^1];
                frames.RemoveAt(frames.Count - 1);
                done.Add(finished.Node.Id);
                notes.Add($"Оба слота узла «{finished.Node.Label}» заполнены — узел готов, снимаем его со стека.");
            }
        }

        for (var index = 0; index < tokens.Length; index++)
        {
            var token = tokens[index];
            var notes = new List<string>();

            if (token == "*")
            {
                if (frames.Count == 0)
                {
                    rec.Add(
                        StepKind.Error,
                        $"Токен {index + 1}: * в неправильном месте",
                        "Символ * закрывает свободный слот какого-то узла, но сейчас незавершённых узлов нет: "
                        + "звёздочка стоит в начале записи или после того, как дерево уже полностью построено.",
                        Snap(index, null));
                    return rec.ToList();
                }

                var frame = frames[^1];
                var slot = frame.Filled == 0 ? "левый" : "правый";
                frame.Filled++;
                var owner = frame.Node;
                notes.Add(
                    $"Звёздочка закрывает {slot} слот узла «{owner.Label}»: потомка здесь не будет.");
                PopFull(notes);
                rec.Add(
                    StepKind.Skip,
                    $"Токен {index + 1}: * — у «{owner.Label}» нет {(slot == "левый" ? "левого" : "правого")} потомка",
                    string.Join(' ', notes),
                    Snap(index, owner, NodeRole.Current));
                continue;
            }

            var node = new SNode { Id = nextId++, Label = token };
            if (frames.Count == 0)
            {
                if (root is not null)
                {
                    rec.Add(
                        StepKind.Error,
                        $"Токен {index + 1}: лишний узел «{token}»",
                        "Дерево уже полностью построено (стек пуст), а в записи остались ещё узлы. "
                        + "Корень у дерева только один.",
                        Snap(index, null));
                    return rec.ToList();
                }

                root = node;
                frames.Add(new Frame(node));
                rec.Add(
                    StepKind.Visit,
                    $"Токен {index + 1}: «{token}» — это корень",
                    $"Первый узел записи — всегда корень дерева. Создаём узел «{token}» и кладём его в стек "
                    + "как незавершённый: пока у него не определены ни левый, ни правый потомок.",
                    Snap(index, node, NodeRole.New));
                continue;
            }

            var parent = frames[^1];
            var isLeft = parent.Filled == 0;
            if (isLeft)
            {
                parent.Node.L = node;
            }
            else
            {
                parent.Node.R = node;
            }

            parent.Filled++;
            frames.Add(new Frame(node));
            rec.Add(
                StepKind.Visit,
                $"Токен {index + 1}: «{token}» — {(isLeft ? "левый" : "правый")} потомок «{parent.Node.Label}»",
                $"Читаем узел «{token}». Он занимает {(isLeft ? "левый" : "правый")} слот ближайшего незавершённого узла "
                + $"«{parent.Node.Label}» (того, что лежит на вершине стека). Теперь «{token}» сам становится "
                + "незавершённым и ложится на вершину стека — следующие токены будут относиться уже к нему.",
                Snap(index, node, NodeRole.New));
        }

        if (frames.Count > 0)
        {
            rec.Add(
                StepKind.Error,
                "Запись оборвалась раньше времени",
                $"Токены закончились, а в стеке остался незавершённый узел «{frames[^1].Node.Label}»: у него не хватает потомков "
                + "(возможно, пропущены звёздочки *).",
                Snap(tokens.Length, null));
            return rec.ToList();
        }

        var (count, height, leaves) = Measure(root);
        rec.Add(
            StepKind.Result,
            "Дерево построено",
            $"Токены закончились и стек пуст — все узлы получили по два слота. Итог: узлов — {count}, высота — {height}, "
            + $"листьев — {leaves}, корень — «{root!.Label}». Время построения O(n): каждый токен обработан один раз.",
            Snap(tokens.Length, null));
        return rec.ToList();
    }

    private static (int Count, int Height, int Leaves) Measure(SNode? node)
    {
        if (node is null)
        {
            return (0, 0, 0);
        }

        var left = Measure(node.L);
        var right = Measure(node.R);
        var leaves = node.L is null && node.R is null ? 1 : left.Leaves + right.Leaves;
        return (1 + left.Count + right.Count, 1 + Math.Max(left.Height, right.Height), leaves);
    }
}
