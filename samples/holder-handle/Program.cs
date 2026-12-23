// Educational example written separately from the original game sources.
// Single-threaded only. An API with domain-specific operations would normally hide mutable state.
using System;

namespace PortfolioSamples.HolderHandle;

internal sealed class StateSlot
{
    private int _value;
    public bool IsActive { get; private set; } = true;

    public StateSlot(int initialValue) => _value = initialValue;

    public bool TryRead(out int value)
    {
        value = IsActive ? _value : default;
        return IsActive;
    }

    public bool TryAdd(int amount)
    {
        if (!IsActive) return false;
        checked { _value += amount; }
        return true;
    }

    public bool TryReplace(int next)
    {
        if (!IsActive) return false;
        _value = next;
        return true;
    }

    public void Invalidate() => IsActive = false;
}

// A Handle is a non-owning capability: it cannot Dispose its StateStore.
internal readonly struct StateHandle
{
    private readonly StateSlot? _slot;

    internal StateHandle(StateSlot slot) => _slot = slot;
    public bool TryRead(out int value)
    {
        value = default;
        return _slot is not null && _slot.TryRead(out value);
    }
    public bool TryAdd(int amount) => _slot?.TryAdd(amount) ?? false;
}

internal sealed class StateStore : IDisposable
{
    private StateSlot? _active;
    private bool _disposed;

    public StateHandle Register(int initial)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_active is not null) throw new InvalidOperationException("Remove the current state first.");
        _active = new StateSlot(initial); // Never revive an invalidated slot.
        return new StateHandle(_active);
    }

    public bool Replace(int next) => !_disposed && (_active?.TryReplace(next) ?? false);

    public void Remove()
    {
        _active?.Invalidate();
        _active = null;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Remove();
    }
}

internal static class Program
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Main()
    {
        using var store = new StateStore();
        StateHandle old = store.Register(10);
        Require(old.TryRead(out int first) && first == 10, "initial read");
        Require(store.Replace(20), "replace");
        Require(old.TryRead(out int second) && second == 20, "old handle should follow replacement");
        Require(old.TryAdd(2), "domain operation");
        Require(old.TryRead(out int third) && third == 22, "updated value");
        store.Remove();
        Require(!old.TryRead(out _) && !old.TryAdd(1), "removed handle must be invalid");
        StateHandle current = store.Register(30);
        Require(!old.TryRead(out _), "re-registration must not revive old handle");
        Require(current.TryRead(out int value) && value == 30, "new handle valid");
        store.Dispose();
        Require(!current.TryRead(out _), "disposed store invalidates current handle");
        Console.WriteLine("PASS: replace / remove / re-register / dispose invariants");
    }
}
