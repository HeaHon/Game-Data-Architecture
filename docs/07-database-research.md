# 07. SQLiteMemoryEngine — 게임 런타임 상태를 DB에 둘 수 있는가?

> **별도 구현·측정 프로젝트:** [HeaHon/SQLiteMemoryEngine](https://github.com/HeaHon/SQLiteMemoryEngine)  
> 여기 표의 값은 **2026-12-22 Standalone Quick Run**의 지정된 조건에 한정합니다.

## 7.1 가설

목표는 SQLite가 일반 C# 컬렉션보다 빠르다고 입증하는 것이 아닙니다. **DB를 런타임의 단일 원본 상태로 쓰면서** 검색·트랜잭션·저장/복구의 장점이 게임의 실행 예산 안에서 실용적으로 작동할 수 있는지 검증합니다.

연구 우선순위는 **B 런타임 상태 → C 저장·복구 → A 마스터 데이터**입니다.

| 연구 | 검증 질문 |
| --- | --- |
| A Master | 정의 데이터 대량 적재와 조건·관계 조회에 적합한가? |
| B Runtime | 매 틱 상태 변경을 DB가 감당할 수 있는가? |
| C Save/Recovery | 트랜잭션·스냅숏·변경 이력으로 정확히 복구할 수 있는가? |

## 7.2 공통 실험 구조

```mermaid
flowchart TB
  Data["Canonical DataSet / Deterministic Generator"] --> Shape["Shape Mapper"]
  Shape --> SQL["SQLite Relational / Document / Sparse"]
  Shape --> Lite["LiteDB Relational / Document / Sparse"]
  Data --> Work["Workload Generator / Command Trace"]
  Work --> Run["Experiment Runner"]
  SQL --> Run
  Lite --> Run
  Run --> Verify["Result + State Hash Verification"]
  Run --> Report["Raw Samples / Summary / Manifest"]
```

동일한 논리 데이터와 명령 추적, 상태 해시 검증을 사용하여 비교합니다. 단, 동일 실험에서도 엔진뿐 아니라 물리 저장 Shape가 달라지는 조합이 있어 엔진 단독 효과로 해석할 수 없습니다.

## 7.3 B — Runtime State: 대표 혼합 틱

**S100 · C3 · FixedV1 · 활성 엔티티 64개 · 20 commands/tick · n=8 ticks.**

| 처리 경로 | Mixed-path P95 (ms) | 60Hz 16.67ms 기준 점유 |
| --- | ---: | ---: |
| C# Collection | 0.0258 | 0.15% |
| Optimized Collection | 0.0186 | 0.11% |
| SQLite Native | **0.4370** | **2.62%** |
| LiteDB | 16.4447 | 98.65% |

해당 조건에서 SQLite의 8/8 측정 틱은 16.67ms 기준에 들어왔습니다. 그러나 **컬렉션보다 느렸고**, 이것은 **한 틱의 데이터 처리 비용**이지 애니메이션·렌더링·입력·GC까지 포함한 게임 FPS 보장이 아닙니다.

고빈도 연산 10종은 이 환경에서 SQLite 최대 P95 0.1431ms 수준이었으나, 넓은 결과를 다루는 Cold C02 쿼리는 SQLite **17.2717ms**(n=3)로 16.67ms를 초과했습니다. 결과 크기와 호출 빈도 관리가 중요합니다.

## 7.4 C — 저장·롤백·이력 복원

미커밋 트랜잭션 롤백과 이미 커밋된 체크포인트의 Undo/Redo를 구분합니다. S100/C3, 깊이 2, 3턴, 4명령/턴 조건에서 다음 결과를 얻었습니다.

| 전략 | Undo P95 (ms) | Redo P95 (ms) |
| --- | ---: | ---: |
| C# DeepCopy | 5.8150 | 5.4760 |
| SQLite Snapshot | **0.9018** | **0.6209** |
| SQLite ChangeLog | 2.7158 | 2.6735 |
| LiteDB History | 3.7342 | 3.7266 |

Undo/Redo는 n=6입니다. Snapshot은 제한된 시나리오에서 빠른 복구를 보였으나 **전략별 구현/페이로드/메모리 특성이 다릅니다.** Snapshot payload **2,273,280 bytes**는 프로세스 전체 메모리 점유량이 아닙니다.

상태 저장과 재개방까지 포함한 별도 End-to-End 성능:

| P95 (ms) | Collection | SQLite Native | LiteDB |
| --- | ---: | ---: | ---: |
| StateOnly | 389.4229 | 655.3412 | 2269.5461 |
| WithHistory | 1500.1331 | 2360.0465 | 6006.3227 |

복구가 빠르다는 점이 전체 저장/로드도 빠르다는 뜻은 아닙니다.

## 7.5 A — 마스터 조회

S1K/C3에서도 Master Data는 별도의 19,800건으로 고정됩니다. P95 단위 ms:

| 연산 | SQLite Native | SQLite ORM | LiteDB |
| --- | ---: | ---: | ---: |
| Bulk Load | 46.2294 | 70.9028 | 295.9639 |
| 복합 조건 조회 | 0.9066 | 1.3571 | 88.4740 |
| 관계 조회 | 0.5333 | 0.7492 | 48.9602 |
| 집계 | 0.7126 | 0.7793 | 88.0714 |

복합/관계 질의에서 Native 경로가 유리했지만, 동일 Shape의 순수 엔진 벤치마크로 읽으면 안 됩니다.

## 7.6 결론의 범위

**소규모 대표 워크로드에서는 SQLite를 런타임 상태 원본으로 사용하는 가능성을 확인했습니다.** 하지만 DB 도입이 컬렉션을 대체하는 보편적인 최적화라는 주장은 할 수 없습니다. 대규모 B/C 전체 측정, 전체 프레임, GC, 장시간 실행, 다양한 플랫폼과 실제 게임 연동은 추가 검증이 필요합니다.

실험의 성공·미완료 건수와 통제 조건은 [실험 방법](08-experiment-method.md)에 따로 적었습니다. 원본 구현과 데이터는 [연구 저장소](https://github.com/HeaHon/SQLiteMemoryEngine)를 참조하세요.
