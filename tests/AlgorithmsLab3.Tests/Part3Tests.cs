using AlgorithmsLab3.Domain.Part3;
using AlgorithmsLab3.Domain.Steps;

namespace AlgorithmsLab3.Tests;

/// <summary>Примеры части 3: плейлист, история браузера, очередь печати, Trie.</summary>
public sealed class Part3Tests
{
    private static void AssertExplained<T>(IReadOnlyList<AlgoStep<T>> steps)
    {
        Assert.NotEmpty(steps);
        foreach (var step in steps)
        {
            Assert.False(string.IsNullOrWhiteSpace(step.Title));
            Assert.False(string.IsNullOrWhiteSpace(step.Explanation));
        }
    }

    [Fact]
    public void DoublyLinkedListMatchesListModel()
    {
        var random = new Random(1);
        for (var round = 0; round < 200; round++)
        {
            var list = new DoublyLinkedList<int>();
            var model = new List<int>();
            for (var step = 0; step < 30; step++)
            {
                var action = random.Next(4);
                var value = random.Next(100);
                if (action == 0 || model.Count == 0)
                {
                    list.AddLast(value);
                    model.Add(value);
                }
                else if (action == 1)
                {
                    list.AddFirst(value);
                    model.Insert(0, value);
                }
                else if (action == 2)
                {
                    var index = random.Next(model.Count);
                    list.AddAfter(list.Nodes()[index], value);
                    model.Insert(index + 1, value);
                }
                else
                {
                    var index = random.Next(model.Count);
                    list.Remove(list.Nodes()[index]);
                    model.RemoveAt(index);
                }

                Assert.Equal(model, list.ToList());
                Assert.Equal(Enumerable.Reverse(model).ToList(), list.ToListBackward());
            }
        }
    }

    [Fact]
    public void PlaylistFollowsModelAndKeepsLinksConsistent()
    {
        var random = new Random(2);
        for (var round = 0; round < 150; round++)
        {
            var playlist = new Playlist(Part3Examples.SampleTracks);
            var model = Part3Examples.SampleTracks.Select(track => track.Title).ToList();
            var current = 0;
            for (var step = 0; step < 40; step++)
            {
                var track = new Track("T" + random.Next(1000), "A", 100);
                IReadOnlyList<AlgoStep<PlaylistState>> steps;
                switch (random.Next(5))
                {
                    case 0:
                        steps = playlist.MoveNext();
                        if (model.Count > 0 && current < model.Count - 1)
                        {
                            current++;
                        }

                        break;
                    case 1:
                        steps = playlist.MovePrevious();
                        if (model.Count > 0 && current > 0)
                        {
                            current--;
                        }

                        break;
                    case 2:
                        steps = playlist.AddToEnd(track);
                        model.Add(track.Title);
                        if (model.Count == 1)
                        {
                            current = 0;
                        }

                        break;
                    case 3:
                        steps = playlist.AddNext(track);
                        if (model.Count == 0)
                        {
                            model.Add(track.Title);
                            current = 0;
                        }
                        else
                        {
                            model.Insert(current + 1, track.Title);
                        }

                        break;
                    default:
                        steps = playlist.RemoveCurrent();
                        if (model.Count > 0)
                        {
                            model.RemoveAt(current);
                            if (current >= model.Count)
                            {
                                current = model.Count - 1;
                            }
                        }

                        break;
                }

                AssertExplained(steps);
                Assert.Equal(model, playlist.TitlesForward());
                Assert.Equal(Enumerable.Reverse(model).ToList(), playlist.TitlesBackward());
                Assert.Equal(model.Count == 0 ? null : model[current], playlist.Current?.Title);

                var state = steps[^1].State;
                Assert.Equal(model.Count, state.Cells.Count);
                for (var i = 0; i < state.Cells.Count; i++)
                {
                    Assert.Equal(i + 1 < state.Cells.Count ? i + 1 : -1, state.Cells[i].Next);
                    Assert.Equal(i - 1, state.Cells[i].Prev);
                }
            }
        }
    }

    [Fact]
    public void BrowserHistoryMatchesTwoStackModel()
    {
        var random = new Random(3);
        for (var round = 0; round < 200; round++)
        {
            var browser = new BrowserHistory();
            var back = new List<string>();
            var forward = new List<string>();
            string? current = null;
            for (var step = 0; step < 40; step++)
            {
                IReadOnlyList<AlgoStep<BrowserState>> steps;
                switch (random.Next(3))
                {
                    case 0:
                        var url = "site" + random.Next(50);
                        steps = browser.Visit(url);
                        if (current is not null)
                        {
                            back.Add(current);
                        }

                        forward.Clear();
                        current = url;
                        break;
                    case 1:
                        steps = browser.GoBack();
                        if (current is not null && back.Count > 0)
                        {
                            forward.Add(current);
                            current = back[^1];
                            back.RemoveAt(back.Count - 1);
                        }

                        break;
                    default:
                        steps = browser.GoForward();
                        if (current is not null && forward.Count > 0)
                        {
                            back.Add(current);
                            current = forward[^1];
                            forward.RemoveAt(forward.Count - 1);
                        }

                        break;
                }

                AssertExplained(steps);
                Assert.Equal(back, browser.BackPages);
                Assert.Equal(forward, browser.ForwardPages);
                Assert.Equal(current, browser.Current);
                Assert.Equal(current, steps[^1].State.Current);
            }
        }
    }

    [Fact]
    public void PrintQueueKeepsPriorityThenArrivalOrder()
    {
        var random = new Random(4);
        for (var round = 0; round < 200; round++)
        {
            var queue = new PrintQueue();
            var model = new List<PrintJob>();
            var nextId = 1;
            for (var step = 0; step < 40; step++)
            {
                var action = random.Next(4);
                if (action <= 1)
                {
                    var priority = random.Next(1, 4);
                    var steps = queue.EnqueueWithSteps("doc" + nextId, random.Next(1, 30), priority);
                    AssertExplained(steps);
                    model.Add(new PrintJob(nextId++, "doc", 1, priority));
                    model = model.OrderByDescending(job => job.Priority).ThenBy(job => job.Id).ToList();
                }
                else if (action == 2)
                {
                    AssertExplained(queue.PrintNext());
                    if (model.Count > 0)
                    {
                        model.RemoveAt(0);
                    }
                }
                else
                {
                    var id = random.Next(1, nextId + 1);
                    AssertExplained(queue.Cancel(id));
                    model.RemoveAll(job => job.Id == id);
                }

                Assert.Equal(model.Select(job => job.Id).ToList(), queue.Jobs.Select(job => job.Id).ToList());
            }
        }
    }

    [Fact]
    public void TrieMatchesSetModelAndAutocompletes()
    {
        var random = new Random(5);
        var alphabet = "abc";
        for (var round = 0; round < 200; round++)
        {
            var demo = new TrieDemo();
            var model = new SortedSet<string>(StringComparer.Ordinal);
            for (var step = 0; step < 40; step++)
            {
                var word = string.Concat(Enumerable.Range(0, random.Next(1, 5)).Select(_ => alphabet[random.Next(alphabet.Length)]));
                if (random.Next(3) == 0)
                {
                    AssertExplained(demo.Remove(word));
                    model.Remove(word);
                }
                else
                {
                    AssertExplained(demo.Insert(word));
                    model.Add(word);
                }

                Assert.Equal(model.Count, demo.Trie.WordCount);
                var prefix = string.Concat(Enumerable.Range(0, random.Next(0, 3)).Select(_ => alphabet[random.Next(alphabet.Length)]));
                var expected = model.Where(item => item.StartsWith(prefix, StringComparison.Ordinal)).ToList();
                Assert.Equal(expected, demo.Trie.WordsWithPrefix(prefix));
                Assert.Equal(model.Contains(word), demo.Trie.Contains(word));

                var suggestions = demo.Autocomplete(prefix, 1000).State.Strips[0].Cells.Select(cell => cell.Text).ToList();
                Assert.Equal(expected, suggestions);
            }

            foreach (var word in model.ToList())
            {
                demo.Remove(word);
            }

            Assert.Equal(1, demo.Trie.NodeCount);
        }
    }

    [Fact]
    public void Part3ExamplesPlanCoversFourStructures()
    {
        Assert.Equal(4, Part3Examples.Plan.Count);
        Assert.Contains("двусвязном", Part3Examples.Plan[0].Example);
        Assert.Contains("Trie", Part3Examples.Plan[3].Example);
    }
}
