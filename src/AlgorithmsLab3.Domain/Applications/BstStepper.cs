using System.Globalization;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.Domain.Applications;

/// <summary>
/// Пошаговые версии операций двоичного дерева поиска. Работают на собственной копии дерева
/// и <b>не изменяют</b> переданное <see cref="BinarySearchTree"/>: после показа шагов вызывающий код
/// сам применяет операцию к настоящему дереву.
/// </summary>
public static class BstStepper
{
    private sealed class SNode
    {
        public int Id;
        public int Value;
        public SNode? L;
        public SNode? R;
    }

    private sealed class Sim
    {
        private int _nextId = 1;

        public SNode? Root { get; set; }

        public static Sim From(BstNode? root)
        {
            var sim = new Sim();
            sim.Root = sim.Copy(root);
            return sim;
        }

        public SNode Create(int value) => new() { Id = _nextId++, Value = value };

        public VizNode? ToViz(SNode? node) =>
            node is null
                ? null
                : new VizNode(node.Id, node.Value.ToString(CultureInfo.InvariantCulture), ToViz(node.L), ToViz(node.R));

        private SNode? Copy(BstNode? node)
        {
            if (node is null)
            {
                return null;
            }

            var copy = Create(node.Value);
            copy.L = Copy(node.Left);
            copy.R = Copy(node.Right);
            return copy;
        }
    }

    private static string Num(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static Dictionary<int, NodeRole> Roles(
        IEnumerable<int>? path = null,
        int? current = null,
        NodeRole currentRole = NodeRole.Current,
        IEnumerable<int>? done = null)
    {
        var roles = new Dictionary<int, NodeRole>();
        if (path is not null)
        {
            foreach (var id in path)
            {
                roles[id] = NodeRole.Path;
            }
        }

        if (done is not null)
        {
            foreach (var id in done)
            {
                roles[id] = NodeRole.Done;
            }
        }

        if (current is { } value)
        {
            roles[value] = currentRole;
        }

        return roles;
    }

    private static TreeStepState State(
        Sim sim,
        Dictionary<int, NodeRole> roles,
        IReadOnlyList<LinearView>? strips = null,
        string caption = "") =>
        new(sim.ToViz(sim.Root), roles, strips ?? [], caption);

    /// <summary>Снимок дерева без подсветки — для начального экрана и состояния «между операциями».</summary>
    public static TreeStepState Snapshot(BinarySearchTree tree)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var sim = Sim.From(tree.Root);
        return State(sim, Roles());
    }

    // ----------------------------------------------------------------- вставка

    public static IReadOnlyList<AlgoStep<TreeStepState>> Insert(BinarySearchTree tree, int value)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var sim = Sim.From(tree.Root);
        var rec = new StepRecorder<TreeStepState>();
        var path = new List<int>();

        rec.Add(
            StepKind.Info,
            $"Вставляем значение {value}",
            "В двоичном дереве поиска у каждого узла всё левое поддерево меньше него, а всё правое — больше. "
            + $"Чтобы вставить {value}, спускаемся от корня вниз: на каждом узле сравниваем и выбираем сторону, "
            + "пока не найдём свободное место.",
            State(sim, Roles()));

        if (sim.Root is null)
        {
            sim.Root = sim.Create(value);
            rec.Add(
                StepKind.Result,
                "Дерево пусто — значение становится корнем",
                $"Корня ещё нет, поэтому новый узел {value} просто становится корнем дерева.",
                State(sim, Roles(null, sim.Root.Id, NodeRole.New)));
            return rec.ToList();
        }

        var current = sim.Root;
        while (true)
        {
            if (value == current.Value)
            {
                rec.Add(
                    StepKind.Skip,
                    $"{value} уже есть в дереве — дубликат не добавляем",
                    $"Значение совпало с узлом {current.Value}. Наше дерево — это множество: одинаковые значения "
                    + "в нём не хранятся, поэтому дерево не меняется.",
                    State(sim, Roles(path, current.Id, NodeRole.Found)));
                return rec.ToList();
            }

            var goLeft = value < current.Value;
            var child = goLeft ? current.L : current.R;
            rec.Add(
                StepKind.Action,
                $"Сравниваем {value} и {current.Value}: {(goLeft ? "меньше → влево" : "больше → вправо")}",
                $"{value} {(goLeft ? "<" : ">")} {current.Value}, значит новое значение должно лежать "
                + $"{(goLeft ? "в левом" : "в правом")} поддереве узла {current.Value}. "
                + (child is null
                    ? $"Но {(goLeft ? "левого" : "правого")} потомка у узла {current.Value} нет — это и есть свободное место."
                    : $"Переходим к узлу {child.Value}."),
                State(sim, Roles(path, current.Id)));

            if (child is null)
            {
                var node = sim.Create(value);
                if (goLeft)
                {
                    current.L = node;
                }
                else
                {
                    current.R = node;
                }

                rec.Add(
                    StepKind.Visit,
                    $"Создаём узел {value} как {(goLeft ? "левого" : "правого")} потомка {current.Value}",
                    $"Новый узел {value} подвешен к узлу {current.Value}. Теперь инвариант дерева сохранён: "
                    + "слева от каждого узла — меньшие значения, справа — большие.",
                    State(sim, Roles(path.Append(current.Id), node.Id, NodeRole.New)));
                return rec.ToList();
            }

            path.Add(current.Id);
            current = child;
        }
    }

    // ------------------------------------------------------------------- поиск

    public static IReadOnlyList<AlgoStep<TreeStepState>> Search(BinarySearchTree tree, int value)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var sim = Sim.From(tree.Root);
        var rec = new StepRecorder<TreeStepState>();
        var path = new List<int>();

        rec.Add(
            StepKind.Info,
            $"Ищем значение {value}",
            "Поиск идёт так же, как вставка: от корня вниз. Если искомое меньше текущего узла — идём влево, "
            + "если больше — вправо. Каждое сравнение отсекает половину (в сбалансированном дереве) оставшихся узлов.",
            State(sim, Roles()));

        var current = sim.Root;
        while (current is not null)
        {
            if (value == current.Value)
            {
                rec.Add(
                    StepKind.Result,
                    $"Нашли {value}!",
                    $"Значение узла равно искомому — {value} есть в множестве. Понадобилось сравнений: {path.Count + 1}.",
                    State(sim, Roles(path, current.Id, NodeRole.Found)));
                return rec.ToList();
            }

            var goLeft = value < current.Value;
            rec.Add(
                StepKind.Action,
                $"{value} {(goLeft ? "<" : ">")} {current.Value} → {(goLeft ? "влево" : "вправо")}",
                $"Искомое {value} {(goLeft ? "меньше" : "больше")} значения {current.Value}, поэтому, если оно в дереве, "
                + $"то только в {(goLeft ? "левом" : "правом")} поддереве.",
                State(sim, Roles(path, current.Id)));
            path.Add(current.Id);
            current = goLeft ? current.L : current.R;
        }

        rec.Add(
            StepKind.Result,
            $"{value} не найдено",
            $"Дошли до пустого места (null) и не встретили {value}. Значит, в множестве такого значения нет. "
            + $"Сравнений сделано: {path.Count}.",
            State(sim, Roles(path)));
        return rec.ToList();
    }

    // ------------------------------------------------------------ минимум и максимум

    public static IReadOnlyList<AlgoStep<TreeStepState>> Extreme(BinarySearchTree tree, bool findMin)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var sim = Sim.From(tree.Root);
        var rec = new StepRecorder<TreeStepState>();
        var word = findMin ? "минимум" : "максимум";
        var side = findMin ? "влево" : "вправо";

        if (sim.Root is null)
        {
            rec.Add(StepKind.Result, "Дерево пусто", $"В пустом дереве нет элементов, поэтому {word} найти нельзя.", State(sim, Roles()));
            return rec.ToList();
        }

        rec.Add(
            StepKind.Info,
            $"Ищем {word}",
            findMin
                ? "Меньшие значения всегда лежат слева, поэтому минимум — это самый левый узел: идём влево, пока можем."
                : "Большие значения всегда лежат справа, поэтому максимум — это самый правый узел: идём вправо, пока можем.",
            State(sim, Roles()));

        var path = new List<int>();
        var current = sim.Root;
        while (true)
        {
            var next = findMin ? current.L : current.R;
            if (next is null)
            {
                rec.Add(
                    StepKind.Result,
                    $"{(findMin ? "Минимум" : "Максимум")} = {current.Value}",
                    $"У узла {current.Value} нет потомка {(findMin ? "слева" : "справа")} — дальше идти некуда. "
                    + $"Это и есть {word} множества.",
                    State(sim, Roles(path, current.Id, NodeRole.Found)));
                return rec.ToList();
            }

            rec.Add(
                StepKind.Action,
                $"Узел {current.Value}: идём {side}",
                $"У узла {current.Value} есть {(findMin ? "левый" : "правый")} потомок {next.Value}, "
                + $"значит {word} находится там. Идём {side}.",
                State(sim, Roles(path, current.Id)));
            path.Add(current.Id);
            current = next;
        }
    }

    // ----------------------------------------------------------------- удаление

    public static IReadOnlyList<AlgoStep<TreeStepState>> Remove(BinarySearchTree tree, int value)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var sim = Sim.From(tree.Root);
        var rec = new StepRecorder<TreeStepState>();
        var path = new List<int>();

        rec.Add(
            StepKind.Info,
            $"Удаляем значение {value}",
            "Сначала нужно найти узел обычным поиском. Дальше всё зависит от числа потомков у найденного узла: "
            + "0 (лист), 1 или 2 — для каждого случая своё правило, чтобы дерево осталось корректным.",
            State(sim, Roles()));

        SNode? parent = null;
        var isLeft = false;
        var current = sim.Root;
        while (current is not null && current.Value != value)
        {
            var goLeft = value < current.Value;
            rec.Add(
                StepKind.Action,
                $"{value} {(goLeft ? "<" : ">")} {current.Value} → {(goLeft ? "влево" : "вправо")}",
                $"Ищем узел {value}: он {(goLeft ? "меньше" : "больше")} {current.Value}, идём {(goLeft ? "влево" : "вправо")}.",
                State(sim, Roles(path, current.Id)));
            path.Add(current.Id);
            parent = current;
            isLeft = goLeft;
            current = goLeft ? current.L : current.R;
        }

        if (current is null)
        {
            rec.Add(
                StepKind.Skip,
                $"{value} не найдено — удалять нечего",
                $"Дошли до пустого места и не нашли {value}. Дерево остаётся без изменений.",
                State(sim, Roles(path)));
            return rec.ToList();
        }

        void Replace(SNode? replacement)
        {
            if (parent is null)
            {
                sim.Root = replacement;
            }
            else if (isLeft)
            {
                parent.L = replacement;
            }
            else
            {
                parent.R = replacement;
            }
        }

        rec.Add(
            StepKind.Visit,
            $"Нашли узел {value}",
            $"Узел с значением {value} найден. Смотрим, сколько у него потомков: "
            + $"{(current.L is null ? "левого нет" : "левый есть")}, {(current.R is null ? "правого нет" : "правый есть")}.",
            State(sim, Roles(path, current.Id, NodeRole.Found)));

        if (current.L is null && current.R is null)
        {
            rec.Add(
                StepKind.Action,
                "Случай 1: узел — лист",
                "У узла нет потомков, его можно просто убрать: ссылка на него у родителя станет пустой (null).",
                State(sim, Roles(path, current.Id, NodeRole.Removed)));
            Replace(null);
            rec.Add(
                StepKind.Result,
                $"Лист {value} удалён",
                "Дерево осталось корректным: остальные узлы не затронуты.",
                State(sim, Roles(path.Where(id => id != current.Id))));
            return rec.ToList();
        }

        if (current.L is null || current.R is null)
        {
            var child = current.L ?? current.R!;
            rec.Add(
                StepKind.Action,
                $"Случай 2: один потомок ({child.Value})",
                $"У узла {value} только один потомок — {child.Value}. Его поддерево целиком поднимается на место удаляемого узла: "
                + "родитель теперь ссылается прямо на него. Порядок значений при этом не нарушается.",
                State(sim, Roles(path, current.Id, NodeRole.Removed).WithRole(child.Id, NodeRole.Path)));
            Replace(child);
            rec.Add(
                StepKind.Result,
                $"Узел {value} удалён, поддерево {child.Value} поднялось",
                $"Родитель узла {value} теперь указывает на {child.Value}.",
                State(sim, Roles(path, child.Id, NodeRole.Found)));
            return rec.ToList();
        }

        // Два потомка: ищем преемника — минимум правого поддерева.
        rec.Add(
            StepKind.Action,
            "Случай 3: два потомка — нужен преемник",
            $"Если просто убрать узел {value}, два его поддерева «осиротеют». Поэтому на его место ставят преемника — "
            + "узел со следующим по величине значением. Это минимум правого поддерева: самый левый узел справа.",
            State(sim, Roles(path, current.Id, NodeRole.Found)));

        var successorParent = current;
        var successor = current.R;
        rec.Add(
            StepKind.Action,
            $"Идём в правое поддерево: {successor.Value}",
            $"Сначала шагаем один раз вправо — к узлу {successor.Value} — и дальше будем идти только влево.",
            State(sim, Roles(path.Append(current.Id), successor.Id)));
        var trail = new List<int>(path) { current.Id };
        while (successor.L is not null)
        {
            trail.Add(successor.Id);
            successorParent = successor;
            successor = successor.L;
            rec.Add(
                StepKind.Action,
                $"Идём влево: {successor.Value}",
                $"У предыдущего узла есть левый потомок, значит меньшее значение — слева. Переходим к {successor.Value}.",
                State(sim, Roles(trail, successor.Id)));
        }

        rec.Add(
            StepKind.Visit,
            $"Преемник найден: {successor.Value}",
            $"У узла {successor.Value} нет левого потомка — это самый левый узел правого поддерева, то есть наименьшее "
            + $"значение, которое больше {value}. Именно оно подходит на место удаляемого.",
            State(sim, Roles(trail, successor.Id, NodeRole.Found)));

        var oldValue = current.Value;
        current.Value = successor.Value;
        rec.Add(
            StepKind.Action,
            $"Копируем {successor.Value} в узел, где было {oldValue}",
            $"Записываем значение преемника в удаляемый узел: узел теперь хранит {current.Value}. "
            + $"Старое значение {oldValue} исчезло из дерева, но значение {successor.Value} пока встречается дважды — "
            + "второй (нижний) экземпляр сейчас удалим.",
            State(sim, Roles(path, current.Id, NodeRole.Current).WithRole(successor.Id, NodeRole.Removed)));

        if (successorParent == current)
        {
            current.R = successor.R;
        }
        else
        {
            successorParent.L = successor.R;
        }

        rec.Add(
            StepKind.Result,
            $"Преемник {successor.Value} вырезан из нижней позиции",
            "Нижний экземпляр удалён: на его место встал его правый потомок (или пустое место). "
            + "Левого потомка у него по построению не было, так что потеряться ничего не могло. Дерево снова корректно.",
            State(sim, Roles(path, current.Id, NodeRole.Found)));
        return rec.ToList();
    }

    private static Dictionary<int, NodeRole> WithRole(this Dictionary<int, NodeRole> roles, int id, NodeRole role)
    {
        roles[id] = role;
        return roles;
    }

    // ------------------------------------------------------------------- обходы

    public static IReadOnlyList<AlgoStep<TreeStepState>> Traverse(BinarySearchTree tree, TreeTraversal order)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var sim = Sim.From(tree.Root);
        return order switch
        {
            TreeTraversal.InOrder => InOrder(sim),
            TreeTraversal.PreOrder => PreOrder(sim),
            TreeTraversal.PostOrder => PostOrder(sim),
            TreeTraversal.LevelOrder => LevelOrder(sim),
            _ => throw new ArgumentOutOfRangeException(nameof(order), order, null),
        };
    }

    private static IReadOnlyList<AlgoStep<TreeStepState>> EmptyTraversal(Sim sim)
    {
        var rec = new StepRecorder<TreeStepState>();
        rec.Add(StepKind.Result, "Дерево пусто", "Обходить нечего.", State(sim, Roles()));
        return rec.ToList();
    }

    private static IReadOnlyList<LinearView> Strips(
        string stackTitle,
        bool queue,
        IEnumerable<SNode> pending,
        IEnumerable<SNode> output,
        LinearView? extra = null)
    {
        var list = new List<LinearView>
        {
            queue
                ? LinearView.QueueOf(stackTitle, pending.Select(n => Num(n.Value)), pending.Any() ? 0 : null)
                : LinearView.StackOf(stackTitle, pending.Select(n => Num(n.Value)), pending.Count() - 1),
        };
        if (extra is not null)
        {
            list.Add(extra);
        }

        list.Add(LinearView.SequenceOf("Результат обхода", output.Select(n => Num(n.Value)), null, CellRole.Done, "пока пусто"));
        return list;
    }

    private static IReadOnlyList<AlgoStep<TreeStepState>> InOrder(Sim sim)
    {
        if (sim.Root is null)
        {
            return EmptyTraversal(sim);
        }

        var rec = new StepRecorder<TreeStepState>();
        var stack = new List<SNode>();
        var output = new List<SNode>();

        TreeStepState Snap(SNode? current) =>
            State(
                sim,
                Roles(stack.Select(n => n.Id), current?.Id, NodeRole.Current, output.Select(n => n.Id)),
                Strips("Стек (вершина — справа)", false, stack, output));

        rec.Add(
            StepKind.Info,
            "Симметричный обход (in-order): левое → узел → правое",
            "Для каждого узла сначала обходим всё его левое поддерево, затем выводим сам узел, затем обходим правое. "
            + "В дереве поиска так значения выводятся по возрастанию. Рекурсию заменяет стек: в нём лежат узлы, "
            + "к которым нужно вернуться, когда закончим с их левой частью.",
            Snap(null));

        var current = sim.Root;
        while (current is not null || stack.Count > 0)
        {
            while (current is not null)
            {
                stack.Add(current);
                rec.Add(
                    StepKind.Action,
                    $"Кладём {current.Value} в стек и идём влево",
                    $"Узел {current.Value} пока не выводим — сначала нужно обойти его левое поддерево. "
                    + "Запоминаем узел в стеке, чтобы вернуться. "
                    + (current.L is null
                        ? "Слева пусто — спускаться дальше некуда."
                        : $"Спускаемся влево, к узлу {current.L.Value}."),
                    Snap(current));
                current = current.L;
            }

            var node = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            output.Add(node);
            rec.Add(
                StepKind.Visit,
                $"Достаём {node.Value} из стека и выводим",
                $"Левое поддерево узла {node.Value} закончилось, значит пора вывести сам узел: {node.Value}. "
                + (node.R is null
                    ? "Правого поддерева нет, поэтому следующим возьмём узел из стека."
                    : $"Затем нужно обойти правое поддерево — перейдём к узлу {node.R.Value}."),
                Snap(node));
            current = node.R;
        }

        rec.Add(
            StepKind.Result,
            "Обход закончен",
            $"Стек пуст, узлы закончились. Результат: {string.Join(" ", output.Select(n => Num(n.Value)))}. "
            + "Видно, что значения идут строго по возрастанию.",
            Snap(null));
        return rec.ToList();
    }

    private static IReadOnlyList<AlgoStep<TreeStepState>> PreOrder(Sim sim)
    {
        if (sim.Root is null)
        {
            return EmptyTraversal(sim);
        }

        var rec = new StepRecorder<TreeStepState>();
        var stack = new List<SNode> { sim.Root };
        var output = new List<SNode>();

        TreeStepState Snap(SNode? current) =>
            State(
                sim,
                Roles(stack.Select(n => n.Id), current?.Id, NodeRole.Current, output.Select(n => n.Id)),
                Strips("Стек (вершина — справа)", false, stack, output));

        rec.Add(
            StepKind.Info,
            "Прямой обход (pre-order): узел → левое → правое",
            "Сначала выводим сам узел, потом обходим левое поддерево, потом правое. Кладём корень в стек. "
            + "Дальше повторяем: достали узел — вывели — положили его детей. Правого кладём первым, а левого вторым, "
            + "чтобы левый оказался на вершине стека и был обработан раньше.",
            Snap(null));

        while (stack.Count > 0)
        {
            var node = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            output.Add(node);
            var pushed = new List<string>();
            if (node.R is not null)
            {
                stack.Add(node.R);
                pushed.Add($"правого {node.R.Value}");
            }

            if (node.L is not null)
            {
                stack.Add(node.L);
                pushed.Add($"левого {node.L.Value}");
            }

            rec.Add(
                StepKind.Visit,
                $"Достаём {node.Value}, выводим",
                $"Достали узел {node.Value} с вершины стека и сразу вывели его. "
                + (pushed.Count == 0
                    ? "У него нет потомков, класть в стек нечего."
                    : $"Затем кладём в стек его потомков: {string.Join(", затем ", pushed)}."),
                Snap(node));
        }

        rec.Add(
            StepKind.Result,
            "Обход закончен",
            $"Стек пуст. Результат: {string.Join(" ", output.Select(n => Num(n.Value)))}. "
            + "Корень всегда выводится первым — такой порядок удобен, чтобы скопировать или сохранить дерево.",
            Snap(null));
        return rec.ToList();
    }

    private static IReadOnlyList<AlgoStep<TreeStepState>> PostOrder(Sim sim)
    {
        if (sim.Root is null)
        {
            return EmptyTraversal(sim);
        }

        var rec = new StepRecorder<TreeStepState>();
        var stack = new List<SNode> { sim.Root };
        var second = new List<SNode>();
        var output = new List<SNode>();
        SNode? lastOut = null;

        TreeStepState Snap(SNode? current) =>
            State(
                sim,
                Roles(stack.Select(n => n.Id), current?.Id, NodeRole.Current, output.Select(n => n.Id)),
                Strips(
                    "Стек обхода (вершина — справа)",
                    false,
                    stack,
                    output,
                    LinearView.StackOf("Второй стек (узлы «наизнанку»)", second.Select(n => Num(n.Value)), second.Count - 1)));
        _ = lastOut;

        rec.Add(
            StepKind.Info,
            "Обратный обход (post-order): левое → правое → узел",
            "Узел выводится после обоих поддеревьев. Хитрость с двумя стеками: первым стеком делаем обход "
            + "«узел → правое → левое» и каждый достанный узел перекладываем во второй стек. "
            + "Когда всё закончится, второй стек отдаст узлы в нужном порядке «левое → правое → узел».",
            Snap(null));

        while (stack.Count > 0)
        {
            var node = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            second.Add(node);
            if (node.L is not null)
            {
                stack.Add(node.L);
            }

            if (node.R is not null)
            {
                stack.Add(node.R);
            }

            rec.Add(
                StepKind.Action,
                $"Достаём {node.Value} и перекладываем во второй стек",
                $"Узел {node.Value} уходит во второй стек. Затем в первый стек кладём его потомков: левого, потом правого "
                + "(правый будет обработан раньше).",
                Snap(node));
        }

        rec.Add(
            StepKind.Info,
            "Первый стек пуст — читаем второй стек",
            "Теперь достаём узлы из второго стека по одному: он выдаёт их в обратном порядке, и получается "
            + "именно post-order — потомки раньше родителей.",
            Snap(null));

        while (second.Count > 0)
        {
            var node = second[^1];
            second.RemoveAt(second.Count - 1);
            output.Add(node);
            lastOut = node;
            rec.Add(
                StepKind.Visit,
                $"Достаём {node.Value} из второго стека и выводим",
                $"Выводим {node.Value}. Все его потомки уже выведены раньше — так и должно быть в обратном обходе.",
                Snap(node));
        }

        rec.Add(
            StepKind.Result,
            "Обход закончен",
            $"Результат: {string.Join(" ", output.Select(n => Num(n.Value)))}. Корень выводится последним — "
            + "такой порядок нужен, например, чтобы безопасно удалять дерево: сначала потомки, потом родитель.",
            Snap(null));
        return rec.ToList();
    }

    private static IReadOnlyList<AlgoStep<TreeStepState>> LevelOrder(Sim sim)
    {
        if (sim.Root is null)
        {
            return EmptyTraversal(sim);
        }

        var rec = new StepRecorder<TreeStepState>();
        var queue = new List<SNode> { sim.Root };
        var output = new List<SNode>();

        TreeStepState Snap(SNode? current) =>
            State(
                sim,
                Roles(queue.Select(n => n.Id), current?.Id, NodeRole.Current, output.Select(n => n.Id)),
                Strips("Очередь (выход — слева)", true, queue, output));

        rec.Add(
            StepKind.Info,
            "Обход по уровням (в ширину)",
            "Узлы выводятся слоями: сначала корень, потом все его дети, потом все внуки и так далее. "
            + "Для этого вместо стека нужна очередь: кто раньше встал — тот раньше обработан.",
            Snap(null));

        while (queue.Count > 0)
        {
            var node = queue[0];
            queue.RemoveAt(0);
            output.Add(node);
            var added = new List<string>();
            if (node.L is not null)
            {
                queue.Add(node.L);
                added.Add($"левого {node.L.Value}");
            }

            if (node.R is not null)
            {
                queue.Add(node.R);
                added.Add($"правого {node.R.Value}");
            }

            rec.Add(
                StepKind.Visit,
                $"Берём {node.Value} из очереди, выводим",
                $"Достали узел {node.Value} с начала очереди и вывели его. "
                + (added.Count == 0
                    ? "Потомков нет."
                    : $"В конец очереди ставим его потомков: {string.Join(", затем ", added)}."),
                Snap(node));
        }

        rec.Add(
            StepKind.Result,
            "Обход закончен",
            $"Очередь пуста. Результат по уровням: {string.Join(" ", output.Select(n => Num(n.Value)))}.",
            Snap(null));
        return rec.ToList();
    }
}
