using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class GameDatabaseManager : Singleton<GameDatabaseManager>
{
    // 최상위 전역 고정 스코프 (게임 켤 때 로드)
    public DataScope StaticRoot { get; private set; }

    // 현재 활성화된 영구 데이터(세이브) 스코프 (새 게임 시 교체 가능)
    public DataScope Persistent { get; private set; }

    // 런타임에 동적으로 생성된 세션/로컬 스코프들을 관리하는 저장소
    private readonly Dictionary<string, DataScope> activeScopes = new();

    public async Task InitializeAsync()
    {
        // 1. 최상위 Static 스코프 생성 (부모 없음)
        StaticRoot = new DataScope("StaticRoot");

        // Static 자산 로드
        await LoadStaticAssetsAsync();

        // 2. 기본 Persistent 스코프 생성 (부모는 StaticRoot)
        CreateNewPersistentScope();
    }

    /// <summary>
    /// [Persistent 해결] 새 게임을 시작하거나 다른 슬롯을 로드할 때 기존 영구 데이터를 갈아끼웁니다.
    /// </summary>
    public void CreateNewPersistentScope()
    {
        if (Persistent != null)
        {
            Persistent.Dispose();
            activeScopes.Remove(Persistent.ScopeId);
        }

        // StaticRoot를 부모로 삼는 새로운 Persistent 스코프 생성
        Persistent = new DataScope("Persistent", StaticRoot);
        activeScopes[Persistent.ScopeId] = Persistent;

        // 필요시 여기에 초기 런타임 상태(RuntimeScope 대체) 주입
        Persistent.SetState("GlobalState", new GlobalState());
        Persistent.SetState("FlagState", new FlagState());
        Persistent.SetState("RuntimeState", new RuntimeState());
        Debug.Log("[GameDatabaseManager] 새로운 Persistent 스코프가 생성되었습니다.");
    }

    /// <summary>
    /// [Session, Local 해결] 동적으로 새로운 하위 스코프를 생성합니다.
    /// </summary>
    /// <param name="scopeId">고유 이름 (예: "Chapter_1", "Serving_Stage_A")</param>
    /// <param name="parentScopeId">부모 스코프 ID (비어있으면 Persistent가 부모가 됨)</param>
    public DataScope CreateScope(string scopeId, string parentScopeId = null)
    {
        if (activeScopes.ContainsKey(scopeId))
        {
            Debug.LogWarning($"[GameDatabaseManager] 이미 존재하는 스코프입니다: {scopeId}");
            return activeScopes[scopeId];
        }

        // 부모 스코프 결정 (지정 안 하면 세이브 데이터인 Persistent를 부모로 설정)
        DataScope parent = Persistent;
        if (!string.IsNullOrEmpty(parentScopeId) && activeScopes.TryGetValue(parentScopeId, out var foundParent))
        {
            parent = foundParent;
        }

        DataScope newScope = new DataScope(scopeId, parent);
        activeScopes[scopeId] = newScope;

        Debug.Log($"[GameDatabaseManager] 스코프 생성 완료: {scopeId} (Parent: {parent.ScopeId})");
        return newScope;
    }

    /// <summary>
    /// 사용이 끝난 스코프를 완전히 제거하고 메모리를 해제합니다.
    /// </summary>
    public void DestroyScope(string scopeId)
    {
        if (activeScopes.TryGetValue(scopeId, out var scope))
        {
            scope.Dispose();
            activeScopes.Remove(scopeId);
        }
    }

    /// <summary>
    /// 특정 스코프 객체를 안전하게 가져옵니다.
    /// </summary>
    public DataScope GetScope(string scopeId)
    {
        DataScope result = null;

        if (activeScopes.TryGetValue(scopeId, out var scope))
        {
            result = scope;
        }
        else
        {
            Debug.LogWarning($"[GameDatabaseManager] 스코프를 찾을 수 없습니다: {scopeId}");
        }

        return result;
    }

    #region Static Loading
    private async Task LoadStaticAssetsAsync()
    {
        var rm = AddressableResourceManager.Instance;
        var container = StaticRoot.Container;

        StaticDef staticDef = new StaticDef();

        await rm.LoadAssetsByLabelAsync<ScriptableObject>("Config", container);

        var soundData = await rm.LoadJsonAsync<SoundDef>("Data/SoundDB", container);
        if (soundData != null)
        {
            foreach (var sound in soundData.sounds)
            {
                staticDef.sounds[sound.key] = sound.path;
            }
        }

        StaticRoot.SetState("StaticDef", staticDef);
    }
    #endregion
}