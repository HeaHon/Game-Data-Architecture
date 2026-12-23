# CardFactory · 변수 해석 · Action Processor — Original source notes

**분류:** On-The-Rock 실제 원본 C# 파일 · 특정 Git 스냅샷 · 정적 소스 검토 대상

| 공개된 원본 파일 | 소스 커밋 접두 | 원본 Blob SHA-1 | 원래 프로젝트 경로 |
| --- | --- | --- | --- |
| [`CardFactory.cs`](original/CardFactory.cs) | `edb225cc6233` | `030b6763ba7c0be3a67acc77e11c8eabc3403af3` | `Assets/01.Scripts/hansol/Card/CardFactory.cs` |
| [`CardInstance.cs`](original/CardInstance.cs) | `edb225cc6233` | `eb7cc20f5d33b4259e89f8f903e61baaf6de7281` | `Assets/01.Scripts/hansol/Card/CardInstance.cs` |
| [`CardEffectProcessor.cs`](original/CardEffectProcessor.cs) | `edb225cc6233` | `ddd001e802580688d751155709a9a97208c88fa3` | `Assets/01.Scripts/hansol/Card/CardEffect/CardEffectProcessor.cs` |
| [`CardActionHandlerRegistry.cs`](original/CardActionHandlerRegistry.cs) | `edb225cc6233` | `e13cfd1b3df9d9395342757ed6515b0cd3856225` | `Assets/01.Scripts/hansol/Card/CardEffect/CardActionHandlerRegistry.cs` |
| [`ICardActionHandler.cs`](original/ICardActionHandler.cs) | `edb225cc6233` | `c2dd19eeca4118641b8a72377c168d68868bdc83` | `Assets/01.Scripts/hansol/Card/CardEffect/ICardActionHandler.cs` |
| [`DealDamageCardActionHandler.cs`](original/DealDamageCardActionHandler.cs) | `edb225cc6233` | `49138d80c964b50a8119d6b22b24d93a83a776b9` | `Assets/01.Scripts/hansol/Card/CardEffect/CardActions/DealDamageCardActionHandler.cs` |

## 공개 형태 및 재현성

- 파일은 **원본 스냅샷**이며 GameObject, Unity API, 외부 패키지, 팀 프로젝트 내 다른 타입을 참조할 수 있습니다. 이 디렉터리만으로 독립 컴파일된다는 의미가 아닙니다.
- 출처 저장소는 **비공개**이므로 원본 GitHub URL 대신 원본 커밋/Blob SHA를 기록했습니다.
- 원본 파일의 의미와 코드 구조를 보존하며 텍스트 전송 시 UTF-8 BOM만 제거할 수 있습니다. 따라서 게시된 파일의 Git Blob SHA와 표기한 **원본** Blob SHA는 달라질 수 있습니다.
- 원본 코드에 임의의 Mock, 게임 매니저, 실제 카드 JSON을 삽입하지 않습니다. 독립 예제는 `samples/`에서 별도로 제공합니다.
- 허가 받은 본인 구현 코드의 공개 전시 목적이며, 라이선스 및 재사용 조건은 [권리 고지](../SOURCE_LICENSE.md)를 따릅니다.
- **검증 상태:** 원본 GitHub 파일 조회 및 파일 단위 검사. 전체 Unity 빌드/실행/회귀 테스트 미수행.

## 이 단계에서 확인할 것

`CardFactory`에서의 템플릿/인스턴스 생성과 변수 해결, `CardEffectProcessor`의 Trigger 해석, Registry의 Handler 등록을 순서대로 읽습니다. 일부 내부 함수가 같은 파일에 포함되어 있어 **존재하지 않는 독립 `VariableResolver.cs`를 만들지 않았습니다.** 실제 게임 JSON은 제외하고 [중립 예제](../../samples/cards/demo-card.json)를 사용합니다.
