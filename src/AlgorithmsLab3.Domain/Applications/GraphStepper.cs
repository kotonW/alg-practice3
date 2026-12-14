using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.Domain.Applications;

/// <summary>
/// Пошаговые версии DFS и BFS. Повторяют логику <see cref="IterativeDfs"/> и
/// <see cref="BreadthFirstSearch"/>, но после каждого действия сохраняют снимок состояния
/// и подробное объяснение для визуализации.
/// </summary>
public static class GraphStepper
{
    public static IReadOnlyList<AlgoStep<GraphStepState>> Dfs(Graph graph, int start)
    {
        ArgumentNullException.ThrowIfNull(graph);
        if (!graph.ContainsVertex(start))
        {
            throw new ArgumentException($"Вершины {start} нет в графе.", nameof(start));
        }

        var rec = new StepRecorder<GraphStepState>();
        var stack = new List<int>(); // последний элемент — вершина стека
        var visited = new HashSet<int>();
        var order = new List<int>();

        GraphStepState Snap(int? current = null, IEnumerable<(int, int)>? active = null) =>
            new(
                graph.Vertices,
                graph.Edges,
                graph.IsDirected,
                start,
                current,
                order.ToList(),
                stack.ToList(),
                active?.ToList() ?? [],
                null,
                [
                    LinearView.StackOf("Стек (вершина — справа)", stack.Select(v => v.ToString()), stack.Count - 1),
                    LinearView.SequenceOf("Порядок посещения", order.Select(v => v.ToString()), null, CellRole.Done, "пока никого"),
                ]);

        stack.Add(start);
        rec.Add(
            StepKind.Info,
            $"Старт: кладём {start} в стек",
            $"DFS (поиск в глубину) идёт по графу как по лабиринту: сначала уходит как можно глубже, "
            + $"и только упёршись в тупик, возвращается назад. «Память» о том, куда вернуться, хранит стек. "
            + $"Начинаем с вершины {start}: кладём её в стек.",
            Snap());

        while (stack.Count > 0)
        {
            var vertex = stack[^1];
            stack.RemoveAt(stack.Count - 1);

            if (!visited.Add(vertex))
            {
                rec.Add(
                    StepKind.Skip,
                    $"Достаём {vertex} — уже были здесь",
                    $"Из вершины стека достали {vertex}, но эту вершину мы уже посещали (в стек она попала раньше, "
                    + "пока мы шли другим путём). Второй раз её обрабатывать не нужно — просто пропускаем.",
                    Snap(vertex));
                continue;
            }

            order.Add(vertex);
            rec.Add(
                StepKind.Visit,
                $"Посещаем вершину {vertex} (№{order.Count})",
                $"Достали {vertex} с вершины стека и посетили её — это {order.Count}-я вершина обхода. "
                + "Теперь вершина помечена как посещённая (зелёная), и мы вернёмся к ней только если нужно будет отступить назад.",
                Snap(vertex));

            var neighbors = graph.Neighbors(vertex).Where(n => !visited.Contains(n)).ToList();
            if (neighbors.Count == 0)
            {
                rec.Add(
                    StepKind.Action,
                    $"У {vertex} нет новых соседей — тупик",
                    $"Все соседи вершины {vertex} уже посещены (или соседей нет вовсе). Класть в стек нечего. "
                    + "На следующем шаге мы достанем вершину, лежащую на стеке ниже, — это и есть «возврат назад».",
                    Snap(vertex));
                continue;
            }

            for (var index = neighbors.Count - 1; index >= 0; index--)
            {
                stack.Add(neighbors[index]);
            }

            rec.Add(
                StepKind.Action,
                $"Кладём соседей {vertex} в стек: {string.Join(", ", neighbors)}",
                $"У вершины {vertex} есть непосещённые соседи: {string.Join(", ", neighbors)}. "
                + "Кладём их в стек в обратном порядке, чтобы меньший номер оказался на самой вершине стека и "
                + $"был обработан первым. Следующей будет вершина {neighbors[0]}.",
                Snap(vertex, neighbors.Select(n => (vertex, n))));
        }

        var unreachable = graph.Vertices.Count - order.Count;
        rec.Add(
            StepKind.Result,
            "Стек пуст — обход закончен",
            $"Стек опустел, значит идти больше некуда. Порядок обхода: {string.Join(" → ", order)}. "
            + (unreachable == 0
                ? "Достигнуты все вершины графа."
                : $"Недостижимо из вершины {start}: {unreachable} вершин(ы) — они лежат в другой компоненте связности "
                  + "(запустите обход из одной из них)."),
            Snap());

        return rec.ToList();
    }

    public static IReadOnlyList<AlgoStep<GraphStepState>> Bfs(Graph graph, int start)
    {
        ArgumentNullException.ThrowIfNull(graph);
        if (!graph.ContainsVertex(start))
        {
            throw new ArgumentException($"Вершины {start} нет в графе.", nameof(start));
        }

        var rec = new StepRecorder<GraphStepState>();
        var queue = new List<int>(); // первый элемент — начало очереди
        var discovered = new HashSet<int> { start };
        var level = new Dictionary<int, int> { [start] = 0 };
        var order = new List<int>();

        GraphStepState Snap(int? current = null, IEnumerable<(int, int)>? active = null) =>
            new(
                graph.Vertices,
                graph.Edges,
                graph.IsDirected,
                start,
                current,
                order.ToList(),
                queue.ToList(),
                active?.ToList() ?? [],
                new Dictionary<int, int>(level),
                [
                    LinearView.QueueOf("Очередь (выход — слева, вход — справа)", queue.Select(v => v.ToString()), queue.Count > 0 ? 0 : null),
                    LinearView.SequenceOf("Порядок посещения", order.Select(v => v.ToString()), null, CellRole.Done, "пока никого"),
                ]);

        queue.Add(start);
        rec.Add(
            StepKind.Info,
            $"Старт: ставим {start} в очередь",
            "BFS (поиск в ширину) обходит граф «волнами»: сначала сама стартовая вершина, потом все её соседи, "
            + "потом соседи соседей и так далее — как круги на воде. Порядок «кто следующий» хранит очередь: "
            + $"первым пришёл — первым вышел. Ставим стартовую вершину {start} в очередь (расстояние до неё 0).",
            Snap());

        while (queue.Count > 0)
        {
            var vertex = queue[0];
            queue.RemoveAt(0);
            order.Add(vertex);
            var distance = level[vertex];
            rec.Add(
                StepKind.Visit,
                $"Берём {vertex} из очереди и посещаем (уровень {distance})",
                $"Достали вершину {vertex} с начала очереди и посетили её. Это {order.Count}-я вершина обхода. "
                + $"Она находится на расстоянии {distance} шаг(ов) от старта — BFS всегда находит кратчайший путь по числу рёбер.",
                Snap(vertex));

            var added = new List<int>();
            var skipped = new List<int>();
            foreach (var neighbor in graph.Neighbors(vertex))
            {
                if (!discovered.Add(neighbor))
                {
                    skipped.Add(neighbor);
                    continue;
                }

                level[neighbor] = distance + 1;
                queue.Add(neighbor);
                added.Add(neighbor);
            }

            var details = new List<string>();
            if (added.Count > 0)
            {
                details.Add(
                    $"Новые соседи {string.Join(", ", added)} ставим в конец очереди (уровень {distance + 1}).");
            }

            if (skipped.Count > 0)
            {
                details.Add(
                    $"Соседей {string.Join(", ", skipped)} пропускаем: мы их уже видели (они в очереди или уже посещены), "
                    + "повторно ставить их не нужно.");
            }

            if (details.Count == 0)
            {
                details.Add("Соседей у этой вершины нет.");
            }

            rec.Add(
                added.Count > 0 ? StepKind.Action : StepKind.Skip,
                added.Count > 0
                    ? $"Смотрим соседей {vertex}: в очередь {string.Join(", ", added)}"
                    : $"Смотрим соседей {vertex}: новых нет",
                string.Join(' ', details),
                Snap(vertex, added.Select(n => (vertex, n))));
        }

        var unreachable = graph.Vertices.Count - order.Count;
        rec.Add(
            StepKind.Result,
            "Очередь пуста — обход закончен",
            $"Очередь опустела. Порядок обхода: {string.Join(" → ", order)}. "
            + (unreachable == 0
                ? "Достигнуты все вершины графа."
                : $"Недостижимо из вершины {start}: {unreachable} вершин(ы) — они в другой компоненте связности."),
            Snap());

        return rec.ToList();
    }
}
