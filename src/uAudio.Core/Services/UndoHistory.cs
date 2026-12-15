using uAudio.Core.Models;

namespace uAudio.Core.Services;

/// <summary>
/// Instance-based undo/redo. The WPF version was a static singleton with a single
/// global stack (tests had to Clear() it, two documents would corrupt each other).
/// </summary>
public sealed class UndoHistory
{
    private readonly int _capacity;
    private readonly LinkedList<ProjectDocument> _undo = new();
    private readonly Stack<ProjectDocument> _redo = new();

    public UndoHistory(int capacity = AppConstants.MaxUndoLevels)
    {
        _capacity = Math.Max(1, capacity);
    }

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public int UndoCount => _undo.Count;

    public event EventHandler? Changed;

    /// <summary>Call BEFORE applying a mutation, with the current state.</summary>
    public void Push(ProjectDocument currentState)
    {
        ArgumentNullException.ThrowIfNull(currentState);
        _undo.AddLast(currentState.Clone());
        while (_undo.Count > _capacity)
            _undo.RemoveFirst();
        _redo.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public ProjectDocument? Undo(ProjectDocument currentState)
    {
        ArgumentNullException.ThrowIfNull(currentState);
        if (_undo.Count == 0)
            return null;

        var previous = _undo.Last!.Value;
        _undo.RemoveLast();
        _redo.Push(currentState.Clone());
        Changed?.Invoke(this, EventArgs.Empty);
        return previous.Clone();
    }

    public ProjectDocument? Redo(ProjectDocument currentState)
    {
        ArgumentNullException.ThrowIfNull(currentState);
        if (_redo.Count == 0)
            return null;

        var next = _redo.Pop();
        _undo.AddLast(currentState.Clone());
        while (_undo.Count > _capacity)
            _undo.RemoveFirst();
        Changed?.Invoke(this, EventArgs.Empty);
        return next.Clone();
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
