using uAudio.Core;
using uAudio.Core.Models;
using uAudio.Core.Services;
using Xunit;

namespace uAudio.Core.Tests;

public sealed class UndoHistoryTests
{
    private static ProjectDocument Doc(string trackName) => new()
    {
        Tracks = { new TrackModel { Name = trackName, Clips = { new AudioClip { FilePath = "a.wav", Duration = 1 } } } }
    };

    [Fact]
    public void Undo_ReturnsPreviousState_AndRedoReturnsForward()
    {
        var history = new UndoHistory();
        var current = Doc("one");
        history.Push(current);

        var edited = Doc("two");
        var undone = history.Undo(edited);
        Assert.Equal("one", undone!.Tracks[0].Name);
        Assert.True(history.CanRedo);

        var redone = history.Redo(undone);
        Assert.Equal("two", redone!.Tracks[0].Name);
    }

    [Fact]
    public void Push_ClonesInput()
    {
        var history = new UndoHistory();
        var doc = Doc("original");
        history.Push(doc);
        doc.Tracks[0].Name = "mutated";
        doc.Tracks[0].Clips[0].StartTime = 42;

        var restored = history.Undo(Doc("current"));
        Assert.Equal("original", restored!.Tracks[0].Name);
        Assert.Equal(0, restored.Tracks[0].Clips[0].StartTime);
    }

    [Fact]
    public void Push_TrimsToCapacity()
    {
        var history = new UndoHistory();
        for (var i = 0; i < AppConstants.MaxUndoLevels + 10; i++)
            history.Push(Doc($"Track {i}"));
        Assert.Equal(AppConstants.MaxUndoLevels, history.UndoCount);
    }

    [Fact]
    public void Instances_AreIndependent()
    {
        var first = new UndoHistory();
        var second = new UndoHistory();
        first.Push(Doc("x"));
        Assert.True(first.CanUndo);
        Assert.False(second.CanUndo);
    }
}
