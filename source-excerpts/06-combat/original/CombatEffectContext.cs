using System.Collections.Generic;

public class CombatEffectContext
{
    public CombatEffect Effect { get; }
    public CombatEntity Source { get; }
    public CombatEntity Target { get; }

    public object Value { get; set; }

    // 다양한 타입의 실행 파라미터/결과 전달용 제네릭 페이로드 저장소
    private readonly Dictionary<string, object> localVars = new();

    public bool IsCancelled { get; set; }

    public CombatEffectContext(CombatEffect effect, CombatEntity source = null, CombatEntity target = null, Dictionary<string, object> localVars = null)
    {
        Effect = effect;
        Source = source;
        Target = target;

        if (localVars != null)
        {
            foreach (var kvp in localVars)
            {
                this.localVars[kvp.Key] = kvp.Value;
            }
        }

        // Effect가 IValueEffect를 구현하고 있다면 초기값 세팅
        if (effect is IValueEffect valueEffect)
        {
            Value = valueEffect.RawBaseValue;
        }
    }

    #region Generic Parameter Payload
    public void SetParam<T>(string key, T value)
    {
        localVars[key] = value;
    }

    public T GetParam<T>(string key, T defaultValue = default)
    {
        if (localVars.TryGetValue(key, out var val) && val is T typedVal)
        {
            return typedVal;
        }
        return defaultValue;
    }
    #endregion

    #region Generic Value Access Helper
    /// <summary>
    /// Effect의 BaseValue를 타입에 맞게 안전하게 가져옵니다.
    /// </summary>
    public bool TryGetBaseValue<T>(out T baseValue)
    {
        return Effect.TryGetBaseValue(out baseValue);
    }

    /// <summary>
    /// 상태이상/Modifier가 변조 중인 평가값을 타입에 맞게 가져옵니다.
    /// </summary>
    public T GetValue<T>()
    {
        if (Value is T typedVal) return typedVal;
        return default;
    }

    public void SetValue<T>(T newValue)
    {
        Value = newValue;
    }
    #endregion
}