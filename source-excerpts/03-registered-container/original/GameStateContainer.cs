using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 게임 상태 컨테이너. 키마다 홀더 하나를 소유하고, 홀더가 상태 데이터를 소유한다. 메인 스레드 전용.
/// 등록에 성공한 데이터의 해제 책임은 컨테이너로 넘어오며 교체·제거·컨테이너 해제 시 정확히 한 번 해제된다.
/// </summary>
public sealed class GameStateContainer : IScopeContainer
{
    private readonly Dictionary<object, StateHolder> holders = new();
    private bool isDisposed;

    /// <summary>
    /// 새 항목이면 홀더를 만들고, 있으면 같은 홀더의 데이터를 교체한다.
    /// 같은 키에 같은 인스턴스를 다시 넣으면 아무것도 하지 않는다(살아 있는 데이터를 해제하지 않기 위해).
    /// 이미 다른 키나 컨테이너가 소유한 인스턴스면 false이며 소유권은 호출자에게 남는다.
    /// </summary>
    public bool Set<TState>(StateKey<TState> key, TState state) where TState : class, IDisposable
    {
        if (isDisposed || key == null || state == null)
            return false;

        holders.TryGetValue(key, out var existing);
        var holder = (StateHolder<TState>)existing;

        if (holder != null && ReferenceEquals(holder.Peek(), state))
            return true;

        if (!ScopeOwnership.TryClaim(state))
        {
            Debug.LogWarning($"[GameStateContainer] 이미 다른 곳이 소유한 {typeof(TState).Name}는 {key}에 등록할 수 없습니다.");
            return false;
        }

        if (holder == null)
        {
            holders.Add(key, new StateHolder<TState>(state));
            return true;
        }

        // 홀더가 새 데이터를 가리키게 한 뒤 이전 데이터를 해제한다.
        // 이전 데이터의 Dispose 알림에서 핸들을 읽어도 이미 새 데이터를 보게 된다.
        Release(holder.Replace(state));
        return true;
    }

    /// <summary>항목을 제거한다. 홀더를 먼저 무효화하므로 데이터가 해제되는 동안에도 기존 핸들은 무효로 보인다.</summary>
    public bool Remove<TState>(StateKey<TState> key) where TState : class, IDisposable
    {
        if (isDisposed || key == null || !holders.TryGetValue(key, out var holder))
            return false;

        holders.Remove(key);
        Release(holder.Invalidate());
        return true;
    }

    public bool Contains<TState>(StateKey<TState> key) where TState : class, IDisposable
    {
        return !isDisposed && key != null && holders.ContainsKey(key);
    }

    internal bool TryGetHolder<TState>(StateKey<TState> key, out StateHolder<TState> holder) where TState : class, IDisposable
    {
        holder = null;
        if (isDisposed || key == null || !holders.TryGetValue(key, out var found))
            return false;

        holder = (StateHolder<TState>)found;
        return true;
    }

    /// <summary>모든 홀더를 먼저 무효화한 뒤 데이터를 해제한다. 어떤 상태의 해제 알림에서도 다른 핸들은 이미 무효다.</summary>
    public void Dispose()
    {
        if (isDisposed)
            return;

        isDisposed = true;

        var detached = new List<IDisposable>(holders.Count);
        foreach (var holder in holders.Values)
            detached.Add(holder.Invalidate());
        holders.Clear();

        foreach (var state in detached)
            Release(state);
    }

    private static void Release(IDisposable state)
    {
        if (state == null)
            return;

        try
        {
            state.Dispose();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameStateContainer] {state.GetType().Name} 해제 중 예외: {ex}");
        }
        finally
        {
            ScopeOwnership.Release(state);
        }
    }
}
