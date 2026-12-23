using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using UnityEngine;

public class CardInstance
{
    public string InstanceId { get; set; } // 유저 소유 고유 ID
    public string TemplateId { get; set; } // 예: "GEN_008"
    public string Name { get; set; }
    public string Description { get; set; }
    public int Cost{ get; set; }
    public string CardType { get; set; }
    public List<string> ModificationTypes { get; set; } = new();
    public List<string> SubDescriptions { get; set; } = new(); // 부가 설명

    public int Grade { get; set; } = 1; // 카드 등급 (1~3)
    public int EnhanceLevel { get; set; } = 0; // 수치 강화 단계

    public string ScopeId { get; set; } // 카드 데이터 경로 (스코프)
    public string FrameKey { get; set; } // 카드 프레임 이미지 경로
    public string IllustKey { get; set; } // 카드 일러스트 이미지 경로
    public string IconKey { get; set; } // 카드 아이콘 이미지 경로

    public Dictionary<string, object> ResolvedVariables { get; set; } = new();  // 획득 시 확정된 수치 ($n, $m, $dmg_amount 등)
    public Dictionary<string, int> BonusVariables { get; set; } = new();     // 개별 변수별 주입/추가된 강화 수치 ($n -> +3 등)
    public JObject TemplateJson { get; set; } // 원본 트리거 구조 데이터


    // 전투 중 동적으로 변하는 배율 (SEQ_000 등에 의해 부여됨)
    public float EffectMultiplier { get; set; } = 1.0f;

    // 체류형 카드를 위한 상태값 (SEQ_002)
    public bool IsInStaging { get; set; } = false;

    /// <summary>
    /// 카드 인스턴스를 깊은 복사합니다.
    /// </summary>
    public CardInstance CloneForCopy()
    {
        return new CardInstance
        {
            InstanceId = this.InstanceId,
            TemplateId = this.TemplateId,
            Name = this.Name,
            Description = this.Description,
            Cost = this.Cost,
            CardType = this.CardType,
            SubDescriptions = this.SubDescriptions != null ? new List<string>(this.SubDescriptions) : new List<string>(),
            ModificationTypes = new List<string>(this.ModificationTypes),
            Grade = this.Grade,
            EnhanceLevel = this.EnhanceLevel,
            ScopeId = this.ScopeId,
            FrameKey = this.FrameKey,
            IllustKey = this.IllustKey,
            IconKey = this.IconKey,
            ResolvedVariables = new Dictionary<string, object>(this.ResolvedVariables),
            BonusVariables = new Dictionary<string, int>(this.BonusVariables),
            TemplateJson = this.TemplateJson?.DeepClone() as JObject,
            EffectMultiplier = this.EffectMultiplier,
            IsInStaging = this.IsInStaging
        };
    }

    /// <summary>
    /// 초기화할 변수를 초기화 합니다.
    /// </summary>
    public void Init()
    {
        EffectMultiplier = 1.0f;
        IsInStaging = false;
    }

    /// <summary>
    /// 카드가 변조 가능한지 여부를 확인합니다.
    /// </summary>
    public bool CanModify(string modificationType)
    {
        return ModificationTypes.Contains(modificationType);
    }

    /// <summary>
    /// 지정한 개별 변수에 강화 수치를 주입(누적 추가)합니다.
    /// </summary>
    public void InjectBonus(string varName, int bonusAmount)
    {
        if (!BonusVariables.ContainsKey(varName))
            BonusVariables[varName] = 0;

        BonusVariables[varName] += bonusAmount;
        EnhanceLevel++;
    }

    /// <summary>
    /// 지정한 개별 변수의 강화 수치를 특정 값으로 직접 설정(덮어쓰기)합니다.
    /// </summary>
    public void SetBonus(string varName, int bonusValue)
    {
        BonusVariables[varName] = bonusValue;
    }

    public T GetVariable<T>(string varName, T defaultValue = default)
    {
        if (!ResolvedVariables.TryGetValue(varName, out var value))
            return defaultValue;

        try
        {
            return ConvertValue<T>(value);
        }
        catch
        {
            return defaultValue;
        }
    }

    public void SetVariable<T>(string varName, T defaultValue)
    {
        ResolvedVariables[varName] = defaultValue;
    }

    /// <summary>
    /// 변수의 최종 수치 (기본 수치 + 주입된 강화 수치) 반환
    /// </summary>
    public T GetTotalVariableValue<T>(string varName, T defaultValue = default)
    {
        if (!ResolvedVariables.TryGetValue(varName, out var baseValue))
            return defaultValue;

        try
        {
            T result = ConvertValue<T>(baseValue);

            // 숫자형 변수만 강화 수치 적용
            if (BonusVariables.TryGetValue(varName, out int bonus))
            {
                if (typeof(T) == typeof(int))
                {
                    result = (T)(object)(
                        (int)(object)result + bonus
                    );
                }
                else if (typeof(T) == typeof(float))
                {
                    result = (T)(object)(
                        (float)(object)result + bonus
                    );
                }
            }

            return result;
        }
        catch
        {
            return defaultValue;
        }
    }

    /// <summary>
    /// 변수의 최종 수치 (기본 수치 + 주입된 강화 수치) 반환
    /// 변수가 존재하지 않거나 변환에 실패하면 false를 반환한다.
    /// </summary>
    public bool TryGetTotalVariableValue<T>(string varName, out T value)
    {
        value = default;

        if (!ResolvedVariables.TryGetValue(varName, out var baseValue))
            return false;

        try
        {
            value = ConvertValue<T>(baseValue);

            if (BonusVariables.TryGetValue(varName, out int bonus))
            {
                if (typeof(T) == typeof(int))
                {
                    value = (T)(object)(
                        (int)(object)value + bonus
                    );
                }
                else if (typeof(T) == typeof(float))
                {
                    value = (T)(object)(
                        (float)(object)value + bonus
                    );
                }
            }

            return true;
        }
        catch
        {
            value = default;
            return false;
        }
    }


    private T ConvertValue<T>(object value)
    {
        if (value is T result)
            return result;

        return (T)System.Convert.ChangeType(
            value,
            typeof(T),
            System.Globalization.CultureInfo.InvariantCulture
        );
    }
}
