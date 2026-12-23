using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// DataScope 하나가 소유한 Addressable 로드 결과와 그 핸들을 보관한다. 메인 스레드 전용.
/// 결과는 (주소, 결과 타입) 단위로 저장하므로 같은 주소를 GameObject와 Component, TextAsset과 JSON으로 읽어도 서로 덮어쓰지 않는다.
/// 핸들은 로드마다 획득한 참조를 따로 보관하고 Dispose에서 정확히 한 번씩 해제한다.
/// </summary>
public sealed class AddressableContainer : IScopeContainer
{
    private readonly Dictionary<AddressableRequestKey, object> assets = new();

    // (라벨, 타입)마다 가장 최근에 등록한 결과. 빈 사전도 "등록된 빈 결과"로 보관해 미등록과 구분한다.
    private readonly Dictionary<AddressableRequestKey, Dictionary<string, object>> labels = new();

    private readonly List<AsyncOperationHandle> ownedHandles = new();

    public bool IsDisposed { get; private set; }

    /// <summary>없거나 다른 타입으로만 로드된 키면 로그 없이 false. 스코프 계층 탐색에서 부모로 넘어가기 위한 조회다.</summary>
    public bool TryGet<T>(string key, out T asset) where T : class
    {
        asset = null;
        if (!ThreadSafetyUtility.EnsureMainThread("AddressableContainer.TryGet") || IsDisposed || key == null)
            return false;

        return TryGetCached(new AddressableRequestKey(key, typeof(T)), out asset);
    }

    /// <summary>
    /// 이 타입으로 라벨을 로드한 적이 없으면 로그 없이 false.
    /// 로드했지만 결과가 비어 있으면 true와 빈 사전을 돌려준다(부모로 넘어가지 않는다). 반환값은 복사본이다.
    /// </summary>
    public bool TryGetByLabel<T>(string label, out Dictionary<string, T> result) where T : class
    {
        result = null;
        if (!ThreadSafetyUtility.EnsureMainThread("AddressableContainer.TryGetByLabel") || IsDisposed || label == null)
            return false;

        return TryGetCachedLabel(new AddressableRequestKey(label, typeof(T)), out result);
    }

    internal bool TryGetCached<T>(AddressableRequestKey key, out T asset) where T : class
    {
        asset = null;
        if (IsDisposed || !assets.TryGetValue(key, out var found))
            return false;

        asset = (T)found;
        return true;
    }

    internal bool TryGetCachedLabel<T>(AddressableRequestKey key, out Dictionary<string, T> result) where T : class
    {
        result = null;
        if (IsDisposed || !labels.TryGetValue(key, out var entries))
            return false;

        result = new Dictionary<string, T>(entries.Count);
        foreach (var pair in entries)
            result[pair.Key] = (T)pair.Value;
        return true;
    }

    /// <summary>
    /// 단일 로드 결과를 등록하고 컨테이너에 남은 결과를 돌려준다.
    /// 새로 등록하면 lease의 핸들을 인수한다(lease는 빈다). 같은 키가 이미 있으면(예: 라벨 로드가 먼저 색인) 기존 결과를 돌려주고
    /// 핸들은 lease에 남겨 로더가 해제한다. 종료된 컨테이너면 null이며 핸들은 역시 lease에 남는다.
    /// </summary>
    internal object Commit(AddressableRequestKey key, object asset, AddressableHandleLease lease)
    {
        if (IsDisposed || asset == null)
            return null;

        if (assets.TryGetValue(key, out var existing))
            return existing;

        assets.Add(key, asset);
        lease.TransferTo(ownedHandles);
        return asset;
    }

    /// <summary>
    /// 라벨 로드 결과를 등록하고 lease의 핸들을 인수한다. 각 항목은 단일 키 조회로도 찾을 수 있게 색인하되,
    /// 이미 같은 (주소, 타입)으로 등록된 결과는 그대로 둔다(그 결과를 붙든 핸들도 이 컨테이너가 이미 소유한다).
    /// </summary>
    internal bool TryCommitLabel(AddressableRequestKey key, Dictionary<string, object> entries, AddressableHandleLease lease)
    {
        if (IsDisposed || entries == null)
            return false;

        // 이미 등록된 라벨 결과는 교체하지 않는다(재로드로 키가 누적되거나 사용 중인 결과가 바뀌지 않게). 새 핸들은 로더가 해제한다.
        if (labels.ContainsKey(key))
            return true;

        labels.Add(key, entries);
        foreach (var pair in entries)
            assets.TryAdd(new AddressableRequestKey(pair.Key, key.ResultType), pair.Value);

        lease.TransferTo(ownedHandles);
        return true;
    }

    /// <summary>여러 번 호출해도 인수한 핸들 참조를 정확히 한 번씩 해제한다. 진행 중인 로드는 완료 시점에 종료를 확인하고 자기 핸들을 직접 해제한다.</summary>
    public void Dispose()
    {
        if (!ThreadSafetyUtility.EnsureMainThread("AddressableContainer.Dispose") || IsDisposed)
            return;

        IsDisposed = true;
        assets.Clear();
        labels.Clear();

        var handles = ownedHandles.ToArray();
        ownedHandles.Clear();
        foreach (var handle in handles)
            AddressableHandleLease.ReleaseSafely(handle, "AddressableContainer");
    }
}

/// <summary>컨테이너 안의 결과 식별자. 같은 주소라도 결과 타입이 다르면 다른 항목이다.</summary>
internal readonly struct AddressableRequestKey : IEquatable<AddressableRequestKey>
{
    public readonly string Id;
    public readonly Type ResultType;

    public AddressableRequestKey(string id, Type resultType)
    {
        Id = id;
        ResultType = resultType;
    }

    public bool Equals(AddressableRequestKey other) => Id == other.Id && ResultType == other.ResultType;
    public override bool Equals(object obj) => obj is AddressableRequestKey other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Id, ResultType);
    public override string ToString() => $"{Id}<{ResultType?.Name}>";
}

/// <summary>
/// 컨테이너가 인수하기 전까지 로더가 들고 있는 핸들 묶음. 인수(TransferTo)되지 않은 핸들은 Release로 로더가 해제한다.
/// </summary>
internal sealed class AddressableHandleLease
{
    private readonly List<AsyncOperationHandle> handles = new(2);

    public void Add(AsyncOperationHandle handle) => handles.Add(handle);

    public void TransferTo(List<AsyncOperationHandle> owner)
    {
        owner.AddRange(handles);
        handles.Clear();
    }

    public void Release()
    {
        foreach (var handle in handles)
            ReleaseSafely(handle, "AddressableHandleLease");
        handles.Clear();
    }

    public static void ReleaseSafely(AsyncOperationHandle handle, string owner)
    {
        try
        {
            if (handle.IsValid())
                Addressables.Release(handle);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[{owner}] 핸들 해제 중 예외: {ex.Message}");
        }
    }
}
