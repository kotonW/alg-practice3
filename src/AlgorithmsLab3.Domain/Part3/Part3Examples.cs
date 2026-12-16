namespace AlgorithmsLab3.Domain.Part3;

/// <summary>Исходные данные и описание примеров части 3: по одному примеру применения на структуру.</summary>
public static class Part3Examples
{
    /// <summary>Таблица из плана: структура, пример, что видно в интерфейсе.</summary>
    public static readonly IReadOnlyList<(string Structure, string Example, string Visible)> Plan =
    [
        ("Список", "плейлист на двусвязном списке", "переходы Prev/Next, удаление текущего трека"),
        ("Стек", "история браузера на двух стеках", "содержимое стеков «Назад» и «Вперёд» после каждого перехода"),
        ("Очередь", "очередь печати с приоритетами", "вставка по приоритету, печать из головы, отмена задания из середины"),
        ("Дерево", "префиксное дерево (Trie)", "автодополнение при вводе и поддерево для префикса"),
    ];

    public static IReadOnlyList<Track> SampleTracks { get; } =
    [
        new Track("Bohemian Rhapsody", "Queen", 354),
        new Track("Hotel California", "Eagles", 391),
        new Track("Smells Like Teen Spirit", "Nirvana", 301),
        new Track("Billie Jean", "Michael Jackson", 294),
        new Track("Imagine", "John Lennon", 187),
    ];

    public static IReadOnlyList<Track> MoreTracks { get; } =
    [
        new Track("Wonderwall", "Oasis", 258),
        new Track("Yesterday", "The Beatles", 125),
        new Track("Sweet Child O' Mine", "Guns N' Roses", 356),
        new Track("Back in Black", "AC/DC", 255),
    ];

    public static IReadOnlyList<string> SampleSites { get; } =
    [
        "yandex.ru",
        "wikipedia.org",
        "github.com",
        "habr.com",
        "mail.ru",
        "youtube.com",
        "stackoverflow.com",
    ];

    public static IReadOnlyList<(string Name, int Pages, int Priority)> SampleJobs { get; } =
    [
        ("Отчёт по практике", 12, 2),
        ("Договор", 4, 3),
        ("Презентация", 20, 1),
        ("Реферат", 15, 2),
    ];

    public static IReadOnlyList<string> SampleWords { get; } =
    [
        "кот", "кошка", "код", "кодировка", "кодер", "компас", "комната", "компьютер", "книга", "кино",
        "море", "мост", "метро", "мама", "программа", "процесс", "привет",
    ];
}
