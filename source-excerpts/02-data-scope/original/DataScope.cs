using Cysharp.Threading.Tasks;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;

public class DataScope : IDisposable
{
    public string ScopeId { get; private set; }
    public DataScope Parent { get; private set; }
    private readonly ConcurrentDictionary<DataScope, byte> children = new();

    public AddressableContainer AddressableContainer { get; private set; } = new AddressableContainer();
    public ObjectPoolContainer PoolContainer { get; private set; } = new ObjectPoolContainer();
    public NativeMemoryContainer MemoryPoolContainer { get; private set; } = new NativeMemoryContainer();

    // 해당 스코프 전용 런타임 데이터 상태나 플래그를 담을 수도 있습니다.
    private readonly ConcurrentDictionary<string, IDisposable> localStates = new();

    // Lock-Free 상태 관리를 위한 CAS 플래그 (0: Active, 1: Disposed)
    private int isDisposed = 0;
    public bool IsDisposed => isDisposed == 1;

    public DataScope(string scopeId, DataScope parent = null)
    {
        ScopeId = scopeId;
        Parent = parent;

        if (Parent != null)
        {
            Parent.RegisterChild(this);
        }
    }

    private void RegisterChild(DataScope child) => children.TryAdd(child, 0);
    private void UnregisterChild(DataScope child) => children.TryRemove(child, out _);

    #region State Access

    // 런타임 상태 저장 및 획득용
    /// <summary>
    /// IDisposable을 구현한 상태 객체만 등록을 허용합니다.
    /// </summary>
    public void SetState<T>(string key, T state) where T : IDisposable
    {
        if (state == null || IsDisposed) return;

        // 원자적으로 상태 교체 및 기존 상태 안전 해제
        localStates.AddOrUpdate(key, state, (key, oldState) =>
        {
            oldState.Dispose();
            return state;
        });
    }

    public T GetState<T>(string key) where T : class, IDisposable
    {
        if (IsDisposed) return null;

        if (localStates.TryGetValue(key, out var state))
        {
            return state as T;
        }

        if (Parent != null) return Parent.GetState<T>(key);

        Debug.LogWarning($"[DataScope] 스코프 {ScopeId}에서 상태를 찾을 수 없습니다: {key}");

        return null;
    }

    #endregion

    #region Asset Access

    /// <summary>
    /// 단일 에셋을 가져옵니다. (제너릭)
    /// </summary>
    public T GetAsset<T>(string key) where T : class
    {
        if (IsDisposed) return null;

        T asset = AddressableContainer.Get<T>(key);
        if (asset != null) return asset;

        // 내가 없으면 부모에게 물어본다 (계층형 검색의 핵심)
        if (Parent != null) return Parent.GetAsset<T>(key);

        return null;
    }

    /// <summary>
    /// 단일 에셋을 가져옵니다. (비제너릭)
    /// </summary>
    public object GetAsset(Type type, string key)
    {
        if (IsDisposed) return null;

        object asset = AddressableContainer.Get(type, key);
        if (asset != null) return asset;

        // 내가 없으면 부모에게 물어본다 (계층형 검색의 핵심)
        if (Parent != null) return Parent.GetAsset(type, key);

        return null;
    }

    /// <summary>
    /// 여러 에셋을 가져옵니다. (리스트, 제너릭)
    /// </summary>
    public List<T> GetByLabel<T>(string label) where T : class
    {
        if (IsDisposed) return null;

        List<T> assets = AddressableContainer.GetByLabel<T>(label);
        if (assets != null) return assets;

        // 내가 없으면 부모에게 물어본다 (계층형 검색의 핵심)
        if (Parent != null) return Parent.GetByLabel<T>(label);

        return null;
    }

    /// <summary>
    /// 여러 에셋을 가져옵니다. (리스트,비제너릭)
    /// </summary>
    public List<object> GetByLabel(Type type, string label)
    {
        if (IsDisposed) return null;

        List<object> assets = AddressableContainer.GetByLabel(type, label);
        if (assets != null) return assets;

        // 내가 없으면 부모에게 물어본다 (계층형 검색의 핵심)
        if (Parent != null) return Parent.GetByLabel(type, label);

        return null;
    }

    /// <summary>
    /// 여러 에셋을 가져옵니다. (딕셔너리, 제너릭)
    /// </summary>
    public Dictionary<string, T> GetDictByLabel<T>(string label) where T : class
    {
        if (IsDisposed) return null;

        Dictionary<string, T> assets = AddressableContainer.GetDictByLabel<T>(label);
        if (assets != null) return assets;

        // 내가 없으면 부모에게 물어본다 (계층형 검색의 핵심)
        if (Parent != null) return Parent.GetDictByLabel<T>(label);

        return null;
    }

    /// <summary>
    /// 여러 에셋을 가져옵니다. (딕셔너리, 비제너릭)
    /// </summary>
    public Dictionary<string, object> GetDictByLabel(Type type, string label)
    {
        if (IsDisposed) return null;

        Dictionary<string, object> assets = AddressableContainer.GetDictByLabel(type, label);
        if (assets != null) return assets;

        // 내가 없으면 부모에게 물어본다 (계층형 검색의 핵심)
        if (Parent != null) return Parent.GetDictByLabel(type, label);

        return null;
    }

    #endregion

    #region Object Pool Wrapper

    public void RegisterAddressableAsset<T>(string assetKey, string poolKey = "Default", int defaultSize = 10, int maxSize = 100) where T : Component
    {
        if (IsDisposed) return;

        T prefabAsset = GetAsset<T>(assetKey);

        if (prefabAsset == null)
        {
            Debug.LogError($"[DataScope] Type {typeof(T).Name}에 대한 에셋을 찾을 수 없습니다. Key: {assetKey}");
            return;
        }
        PoolContainer.RegisterAsset<T>(prefabAsset, poolKey, defaultSize, maxSize);
    }

    public void RegisterAddressableAsset(Type type, string assetKey, string poolKey = "Default", int defaultSize = 10, int maxSize = 100)
    {
        if (IsDisposed) return;

        GameObject prefabAsset = GetAsset(type, assetKey) as GameObject;

        if (prefabAsset == null)
        {
            Debug.LogError($"[DataScope] Type {type.Name}에 대한 에셋을 찾을 수 없습니다. Key: {assetKey}");
            return;
        }
        PoolContainer.RegisterAsset(type, prefabAsset, poolKey, defaultSize, maxSize);
    }

    /// <summary>
    /// 풀에서 객체를 대여합니다. (수동 반납 필요) (제너릭)
    /// </summary>
    public T GetFromPool<T>(string poolKey = "Default") where T : class
    {
        if (IsDisposed) return null;

        T item = PoolContainer.Get<T>(poolKey);
        if (item != null) return item;

        // 부모 스코프 체인 탐색
        if (Parent != null) return Parent.GetFromPool<T>(poolKey);

        Debug.LogError($"[DataScope] Type {typeof(T).Name} (Key: {poolKey}) 풀을 찾을 수 없습니다.");
        return null;
    }

    /// <summary>
    /// 풀에서 객체를 대여합니다. (수동 반납 필요) (비제너릭)
    /// </summary>
    public object GetFromPool(Type type, string poolKey = "Default")
    {
        if (IsDisposed) return null;

        object item = PoolContainer.Get(type, poolKey);
        if (item != null) return item;

        // 부모 스코프 체인 탐색
        if (Parent != null) return Parent.GetFromPool(type, poolKey);

        Debug.LogError($"[DataScope] Type {type.Name} (Key: {poolKey}) 풀을 찾을 수 없습니다.");
        return null;
    }

    /// <summary>
    /// using 문을 사용하여 안전하게 객체를 대여합니다.
    /// </summary>
    public PoolableHandle<T> RentFromPool<T>(string poolKey = "Default") where T : class
    {
        if (IsDisposed) return default;

        // 1. 내가 풀을 가지고 있다면 내 Return 함수를 캡처
        IPool<T> pool = PoolContainer.GetPool<T>(poolKey);
        if (pool != null)
        {
            return new PoolableHandle<T>(pool.Get(), pool);
        }

        // 2. 내가 없으면 부모 스코프에게 대여 위임 (부모의 RentFromPool 호출!)
        if (Parent != null)
        {
            return Parent.RentFromPool<T>(poolKey);
        }

        Debug.LogError($"[DataScope] Type {typeof(T).Name} (Key: {poolKey}) 풀을 찾을 수 없습니다.");
        return default;
    }

    /// <summary>
    /// using 문을 사용하여 안전하게 객체를 대여합니다.
    /// </summary>
    public PoolableHandle RentFromPool(Type type, string poolKey = "Default")
    {
        if (IsDisposed) return default;

        // 1. 내가 풀을 가지고 있다면 내 Return 함수를 캡처
        IPool pool = PoolContainer.GetPool(type, poolKey);
        if (pool != null)
        {
            return new PoolableHandle(pool.Get(), pool);
        }

        // 2. 내가 없으면 부모 스코프에게 대여 위임 (부모의 RentFromPool 호출!)
        if (Parent != null)
        {
            return Parent.RentFromPool(type, poolKey);
        }

        Debug.LogError($"[DataScope] Type {type.Name} (Key: {poolKey}) 풀을 찾을 수 없습니다.");
        return default;
    }

    /// <summary>
    /// 객체를 풀에 반납합니다. (제너릭)
    /// </summary>
    public bool ReturnToPool<T>(T obj, string poolKey = "Default") where T : class
    {
        if (IsDisposed) return false;

        if (PoolContainer.Return(obj, poolKey)) return true;

        // 부모 스코프 체인 탐색
        if (Parent != null) return Parent.ReturnToPool(obj, poolKey);

        return false;
    }

    /// <summary>
    /// 객체를 풀에 반납합니다. (비제너릭)
    /// </summary>
    public bool ReturnToPool(object obj, string poolKey = "Default")
    {
        if (IsDisposed) return false;

        if (PoolContainer.Return(obj, poolKey)) return true;

        // 부모 스코프 체인 탐색
        if (Parent != null) return Parent.ReturnToPool(obj, poolKey);

        return false;
    }

    #endregion

    #region Native Memory Wrapper

    /// <summary>
    /// 네이티브 메모리 풀 미리 등록
    /// </summary>
    public void RegisterMemoryPool<T>(int totalPowerOfTwo = 12) where T : struct
    {
        if (IsDisposed) return;

        MemoryPoolContainer.RegisterType<T>(totalPowerOfTwo);
    }

    /// <summary>
    /// 비제네릭 네이티브 메모리 풀 사전 등록
    /// </summary>
    public void RegisterMemoryPool(Type type, int totalPowerOfTwo = 12)
    {
        if (IsDisposed || type == null) return;

        MemoryPoolContainer.RegisterType(type, totalPowerOfTwo);
    }

    /// <summary>
    /// 수동 반납 방식 할당
    /// </summary>
    public NativeSlice<T> GetFromMemoryPool<T>(int count, out int handle) where T : struct
    {
        handle = -1;
        if (IsDisposed)
        {
            return default;
        }

        // 1. 내가 소유한 버디 풀이 있다면 할당 후 내 풀 인터페이스 주입
        NativeSlice<T> slice = MemoryPoolContainer.Rent<T>(count, out handle);

        if(handle != -1) return slice;

        // 2. 내가 없으면 부모 스코프 체인 탐색 (위임)
        if (Parent != null) return Parent.GetFromMemoryPool<T>(count, out handle);

        return default;
    }

    /// <summary>
    /// [비제네릭 수동 반납 방식] 핸들 구조체를 반환받아 사용 후 ReturnToMemoryPool로 반납
    /// </summary>
    public unsafe NativeMemoryHandle GetFromMemoryPool(Type type, int count)
    {
        if(IsDisposed || type == null) return default;

        // 1. 내 컨테이너 탐색
        var handle = MemoryPoolContainer.Rent(type, count);
        if (handle.Pointer != null) return handle;

        // 2. 부모 스코프 체인 탐색
        if (Parent != null) return Parent.GetFromMemoryPool(type, count);

        return default;
    }

    /// <summary>
    /// using 블록으로 안전하게 네이티브 메모리를 대여합니다.
    /// </summary>
    public NativeMemoryHandle<T> RentFromMemoryPool<T>(int count) where T : struct
    {
        if (IsDisposed) return default;

        // 1. 내가 소유한 버디 풀이 있다면 할당 후 내 풀 인터페이스 주입
        INativeMemoryPool<T> pool = MemoryPoolContainer.GetPool<T>();
        if (pool != null)
        {
            var slice = pool.Allocate(count, out int handle);
            return new NativeMemoryHandle<T>(slice, handle, pool);
        }

        // 2. 내가 없으면 부모 스코프 체인 탐색 (위임)
        if (Parent != null)
        {
            return Parent.RentFromMemoryPool<T>(count);
        }

        // 3. 부모 체인에도 없으면 자동 등록 후 생성
        MemoryPoolContainer.RegisterType<T>(12);
        pool = MemoryPoolContainer.GetPool<T>();
        var defaultSlice = pool.Allocate(count, out int defaultHandle);
        Debug.LogWarning($"[NativeMemoryContainer] {typeof(T).Name} 타입이 자동 등록되었습니다. (Size: 2^12)");
        return new NativeMemoryHandle<T>(defaultSlice, defaultHandle, pool);
    }

    /// <summary>
    /// [비제네릭 using 지원 방식] using 블록 종료 시 자동 반납
    /// </summary>
    public unsafe NativeMemoryHandle RentFromMemoryPool(Type type, int count)
    {
        // 수동 대여와 동일한 NativeMemoryHandle을 반환하며 using(var handle = ...) 형태로 사용
        return GetFromMemoryPool(type, count);
    }

    /// <summary>
    /// 수동 반납
    /// </summary>
    public bool ReturnToMemoryPool<T>(int handle) where T : struct
    {
        if (IsDisposed) return false;

        if (MemoryPoolContainer.Return<T>(handle)) return true;

        // 부모 스코프 체인 탐색
        if (Parent != null) return Parent.ReturnToMemoryPool<T>(handle);

        return false;
    }

    /// <summary>
    /// [비제네릭 수동 반납] NativeMemoryHandle 구조체 또는 Handle ID로 반납
    /// </summary>
    public bool ReturnToMemoryPool(Type type, int handle)
    {
        if (IsDisposed) return false;

        if (MemoryPoolContainer.Return(type, handle)) return true;

        if (Parent != null) return Parent.ReturnToMemoryPool(type, handle);

        return false;
    }

    #endregion

    [Obsolete("DataScope를 직접 Dispose하지 마세요. GameDatabaseManager.Instance.DestroyScope(scopeId)를 사용해야 합니다.", false)]
    /// <summary>
    /// 이 스코프와 자산들을 메모리에서 완전히 해제합니다.
    /// </summary>
    public void Dispose()
    {
        // CAS(Compare-And-Swap)를 통해 단 한 번만 Dispose 실행 보장 (Lock-Free)
        if (System.Threading.Interlocked.CompareExchange(ref isDisposed, 1, 0) != 0)
            return;

        // 반드시 메인 스레드에서 수행되어야 함
        if (!ThreadSafetyUtility.EnsureMainThread("DataScope.Dispose"))
        {
            // 백그라운드 스레드에서 호출된 경우, 메인 스레드로 디스패치하여 해제
            UniTask.Post(() => ReleaseAllHandles());
            return;
        }

        ReleaseAllHandles();
    }

    private void ReleaseAllHandles()
    {
        foreach (var child in children.Keys)
        {
#pragma warning disable CS0618 // Obsolete 경고 억제
            child?.Dispose(); // 자식 스코프 해제
#pragma warning restore CS0618
        }
        children.Clear();

        // 2. 오브젝트 풀 및 에셋 및 메모리풀 정리
        PoolContainer?.Dispose();
        AddressableContainer?.Dispose();
        MemoryPoolContainer?.Dispose();

        // 3. 런타임 상태 정리
        foreach (var state in localStates.Values)
        {
            try
            {
                state?.Dispose();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataScope] {ScopeId} 상태 객체 해제 중 예외 발생: {ex.Message}");
            }
        }
        localStates.Clear();

        // 4. 부모 스코프의 children 목록에서 나를 제거하고 부모 참조 해제
        if (Parent != null)
        {
            Parent.UnregisterChild(this);
            Parent = null;
        }

        Debug.Log($"[DataScope] 스코프 및 하위 컨테이너들이 해제되었습니다: {ScopeId}");
    }
}