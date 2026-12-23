# CombatPipeline · Effect · Modifier — Original source notes

**분류:** On-The-Rock 실제 원본 C# 파일 · 특정 Git 스냅샷 · 정적 소스 검토 대상

| 공개된 원본 파일 | 소스 커밋 접두 | 원본 Blob SHA-1 | 원래 프로젝트 경로 |
| --- | --- | --- | --- |
| [`CombatPipeline.cs`](original/CombatPipeline.cs) | `edb225cc6233` | `b2d1760f5c7e59fc58c3224ba862f439fa0f87c1` | `Assets/01.Scripts/hansol/Combat/CombatPipeline/CombatPipeline.cs` |
| [`CombatProcessor.cs`](original/CombatProcessor.cs) | `edb225cc6233` | `921aca48d9ba55da166b959cbb6ec3204257bf4c` | `Assets/01.Scripts/hansol/Combat/CombatPipeline/CombatProcessor.cs` |
| [`CombatActionQueue.cs`](original/CombatActionQueue.cs) | `edb225cc6233` | `08e417a5c11cc7653fca8e59ce45b42aa0b504db` | `Assets/01.Scripts/hansol/Combat/CombatPipeline/CombatActionQueue.cs` |
| [`CombatModifier.cs`](original/CombatModifier.cs) | `edb225cc6233` | `bd0f01fa750273c1d014292e07009fb80cc775fe` | `Assets/01.Scripts/hansol/Combat/CombatPipeline/CombatModifier.cs` |
| [`CombatEffect.cs`](original/CombatEffect.cs) | `edb225cc6233` | `e1b2d30b5f1333c1c9b1a122217558d9ecefa9a1` | `Assets/01.Scripts/hansol/Combat/CombatEffect/CombatEffect.cs` |
| [`CombatEffectContext.cs`](original/CombatEffectContext.cs) | `edb225cc6233` | `42c0a613d6b366acff903a518a5433c45a8e3b94` | `Assets/01.Scripts/hansol/Combat/CombatEffect/CombatEffectContext.cs` |
| [`DataPipeline.cs`](original/DataPipeline.cs) | `edb225cc6233` | `7d542803ef695ac4eb0ec0360879a36dc5034988` | `Assets/01.Scripts/hansol/Combat/DataPipeline/DataPipeline.cs` |
| [`DataModifier.cs`](original/DataModifier.cs) | `edb225cc6233` | `d29b6f22f2e0816a40d969c4b1cad0d7995a9527` | `Assets/01.Scripts/hansol/Combat/DataPipeline/DataModifier.cs` |

## 공개 형태 및 재현성

- 파일은 **원본 스냅샷**이며 GameObject, Unity API, 외부 패키지, 팀 프로젝트 내 다른 타입을 참조할 수 있습니다. 이 디렉터리만으로 독립 컴파일된다는 의미가 아닙니다.
- 출처 저장소는 **비공개**이므로 원본 GitHub URL 대신 원본 커밋/Blob SHA를 기록했습니다.
- 원본 파일의 의미와 코드 구조를 보존하며 텍스트 전송 시 UTF-8 BOM만 제거할 수 있습니다. 따라서 게시된 파일의 Git Blob SHA와 표기한 **원본** Blob SHA는 달라질 수 있습니다.
- 원본 코드에 임의의 Mock, 게임 매니저, 실제 카드 JSON을 삽입하지 않습니다. 독립 예제는 `samples/`에서 별도로 제공합니다.
- 허가 받은 본인 구현 코드의 공개 전시 목적이며, 라이선스 및 재사용 조건은 [권리 고지](../SOURCE_LICENSE.md)를 따릅니다.
- **검증 상태:** 원본 GitHub 파일 조회 및 파일 단위 검사. 전체 Unity 빌드/실행/회귀 테스트 미수행.

## 이 단계에서 확인할 것

실행 큐 등록 → Context 구성 → Source/Target/Global Modifier → Cancel → Apply → Notify 흐름입니다. `CombatPipeline`과 `DataPipeline`을 역할별로 구분하고, 시스템 바깥 GameManager나 다른 팀원의 상태 클래스까지 복제하지 않습니다.
