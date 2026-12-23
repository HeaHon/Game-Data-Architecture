using System;

/// <summary>
/// GameStateContainer가 등록 항목마다 하나씩 소유하는 자리. 핸들은 이 홀더만 기억한다.
/// 교체: 같은 홀더가 새 데이터를 가리킨다 → 기존 핸들이 그대로 새 데이터를 읽는다.
/// 무효화: 원본 참조를 끊고 영구히 죽는다. 같은 키로 다시 등록하면 새 홀더가 생기므로 예전 핸들은 되살아나지 않는다.
/// </summary>
internal abstract class StateHolder
{
    /// <summary>원본 참조를 끊고 떼어 낸 데이터를 반환한다(해제는 호출자 책임). 두 번째부터는 null.</summary>
    public abstract IDisposable Invalidate();
}

internal sealed class StateHolder<TState> : StateHolder where TState : class, IDisposable
{
    private TState state;

    public StateHolder(TState state)
    {
        this.state = state ?? throw new ArgumentNullException(nameof(state));
    }

    public TState Peek() => state;

    /// <summary>새 데이터로 바꾸고 이전 데이터를 반환한다(해제는 호출자 책임). 무효화된 홀더는 바꾸지 않는다.</summary>
    public TState Replace(TState next)
    {
        var previous = state;
        if (previous != null)
            state = next;
        return previous;
    }

    public override IDisposable Invalidate()
    {
        var detached = state;
        state = null;
        return detached;
    }
}

internal static class StateHolderExtensions
{
    // 핸들이 default(홀더 null)여도 안전하게 쓰도록 확장 메서드로 둔다.
    public static bool TryRead<TState>(this StateHolder<TState> holder, out TState state) where TState : class, IDisposable
    {
        state = holder?.Peek();
        return state != null;
    }
}
