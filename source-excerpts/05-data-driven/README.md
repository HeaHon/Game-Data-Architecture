# 05 · 데이터 주도 카드 — On-The-Rock

**개발 단계:** 콘텐츠 정의와 실행기의 분리 / **코드 공개:** 원본 C# 게시 완료

### 실제 게시한 원본 및 추가 설명 후보

| 원본 파일 | 설명 |
| --- | --- |
| `On-The-Rock 개인 구현 디렉터리/Card/CardFactory.cs` | JSON 카드 템플릿으로 CardInstance 생성, 등급별 변수 해결 |
| `On-The-Rock 개인 구현 디렉터리/Card/CardInstance.cs` | TemplateId/InstanceId, Grade, Resolved/Bonus Variables |
| `On-The-Rock 개인 구현 디렉터리/Card/CardEffect/CardEffectProcessor.cs` | Trigger 및 순차 Action 실행 |
| `On-The-Rock 개인 구현 디렉터리/Card/CardEffect/CardActionHandlerRegistry.cs` | ActionType 기반 Handler 등록·조회 |
| `On-The-Rock 개인 구현 디렉터리/Card/CardEffect/CardActions/DealDamageCardActionHandler.cs` | 단일 기본 액션의 처리 방식 |

### 출판 전략

`CardFactory.cs` 전체는 에셋 경로, Unity, Newtonsoft.Json, UniTask 등의 의존성이 큽니다. 따라서 **핵심 설계 단위의 발췌**를 권장하고, 실제 사용된 팀 카드 JSON·일러스트·게임 밸런스 데이터를 동반 공개하지 않습니다.

- Template에서 Instance를 생성하는 부분
- 등급별/자료형별 변수 해석 부분
- `ON_PLAY` → Action Handler 경로
- 미지원 액션·잘못된 JSON의 오류 경로

`CardActionHandlerRegistry`는 reflection을 통한 Handler 등록을 사용합니다. Unity IL2CPP/AOT의 stripping 안정성은 별도 검증 대상입니다.

[기술 해설](../../docs/05-data-driven-cards.md) · [이미 공개된 신규 JSON 예제](../../samples/cards/README.md)

## 실제 게시한 원본

[이 단계의 C# 원본 및 고정 출처 목록](SOURCE_NOTE.md). 이 단계의 원본 파일만으로 전체 게임을 독립 실행할 수 있는 것은 아닙니다.
