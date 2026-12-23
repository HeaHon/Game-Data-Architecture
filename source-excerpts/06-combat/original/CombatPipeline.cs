using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using System.Threading;

public static class CombatPipeline
{
    private static readonly CombatActionQueue actionQueue = new CombatActionQueue();
    public static CombatActionQueue Queue => actionQueue;

    // 전투 파이프라인 전용 Global Modifiers
    private static readonly List<CombatModifier> globalModifiers = new List<CombatModifier>();
    private static bool isDirty = false;

    #region Global Modifier Management
    public static void AddModifier(CombatModifier modifier)
    {
        if (modifier == null) return;
        globalModifiers.Add(modifier);
        isDirty = true;
    }

    public static void RemoveModifier(string modifierId)
    {
        if (string.IsNullOrEmpty(modifierId)) return;
        globalModifiers.RemoveAll(m => m.ID == modifierId);
        isDirty = true;
    }

    public static void EvaluateGlobalModifiers(CombatEffectContext ctx)
    {
        if (isDirty)
        {
            globalModifiers.Sort((a, b) => a.Priority.CompareTo(b.Priority));
            isDirty = false;
        }

        for (int i = 0; i < globalModifiers.Count; i++)
        {
            globalModifiers[i].ModifyEffect(ctx);
        }
    }
    #endregion

    #region Direct Enqueue Methods

    public static void BindPauseGate(CombatPauseGate pauseGate)
    {
        actionQueue.PauseGate = pauseGate;
    }


    /// <summary>
    /// CombatEffect를 받아 바로 파이프라인 큐에 등록합니다.
    /// </summary>
    public static void Enqueue(CombatEffect effect, CombatEntity source = null, CombatEntity target = null, Dictionary<string, object> localVars = null)
    {
        var ctx = new CombatEffectContext(effect, source, target, localVars);
        actionQueue.EnqueueEffect(ctx);
    }

    /// <summary>
    /// 이미 생성된 Context를 큐에 등록합니다.
    /// </summary>
    public static void Enqueue(CombatEffectContext ctx)
    {
        actionQueue.EnqueueEffect(ctx);
    }

    public static void Clear()
    {
        actionQueue.ClearQueue();
        globalModifiers.Clear();
    }

    public static async UniTask WaitUntilEmptyAsync(CancellationToken ct = default)
    {
        await actionQueue.WaitUntilEmptyAsync(ct);
    }

    public static async UniTask WaitIfPausedAsync(CancellationToken ct = default)
    {
        await actionQueue.WaitIfPausedAsync(ct);
    }

    public static async UniTask DelayAsync(int milliseconds, CancellationToken ct = default)
    {
        await actionQueue.DelayAsync(milliseconds, ct);
    }

    #endregion
}