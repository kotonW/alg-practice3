using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.Domain.Expressions;

/// <summary>
/// Пошаговые версии вычисления постфиксной записи и перевода инфикса в постфикс.
/// Логика повторяет <see cref="PostfixEvaluator"/> и <see cref="InfixToPostfixConverter"/>.
/// </summary>
public static class ExpressionStepper
{
    private static string Show(ExpressionToken token) =>
        token.Kind == TokenKind.Number ? PostfixEvaluator.Format(token.Number) : token.Text;

    private static string Fmt(double value) => PostfixEvaluator.Format(value);

    private static StripsState Empty() => new([]);

    /// <summary>Вычисление постфиксной записи по шагам.</summary>
    public static IReadOnlyList<AlgoStep<StripsState>> EvaluatePostfix(string? text, out string? resultText)
    {
        var rec = new StepRecorder<StripsState>();
        IReadOnlyList<ExpressionToken> tokens;
        try
        {
            tokens = ExpressionTokenizer.Tokenize(text);
        }
        catch (ExpressionException exception)
        {
            rec.Add(StepKind.Error, "Ошибка в записи", exception.Message, Empty());
            resultText = null;
            return rec.ToList();
        }

        if (tokens.Count == 0)
        {
            rec.Add(StepKind.Error, "Запись пуста", "Постфиксное выражение пусто. Пример: 7 8 + 3 2 + /", Empty());
            resultText = null;
            return rec.ToList();
        }

        resultText = AppendEvaluation(rec, tokens, true);
        return rec.ToList();
    }

    /// <summary>Перевод инфиксной записи в постфиксную и затем вычисление результата — всё по шагам.</summary>
    public static IReadOnlyList<AlgoStep<StripsState>> InfixToResult(
        string? text,
        out string? postfixText,
        out string? resultText)
    {
        var rec = new StepRecorder<StripsState>();
        postfixText = null;
        resultText = null;
        IReadOnlyList<ExpressionToken> tokens;
        try
        {
            tokens = ExpressionTokenizer.Tokenize(text);
        }
        catch (ExpressionException exception)
        {
            rec.Add(StepKind.Error, "Ошибка в выражении", exception.Message, Empty());
            return rec.ToList();
        }

        if (tokens.Count == 0)
        {
            rec.Add(StepKind.Error, "Выражение пусто", "Введите выражение, например: 2 + 2 * (3 - 1)", Empty());
            return rec.ToList();
        }

        var output = Convert(rec, tokens);
        if (output is null)
        {
            return rec.ToList();
        }

        postfixText = string.Join(' ', output.Select(Show));
        rec.Add(
            StepKind.Info,
            "Теперь вычисляем получившийся постфикс",
            $"Перевод закончен: {postfixText}. Постфиксную запись вычислить проще всего — одним проходом слева направо "
            + "с одним стеком значений и без скобок.",
            new StripsState(
            [
                LinearView.SequenceOf("Постфиксная запись", output.Select(Show)),
            ]));
        resultText = AppendEvaluation(rec, output, false);
        return rec.ToList();
    }

    // ------------------------------------------------------------------ вычисление

    private static string? AppendEvaluation(StepRecorder<StripsState> rec, IReadOnlyList<ExpressionToken> tokens, bool withIntro)
    {
        var stack = new List<double>();

        StripsState Snap(int tokenIndex, LinearView? extra = null, int? highlightTop = null, CellRole topRole = CellRole.Active)
        {
            var cells = new List<LinearCell>();
            for (var i = 0; i < tokens.Count; i++)
            {
                var role = i < tokenIndex ? CellRole.Muted : i == tokenIndex ? CellRole.Active : CellRole.Normal;
                cells.Add(new LinearCell(Show(tokens[i]), role));
            }

            var strips = new List<LinearView>
            {
                new("Запись (текущий токен подсвечен)", LinearKind.Sequence, cells, "пусто"),
                LinearView.StackOf("Стек значений (вершина — справа)", stack.Select(Fmt), highlightTop ?? (stack.Count - 1), topRole),
            };
            if (extra is not null)
            {
                strips.Add(extra);
            }

            return new StripsState(strips);
        }

        if (withIntro)
        {
            rec.Add(
                StepKind.Info,
                "Постфиксная запись: операция идёт после операндов",
                "В записи «7 8 +» знак операции стоит после чисел. Читаем слева направо с одним стеком: "
                + "число — кладём в стек; операция — достаём из стека нужное число операндов, считаем и кладём результат "
                + "обратно. Скобки и приоритеты не нужны: порядок вычислений зашит в самой записи.",
                Snap(-1));
        }

        for (var index = 0; index < tokens.Count; index++)
        {
            var token = tokens[index];
            switch (token.Kind)
            {
                case TokenKind.Number:
                    stack.Add(token.Number);
                    rec.Add(
                        StepKind.Action,
                        $"Число {Show(token)} → в стек",
                        $"Токен «{Show(token)}» — число, а числа мы просто кладём на вершину стека и ждём операцию.",
                        Snap(index, null, stack.Count - 1, CellRole.New));
                    break;

                case TokenKind.Function:
                case TokenKind.Operator:
                    if (!ApplyOperation(rec, token, index, stack, Snap))
                    {
                        return null;
                    }

                    break;

                default:
                    rec.Add(
                        StepKind.Error,
                        $"Недопустимый токен «{token.Text}»",
                        $"В постфиксной записи не бывает скобок: токен «{token.Text}» здесь недопустим.",
                        Snap(index));
                    return null;
            }
        }

        if (stack.Count != 1)
        {
            rec.Add(
                StepKind.Error,
                stack.Count == 0 ? "В выражении недостаточно операндов" : "В выражении лишние операнды",
                stack.Count == 0
                    ? "Токены закончились, а в стеке ничего нет."
                    : $"Токены закончились, а в стеке осталось {stack.Count} значений вместо одного: "
                      + "в записи слишком много чисел или не хватает операций.",
                Snap(tokens.Count));
            return null;
        }

        var result = Fmt(stack[0]);
        rec.Add(
            StepKind.Result,
            $"Результат = {result}",
            $"Токены закончились, в стеке осталось ровно одно число — оно и есть результат: {result}. "
            + $"Каждый токен обработан один раз, поэтому время O(n); размер стека не превысил числа операндов.",
            Snap(tokens.Count, null, 0, CellRole.Done));
        return result;
    }

    private static bool ApplyOperation(
        StepRecorder<StripsState> rec,
        ExpressionToken token,
        int index,
        List<double> stack,
        Func<int, LinearView?, int?, CellRole, StripsState> snap)
    {
        var name = token.Text;
        var isUnary = token.IsFunction || name == "neg";
        var needed = isUnary ? 1 : 2;
        var display = name == "neg" ? "унарный минус" : name;

        if (stack.Count < needed)
        {
            rec.Add(
                StepKind.Error,
                $"Для «{display}» не хватает операндов",
                $"Операции «{display}» нужно операндов: {needed}, а в стеке их только {stack.Count}. "
                + "Значит, запись составлена неверно: перед операцией должно стоять достаточно чисел.",
                snap(index, null, null, CellRole.Active));
            return false;
        }

        double result;
        string formula;
        if (isUnary)
        {
            var argument = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            rec.Add(
                StepKind.Action,
                $"«{display}» — достаём один операнд: {Fmt(argument)}",
                $"Токен «{display}» — операция с одним аргументом. Достаём с вершины стека число {Fmt(argument)}.",
                snap(index, LinearView.SequenceOf("Достали из стека", [Fmt(argument)], 0, CellRole.Removed), null, CellRole.Active));

            try
            {
                result = ApplyUnary(name, argument, out formula);
            }
            catch (ExpressionException exception)
            {
                rec.Add(StepKind.Error, "Ошибка вычисления", exception.Message, snap(index, null, null, CellRole.Active));
                return false;
            }
        }
        else
        {
            var right = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            var left = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            rec.Add(
                StepKind.Action,
                $"«{name}» — достаём два операнда: {Fmt(left)} и {Fmt(right)}",
                $"Операция «{name}» бинарная, ей нужны два числа. Первым с вершины достаётся правый операнд ({Fmt(right)}), "
                + $"вторым — левый ({Fmt(left)}). Порядок важен для вычитания, деления и возведения в степень.",
                snap(
                    index,
                    LinearView.SequenceOf("Достали из стека (левый, правый)", [Fmt(left), Fmt(right)], null, CellRole.Removed),
                    null,
                    CellRole.Active));

            try
            {
                result = ApplyBinary(name, left, right, out formula);
            }
            catch (ExpressionException exception)
            {
                rec.Add(StepKind.Error, "Ошибка вычисления", exception.Message, snap(index, null, null, CellRole.Active));
                return false;
            }
        }

        stack.Add(result);
        rec.Add(
            StepKind.Visit,
            $"{formula} → в стек",
            $"Вычислили {formula} и положили результат {Fmt(result)} обратно в стек. Он станет операндом для "
            + "следующей операции.",
            snap(index, null, stack.Count - 1, CellRole.New));
        return true;
    }

    private static double ApplyUnary(string name, double argument, out string formula)
    {
        double result;
        switch (name)
        {
            case "neg":
                result = -argument;
                formula = $"−({Fmt(argument)}) = {Fmt(result)}";
                return result;
            case "ln":
                result = argument > 0
                    ? Math.Log(argument)
                    : throw new ExpressionException("ln определён только для положительных чисел.");
                break;
            case "cos":
                result = Math.Cos(argument);
                break;
            case "sin":
                result = Math.Sin(argument);
                break;
            case "tg":
            case "tan":
                result = Math.Tan(argument);
                break;
            case "sqrt":
                result = argument >= 0
                    ? Math.Sqrt(argument)
                    : throw new ExpressionException("sqrt определён только для неотрицательных чисел.");
                break;
            case "abs":
                result = Math.Abs(argument);
                break;
            default:
                throw new ExpressionException($"Неизвестная функция «{name}».");
        }

        EnsureFinite(result, name);
        formula = $"{name}({Fmt(argument)}) = {Fmt(result)}";
        return result;
    }

    private static double ApplyBinary(string op, double left, double right, out string formula)
    {
        var result = op switch
        {
            "+" => left + right,
            "-" => left - right,
            "*" => left * right,
            "/" or ":" => right == 0
                ? throw new ExpressionException("Деление на ноль.")
                : left / right,
            "^" => Math.Pow(left, right),
            _ => throw new ExpressionException($"Неизвестная операция «{op}»."),
        };

        EnsureFinite(result, op);
        formula = $"{Fmt(left)} {op} {Fmt(right)} = {Fmt(result)}";
        return result;
    }

    private static void EnsureFinite(double value, string operation)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            throw new ExpressionException($"Операция «{operation}» дала недопустимый результат.");
        }
    }

    // ---------------------------------------------------------- инфикс → постфикс

    private static int Precedence(ExpressionToken token) => token.Text switch
    {
        "neg" => 4,
        "^" => 5,
        "*" or "/" or ":" => 3,
        "+" or "-" => 2,
        _ when token.IsFunction => 6,
        _ => 0,
    };

    private static bool IsRightAssociative(ExpressionToken token) => token.Text is "^" or "neg";

    private static bool IsUnaryPosition(ExpressionToken? previous) =>
        previous is null
        || previous.Kind is TokenKind.Operator or TokenKind.Function or TokenKind.LeftParenthesis;

    private static IReadOnlyList<ExpressionToken>? Convert(StepRecorder<StripsState> rec, IReadOnlyList<ExpressionToken> tokens)
    {
        var output = new List<ExpressionToken>();
        var operators = new List<ExpressionToken>(); // последний — вершина стека

        StripsState Snap(int tokenIndex, int? opHighlight = null, bool outputNew = false)
        {
            var cells = new List<LinearCell>();
            for (var i = 0; i < tokens.Count; i++)
            {
                var role = i < tokenIndex ? CellRole.Muted : i == tokenIndex ? CellRole.Active : CellRole.Normal;
                cells.Add(new LinearCell(Show(tokens[i]), role));
            }

            return new StripsState(
            [
                new LinearView("Исходное выражение (текущий токен подсвечен)", LinearKind.Sequence, cells, "пусто"),
                LinearView.StackOf("Стек операторов (вершина — справа)", operators.Select(Show), opHighlight ?? (operators.Count - 1)),
                LinearView.SequenceOf(
                    "Выход (получающийся постфикс)",
                    output.Select(Show),
                    outputNew && output.Count > 0 ? output.Count - 1 : null,
                    CellRole.New,
                    "пока пусто"),
            ]);
        }

        rec.Add(
            StepKind.Info,
            "Алгоритм «сортировочная станция» Дейкстры",
            "Привычная нам инфиксная запись (2 + 3 * 4) требует знать приоритеты и скобки. Алгоритм переписывает её в "
            + "постфиксную. У нас есть вход (выражение), выход (результат) и стек операторов. Числа сразу уходят на "
            + "выход. Оператор ждёт на стеке, пока не станет ясно, что его пора вывести: перед этим с вершины "
            + "выталкиваются операторы с большим или равным приоритетом (чтобы они выполнились раньше).",
            Snap(-1));

        ExpressionToken? previous = null;
        for (var index = 0; index < tokens.Count; index++)
        {
            var token = tokens[index];
            switch (token.Kind)
            {
                case TokenKind.Number:
                    output.Add(token);
                    rec.Add(
                        StepKind.Action,
                        $"Число {Show(token)} → сразу на выход",
                        "Числа не нужно ни с чем сравнивать: порядок чисел в записи не меняется, поэтому число "
                        + "просто дописывается в выходную строку.",
                        Snap(index, null, true));
                    break;

                case TokenKind.Function:
                    operators.Add(token);
                    rec.Add(
                        StepKind.Action,
                        $"Функция {token.Text} → в стек операторов",
                        $"Функция {token.Text} применится к выражению в скобках после неё, поэтому пока ждёт на стеке.",
                        Snap(index));
                    break;

                case TokenKind.LeftParenthesis:
                    operators.Add(token);
                    rec.Add(
                        StepKind.Action,
                        "( → в стек операторов",
                        "Открывающая скобка кладётся в стек как «ограничитель»: операторы внутри скобок не должны "
                        + "выталкивать то, что лежит под скобкой.",
                        Snap(index));
                    break;

                case TokenKind.RightParenthesis:
                    var popped = new List<string>();
                    var foundLeft = false;
                    while (operators.Count > 0)
                    {
                        var top = operators[^1];
                        operators.RemoveAt(operators.Count - 1);
                        if (top.Kind == TokenKind.LeftParenthesis)
                        {
                            foundLeft = true;
                            break;
                        }

                        output.Add(top);
                        popped.Add(Show(top));
                    }

                    if (!foundLeft)
                    {
                        rec.Add(
                            StepKind.Error,
                            "Лишняя закрывающая скобка",
                            "Закрывающей скобке не нашлось пары: в стеке нет открывающей скобки.",
                            Snap(index));
                        return null;
                    }

                    var functionNote = string.Empty;
                    if (operators.Count > 0 && operators[^1].IsFunction)
                    {
                        var function = operators[^1];
                        operators.RemoveAt(operators.Count - 1);
                        output.Add(function);
                        functionNote = $" Под скобкой лежала функция {function.Text} — она тоже уходит на выход.";
                    }

                    rec.Add(
                        StepKind.Action,
                        popped.Count > 0
                            ? $") → выталкиваем {string.Join(" ", popped)} до «(»"
                            : ") → скобки пусты, убираем «(»",
                        (popped.Count > 0
                            ? $"Закрывающая скобка выталкивает на выход все операторы до ближайшей «(»: {string.Join(" ", popped)}. "
                            : "Между скобками операторов не осталось. ")
                        + "Сама пара скобок в выход не попадает — в постфиксной записи скобки не нужны." + functionNote,
                        Snap(index, null, true));
                    break;

                case TokenKind.Operator:
                    var text = token.Text;
                    var current = token;
                    if ((text == "-" || text == "+") && IsUnaryPosition(previous))
                    {
                        if (text == "+")
                        {
                            rec.Add(
                                StepKind.Skip,
                                "Унарный + пропускаем",
                                "Плюс в начале выражения или после оператора ничего не меняет — просто пропускаем его.",
                                Snap(index));
                            previous = token;
                            continue;
                        }

                        current = ExpressionToken.OperatorToken("neg");
                        text = "neg";
                    }

                    var pops = new List<string>();
                    // Унарный минус префиксный: левого операнда у него нет,
                    // поэтому он ничего не выталкивает (иначе ломается 2 ^ -3).
                    while (text != "neg" && operators.Count > 0)
                    {
                        var top = operators[^1];
                        if (top.Kind == TokenKind.LeftParenthesis)
                        {
                            break;
                        }

                        var topPrecedence = Precedence(top);
                        var currentPrecedence = Precedence(current);
                        var shouldPop = topPrecedence > currentPrecedence
                            || (topPrecedence == currentPrecedence && !IsRightAssociative(current));
                        if (!shouldPop)
                        {
                            break;
                        }

                        operators.RemoveAt(operators.Count - 1);
                        output.Add(top);
                        pops.Add(
                            $"«{Show(top)}» (приоритет {topPrecedence}) не ниже «{text}» (приоритет {currentPrecedence}) — выталкиваем на выход");
                    }

                    operators.Add(current);
                    var label = text == "neg" ? "унарный минус (neg)" : text;
                    rec.Add(
                        StepKind.Action,
                        pops.Count > 0
                            ? $"Оператор {label}: выталкиваем {pops.Count} с вершины, затем кладём его"
                            : $"Оператор {label} → в стек операторов",
                        (pops.Count > 0
                            ? "Прежде чем положить оператор в стек, сравним его с вершиной. " + string.Join("; ", pops) + ". "
                            : text == "neg"
                                ? "Унарный минус стоит перед своим операндом, поэтому при добавлении ничего не выталкивает. "
                                : "На вершине стека нет оператора с большим или равным приоритетом (или там скобка / стек пуст), "
                                  + "поэтому ничего не выталкиваем. ")
                        + $"Теперь «{label}» ждёт на вершине стека."
                        + (text == "neg" ? " Минус в начале или после оператора — это унарный минус (смена знака)." : string.Empty),
                        Snap(index, null, pops.Count > 0));
                    previous = token;
                    continue;

                default:
                    rec.Add(StepKind.Error, "Неизвестный токен", $"Неизвестный токен «{token.Text}».", Snap(index));
                    return null;
            }

            previous = token;
        }

        while (operators.Count > 0)
        {
            var top = operators[^1];
            operators.RemoveAt(operators.Count - 1);
            if (top.Kind is TokenKind.LeftParenthesis or TokenKind.RightParenthesis)
            {
                rec.Add(
                    StepKind.Error,
                    "Не закрыта открывающая скобка",
                    "Выражение закончилось, а в стеке осталась открывающая скобка без пары.",
                    Snap(tokens.Count));
                return null;
            }

            output.Add(top);
            rec.Add(
                StepKind.Action,
                $"Выражение кончилось: «{Show(top)}» из стека → на выход",
                $"Входные токены закончились. Все оставшиеся в стеке операторы переносим на выход — по одному, "
                + $"начиная с вершины. Сейчас переносим «{Show(top)}».",
                Snap(tokens.Count, null, true));
        }

        rec.Add(
            StepKind.Result,
            $"Постфикс готов: {string.Join(' ', output.Select(Show))}",
            "Стек операторов пуст, весь вход прочитан. На выходе — постфиксная запись того же выражения. "
            + "Алгоритм обработал каждый токен по одному разу: время O(n).",
            Snap(tokens.Count));
        return output;
    }
}
