using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using UnityEngine;

public static class CardFactory
{
    // ----------------------------------------------------
    // 1. 신규 카드 인스턴스 생성
    // ----------------------------------------------------
    #region Create new instance from template
    public async static UniTask<CardInstance> CreateInstanceAsync(string scopeId, string templateId, int grade = 1, string parentScopeId = null, System.Random rng = null)
    {
        // 카드 템플릿은 앱 시작 때 StaticRoot가 CardData 라벨을 JObject로 로드해 둔다.
        GameDatabaseManager.Instance.StaticRoot.TryGetAsset<JObject>($"Assets/Resources_moved/Data/Card/{templateId}.json", out var cardDatas);

        if(cardDatas == null)
        {
            Debug.LogError($"[CardFactory] 카드 데이터 불어오기 실패 : {templateId}");
            return null;
        }

        var card = CreateInstanceFromTemplate(cardDatas, grade, rng);
        var scope = GameDatabaseManager.Instance.GetScope(scopeId);
        if (scope == null)
            scope = GameDatabaseManager.Instance.CreateScope(scopeId, parentScopeId);

        Sprite frame = await scope.LoadAssetAsync<Sprite>(card.FrameKey);
        Sprite illust = await scope.LoadAssetAsync<Sprite>(card.IllustKey);
        Sprite icon = null;
        if (!string.IsNullOrEmpty(card.IconKey))
        {
            icon = await scope.LoadAssetAsync<Sprite>(card.IconKey);
        }   

        if (frame == null || illust == null || (icon == null && !string.IsNullOrEmpty(card.IconKey)))
        {
            Debug.LogError($"[CardFactory] 카드 이미지 로드 실패. templateId={templateId}, frame={card.FrameKey}, illust={card.IllustKey}, icon={card.IconKey}");
            return null;
        }

        card.ScopeId = scopeId;

        return card;
    }

    public static CardInstance CreateInstanceFromTemplate(JObject templateJson, int grade = 1, System.Random rng = null)
    {
        grade = Mathf.Clamp(grade, 1, 3);

        var instance = new CardInstance
        {
            InstanceId = Guid.NewGuid().ToString(),
            TemplateId = templateJson["id"].ToString(),
            Name = templateJson["name"].ToString(),
            Cost = templateJson["cost"].Value<int>(),
            CardType = templateJson["cardType"]?.ToString() ?? "NORMAL",
            ModificationTypes = InitializeModificationTypes(templateJson["modification_types"]),
            Grade = grade,
            TemplateJson = templateJson.DeepClone() as JObject
        };

        // 기본 변수 생성 ($n, $m 등)
        if (templateJson["variable_definitions"] is JObject definitions)
        {
            foreach (var prop in definitions.Properties())
            {
                string varName = prop.Name;

                try
                {
                    object resolvedValue = GenerateVariable(prop.Value, grade, rng);

                    if (resolvedValue != null)
                        instance.ResolvedVariables[varName] = resolvedValue;
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[CardGenerator] 변수 생성 실패: {varName}\n{ex.Message}");
                }
            }
        }

        // 설명 및 리소스 키 업데이트
        UpdateCardInstance(instance);

        return instance;
    }

    private static List<string> InitializeModificationTypes(JToken token)
    {
        var result = new List<string>();

        if (token is not JArray types)
            return result;

        foreach (JToken typeToken in types)
        {
            string type = typeToken.Value<string>();

            if (string.IsNullOrEmpty(type))
                continue;

            switch (type)
            {
                case ModificationType.GRADE_UP:
                case ModificationType.VALUE_CHANGE:
                case ModificationType.VALUE_REPLACE:
                    if (!result.Contains(type))
                        result.Add(type);
                    break;

                default:
                    Debug.LogWarning(
                        $"[CardGenerator] 지원하지 않는 변조 타입: {type}"
                    );
                    break;
            }
        }

        return result;
    }

    #endregion

    // ----------------------------------------------------
    // 2. 카드 변수 생성
    // value: 고정값, values: 선택 목록, min/max: 범위 난수
    // ----------------------------------------------------

    #region Variable Generation

    private static object GenerateVariable(JToken config, int grade, System.Random rng)
    {
        if (config == null)
            return null;

        JObject root = config as JObject;

        // 등급별 설정 우선 선택
        string gradeKey = $"grade_{grade}";
        JToken selected = root?[gradeKey] ?? config;

        // 자료형 지정 (없으면 자동 추론, 등급별 설정의 type을 우선)
        string type = (selected as JObject)?["type"]?.Value<string>()
                  ?? root?["type"]?.Value<string>()
                  ?? InferVariableType(selected);

        switch (type.ToLowerInvariant())
        {
            case "int":
            case "integer":
                return GenerateInt(selected, rng, root);

            case "float":
                return GenerateFloat(selected, rng);

            case "string":
                return GenerateString(selected, rng);

            case "string[]":
                return GenerateStringArray(selected, rng);

            case "bool":
            case "boolean":
                return GenerateBool(selected, rng);

            default:
                Debug.LogError($"[CardGenerator] 지원하지 않는 변수 타입: {type}");
                return null;
        }
    }

    private static string InferVariableType(JToken token)
    {
        if (token == null)
            return "string";

        if (token is JObject obj)
        {
            if (obj["value"] != null)
                return InferVariableType(obj["value"]);

            if (obj["values"] is JArray values && values.Count > 0)
                return InferVariableType(values[0]);

            if (obj["min"] != null)
                return InferVariableType(obj["min"]);
        }

        if (token is JValue value)
        {
            switch (value.Type)
            {
                case JTokenType.Integer:
                    return "int";

                case JTokenType.Float:
                    return "float";

                case JTokenType.String:
                    return "string";

                case JTokenType.Boolean:
                    return "bool";
            }
        }

        return "string";
    }

    private static int GenerateInt(JToken config, System.Random rng, JObject root)
    {
        if (config is JObject obj)
        {
            // 고정값
            if (obj["value"] != null)
                return obj["value"].Value<int>();

            // 선택 목록
            if (obj["values"] is JArray values)
            {
                if (values.Count == 0)
                    return 0;

                int index = NextInt(rng, 0, values.Count - 1);
                return values[index].Value<int>();
            }

            // 범위 난수
            if (obj["min"] != null && obj["max"] != null)
            {
                int min = obj["min"].Value<int>();
                int max = obj["max"].Value<int>();

                return NextInt(rng, min, max);
            }
        }

        // 등급별 단순 고정값 등
        return config.Value<int>();
    }

    private static float GenerateFloat(JToken config, System.Random rng)
    {
        if (config is JObject obj)
        {
            // 고정값
            if (obj["value"] != null)
                return obj["value"].Value<float>();

            // 선택 목록
            if (obj["values"] is JArray values)
            {
                if (values.Count == 0)
                    return 0f;

                int index = NextInt(rng, 0, values.Count - 1);
                return values[index].Value<float>();
            }

            // 범위 난수
            if (obj["min"] != null && obj["max"] != null)
            {
                float min = obj["min"].Value<float>();
                float max = obj["max"].Value<float>();

                return NextFloat(rng, min, max);
            }
        }

        // 등급별 단순 고정값 등
        return config.Value<float>();
    }

    private static string GenerateString(JToken config, System.Random rng)
    {
        if (config is JObject obj)
        {
            // 고정값
            if (obj["value"] != null)
                return obj["value"].Value<string>();

            // 선택 목록
            if (obj["values"] is JArray values)
            {
                if (values.Count == 0)
                    return string.Empty;

                int index = NextInt(rng, 0, values.Count - 1);
                return values[index].Value<string>();
            }
        }

        // 등급별 단순 고정값 등
        return config.Value<string>();
    }

    private static string[] GenerateStringArray(JToken config, System.Random rng)
    {
        if (config == null)
            return Array.Empty<string>();

        if (config is JArray directArray)
            return ToStringArray(directArray);

        if (config is JObject obj)
        {
            if (obj["value"] is JArray valArray)
                return ToStringArray(valArray);
        }

        return Array.Empty<string>();
    }

    private static string[] ToStringArray(JArray array)
    {
        if (array == null || array.Count == 0)
            return Array.Empty<string>();

        var list = new List<string>(array.Count);
        for (int i = 0; i < array.Count; i++)
        {
            string item = array[i]?.Value<string>();
            if (item != null)
                list.Add(item);
        }
        return list.ToArray();
    }

    private static bool GenerateBool(JToken config, System.Random rng)
    {
        if (config is JObject obj)
        {
            // 고정값
            if (obj["value"] != null)
                return obj["value"].Value<bool>();

            // 선택 목록
            if (obj["values"] is JArray values)
            {
                if (values.Count == 0)
                    return false;

                int index = NextInt(rng, 0, values.Count - 1);
                return values[index].Value<bool>();
            }
        }

        // 등급별 단순 고정값 등
        return config.Value<bool>();
    }

    private static int NextInt(System.Random rng, int min, int max)
    {
        if (min > max)
            (min, max) = (max, min);

        return rng != null
            ? rng.Next(min, max + 1)
            : UnityEngine.Random.Range(min, max + 1);
    }

    private static float NextFloat(System.Random rng, float min, float max)
    {
        if (min > max)
            (min, max) = (max, min);

        return rng != null
            ? (float)(min + rng.NextDouble() * (max - min))
            : UnityEngine.Random.Range(min, max);
    }

    #endregion

    // ----------------------------------------------------
    // 3. 기존 CardInstance 기반 재생성 / 갱신 (비동기 및 동기)
    // ----------------------------------------------------

    #region Update existing instance

    /// <summary>
    /// 카드가 부여하는 상태이상을 다른 상태이상으로 갈아끼웁니다. (예: 중독 -> 화상/취약 등)
    /// </summary>
    public static void ChangeCardStatusType(CardInstance card, string newStatusId)
    {
        if (card == null) return;

        // 1. 상태이상 ID 변경
        card.SetVariable("status", newStatusId);

        // 2. 카드 설명 및 관련 정보 갱신
        UpdateCardDescription(card);
    }

    //// <summary>
    /// 개별 변수에 특정 강화 수치를 주입하고 카드 데이터를 업데이트합니다.
    /// </summary>
    public static void InjectVariableBonus(CardInstance card, string varName, int bonusAmount)
    {
        if (card == null) return;

        // 1. 개별 변수에 강화 수치 누적 주입
        card.InjectBonus(varName, bonusAmount);

        // 2. 내부 데이터 및 Description 업데이트
        UpdateCardInstance(card);
    }

    /// <summary>
    /// 등급 업 또는 강화 후 이미지 리소스 로드까지 비동기로 업데이트합니다.
    /// </summary>
    public async static UniTask UpdateCardInstanceAsync(CardInstance existingCard)
    {
        if (existingCard == null) return;

        UpdateCardInstance(existingCard);

        if (!string.IsNullOrEmpty(existingCard.ScopeId))
        {
            var scope = GameDatabaseManager.Instance.GetScope(existingCard.ScopeId);
            if (scope != null)
            {
                await scope.LoadAssetAsync<Sprite>(existingCard.FrameKey);
                await scope.LoadAssetAsync<Sprite>(existingCard.IllustKey);
                if (!string.IsNullOrEmpty(existingCard.IconKey))
                {
                    await scope.LoadAssetAsync<Sprite>(existingCard.IconKey);
                }
            }
        }
    }

    /// <summary>
    /// 기존 CardInstance 객체를 유지하면서 FrameKey, IllustKey 및 Description을 업데이트합니다.
    /// </summary>
    public static void UpdateCardInstance(CardInstance existingCard, System.Random rng = null)
    {
        if (existingCard == null || existingCard.TemplateJson == null) return;

        existingCard.Grade = Mathf.Clamp(existingCard.Grade, 1, 3);

        // 등급 변경에 따른 프레임 키 업데이트
        existingCard.FrameKey = $"Assets/02.Sprites/Card/Card_frame/card_frame_{existingCard.CardType}_{existingCard.Grade}.png";
        existingCard.IllustKey = $"Assets/02.Sprites/Card/Card_illust/{existingCard.TemplateId}.png";
        if (existingCard.CardType != "NORMAL")
        {
            existingCard.IconKey = $"Assets/02.Sprites/Card/Card_Icon/Icon_{existingCard.CardType}.png";
        }
        else
        {
            existingCard.IconKey = null;
        }

        // 등급별 변수 재계산 (기존 ResolvedVariables 덮어쓰기)
        UpdateGradeDependentVariables(existingCard, rng);

        // Description 갱신 ($n -> "10 (+3)" 형식)
        UpdateCardDescription(existingCard);

        // 등급이 바뀌면 해당 카드가 속한 스코프에 새 프레임/일러스트를 즉시 로드
        TryLoadCardSpritesIntoScope(existingCard);
    }

    /// <summary>
    /// 원본 TemplateJson을 기준으로 기본 수치 + (주입된 강화 수치) 형태로 Description을 재구성
    /// </summary>
    public static void UpdateCardDescription(CardInstance card)
    {
        if (card.TemplateJson == null || card.TemplateJson["description"] == null) return;

        string rawDesc = card.TemplateJson["description"].ToString();

        // 로컬 변수 컨테이너 생성 (TextManager.FormatText에 전달할 데이터)
        var localVars = new Dictionary<string, object>();

        string statusId = card.GetVariable<string>("status");

        // {target} 치환 (상태이상이 누구에게 적용되는지에 따라 "자신" 또는 "상대" 매핑)
        if (!string.IsNullOrEmpty(statusId))
        {
            // 상태이상 인스턴스를 임시로 생성하여 Target("OWNER" 또는 "TARGET")을 확인
            string target = StatusHelper.GetTarget(statusId);
            if (!string.IsNullOrEmpty(target))
            {
                // "OWNER"면 자신, "TARGET"이면 상대로 치환 (TextManager 활용 가능)
                string targetText = (target == "OWNER")
                    ? TextManager.Get("TARGET_OWNER")
                    : TextManager.Get("TARGET_ENEMY");

                localVars["target"] = targetText;
            }

            // 상태이상 이름 치환 (status_name -> "화상" 등)
            string statusKey = "STATUS_" + statusId.ToUpper();
            localVars["status_name"] = TextManager.Get($"{statusKey}_NAME");
            localVars["status_desc"] = TextManager.Get($"{statusKey}_DESC");
            localVars["status_color"] = StatusHelper.GetColorKey(statusId.ToUpper());
        }

        // 기존 수치(n 등) 치환 및 강화 수치 반영 로직
        foreach (var pair in card.ResolvedVariables)
        {
            string varName = pair.Key; // 예: "n", "m"

            // 숫자 타입이 아닌 변수는 그대로 전달
            if (pair.Value is not int && pair.Value is not float)
            {
                localVars[varName] = pair.Value.ToString();
                continue;
            }


            int baseVal = Convert.ToInt32(pair.Value);
            int bonusVal = card.BonusVariables != null && card.BonusVariables.TryGetValue(varName, out var b) ? b : 0;

            string displayText;
            if (bonusVal > 0)
            {
                // 수치 + 주입된 강화 수치 (색상 태그 연출 가능)
                displayText = $"{baseVal} (<color=#00FF00>+{bonusVal}</color>)";
            }
            else
            {
                displayText = baseVal.ToString();
            }

            localVars[varName] = displayText;
        }

        // TextManager를 통해 일괄 파싱 및 포맷팅 수행 (이스케이프, 변수 치환, 조사 필터 등 자동 적용)
        card.Description = TextManager.FormatText(rawDesc, localVars);

        // 부가 설명 치환
        card.SubDescriptions.Clear();

        var rawSubDescriptions = card.GetVariable<string[]>("sub_descriptions");
        if (rawSubDescriptions != null)
        {
            for (int i = 0; i < rawSubDescriptions.Length; i++)
            {
                string rawSub = rawSubDescriptions[i];
                if (string.IsNullOrEmpty(rawSub))
                    continue;

                string parsedSub = TextManager.FormatText(rawSub, localVars);
                card.SubDescriptions.Add(parsedSub);
            }
        }
    }

    private static void UpdateGradeDependentVariables(CardInstance card, System.Random rng = null)
    {
        if (card == null || card.TemplateJson == null)
            return;

        if (card.TemplateJson["variable_definitions"] is not JObject definitions)
            return;

        foreach (JProperty property in definitions.Properties())
        {
            string variableName = property.Name;
            JToken config = property.Value;

            // 등급별 정의가 없는 변수는 유지
            if (!HasGradeDefinitions(config))
                continue;

            try
            {
                object value = GenerateVariable(config, card.Grade, rng);

                if (value != null)
                    card.ResolvedVariables[variableName] = value;
            }
            catch (System.Exception ex)
            {
                Debug.LogError(
                    $"[CardGenerator] 등급 변수 갱신 실패: {variableName}\n{ex.Message}");
            }
        }
    }

    private static bool HasGradeDefinitions(JToken config)
    {
        if (config is not JObject obj)
            return false;

        return obj["grade_1"] != null
            || obj["grade_2"] != null
            || obj["grade_3"] != null;
    }

    private static void TryLoadCardSpritesIntoScope(CardInstance card)
    {
        if (card == null || GameDatabaseManager.Instance == null)
        {
            return;
        }

        if (string.IsNullOrEmpty(card.ScopeId))
        {
            return;
        }

        var scope = GameDatabaseManager.Instance.GetScope(card.ScopeId);
        if (scope == null)
        {
            return;
        }

        if (!string.IsNullOrEmpty(card.FrameKey) && !scope.TryGetAsset<Sprite>(card.FrameKey, out _))
        {
            _ = scope.LoadAssetAsync<Sprite>(card.FrameKey);
        }

        if (!string.IsNullOrEmpty(card.IllustKey) && !scope.TryGetAsset<Sprite>(card.IllustKey, out _))
        {
            _ = scope.LoadAssetAsync<Sprite>(card.IllustKey);
        }

        if (!string.IsNullOrEmpty(card.IconKey) && !scope.TryGetAsset<Sprite>(card.IconKey, out _))
        {
            _ = scope.LoadAssetAsync<Sprite>(card.IconKey);
        }
    }
    #endregion

}
