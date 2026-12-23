using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class CombatActionQueue
{
    private readonly Queue<CombatEffectContext> queue = new Queue<CombatEffectContext>();
    private readonly CombatProcessor processor = new CombatProcessor();
    public CombatPauseGate PauseGate { get; set; }
    public bool IsProcessing { get; private set; }

    // 효과 등록
    public void EnqueueEffect(CombatEffectContext ctx)
    {
        if (PauseGate != null && PauseGate.IsStopping)
            return;

        queue.Enqueue(ctx);

        if (!IsProcessing)
        {
            ProcessQueueAsync().Forget();
        }
    }

    public void ClearQueue()
    {
        queue.Clear();
    }

    private async UniTask ProcessQueueAsync()
    {
        if (IsProcessing)
            return;

        IsProcessing = true;

        try
        {
            while (queue.Count > 0)
            {
                await WaitIfPausedAsync();

                if (PauseGate != null && PauseGate.IsStopping)
                {
                    queue.Clear();
                    break;
                }

                CombatEffectContext ctx = queue.Dequeue();

                // Guard Clause: 피고자나 시전자가 이미 사망했다면 실행 스킵
                if ((ctx.Target != null && ctx.Target.IsDead) || (ctx.Source != null && ctx.Source.IsDead))
                {
                    continue;
                }

                // 프로세서를 통해 연산, 변조, Apply 실행
                await processor.ProcessEffectAsync(ctx);

                // 각 효과 실행 후 연출 대기 (필요 시)
                await DelayAsync(100);
            }
        }
        catch (OperationCanceledException)
        {

            queue.Clear();
        }
        finally
        {
            IsProcessing = false;
        }

    }

    //큐와 모든 파생 액션(독, 가시 등)이 완전히 비어있을 때까지 대기해주는 메서드
    public async UniTask WaitUntilEmptyAsync(CancellationToken ct = default)
    {
        await UniTask.WaitWhile(() => IsProcessing, cancellationToken: ct);
    }

    public async UniTask WaitIfPausedAsync(CancellationToken ct = default)
    {
        if (PauseGate != null)
        {
            await PauseGate.WaitIfPausedAsync(ct);
        }
    }

    public async UniTask DelayAsync(int milliseconds, CancellationToken ct = default)
    {
        if (PauseGate != null)
        {
            await PauseGate.DelayAsync(milliseconds, ct);

            return;
        }

        await UniTask.Delay(milliseconds, cancellationToken: ct);
    }
}
