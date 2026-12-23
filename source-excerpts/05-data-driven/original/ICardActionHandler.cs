// 개별 Action Handler 인터페이스
using Cysharp.Threading.Tasks;
using System.Threading;

public interface ICardActionHandler
{
    string ActionType { get; }
    UniTask<bool> ExecuteAsync(CardActionExecutionContext ctx, CancellationToken ct);
}
