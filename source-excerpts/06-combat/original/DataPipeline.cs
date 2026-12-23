using System.Collections.Generic;
using System.Linq;

public static class DataPipeline
{
    // 파이프라인 전용 Modifier 목록 (3번 축)
    private static readonly List<DataModifier> globalModifiers = new List<DataModifier>();
    private static bool isDirty = false;

    #region Pipeline Direct Modifier Management
    public static void AddModifier(DataModifier modifier)
    {
        globalModifiers.Add(modifier);
        isDirty = true;
    }

    public static void RemoveModifier(string modifierId)
    {
        globalModifiers.RemoveAll(m => m.ID == modifierId);
        isDirty = true;
    }
    #endregion

    /// <summary>
    /// 데이터를 조회하고 3대 축(DataModifier, Status/Relic)을 거쳐 변조된 값을 반환합니다.
    /// </summary>
    public static T Query<T>(
        ulong tags,
        T baseValue,
        CombatEntity source = null,
        CombatEntity target = null,
        Dictionary<string, object> localVars = null)
    {
        var query = new DataQueryContext<T>(tags, baseValue, source, target, localVars);

        // 1. 시전자(Source) 변조 체인 (유물 + 상태이상)
        source?.EvaluateDataQuery(query, isOutgoing: true);

        // 2. 피고자(Target) 변조 체인 (유물 + 상태이상)
        target?.EvaluateDataQuery(query, isOutgoing: false);

        // 3. 파이프라인 전용 Modifier 체인 실행
        EvaluateGlobalModifiers(query);

        return query.EvaluatedValue;
    }

    private static void EvaluateGlobalModifiers<T>(DataQueryContext<T> query)
    {
        if (isDirty)
        {
            globalModifiers.Sort((a, b) => a.Priority.CompareTo(b.Priority));
            isDirty = false;
        }

        for (int i = 0; i < globalModifiers.Count; i++)
        {
            globalModifiers[i].EvaluateDataQuery(query);
        }
    }
}