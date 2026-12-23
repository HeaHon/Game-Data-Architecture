using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

/// <summary>
/// 스코프 단위로 (요소 타입, 풀 키)별 네이티브 버디 풀을 보관하는 컨테이너. 키는 PoolKey 규칙(빈 키 → 기본 키)을 따른다.
/// 같은 (타입, 키)의 제네릭·비제네릭 조회는 같은 인스턴스를 돌려주고, 키가 다른 풀은 메모리·용량·할당 기록을 따로 가진다.
/// 등록·조회·해제·종료는 하나의 잠금으로 보호되어 어느 스레드에서든 호출할 수 있다.
/// 풀을 해제하거나 컨테이너를 종료하면 새 할당만 막고, 이미 빌려준 메모리는 마지막 반납 때 해제된다.
/// </summary>
public sealed class NativeMemoryContainer : IScopeContainer
{
    private readonly object gate = new();
    private readonly Dictionary<PoolKey, INativeMemoryPool> pools = new();
    private bool disposed;

    public bool IsDisposed
    {
        get { lock (gate) return disposed; }
    }

    #region Register / Unregister

    /// <summary>(T, poolKey) 풀을 2^totalPowerOfTwo개 용량으로 등록한다. 새로 등록하면 true, 이미 있으면 기존 풀을 유지하고 false.</summary>
    public bool RegisterType<T>(int totalPowerOfTwo = 12, string poolKey = PoolTypes.DefaultKey) where T : struct
    {
        var key = new PoolKey(typeof(T), poolKey);
        if (!NativeBuddyPool<T>.TryValidate(totalPowerOfTwo, out string error))
        {
            Debug.LogError($"[NativeMemoryContainer] {Describe(key)} 풀을 등록하지 않습니다: {error}");
            return false;
        }

        return AddPool(key, () => new NativeBuddyPool<T>(totalPowerOfTwo, key.Identifier));
    }

    /// <summary>런타임 Type으로 풀을 등록한다. 닫힌 제네릭 풀 생성에 쓰는 리플렉션은 등록 시에만 실행된다.</summary>
    public bool RegisterType(Type type, int totalPowerOfTwo = 12, string poolKey = PoolTypes.DefaultKey)
    {
        if (type == null || !type.IsValueType || type.IsGenericTypeDefinition)
        {
            Debug.LogError($"[NativeMemoryContainer] 구조체 타입만 등록할 수 있습니다: {type?.Name}");
            return false;
        }

        var key = new PoolKey(type, poolKey);
        var poolType = typeof(NativeBuddyPool<>).MakeGenericType(type);
        var validateArgs = new object[] { totalPowerOfTwo, null };
        if (!(bool)poolType.GetMethod(nameof(NativeBuddyPool<int>.TryValidate)).Invoke(null, validateArgs))
        {
            Debug.LogError($"[NativeMemoryContainer] {Describe(key)} 풀을 등록하지 않습니다: {validateArgs[1]}");
            return false;
        }

        return AddPool(key, () => (INativeMemoryPool)Activator.CreateInstance(poolType, totalPowerOfTwo, key.Identifier));
    }

    /// <summary>이 컨테이너의 (T, poolKey) 풀을 빼고 닫는다. 빌려준 메모리는 원래 풀로 계속 반납할 수 있다.</summary>
    public bool UnregisterType<T>(string poolKey = PoolTypes.DefaultKey) where T : struct => UnregisterType(typeof(T), poolKey);

    /// <summary>이 컨테이너의 (type, poolKey) 풀을 빼고 닫는다. 빌려준 메모리는 원래 풀로 계속 반납할 수 있다.</summary>
    public bool UnregisterType(Type type, string poolKey = PoolTypes.DefaultKey)
    {
        if (type == null)
            return false;

        INativeMemoryPool pool;
        lock (gate)
        {
            if (disposed || !pools.Remove(new PoolKey(type, poolKey), out pool))
                return false;
        }

        pool.Dispose();
        return true;
    }

    // 네이티브 메모리 확보는 잠금 밖에서 하고, 등록 여부는 잠금 안에서 종료 상태와 함께 결정한다.
    // 경합에서 진 새 풀은 대여가 없으므로 Dispose 즉시 해제된다.
    private bool AddPool(PoolKey key, Func<INativeMemoryPool> create)
    {
        lock (gate)
        {
            if (disposed || pools.ContainsKey(key))
                return false;
        }

        INativeMemoryPool created;
        try
        {
            created = create();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[NativeMemoryContainer] {Describe(key)} 풀 생성 실패: {ex.GetBaseException()}");
            return false;
        }

        lock (gate)
        {
            if (!disposed && !pools.ContainsKey(key))
            {
                pools.Add(key, created);
                return true;
            }
        }

        created.Dispose();
        return false;
    }

    #endregion

    #region Lookup

    /// <summary>이 컨테이너에 (T, poolKey) 풀이 있는지 확인한다.</summary>
    public bool HasPool<T>(string poolKey = PoolTypes.DefaultKey) where T : struct => GetPool(typeof(T), poolKey) != null;

    /// <summary>이 컨테이너에 (type, poolKey) 풀이 있는지 확인한다.</summary>
    public bool HasPool(Type type, string poolKey = PoolTypes.DefaultKey) => GetPool(type, poolKey) != null;

    /// <summary>(T, poolKey) 풀을 얻는다. GetPool(typeof(T), poolKey)와 같은 인스턴스다.</summary>
    public INativeMemoryPool<T> GetPool<T>(string poolKey = PoolTypes.DefaultKey) where T : struct =>
        GetPool(typeof(T), poolKey) as INativeMemoryPool<T>;

    /// <summary>(type, poolKey) 풀을 비제네릭으로 얻는다.</summary>
    public INativeMemoryPool GetPool(Type type, string poolKey = PoolTypes.DefaultKey)
    {
        if (type == null)
            return null;

        var key = new PoolKey(type, poolKey);
        lock (gate)
            return !disposed && pools.TryGetValue(key, out var pool) ? pool : null;
    }

    #endregion

    #region Rent (explicit registration only)

    /// <summary>등록된 (T, poolKey) 풀에서 대여한다. 미등록이면 자동 등록하지 않고 실패한다.</summary>
    public bool TryRent<T>(int count, out NativeMemoryHandle<T> handle, string poolKey = PoolTypes.DefaultKey) where T : struct
    {
        handle = default;
        return GetPool<T>(poolKey) is INativeMemoryPool<T> pool && pool.TryRent(count, out handle);
    }

    /// <summary>등록된 (type, poolKey) 풀에서 비제네릭으로 대여한다. 미등록이면 자동 등록하지 않고 실패한다.</summary>
    public bool TryRent(Type type, int count, out NativeMemoryHandle handle, string poolKey = PoolTypes.DefaultKey)
    {
        handle = default;
        return GetPool(type, poolKey) is INativeMemoryPool pool && pool.TryRent(count, out handle);
    }

    #endregion

    /// <summary>모든 풀을 닫는다. 대여 중인 메모리는 각 풀의 마지막 반납 때 해제된다.</summary>
    public void Dispose()
    {
        List<INativeMemoryPool> closing;
        lock (gate)
        {
            if (disposed)
                return;

            disposed = true;
            closing = new List<INativeMemoryPool>(pools.Values);
            pools.Clear();
        }

        foreach (var pool in closing)
            pool.Dispose();
    }

    private static string Describe(PoolKey key) => $"{key.Type.Name}({key.Identifier})";
}
