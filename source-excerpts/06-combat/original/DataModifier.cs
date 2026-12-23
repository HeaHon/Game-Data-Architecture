public interface IDataEvaluator
{
    int Priority { get; }
    void EvaluateDataQuery<T>(DataQueryContext<T> query);
}

/// <summary>
/// 유물/상태이상과 별개로 파이프라인에 직접 등록하여 사용하는 파이프라인 전용 Modifier
/// </summary>
public class DataModifier : IDataEvaluator
{
    public string ID { get; }
    public int Priority { get; }
    public ulong TargetTags { get; }

    private readonly System.Action<object> modifyAction;

    public DataModifier(string id, ulong targetTags, System.Action<object> modifyAction, int priority = 100)
    {
        ID = id;
        TargetTags = targetTags;
        this.modifyAction = modifyAction;
        Priority = priority;
    }

    public void EvaluateDataQuery<T>(DataQueryContext<T> query)
    {
        // 태그 일치 여부 확인 후 변조 실행
        if ((query.Tags & TargetTags) != 0)
        {
            modifyAction?.Invoke(query);
        }
    }
}