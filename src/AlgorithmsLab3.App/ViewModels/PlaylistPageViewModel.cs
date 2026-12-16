using AlgorithmsLab3.App.Theory;
using AlgorithmsLab3.Domain.Part3;
using AlgorithmsLab3.Domain.Steps;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlgorithmsLab3.App.ViewModels;

/// <summary>Часть 3, пример для списка: плейлист на двусвязном списке.</summary>
public partial class PlaylistPageViewModel : StepPageViewModelBase
{
    private const int MaxTracks = 12;

    private Playlist _playlist = new(Part3Examples.SampleTracks);
    private int _moreIndex;

    [ObservableProperty]
    private string _titleText = "Новый трек";

    [ObservableProperty]
    private string _artistText = "Исполнитель";

    [ObservableProperty]
    private PlaylistState? _state;

    [ObservableProperty]
    private IReadOnlyList<LinearView>? _strips;

    [ObservableProperty]
    private string _info = string.Empty;

    public PlaylistPageViewModel()
    {
        Theory = TheoryLibrary.Playlist;
        Player.IdleTitle = "Плейлист на двусвязном списке";
        Player.IdleText = "Нажимайте «Следующий» и «Предыдущий» — это шаги по ссылкам Next и Prev. "
            + "Каждое действие появится здесь с пояснением, а все прошлые действия останутся в журнале.";
        Status = "Загружен демонстрационный плейлист из 5 треков.";
        ShowPlain();
    }

    protected override void OnStepChanged(IAlgoStep? step)
    {
        if (StateOf<PlaylistState>(step) is { } state)
        {
            State = state;
            Strips = state.Strips;
        }
    }

    [RelayCommand]
    private void NextTrack() => Apply(_playlist.MoveNext());

    [RelayCommand]
    private void PreviousTrack() => Apply(_playlist.MovePrevious());

    [RelayCommand]
    private void RemoveCurrent() => Apply(_playlist.RemoveCurrent());

    [RelayCommand]
    private void AddToEnd()
    {
        if (!CanAdd())
        {
            return;
        }

        Apply(_playlist.AddToEnd(NewTrack()));
    }

    [RelayCommand]
    private void AddNext()
    {
        if (!CanAdd())
        {
            return;
        }

        Apply(_playlist.AddNext(NewTrack()));
    }

    [RelayCommand]
    private void AddSample()
    {
        if (!CanAdd())
        {
            return;
        }

        var track = Part3Examples.MoreTracks[_moreIndex % Part3Examples.MoreTracks.Count];
        _moreIndex++;
        Apply(_playlist.AddToEnd(track));
    }

    [RelayCommand]
    private void Reset()
    {
        _playlist = new Playlist(Part3Examples.SampleTracks);
        _moreIndex = 0;
        Player.Clear();
        ShowPlain();
        Status = "Плейлист сброшен к исходному.";
    }

    private bool CanAdd()
    {
        if (_playlist.Count >= MaxTracks)
        {
            Status = $"Для наглядности в плейлисте не больше {MaxTracks} треков.";
            return false;
        }

        return true;
    }

    private Track NewTrack()
    {
        var title = string.IsNullOrWhiteSpace(TitleText) ? "Без названия" : TitleText.Trim();
        var artist = string.IsNullOrWhiteSpace(ArtistText) ? "Неизвестный исполнитель" : ArtistText.Trim();
        return new Track(title, artist, 150 + (title.Length * 7 % 150));
    }

    private void Apply(IReadOnlyList<AlgoStep<PlaylistState>> steps)
    {
        Player.Append(steps);
        UpdateInfo();
        Status = $"Действие показано за {steps.Count} шаг(а/ов). Листайте их кнопкой «Вперёд».";
    }

    private void ShowPlain()
    {
        var snapshot = _playlist.Snapshot();
        State = snapshot;
        Strips = snapshot.Strips;
        UpdateInfo();
    }

    private void UpdateInfo() =>
        Info = _playlist.Count == 0
            ? "Плейлист пуст."
            : $"Треков: {_playlist.Count} · играет: «{_playlist.Current?.Title}»";
}
