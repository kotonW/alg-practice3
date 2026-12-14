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
        var cycle = new CyclePageViewModel();
        var dfs = new DfsPageViewModel();
        var bfs = new BfsPageViewModel();
        var bst = new BstPageViewModel();
        var lists = new LinkedListPageViewModel();
        var postfixTree = new PostfixTreePageViewModel();

        Items =
        [
            new NavigationItem
            {
                Badge = "1",
                Title = "Стек",
                Subtitle = "Команды, постфикс, инфикс · по шагам",
                Content = stack,
            },
            new NavigationItem
            {
                Badge = "2",
                Title = "Очередь",
                Subtitle = "Команды по шагам · замеры",
                Content = queue,
            },
            new NavigationItem
            {
                Badge = "3",
                Title = "Цикл в списке",
                Subtitle = "Флойд: черепаха и заяц · по шагам",
                Content = cycle,
            },
            new NavigationItem
            {
                Badge = "3",
                Title = "DFS на стеке",
                Subtitle = "Обход графа в глубину · по шагам",
                Content = dfs,
            },
            new NavigationItem
            {
                Badge = "3",
                Title = "BFS на очереди",
                Subtitle = "Обход графа в ширину · по шагам",
                Content = bfs,
            },
            new NavigationItem
            {
                Badge = "3",
                Title = "BST-множество",
                Subtitle = "Вставка, поиск, удаление, обходы",
                Content = bst,
            },
            new NavigationItem
            {
                Badge = "4",
                Title = "Операции со списком",
                Subtitle = "13 алгоритмов по шагам",
                Content = lists,
            },
            new NavigationItem
            {
                Badge = "5",
                Title = "Бинарное дерево",
                Subtitle = "Построение из записи по шагам",
                Content = postfixTree,
            },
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
