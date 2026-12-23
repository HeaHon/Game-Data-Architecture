using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class DataScope
{
    public string ScopeId { get; private set; }
    public DataScope Parent { get; private set; }
    public AddressableContainer Container { get; private set; } = new AddressableContainer();

    // 해당 스코프 전용 런타임 데이터 상태나 플래그를 담을 수도 있습니다.
    private readonly Dictionary<string, object> localStates = new();

    public DataScope(string scopeId, DataScope parent = null)
    {
        ScopeId = scopeId;
        Parent = parent;
    }

    // 런타임 상태 저장 및 획득용
    public void SetState(string key, object state) => localStates[key] = state;
    public T GetState<T>(string key) where T : class
    {
        if (localStates.TryGetValue(key, out var state))
        {
            return state as T;
        }
        else Debug.LogWarning($"[DataScope] 스코프 {ScopeId}에서 상태를 찾을 수 없습니다: {key}");

        return null;
    }

    /// <summary>
    /// 현재 스코프 및 부모 스코프를 체인 검색하여 에셋을 가져옵니다. (재귀 탐색)
    /// </summary>
    public T GetAsset<T>(string key) where T : class
    {
        T asset = Container.Get<T>(key);
        if (asset != null) return asset;

        // 내가 없으면 부모에게 물어본다 (계층형 검색의 핵심)
        if (Parent != null) return Parent.GetAsset<T>(key);

        return null;
    }

    /// <summary>
    /// 이 스코프와 자산들을 메모리에서 완전히 해제합니다.
    /// </summary>
    public void Dispose()
    {
        Container.Clear();
        localStates.Clear();
        Debug.Log($"[DataScope] 스코프가 완전히 파괴되고 메모리가 해제되었습니다: {ScopeId}");
    }
}