using Cysharp.Threading.Tasks;
using UnityEngine;

public class CombatProcessor
{
    public async UniTask ProcessEffectAsync(CombatEffectContext ctx)
    {
        // 1. 시전자 변조 체인
        ctx.Source?.StatusManager.ModifyOutgoingEffect(ctx);
        ctx.Source?.RelicManager.ModifyOutgoingEffect(ctx);

        // 2. 피고자 변조 체인
        ctx.Target?.StatusManager.ModifyIncomingEffect(ctx);
        ctx.Target?.RelicManager.ModifyIncomingEffect(ctx);

        // 3. 전투 파이프라인 전용 Global Modifier 체인
        CombatPipeline.EvaluateGlobalModifiers(ctx);

        // 4. 무효화 체크
        if (ctx.IsCancelled) return;

        // 5. 추상화된 핵심 연산 수행
        ctx.Effect.Apply(ctx);
        
        // 6. 사후 이벤트 통지
        ctx.Source?.StatusManager.OnEffectApplied(ctx);
        ctx.Source?.RelicManager.OnEffectApplied(ctx);
        ctx.Target?.StatusManager.OnEffectApplied(ctx);
        ctx.Target?.RelicManager.OnEffectApplied(ctx);

        ctx.Target?.NotifyStatChanged();
        await UniTask.Yield();
    }
}
