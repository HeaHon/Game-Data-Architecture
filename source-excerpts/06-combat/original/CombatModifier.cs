using System;

public interface ICombatModifier
{
    int Priority { get; }
    void ModifyEffect(CombatEffectContext ctx);
}

public class CombatModifier : ICombatModifier
{
    public string ID { get; }
    public int Priority { get; }
    public ulong TargetTags { get; }

    private readonly Action<CombatEffectContext> modifyAction;

    public CombatModifier(string id, ulong targetTags, Action<CombatEffectContext> modifyAction, int priority = 100)
    {
        ID = id;
        TargetTags = targetTags;
        this.modifyAction = modifyAction;
        Priority = priority;
    }

    public void ModifyEffect(CombatEffectContext ctx)
    {
        // Effect가 지정한 태그를 포함하고 있는지 검사 후 액션 실행
        if (ctx.Effect != null && (ctx.Effect.Tags & TargetTags) != 0)
        {
            modifyAction?.Invoke(ctx);
        }
    }
}