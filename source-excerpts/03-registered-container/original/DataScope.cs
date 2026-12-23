using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 데이터 수명 단위(StaticRoot → Persistent → 전투·상점 등).
/// 부모·자식 관계, 컨테이너 등록·제거, 로컬 조회, 부모 방향 열거, 종료만 담당하며 구체 컨테이너 타입은 모른다.
/// 각 컨테이너의 기능은 해당 모듈의 확장 메서드가 EnumerateContainers로 제공한다.
/// 트리 연결과 ID 등록은 GameDatabaseManager가 하므로 생성자는 internal이다. 모든 연산은 메인 스레드 전용.
/// </summary>
public sealed class DataScope : IDisposable
{
    public string ScopeId { get; }
    public DataScope Parent { get; private set; }
    public bool IsDisposed { get; private set; }

    private readonly List<DataScope> children = new();
    private readonly Dictionary<Type, IScopeContainer> containers = new();
    private readonly List<IScopeContainer> registrationOrder = new(); // 역순 해제용

    private Action<DataScope> onTerminated;

    internal DataScope(string scopeId, DataScope parent, Action<DataScope> onTerminated)
    {
        ScopeId = scopeId;
        Parent = parent;
        this.onTerminated = onTerminated;
    }

    internal bool TryAttachChild(DataScope child)
    {
        if (IsDisposed || child == null || !ReferenceEquals(child.Parent, this) || children.Contains(child))
            return false;

        children.Add(child);
        return true;
    }

    /// <summary>
    /// 컨테이너를 등록 타입 T로 등록한다. 성공하면 해제 책임이 스코프로 넘어온다.
    /// 같은 등록 타입이 이미 있거나, 스코프가 종료됐거나, 인스턴스가 이미 다른 곳에 등록돼 있으면 false이며
    /// 기존 등록은 유지되고 전달한 인스턴스의 소유권은 호출자에게 남는다.
    /// </summary>
    public bool RegisterContainer<T>(T container) where T : class, IScopeContainer
    {
        if (!IsUsable("DataScope.RegisterContainer") || container == null || containers.ContainsKey(typeof(T)))
            return false;

        if (!ScopeOwnership.TryClaim(container))
            return false;

        containers.Add(typeof(T), container);
        registrationOrder.Add(container);
        return true;
    }

    /// <summary>현재 스코프만 조회한다. 부모를 보지 않고, 없을 때 생성하지도 않는다.</summary>
    public bool TryGetLocalContainer<T>(out T container) where T : class, IScopeContainer
    {
        container = null;
        if (!IsUsable("DataScope.TryGetLocalContainer") || !containers.TryGetValue(typeof(T), out var found))
            return false;

        container = (T)found;
        return true;
    }

    /// <summary>
    /// 현재 → 부모 → 루트 순으로 등록 타입 T의 컨테이너를 돌려준다. 등록하지 않은 스코프는 건너뛴다.
    /// 부모에서 얻은 컨테이너는 부모 소유이므로 호출자가 해제하면 안 된다.
    /// </summary>
    public IEnumerable<T> EnumerateContainers<T>() where T : class, IScopeContainer
    {
        if (!IsUsable("DataScope.EnumerateContainers"))
            yield break;

        for (var scope = this; scope != null; scope = scope.Parent)
        {
            if (scope.containers.TryGetValue(typeof(T), out var found))
                yield return (T)found;
        }
    }

    /// <summary>
    /// 현재 스코프에서 등록 타입 T의 컨테이너를 빼고 즉시 해제한다.
    /// 목록에서 먼저 빠지므로 이후 스코프가 종료돼도 다시 해제되지 않는다.
    /// </summary>
    public bool RemoveContainer<T>() where T : class, IScopeContainer
    {
        if (!IsUsable("DataScope.RemoveContainer") || !containers.TryGetValue(typeof(T), out var container))
            return false;

        containers.Remove(typeof(T));
        registrationOrder.Remove(container);
        Release(container);
        return true;
    }

    /// <summary>
    /// 이 스코프와 서브트리를 종료한다. GameDatabaseManager.DestroyScope와 같은 경로이며 중복 호출은 무시한다.
    /// 순서: ID 인덱스 제거 → 자식 서브트리 → 자기 컨테이너(등록 역순) → 부모에서 분리.
    /// ID를 먼저 빼야 정리 도중 이 ID를 부모로 하는 생성·조회가 죽어 가는 스코프를 잡지 않는다.
    /// 자식은 부모의 풀·에셋을 쓰고 있을 수 있으므로 부모 컨테이너보다 먼저 정리한다.
    /// </summary>
    public void Dispose()
    {
        if (IsDisposed || !ThreadSafetyUtility.EnsureMainThread("DataScope.Dispose"))
            return;

        IsDisposed = true;

        var terminated = onTerminated;
        onTerminated = null;
        terminated?.Invoke(this);

        foreach (var child in children.ToArray())
            child.Dispose();
        children.Clear();

        for (int i = registrationOrder.Count - 1; i >= 0; i--)
            Release(registrationOrder[i]);
        registrationOrder.Clear();
        containers.Clear();

        Parent?.children.Remove(this);
        Parent = null;

        Debug.Log($"[DataScope] 스코프가 해제되었습니다: {ScopeId}");
    }

    private bool IsUsable(string operation)
    {
        return !IsDisposed && ThreadSafetyUtility.EnsureMainThread(operation);
    }

    // 해제가 끝날 때까지 소유 기록을 유지해, 해제 중인 인스턴스가 다른 곳에 재등록되지 않게 한다.
    private void Release(IScopeContainer container)
    {
        try
        {
            container.Dispose();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DataScope:{ScopeId}] 컨테이너 해제 중 예외: {ex}");
        }
        finally
        {
            ScopeOwnership.Release(container);
        }
    }
}
