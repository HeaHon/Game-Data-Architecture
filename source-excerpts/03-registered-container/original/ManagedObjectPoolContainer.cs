using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 순수 C# 참조형 객체 풀을 보관하는 스코프 컨테이너. UnityEngine.Object 계열은 등록하지 않는다.
/// 레지스트리(등록·조회·해제·일괄 반납·종료)는 DataScope와 같이 메인 스레드 전용이고,
/// 메인 스레드에서 얻은 개별 풀(IPool/IPool&lt;T&gt;)은 여러 워커가 동시에 대여·반납해도 안전하다.
/// </summary>
public sealed class ManagedObjectPoolContainer : IScopeContainer
{
    private readonly Dictionary<PoolKey, ManagedPoolCore> pools = new();
    private const int MinPruneThreshold = 32;
    private readonly List<PoolableHandle> parentLoans = new();
    private int pruneThreshold = MinPruneThreshold;

    public bool IsDisposed { get; private set; }

    #region Register

    /// <summary>
    /// 새로 등록하면 true. 같은 (타입, 키)가 이미 있으면 기존 풀을 그대로 두고 false.
    /// createFunc를 생략하면 매개변수 없는 생성자로 만든다.
    /// </summary>
    public bool Register<T>(string poolKey = PoolTypes.DefaultKey, Func<T> createFunc = null, Action<T> onGet = null, Action<T> onRelease = null,
        int defaultCapacity = 10, int maxSize = 100) where T : class
    {
        return RegisterCore(typeof(T), poolKey,
            createFunc != null ? () => createFunc() : null,
            onGet != null ? item => onGet((T)item) : null,
            onRelease != null ? item => onRelease((T)item) : null,
            defaultCapacity, maxSize,
            (key, create, get, release) => new ManagedPool<T>(key, create, get, release, defaultCapacity, maxSize));
    }

    /// <summary>런타임 Type 등록. 같은 풀을 GetPool&lt;T&gt;와 GetPool(Type)으로 함께 쓸 수 있다.</summary>
    public bool Register(Type type, string poolKey = PoolTypes.DefaultKey, Func<object> createFunc = null, Action<object> onGet = null, Action<object> onRelease = null,
        int defaultCapacity = 10, int maxSize = 100)
    {
        return RegisterCore(type, poolKey, createFunc, onGet, onRelease, defaultCapacity, maxSize,
            (key, create, get, release) => PoolTypes.CreateClosedPool<ManagedPoolCore>(typeof(ManagedPool<>), type, key, create, get, release, defaultCapacity, maxSize));
    }

    private bool RegisterCore(Type type, string poolKey, Func<object> createFunc, Action<object> onGet, Action<object> onRelease,
        int defaultCapacity, int maxSize, Func<PoolKey, Func<object>, Action<object>, Action<object>, ManagedPoolCore> factory)
    {
        if (!IsUsable("ManagedObjectPoolContainer.Register"))
            return false;

        if (type == null || type.IsValueType || PoolTypes.IsUnityObject(type))
        {
            Debug.LogError($"[ManagedObjectPool] 순수 C# 참조형만 등록할 수 있습니다: {type?.Name}");
            return false;
        }

        if (maxSize < 1 || defaultCapacity < 0)
        {
            Debug.LogError($"[ManagedObjectPool] 용량이 올바르지 않습니다: {type.Name} default={defaultCapacity}, max={maxSize}");
            return false;
        }

        if (createFunc == null)
        {
            if (type.IsAbstract || type.IsInterface || type.GetConstructor(Type.EmptyTypes) == null)
            {
                Debug.LogError($"[ManagedObjectPool] {type.Name}은(는) 매개변수 없는 생성자가 없어 createFunc가 필요합니다.");
                return false;
            }
            createFunc = () => Activator.CreateInstance(type);
        }

        var key = new PoolKey(type, poolKey);
        if (pools.ContainsKey(key))
        {
            Debug.LogWarning($"[ManagedObjectPool] 이미 등록된 풀입니다. 기존 풀을 유지합니다: {type.Name} ({key.Identifier})");
            return false;
        }

        pools.Add(key, factory(key, createFunc, onGet, onRelease));
        return true;
    }

    #endregion

    #region Lookup

    public bool HasPool<T>(string poolKey = PoolTypes.DefaultKey) where T : class => HasPool(typeof(T), poolKey);

    public bool HasPool(Type type, string poolKey = PoolTypes.DefaultKey) => FindPool(type, poolKey) != null;

    /// <summary>워커에 넘길 풀 참조. GetPool(typeof(T), key)와 같은 인스턴스다.</summary>
    public IPool<T> GetPool<T>(string poolKey = PoolTypes.DefaultKey) where T : class => FindPool(typeof(T), poolKey) as IPool<T>;

    public IPool GetPool(Type type, string poolKey = PoolTypes.DefaultKey) => FindPool(type, poolKey) as IPool;

    internal ManagedPoolCore FindPool(Type type, string poolKey)
    {
        if (type == null || !IsUsable("ManagedObjectPoolContainer.GetPool"))
            return null;

        return pools.TryGetValue(new PoolKey(type, poolKey), out var pool) ? pool : null;
    }

    #endregion

    #region Return / Unregister

    /// <summary>부모 풀에서 이 스코프를 통해 빌린 대여를 기록한다.</summary>
    internal void RecordParentLoan(PoolableHandle loan)
    {
        if (IsDisposed)
            return;

        parentLoans.Add(loan);
        if (parentLoans.Count >= pruneThreshold)
        {
            parentLoans.RemoveAll(entry => !entry.IsActive);
            pruneThreshold = Math.Max(MinPruneThreshold, parentLoans.Count * 2);
        }
    }

    /// <summary>사용 중인 워커가 끝난 뒤 호출한다. 부모 풀의 대여 중 이 스코프가 실제로 반납한 개수를 반환한다.</summary>
    public int ReturnParentLoans()
    {
        if (!IsUsable("ManagedObjectPoolContainer.ReturnParentLoans") || parentLoans.Count == 0)
            return 0;

        // 반납 콜백에서 새로 빌린 대여는 다음 회수 대상으로 남긴다.
        var snapshot = parentLoans.ToArray();
        parentLoans.Clear();
        pruneThreshold = MinPruneThreshold;
        int returned = 0;
        foreach (var loan in snapshot)
        {
            if (loan.TryReturn())
                returned++;
        }
        return returned;
    }

    /// <summary>객체를 현재 대여 중인 풀을 찾아 반납한다. 대여 중이 아니면 false.</summary>
    public bool TryReturn(object item)
    {
        if (item == null || !IsUsable("ManagedObjectPoolContainer.TryReturn"))
            return false;

        foreach (var pool in pools.Values)
        {
            if (pool.TryReturnObject(item))
                return true;
        }
        return false;
    }

    /// <summary>
    /// 이 컨테이너의 모든 풀에서 대여 중인 객체를 회수한다.
    /// 사용 중인 객체를 초기화하므로 워커 작업을 모두 멈춘 뒤에만 호출한다.
    /// </summary>
    public void ReturnAll()
    {
        if (!IsUsable("ManagedObjectPoolContainer.ReturnAll"))
            return;

        foreach (var pool in new List<ManagedPoolCore>(pools.Values))
            pool.ReturnAll();
    }

    /// <summary>풀을 레지스트리에서 빼고 닫는다. 대여 중인 객체는 회수하지 않고 원래 풀로의 반납만 받는다.</summary>
    public bool Unregister<T>(string poolKey = PoolTypes.DefaultKey) where T : class => Unregister(typeof(T), poolKey);

    public bool Unregister(Type type, string poolKey = PoolTypes.DefaultKey)
    {
        if (type == null || !IsUsable("ManagedObjectPoolContainer.Unregister"))
            return false;

        var key = new PoolKey(type, poolKey);
        if (!pools.Remove(key, out var pool))
            return false;

        pool.Close();
        return true;
    }

    #endregion

    /// <summary>
    /// 새 대여를 막고 보관 객체만 버린다. 워커가 쓰고 있는 객체는 건드리지 않으며,
    /// 이후 반납은 원래 풀에서 정상 처리(OnClear·onRelease)된 뒤 보관되지 않고 버려진다.
    /// </summary>
    public void Dispose()
    {
        if (IsDisposed || !ThreadSafetyUtility.EnsureMainThread("ManagedObjectPoolContainer.Dispose"))
            return;

        IsDisposed = true;
        parentLoans.Clear();
        foreach (var pool in pools.Values)
            pool.Close();
        pools.Clear();
    }

    private bool IsUsable(string operation) => !IsDisposed && ThreadSafetyUtility.EnsureMainThread(operation);
}

/// <summary>
/// 스레드 안전한 순수 C# 풀의 공통 구현. 상태는 gate 잠금으로 보호하고 호출자 콜백은 잠금 밖에서 실행한다.
/// 콜백 스레드 계약: createFunc·onGet은 대여를 호출한 스레드, IPoolable.OnClear·onRelease는 반납(또는 ReturnAll)을 호출한 스레드.
/// 대여 객체는 콜백이 모두 성공한 뒤에 기록되고, 반납 객체는 콜백 전에 기록에서 빠지므로
/// 콜백이 예외를 던지거나 풀에 재진입해도 한 객체가 두 번 대여되거나 기록에 남지 않는다.
/// </summary>
internal abstract class ManagedPoolCore : ILeasePool
{
    private readonly object gate = new();
    private readonly Stack<object> idle;
    private readonly PoolLeaseLedger ledger = new();
    private readonly Func<object> createFunc;
    private readonly Action<object> onGet;
    private readonly Action<object> onRelease;
    private readonly int maxSize;
    private bool closed;

    public PoolKey Key { get; }

    protected ManagedPoolCore(PoolKey key, Func<object> createFunc, Action<object> onGet, Action<object> onRelease, int defaultCapacity, int maxSize)
    {
        Key = key;
        this.createFunc = createFunc;
        this.onGet = onGet;
        this.onRelease = onRelease;
        this.maxSize = maxSize;
        idle = new Stack<object>(Math.Min(defaultCapacity, maxSize));
    }

    protected abstract bool IsInstance(object item);

    public bool TryRentObject(out object item, out long leaseId)
    {
        item = null;
        leaseId = 0;

        object candidate = null;
        lock (gate)
        {
            if (closed)
                return false;
            if (idle.Count > 0)
                candidate = idle.Pop();
        }

        try
        {
            if (candidate == null)
            {
                candidate = createFunc();
                if (candidate == null || candidate is UnityEngine.Object || !IsInstance(candidate))
                {
                    Debug.LogError($"[ManagedObjectPool] createFunc가 {Key.Type.Name} 순수 C# 객체를 만들지 않았습니다: {candidate?.GetType().Name ?? "null"}");
                    return false;
                }
            }

            onGet?.Invoke(candidate);
        }
        catch (Exception ex)
        {
            // 상태를 알 수 없는 객체는 보관하지 않고 버린다.
            Debug.LogError($"[ManagedObjectPool] {Key.Type.Name} ({Key.Identifier}) 대여 콜백 예외: {ex}");
            return false;
        }

        lock (gate)
        {
            if (closed)
                return false;

            if (!ledger.TryBegin(candidate, out leaseId))
            {
                Debug.LogError($"[ManagedObjectPool] 이미 대여 중인 객체가 다시 나오려 해 대여를 거부합니다: {Key.Type.Name} ({Key.Identifier})");
                return false;
            }
        }

        item = candidate;
        return true;
    }

    public bool TryReturnObject(object item)
    {
        lock (gate)
        {
            if (!ledger.TryEnd(item))
                return false;
        }
        Recycle(item);
        return true;
    }

    public bool TryReturnLease(object item, long leaseId)
    {
        lock (gate)
        {
            if (!ledger.TryEnd(item, leaseId))
                return false;
        }
        Recycle(item);
        return true;
    }

    public bool IsLeaseActive(object item, long leaseId)
    {
        lock (gate)
            return ledger.IsActive(item, leaseId);
    }

    public bool ContainsObject(object item)
    {
        lock (gate)
            return ledger.Contains(item);
    }

    /// <summary>
    /// 지금 대여 중인 객체를 모두 반납 처리한다. 작업을 멈춘 뒤 호출하는 명시적 일괄 회수이며,
    /// 스냅샷 이후 다른 스레드가 먼저 반납·재대여한 객체는 대여 ID가 달라 건드리지 않는다.
    /// </summary>
    public void ReturnAll()
    {
        var snapshot = new List<KeyValuePair<object, long>>();
        lock (gate)
            ledger.CopyTo(snapshot);

        foreach (var lease in snapshot)
            TryReturnLease(lease.Key, lease.Value);
    }

    public void Close()
    {
        lock (gate)
        {
            closed = true;
            idle.Clear();
        }
    }

    private void Recycle(object item)
    {
        try
        {
            if (item is IPoolable poolable)
                poolable.OnClear();
            onRelease?.Invoke(item);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[ManagedObjectPool] {Key.Type.Name} ({Key.Identifier}) 반납 콜백 예외로 객체를 버립니다: {ex}");
            return;
        }

        lock (gate)
        {
            if (!closed && idle.Count < maxSize)
                idle.Push(item);
        }
    }
}

internal sealed class ManagedPool<T> : ManagedPoolCore, IPool<T>, IPool where T : class
{
    public ManagedPool(PoolKey key, Func<object> createFunc, Action<object> onGet, Action<object> onRelease, int defaultCapacity, int maxSize)
        : base(key, createFunc, onGet, onRelease, defaultCapacity, maxSize)
    {
    }

    protected override bool IsInstance(object item) => item is T;

    public T Get() => TryRentObject(out object item, out _) ? (T)item : null;
    object IPool.Get() => Get();

    public void Return(T item) => TryReturnObject(item);
    void IPool.Return(object item) => TryReturnObject(item);

    public bool Contains(T item) => ContainsObject(item);
    bool IPool.Contains(object item) => ContainsObject(item);
}
