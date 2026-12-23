using System;
public interface IValueEffect
{
    object RawBaseValue { get; }
    Type ValueType { get; }

    /// <summary>
    /// 지정한 타입 T로 BaseValue 변환을 시도합니다.
    /// </summary>
    bool TryGetRawBaseValue<T>(out T value);
}


public abstract class CombatEffect
{
    public ulong Tags { get; protected set; }

    protected CombatEffect(ulong tags = 0)
    {
        Tags = tags;
    }

    public bool HasTag(ulong tag) => (Tags & tag) != 0;

    /// <summary>
    /// 전투 효과의 추상 실행 엔트리 포인트
    /// </summary>
    public abstract void Apply(CombatEffectContext ctx);

    /// <summary>
    /// Effect 인스턴스 자체에서 바로 BaseValue 타입 추출을 시도합니다.
    /// </summary>
    public bool TryGetBaseValue<T>(out T value)
    {
        if (this is IValueEffect valueEffect)
        {
            return valueEffect.TryGetRawBaseValue(out value);
        }

        value = default;
        return false;
    }
}

/// <summary>
/// 단일 주요 데이터(int, float, bool, string, Struct 등)를 다루는 제네릭 전투 효과
/// </summary>
public abstract class CombatEffect<T> : CombatEffect, IValueEffect
{
    public T BaseValue { get; protected set; }

    object IValueEffect.RawBaseValue => BaseValue;
    Type IValueEffect.ValueType => typeof(T);

    protected CombatEffect(T baseValue, ulong tags = 0) : base(tags)
    {
        BaseValue = baseValue;
    }

    /// <summary>
    /// IValueEffect 인터페이스 구현: 타입 안전성 및 박싱 최소화 검사
    /// </summary>
    public bool TryGetRawBaseValue<TTarget>(out TTarget value)
    {
        // 1. 완벽한 동일 타입 체크 (박싱 없음)
        if (BaseValue is TTarget typedValue)
        {
            value = typedValue;
            return true;
        }

        // 2. 수치형 호환성 캐스팅 지원 (예: int -> float 요청 시)
        try
        {
            if (BaseValue is IConvertible)
            {
                value = (TTarget)Convert.ChangeType(BaseValue, typeof(TTarget));
                return true;
            }
        }
        catch
        {
            // Conversion 실패 시 fallback
        }

        value = default;
        return false;
    }
}