using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;

public class CardEffectProcessor
{
    private readonly CombatContextHandle context;
    private readonly LocalCardHandle localCard;
    private readonly TurnHistoryHandle turnHistory;
    private CombatEntity owner;
    private CombatEntity target;

    private readonly System.Random rng;
    private readonly CardActionHandlerRegistry actionRegistry;

    public CardEffectProcessor(CombatContextHandle context, LocalCardHandle localCard, TurnHistoryHandle turnHistory, CombatEntity owner, CombatEntity target, System.Random rng, CardActionHandlerRegistry actionRegistry = null)
    {
        this.context = context;
        this.localCard = localCard;
        this.turnHistory = turnHistory;
        this.owner = owner;
        this.target = target;
        this.rng = rng;
        this.actionRegistry = actionRegistry ?? new CardActionHandlerRegistry();
    }   

    // 카드 발동 진입점
    public async UniTask<bool> PlayCard(CardObject CardObj, int feildIndex, CancellationToken ct = default)
    {
        if (CardObj == null || CardObj.Data == null || CardObj.Data.TemplateJson == null)
            return false;

        CardInstance data = CardObj.Data;
        bool isEffectSucceeded = false; // 효과 발동 성공 여부 플래그


        try
        {
            isEffectSucceeded = await ExecuteOnPlayTriggersAsync(CardObj, ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        finally
        {
            // 히스토리 기록 (현재 턴 번호와 턴 내 순번을 함께 저장)
            if (turnHistory.IsValid)
            {
                context.TryGetCounter("ROUND_COUNT", out int currentTurn);
                turnHistory.TryGetNextOrderInTurn(currentTurn, out int orderInTurn);

                var entry = new PlayerCardTurnHistoryEntry(currentTurn, orderInTurn, feildIndex, data, isEffectSucceeded);
                turnHistory.TryAddEntry(entry);
            }

        }

        return isEffectSucceeded;
    }

    // ON_PLAY 트리거 실행 (복사 카드에서도 직접 호출)
    public async UniTask<bool> ExecuteOnPlayTriggersAsync(CardObject CardObj, CancellationToken ct = default)
    {
        if (CardObj == null || CardObj.Data == null || CardObj.Data.TemplateJson == null)
            return false;

        CardInstance data = CardObj.Data;

        // ON_PLAY 트리거 실행
        if (data.TemplateJson["triggers"] is JArray triggers)
        {
            var onPlayTrigger = triggers.FirstOrDefault(t => t["event"]?.ToString() == "ON_PLAY");

            if (onPlayTrigger != null)
            {
                var conditions = onPlayTrigger["conditions"];
                var actions = onPlayTrigger["actions"];

                if (CheckConditions(conditions, data))
                {
                    return await ExecuteActions(actions, CardObj, ct: ct);
                }
            }
        }
        else
        {
            Debug.LogWarning($"[CardEffectProcessor] '{data.TemplateId}' 카드의 'triggers' 키가 비어있거나 올바른 배열 형태가 아닙니다.");
        }

        return false;
    }

    // 액션 인터프리터 (Core)
    public async UniTask<bool> ExecuteActions(JToken actionsToken, CardObject CardObj, Dictionary<string, object> localVars = null, CancellationToken ct = default)
    {
        if (actionsToken == null) return false;
        if (CardObj == null || CardObj.Data == null) return false;

        localVars ??= new Dictionary<string, object>();
        var sequenceControl = new CardActionSequenceControl();
        bool hasActions = false;

        try
        {
            foreach (var action in actionsToken)
            {
                if (action == null || action["type"] == null)
                {
                    Debug.LogWarning("[CardEffectProcessor] 액션 노드 또는 'type' 키가 누락되었습니다.");
                    continue;
                }

                string type = action["type"].ToString();
                hasActions = true;

                if (actionRegistry.TryGetHandler(type, out var handler))
                {
                    var execContext = new CardActionExecutionContext
                    {
                        ActionToken = action,
                        CardObj = CardObj,
                        Rng = rng,
                        LocalVars = localVars,
                        Context = this.context,
                        LocalCard = this.localCard,
                        Owner = this.owner,
                        Target = this.target,
                        SequenceControl = sequenceControl,
                        Processor = this
                    };

                    // 핸들러 실행 결과를 bool로 받음
                    bool isHandlerSuccess = await handler.ExecuteAsync(execContext, ct);

                    // 핸들러가 실패를 리턴했거나, 시퀀스가 중단(STOP)되었다면 실패/중단 처리
                    if (!isHandlerSuccess || sequenceControl.IsStopped)
                    {
                        return false;
                    }
                }
                else
                {
                    Debug.LogWarning($"[CardEffectProcessor] 알 수 없는 액션 타입: {type}");
                    return false; // 알 수 없는 액션이면 실패로 간주
                }
            }

            return hasActions; // 모든 액션이 정상적으로 성공함
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CardEffectProcessor] 액션 실행 중 예외 발생: {ex.Message}");
            return false;
        }
    }

    public bool CheckConditions(JToken conditionsToken, CardInstance card, Dictionary<string, object> localVars = null)
    {
        if (conditionsToken == null) return true;
        localVars ??= new Dictionary<string, object>();

        foreach (var condition in conditionsToken)
        {
            if (condition == null || condition["type"] == null) continue;

            string type = condition["type"].ToString();
            switch (type)
            {
                case "PLAYER_HAS_ENOUGH_ENERGY":
                    int requiredEnergy = ResolveValue<int>(condition["required_energy"], card, localVars);
                    if (!context.TryGetPlayer(out var energyOwner) || energyOwner.Energy < requiredEnergy) return false;
                    break;
                case "TARGET_HAS_STATUS":
                    string status = condition["status"].ToString();
                    if (!context.TryGetTargetEnemy(out var statusTarget) || !statusTarget.StatusManager.HasStatus(status)) return false;
                    break;
                case "TARGET_STATUS_STACKS_AT_LEAST":
                    string statusName = condition["status"].ToString();
                    int minStacks = ResolveValue<int>(condition["min_stacks"], card, localVars);
                    if (!context.TryGetTargetEnemy(out var stackTarget) || stackTarget.StatusManager.GetStatusStacks(statusName) < minStacks) return false;
                    break;
                    // 추가 조건 타입을 여기에 구현 가능
            }
        }
        return true; // 모든 조건 통과
    }

    // 카드/플레이어/변수 수치 해독기 (Resolver)
    public T ResolveValue<T>(JToken token, CardInstance card, Dictionary<string, object> localVars)
    {
        if (token == null) return default;

        string raw = token.ToString();

        // 1. 로컬 변수 ($dmg_amount, $dice_result 등)
        if (localVars != null && localVars.TryGetValue(raw, out var lVal))
            return (T)Convert.ChangeType(lVal, typeof(T));

        // 2. 카드 획득 시 확정된 고정 변수 ($n, $m 등)
        if (card != null && card.ResolvedVariables != null && card.TryGetTotalVariableValue<T>(raw, out var rVal))
            return rVal;

        // 3. 글로벌 속성 참조 (PLAYER.ARMOR, PLAYER.HP, PLAYER.HP_LOST 등)
        context.TryGetPlayer(out var player);
        if (raw == "PLAYER.ARMOR")
            return (T)Convert.ChangeType(player?.Armor ?? 0, typeof(T));
        if (raw == "PLAYER.HP")
            return (T)Convert.ChangeType(player?.HP ?? 0, typeof(T));
        if (raw == "PLAYER.HP_LOST")
            return (T)Convert.ChangeType(player?.MaxHP - player?.HP ?? 0, typeof(T));

        // 4. 단순 리터럴 파싱 예외 처리
        try
        {
            return token.Value<T>();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CardEffectProcessor] '{raw}' 값 변환 중 예외 발생: {ex.Message}");
            return default;
        }
    }

    public CardObject ResolveCardTarget(string target, CardObject card)
    {
        if (!context.IsValid || card == null) return null;

        CardObject resolved = null;
        if (target == "FIELD.LEFT_CARD") localCard.TryGetLeftCard(card, out resolved);
        else if (target == "FIELD.RIGHT_CARD") localCard.TryGetRightCard(card, out resolved);
        return resolved;
    }

    public int EvaluateExpression(string expression, CardInstance card, Dictionary<string, object> localVars)
    {
        expression = expression.Trim();

        // 1. POWER 수식 처리
        if (expression.StartsWith("POWER(", StringComparison.OrdinalIgnoreCase) && expression.EndsWith(")"))
        {
            string inner = expression.Substring(6, expression.Length - 7);
            string[] args = inner.Split(',');

            if (args.Length == 2)
            {
                int baseVal = ResolveValue<int>(args[0].Trim(), card, localVars);
                int expVal = ResolveValue<int>(args[1].Trim(), card, localVars);
                return (int)Math.Pow(baseVal, expVal);
            }
        }

        string evaluatedExpression = expression;

        // 2. localVars 치환 (total_atk_dmg 등)
        if (localVars != null)
        {
            foreach (var kvp in localVars)
            {
                if (evaluatedExpression.Contains(kvp.Key))
                {
                    int val = ResolveValue<int>(kvp.Key, card, localVars);
                    evaluatedExpression = evaluatedExpression.Replace(kvp.Key, val.ToString());
                }
            }
        }

        // 3. 카드 변수 치환 (n 등) - ResolveValue를 통해서 안전하게 가져오기
        if (card != null)
        {
            // 만약 수식에 'n'이 포함되어 있다면 ResolveValue로 'n'의 최종 값을 가져와 치환
            if (evaluatedExpression.Contains("n"))
            {
                int nVal = ResolveValue<int>("n", card, localVars);
                // 단어 단위로 치환하기 위해 대치 (다른 변수명과 겹치지 않게 주의)
                evaluatedExpression = System.Text.RegularExpressions.Regex.Replace(evaluatedExpression, @"\bn\b", nVal.ToString());
            }
        }

        Debug.Log($"[EvaluateExpression] 원본: {expression} -> 변환됨: {evaluatedExpression}");

        // 4. 계산
        try
        {
            var dataTable = new System.Data.DataTable();
            var result = dataTable.Compute(evaluatedExpression, null);
            int finalResult = Convert.ToInt32(result);
            Debug.Log($"[EvaluateExpression] 계산 결과: {finalResult}");
            return finalResult;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[EvaluateExpression] 수식 계산 실패 ({evaluatedExpression}): {ex.Message}");
            return 0;
        }
    }

    public bool EvaluateCondition(string expression, CardInstance card, Dictionary<string, object> localVars)
    {
        if (string.IsNullOrWhiteSpace(expression))
            return false;

        string evaluated = expression;

        // 1. 변수 치환
        evaluated = Regex.Replace(evaluated, @"\b[A-Za-z_][A-Za-z0-9_]*\b", match =>
            {
                string variableName = match.Value;

                // 논리 연산자 및 bool 리터럴은 치환하지 않음
                if (variableName == "AND" ||
                    variableName == "OR" ||
                    variableName == "NOT" ||
                    variableName == "TRUE" ||
                    variableName == "FALSE")
                {
                    return variableName;
                }

                object value = null;

                if (localVars != null && localVars.TryGetValue(variableName, out var localValue))
                {
                    value = localValue;
                }
                else if (card?.ResolvedVariables != null && card.ResolvedVariables.TryGetValue(variableName, out var cardValue))
                {
                    value = cardValue;
                }
                else
                {
                    throw new Exception($"정의되지 않은 변수: {variableName}");
                }

                return Convert.ToString(Convert.ToDouble(value, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
            });

        // 2. C# 연산자를 DataTable 표현식 형식으로 변환
        evaluated = evaluated
            .Replace("!=", "<>")
            .Replace("==", "=")
            .Replace("&&", " AND ")
            .Replace("||", " OR ");

        evaluated = Regex.Replace(evaluated, @"!(?!=)", " NOT ");

        // 3. 논리식 계산
        try
        {
            var dataTable = new DataTable();
            object result = dataTable.Compute(evaluated, null);

            return Convert.ToBoolean(result);
        }
        catch (Exception ex)
        {
            Debug.LogError(
                $"[EvaluateCondition] 조건식 계산 실패 ({expression}): {ex.Message}"
            );

            return false;
        }
    }
}