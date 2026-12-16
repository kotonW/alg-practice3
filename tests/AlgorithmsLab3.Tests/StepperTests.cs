using AlgorithmsLab3.Domain.Applications;
using AlgorithmsLab3.Domain.Execution;
using AlgorithmsLab3.Domain.Expressions;
using AlgorithmsLab3.Domain.Lists;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.Tests;

/// <summary>Пошаговые версии алгоритмов должны давать тот же результат, что и обычные.</summary>
public sealed class StepperTests
{
    private static void AssertHasExplanations<T>(IReadOnlyList<AlgoStep<T>> steps)
    {
        Assert.NotEmpty(steps);
        foreach (var step in steps)
        {
            Assert.False(string.IsNullOrWhiteSpace(step.Title));
            Assert.False(string.IsNullOrWhiteSpace(step.Explanation));
        }
    }

    [Theory]
    [InlineData("5 3 1 * * 4 * * 8 * *", true)]
    [InlineData("K A * * B * *", true)]
    [InlineData("a * *", true)]
    [InlineData("* a", false)]
    [InlineData("a * * b", false)]
    [InlineData("a b * *", false)]
    [InlineData("", false)]
    public void PostfixTreeStepsAgreeWithParser(string record, bool valid)
    {
        var steps = PostfixTreeStepper.Run(record);
        AssertHasExplanations(steps);
        Assert.Equal(valid, steps[^1].Kind != StepKind.Error);
        if (valid)
        {
            Assert.Equal(PostfixTree.Parse(record).Count, steps[^1].State.NodeCount);
        }
    }

    [Fact]
    public void PostfixTreeAcceptsRecordFromAssignmentWithoutSpaces()
    {
        const string record = "ABD*G***CE**FH**J**";
        var tree = PostfixTree.Parse(record);
        Assert.Equal(9, tree.Count);
        Assert.Equal(4, tree.Height);
        Assert.Equal(4, tree.Leaves);
        Assert.Equal("A", tree.Root.Label);
        Assert.Null(tree.Root.Left!.Right);
        Assert.Equal("G", tree.Root.Left.Left!.Right!.Label);

        var steps = PostfixTreeStepper.Run(record);
        AssertHasExplanations(steps);
        Assert.Equal(StepKind.Result, steps[^1].Kind);
        Assert.Equal(9, steps[^1].State.NodeCount);

        // С пробелами то же дерево получается тем же результатом.
        Assert.Equal(9, PostfixTree.Parse("A B D * G * * * C E * * F H * * J * *").Count);
    }

    [Theory]
    [InlineData("2 + 2 * (3 - 1) ^ 2 + sqrt(16)")]
    [InlineData("-3 + 4")]
    [InlineData("2 ^ 3 ^ 2")]
    [InlineData("(1+2)*(3+4)/7")]
    [InlineData("2 * -(1+1)")]
    public void InfixStepsMatchConverterAndEvaluator(string expression)
    {
        var steps = ExpressionStepper.InfixToResult(expression, out var postfix, out var result);
        AssertHasExplanations(steps);
        var converted = InfixToPostfixConverter.Convert(expression);
        Assert.Equal(converted.Postfix, postfix);
        Assert.Equal(PostfixEvaluator.Evaluate(converted.Tokens).FormattedValue, result);
    }

    [Theory]
    [InlineData("1 / 0")]
    [InlineData("(1 + 2")]
    [InlineData("1 + 2)")]
    [InlineData("3 +")]
    public void InfixStepsReportErrorsLikeConverter(string expression)
    {
        var steps = ExpressionStepper.InfixToResult(expression, out _, out var result);
        Assert.Null(result);
        Assert.Equal(StepKind.Error, steps[^1].Kind);
    }

    [Theory]
    [InlineData("7 8 + 3 2 + /")]
    [InlineData("2 3 ^")]
    [InlineData("4 sqrt")]
    public void PostfixEvaluationStepsMatchEvaluator(string text)
    {
        var steps = ExpressionStepper.EvaluatePostfix(text, out var result);
        AssertHasExplanations(steps);
        Assert.Equal(PostfixEvaluator.Evaluate(text).FormattedValue, result);
    }

    [Theory]
    [InlineData("1 2 3")]
    [InlineData("+")]
    [InlineData("1 0 /")]
    public void PostfixEvaluationStepsReportErrors(string text)
    {
        var steps = ExpressionStepper.EvaluatePostfix(text, out var result);
        Assert.Null(result);
        Assert.Equal(StepKind.Error, steps[^1].Kind);
    }

    [Fact]
    public void CommandStepsEndWithSameStackAsRunner()
    {
        const string input = "3 4 1,56 1,7 1,cat 2 5 4";
        var steps = CommandStepper.Stack(input, out var hidden);
        AssertHasExplanations(steps);
        Assert.Equal(0, hidden);
        Assert.Contains(StackCommandRunner.Run(input).FinalState, steps[^1].Explanation);

        var queueSteps = CommandStepper.Queue("1,10 1,20 2 5", out _);
        Assert.Equal(StepKind.Result, queueSteps[^1].Kind);
    }

    [Fact]
    public void CommandStepsLimitShownCommands()
    {
        var input = string.Join(' ', Enumerable.Repeat("1,x", CommandStepper.MaxCommands + 25));
        var steps = CommandStepper.Stack(input, out var hidden);
        Assert.Equal(25, hidden);
        Assert.True(steps.Count <= CommandStepper.MaxCommands + 2);
    }

    [Fact]
    public void ListStepsGiveSameListAsRealOperations()
    {
        var random = new Random(9);
        var operations = Enum.GetValues<ListOperation>();
        for (var round = 0; round < 1500; round++)
        {
            var values = Enumerable.Range(0, random.Next(0, 9)).Select(_ => random.Next(1, 6)).ToList();
            var operation = operations[random.Next(operations.Length)];
            var args = new ListOperationArgs(
                random.Next(1, 6),
                random.Next(1, 6),
                random.Next(10, 20),
                random.Next(0, 7),
                random.Next(1, 10),
                random.Next(1, 10),
                Enumerable.Range(0, random.Next(1, 4)).Select(_ => random.Next(30, 40)).ToList());

            var steps = ListStepper.Steps(operation, values, args);
            AssertHasExplanations(steps);
            var real = IntLinkedList.FromValues(values);
            ListStepper.Apply(real, operation, args);

            if (operation == ListOperation.CountDistinct)
            {
                Assert.Contains(values.Distinct().Count().ToString(), steps[^1].Title);
                continue;
            }

            if (operation == ListOperation.SplitByFirst)
            {
                continue;
            }

            var shown = steps[^1].State.Rows[0].Cells.Select(cell => int.Parse(cell.Text)).ToList();
            Assert.Equal(real.ToList(), shown);
            foreach (var step in steps)
            {
                foreach (var row in step.State.Rows)
                {
                    Assert.All(row.Cells, cell => Assert.InRange(cell.Next, -1, row.Cells.Count - 1));
                }
            }
        }
    }
}
