using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.Domain.Applications;

/// <summary>Снимок шага алгоритма Флойда. Все указатели — индексы узлов (с нуля).</summary>
public sealed record FloydStepState(
    IReadOnlyList<int> Values,
    int? LoopTarget,
    int? Tortoise,
    int? Hare,
    bool HareAtNull,
    int? Meeting,
    int? PointerA,
    int? PointerB,
    int? CycleStart,
    IReadOnlyList<int> CycleNodes);

/// <summary>Итог пошагового алгоритма Флойда — нужен для проверки и сводки на экране.</summary>
public sealed record FloydStepSummary(
    bool HasCycle,
    int? MeetingIndex,
    int? CycleStartIndex,
    int? CycleLength,
    int Iterations);

public static class FloydStepper
{
    public static IReadOnlyList<AlgoStep<FloydStepState>> Run(
        IReadOnlyList<int> values,
        int? loopTarget,
        out FloydStepSummary summary)
    {
        ArgumentNullException.ThrowIfNull(values);
        var count = values.Count;
        var rec = new StepRecorder<FloydStepState>();
        if (count == 0)
        {
            summary = new FloydStepSummary(false, null, null, null, 0);
            return rec.ToList();
        }

        int? target = loopTarget is { } t && t >= 0 && t < count ? t : null;
        int? Next(int? index)
        {
            if (index is not { } i)
            {
                return null;
            }

            return i + 1 < count ? i + 1 : target;
        }

        string V(int index) => $"#{index} (значение {values[index]})";

        FloydStepState Snap(
            int? tortoise = null,
            int? hare = null,
            bool hareAtNull = false,
            int? meeting = null,
            int? a = null,
            int? b = null,
            int? start = null,
            IReadOnlyList<int>? cycleNodes = null) =>
            new(values, target, tortoise, hare, hareAtNull, meeting, a, b, start, cycleNodes ?? []);

        rec.Add(
            StepKind.Info,
            "Задача: есть ли в списке цикл?",
            "У односвязного списка последний узел обычно указывает в никуда (null). Но если «хвост» замкнут на один из "
            + "прежних узлов, список зацикливается, и обычный обход по ссылкам Next не закончится никогда. "
            + "Алгоритм Флойда находит такой цикл без дополнительной памяти, используя два указателя.",
            Snap());

        var tortoise = 0;
        int? hare = 0;
        rec.Add(
            StepKind.Info,
            "Ставим черепаху и зайца на голову",
            "Оба указателя стартуют с первого узла (#0). Черепаха будет делать по 1 шагу за раз, заяц — по 2. "
            + "Если цикла нет, заяц просто убежит в конец списка (null). Если цикл есть, заяц зайдёт в него первым "
            + "и начнёт бегать по кругу, а черепаха рано или поздно заползёт туда же — и заяц её догонит.",
            Snap(tortoise, hare));

        var iterations = 0;
        int? meeting = null;
        while (hare is { } h && Next(h) is not null)
        {
            var tortoiseFrom = tortoise;
            var hareFrom = h;
            var hareMid = Next(h)!.Value;
            tortoise = Next(tortoise)!.Value;
            hare = Next(hareMid);
            iterations++;

            if (hare is null)
            {
                rec.Add(
                    StepKind.Skip,
                    $"Итерация {iterations}: заяц упёрся в конец",
                    $"Черепаха шагнула с {V(tortoiseFrom)} на {V(tortoise)}. Заяц сделал два шага: "
                    + $"с #{hareFrom} через #{hareMid} и дальше — а дальше пусто (null). "
                    + "Заяц добежал до конца списка, значит цикла нет: в цикле «конца» не бывает.",
                    Snap(tortoise, null, true));
                break;
            }

            var hareTo = hare.Value;
            if (tortoise == hareTo)
            {
                meeting = tortoise;
                rec.Add(
                    StepKind.Visit,
                    $"Итерация {iterations}: встреча в узле #{tortoise}!",
                    $"Черепаха шагнула с #{tortoiseFrom} на #{tortoise}. Заяц сделал два шага: с #{hareFrom} через "
                    + $"#{hareMid} на #{hareTo}. Оба указателя оказались в одном узле. Такое возможно только в "
                    + "цикле — заяц догнал черепаху. Значит цикл есть! Но это ещё не вход в цикл, а просто место "
                    + "встречи где-то внутри него.",
                    Snap(tortoise, hareTo, false, meeting));
                break;
            }

            rec.Add(
                StepKind.Action,
                $"Итерация {iterations}: черепаха → #{tortoise}, заяц → #{hareTo}",
                $"Черепаха шагнула на 1 узел: с #{tortoiseFrom} на #{tortoise}. Заяц шагнул на 2 узла: "
                + $"с #{hareFrom} через #{hareMid} на #{hareTo}. Указатели в разных узлах — продолжаем.",
                Snap(tortoise, hareTo));
        }

        if (meeting is null)
        {
            if (hare is { } lastHare && Next(lastHare) is null)
            {
                rec.Add(
                    StepKind.Skip,
                    "Заяц стоит на последнем узле",
                    $"Заяц оказался на последнем узле #{lastHare}, дальше шагать некуда. Цикла нет.",
                    Snap(tortoise, lastHare, true));
            }

            rec.Add(
                StepKind.Result,
                "Цикла нет",
                $"Заяц добежал до конца списка за {iterations} итераций. Список линейный. "
                + "Время O(n), дополнительная память O(1): понадобились только два указателя.",
                Snap(tortoise, null, true));
            summary = new FloydStepSummary(false, null, null, null, iterations);
            return rec.ToList();
        }

        // Фаза 2: ищем вход в цикл.
        var pointerA = 0;
        var pointerB = meeting.Value;
        rec.Add(
            StepKind.Action,
            "Фаза 2: ищем вход в цикл",
            "Теперь найдём, где цикл начинается. Есть математический факт: если один указатель вернуть на голову "
            + "списка, а второй оставить на месте встречи, и двигать их с одинаковой скоростью (по 1 шагу), "
            + "то они встретятся ровно во входе в цикл. Ставим A на голову, B оставляем на месте встречи.",
            Snap(null, null, false, meeting, pointerA, pointerB));

        var round = 0;
        while (pointerA != pointerB)
        {
            var oldA = pointerA;
            var oldB = pointerB;
            pointerA = Next(pointerA)!.Value;
            pointerB = Next(pointerB)!.Value;
            round++;
            rec.Add(
                pointerA == pointerB ? StepKind.Visit : StepKind.Action,
                pointerA == pointerB
                    ? $"Фаза 2, шаг {round}: A и B встретились в #{pointerA}"
                    : $"Фаза 2, шаг {round}: A → #{pointerA}, B → #{pointerB}",
                $"A шагнул с #{oldA} на #{pointerA}, B шагнул с #{oldB} на #{pointerB}. "
                + (pointerA == pointerB
                    ? $"Указатели совпали — узел {V(pointerA)} и есть вход в цикл."
                    : "Пока они в разных узлах — шагаем дальше."),
                Snap(null, null, false, meeting, pointerA, pointerB));
        }

        var cycleStart = pointerA;
        if (round == 0)
        {
            rec.Add(
                StepKind.Visit,
                $"A и B уже в одном узле: вход в цикл — #{cycleStart}",
                $"Место встречи совпало с головой списка, так что A и B сразу указывают на один узел. "
                + $"Вход в цикл — узел {V(cycleStart)}: хвост списка замкнут на голову.",
                Snap(null, null, false, meeting, pointerA, pointerB, cycleStart));
        }

        // Фаза 3: длина цикла.
        var cycleNodes = new List<int> { cycleStart };
        rec.Add(
            StepKind.Action,
            "Фаза 3: считаем длину цикла",
            $"Остаёмся во входе {V(cycleStart)} и идём по ссылкам по кругу, пока не вернёмся сюда же, "
            + "считая шаги. Количество шагов — длина цикла.",
            Snap(null, null, false, meeting, null, null, cycleStart, cycleNodes.ToList()));

        var length = 1;
        var current = Next(cycleStart)!.Value;
        while (current != cycleStart)
        {
            cycleNodes.Add(current);
            length++;
            rec.Add(
                StepKind.Action,
                $"Шаг по циклу: #{current} (пройдено узлов: {length})",
                $"Перешли в узел #{current}. Уже посчитано узлов цикла: {length}. Вход ещё не достигнут — идём дальше.",
                Snap(null, null, false, meeting, current, null, cycleStart, cycleNodes.ToList()));
            current = Next(current)!.Value;
        }

        rec.Add(
            StepKind.Result,
            $"Цикл найден: вход #{cycleStart}, длина {length}",
            $"Вернулись во вход цикла. Итог: цикл есть, он начинается в узле {V(cycleStart)}, "
            + $"в нём {length} узл(а/ов). Время O(n), память O(1) — список мы не меняли и ничего не запоминали.",
            Snap(null, null, false, meeting, null, null, cycleStart, cycleNodes.ToList()));

        summary = new FloydStepSummary(true, meeting, cycleStart, length, iterations);
        return rec.ToList();
    }
}
