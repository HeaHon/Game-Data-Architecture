using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

/// <summary>
/// DataScope에 등록되어 스코프 수명에 묶이는 컨테이너의 공통 계약.
/// 스코프가 알아야 하는 것은 해제 시점뿐이므로 IDisposable 외의 기능은 두지 않는다.
/// </summary>
public interface IScopeContainer : IDisposable
{
}

/// <summary>
/// 해제 책임을 가진 소유자가 인스턴스마다 하나뿐이도록 추적한다(메인 스레드 전용).
/// 같은 컨테이너·상태 객체가 두 곳에 등록되면 양쪽에서 해제되므로 등록 시 선점하고, 해제 후 반납한다.
/// </summary>
internal static class ScopeOwnership
{
    private sealed class ReferenceComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceComparer Instance = new();
        public new bool Equals(object x, object y) => ReferenceEquals(x, y);
        public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
    }

    private static readonly HashSet<object> owned = new(ReferenceComparer.Instance);

    public static bool TryClaim(object instance) => instance != null && owned.Add(instance);

    public static void Release(object instance)
    {
        if (instance != null) owned.Remove(instance);
    }
}
