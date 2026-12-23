# 05. 데이터 주도 카드 시스템

## 5.1 정의와 실행의 경계

카드 하나마다 별도 클래스를 만드는 대신, JSON에 카드 템플릿/변수/트리거/액션을 기록하고 공통 C# 실행기로 해석합니다.

```mermaid
flowchart TD
  JSON["Card Template JSON"] --> Factory["CardFactory"]
  Factory --> Instance["CardInstance\nInstanceId · Grade · ResolvedVariables"]
  Instance --> Trigger["ON_PLAY Trigger"]
  Trigger --> Actions["Action Registry"]
  Actions --> Handler["Action Handler"]
  Handler --> Pipeline["Game / Combat Pipeline"]
```

템플릿과 런타임 인스턴스는 서로 다른 데이터입니다. 템플릿 ID와 별도로 인스턴스 GUID, 등급, 강화·보너스 변수, 해결된 값을 저장합니다.

## 5.2 변수의 해석

`variable_definitions`를 이용하여 등급별 고정값, 목록 선택, 범위 난수를 정의합니다. 구현 분석에서 `int`, `float`, `string`, `string[]`, `bool` 분기를 확인했습니다. 등급별 정의가 우선되며, 생성 단계에서 resolved value를 인스턴스에 기록합니다.

```json
{
  "id": "DEMO_001",
  "name": "연습용 공격",
  "cost": 1,
  "cardType": "ATTACK",
  "variable_definitions": {
    "damage": { "type": "int", "grade_1": 5, "grade_2": 10, "grade_3": 15 }
  },
  "triggers": [
    { "event": "ON_PLAY", "actions": [
      { "type": "DEAL_DAMAGE", "target": "TARGET", "amount": "damage" }
    ] }
  ]
}
```

이 JSON은 **구조 설명을 위한 신규 중립 예제**입니다. 실제 팀 카드 리소스 또는 상품 콘텐츠가 아닙니다. 간단화한 샘플을 게임 프로젝트에서 즉시 실행할 수 있다는 의미도 아닙니다.

## 5.3 액션 실행 경로

실행기는 템플릿의 트리거를 찾고 액션 타입에 해당하는 Handler를 조회하여 순차 처리합니다. Context에는 Owner/Target, 변숫값, RNG, 상태 접근자 등을 전달할 수 있습니다. 데이터 조합만으로 새로운 카드 효과를 표현할 수 있는 범위가 넓어집니다.

그러나 `DEAL_DAMAGE`처럼 새로운 **기본 연산 타입**을 추가하려면 해당 처리 로직을 코드로 구현하고 등록해야 합니다. 데이터화가 모든 새 동작을 코드 수정 없이 지원하는 것은 아닙니다.

## 5.4 검증 및 트레이드오프

| 얻은 구조적 이점 | 남은 확인 과제 |
| --- | --- |
| 등급/강화/효과 정의와 실행 코드 분리 | JSON 스키마 및 변수 타입 검증 |
| 공통 Handler 재사용 | 미등록 액션의 오류 경로 |
| 카드 인스턴스별 고유 상태 | RNG 재현성 및 저장·불러오기 계약 |
| 수정 가능한 템플릿 | 효과 중간 실패 시 부분 반영 |
| 리플렉션 기반 액션 등록 | AOT/IL2CPP stripping 대응 |

콘텐츠 생산 속도가 얼마나 향상되었는지는 측정하지 않았습니다.

[중립 샘플](../samples/cards/demo-card.json) · [전투 파이프라인](06-combat-pipeline.md)
