namespace FocusGuard.Core;

public sealed record BlockRecord(DateTime Time, string ProcessName, string Reason);

/// <summary>The last few blocked windows, newest first. Kept in memory only.</summary>
public sealed class BlockLog
{
    private readonly LinkedList<BlockRecord> _items = new();
    public int Capacity { get; }
    public BlockLog(int capacity = 50) => Capacity = Math.Max(1, capacity);

    public void Add(BlockRecord r)
    {
        _items.AddFirst(r);
        while (_items.Count > Capacity) _items.RemoveLast();
    }

    public IReadOnlyList<BlockRecord> Items => _items.ToList();

    public int CountSince(DateTime since) => _items.Count(i => i.Time >= since);
}
