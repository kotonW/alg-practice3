using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AlgorithmsLab3.App.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    [ObservableProperty]
    private NavigationItem _selectedItem;

    [ObservableProperty]
    private bool _isDarkTheme = true;

    public MainWindowViewModel()
    {
        var stack = new StackPageViewModel();
        var queue = new QueuePageViewModel();
        var playlist = new PlaylistPageViewModel();
        var browser = new BrowserPageViewModel();
        var printQueue = new PrintQueuePageViewModel();
        var trie = new TriePageViewModel();
        var lists = new LinkedListPageViewModel();
        var postfixTree = new PostfixTreePageViewModel();
        var cycle = new CyclePageViewModel();
        var dfs = new DfsPageViewModel();
        var bfs = new BfsPageViewModel();
        var bst = new BstPageViewModel();

        Items =
        [
            new NavigationItem { Badge = "1", Title = "Стек", Subtitle = "Команды, постфикс, инфикс · по шагам", Content = stack },
            new NavigationItem { Badge = "2", Title = "Очередь", Subtitle = "Команды по шагам · замеры", Content = queue },
            new NavigationItem { Badge = "3", Title = "Плейлист", Subtitle = "Список: двусвязный, Prev / Next", Content = playlist },
            new NavigationItem { Badge = "3", Title = "История браузера", Subtitle = "Стек: «Назад» и «Вперёд»", Content = browser },
            new NavigationItem { Badge = "3", Title = "Очередь печати", Subtitle = "Очередь: приоритеты и отмена", Content = printQueue },
            new NavigationItem { Badge = "3", Title = "Автодополнение", Subtitle = "Дерево: префиксное дерево (Trie)", Content = trie },
            new NavigationItem { Badge = "4", Title = "Операции со списком", Subtitle = "13 алгоритмов по шагам", Content = lists },
            new NavigationItem { Badge = "5", Title = "Бинарное дерево", Subtitle = "Построение из записи по шагам", Content = postfixTree },
            new NavigationItem { Badge = "+", Title = "Цикл в списке", Subtitle = "Дополнительно · Флойд по шагам", Content = cycle },
            new NavigationItem { Badge = "+", Title = "DFS на стеке", Subtitle = "Дополнительно · обход в глубину", Content = dfs },
            new NavigationItem { Badge = "+", Title = "BFS на очереди", Subtitle = "Дополнительно · обход в ширину", Content = bfs },
            new NavigationItem { Badge = "+", Title = "BST-множество", Subtitle = "Дополнительно · вставка, поиск, удаление", Content = bst },
        ];

        _selectedItem = Items[0];
    }

    public IReadOnlyList<NavigationItem> Items { get; }

    partial void OnIsDarkThemeChanged(bool value)
    {
        if (Application.Current is { } application)
        {
            application.RequestedThemeVariant = value ? ThemeVariant.Dark : ThemeVariant.Light;
        }
    }
}
