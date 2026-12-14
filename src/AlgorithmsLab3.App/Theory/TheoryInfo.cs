namespace AlgorithmsLab3.App.Theory;

/// <summary>Один раздел справочника: заголовок и текст.</summary>
public sealed record TheorySection(string Heading, string Body);

/// <summary>Справочник по теории для одного алгоритма.</summary>
public sealed record TheoryInfo(string Title, IReadOnlyList<TheorySection> Sections)
{
    public static TheoryInfo Of(string title, params (string Heading, string Body)[] sections) =>
        new(title, sections.Select(section => new TheorySection(section.Heading, section.Body)).ToList());
}
