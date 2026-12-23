using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;

public class DealDamageCardActionHandler : ICardActionHandler
{
    public string ActionType => "DEAL_DAMAGE";

    public async UniTask<bool> ExecuteAsync(CardActionExecutionContext ctx, CancellationToken ct)
    {
        var action = ctx.ActionToken;
        if (action["amount"] == null)
        {
            UnityEngine.Debug.LogError("[DealDamageActionHandler] 'amount' 키 누락");
            return false;
        }

        int baseDmg = ctx.Processor.ResolveValue<int>(action["amount"], ctx.Data, ctx.LocalVars);
        int finalDmg = (int)(baseDmg * ctx.Data.EffectMultiplier);

        string statusType = action["status"] != null
            ? ctx.Processor.ResolveValue<string>(action["status"], ctx.Data, ctx.LocalVars)
            : null;

        ulong effectTag = string.IsNullOrEmpty(statusType)
            ? CombatEffectTag.Damage
            : CombatEffectTag.Damage | StatusHelper.GetCombatEffectTag(statusType);

        var damageTarget = action["target"]?.ToString() == "OWNER" ? ctx.Owner : ctx.Target;
        var damageEffect = new DamageEffect(finalDmg, effectTag);

        CombatPipeline.Enqueue(damageEffect, source: ctx.Owner, target: damageTarget);
        return true;
    }
}
