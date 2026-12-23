# 06 · 전투 효과 파이프라인 — On-The-Rock

**개발 단계:** 개별 카드/상태 연산의 공통 처리 / **코드 공개:** 원본 C# 게시 완료

### 실제 게시한 원본 및 추가 설명 후보

- `On-The-Rock 개인 구현 디렉터리/Combat/CombatEffect/CombatEffect.cs`
- `On-The-Rock 개인 구현 디렉터리/Combat/CombatEffect/CombatEffectContext.cs`
- `On-The-Rock 개인 구현 디렉터리/Combat/CombatPipeline/CombatPipeline.cs`
- `On-The-Rock 개인 구현 디렉터리/Combat/CombatPipeline/CombatProcessor.cs`
- `On-The-Rock 개인 구현 디렉터리/Combat/CombatPipeline/CombatActionQueue.cs`

### 소스에서 확인한 실행 순서

1. Source 상태와 유물의 Outgoing modifier
2. Target 상태와 유물의 Incoming modifier
3. Global modifier
4. 취소 여부 확인
5. `ctx.Effect.Apply(ctx)`
6. 사후 상태/유물 통지 및 Target 변경 통지

`CombatProcessor.ProcessEffectAsync`의 경로를 기준으로 정리했습니다. 정적 큐의 세션 격리나 예외 이후 복원, 부분 적용의 트랜잭션 보장은 확인하지 못했습니다.

**표현 방식:** Effect/Context/Queue/Processor를 각각 20~60줄 정도의 핵심 코드 발췌 + 관계도 + 실패 처리 한계와 함께 제시하는 것을 추천합니다. 한 파일의 전체 코드를 복사해 붙이는 방식은 평가자가 핵심 결정을 발견하기 어렵습니다.

[기술 해설](../../docs/06-combat-pipeline.md)

## 실제 게시한 원본

[이 단계의 C# 원본 및 고정 출처 목록](SOURCE_NOTE.md). 이 단계의 원본 파일만으로 전체 게임을 독립 실행할 수 있는 것은 아닙니다.
