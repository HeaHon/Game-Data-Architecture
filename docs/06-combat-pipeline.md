# 06. 전투 효과 파이프라인

## 효과를 바로 적용하지 않는 이유

카드 효과를 직접 HP에 반영하면 공격자/피격자의 상태이상, 유물, 전역 보정, 무효화, 사후 통지 및 연출 순서를 기능마다 중복 관리하게 됩니다. 전투 시스템에서는 실행 요청을 효과와 Context 형태로 큐에 넣고 공통 처리 경로를 사용했습니다.

```mermaid
flowchart TD
  Card["Card / Status"] --> Enqueue["CombatPipeline.Enqueue"]
  Enqueue --> Queue["Effect Queue · FIFO"]
  Queue --> Out["Source modifiers"]
  Out --> In["Target modifiers"]
  In --> Global["Global modifiers"]
  Global --> Cancel{"Cancelled?"}
  Cancel -->|yes| Skip["Skip"]
  Cancel -->|no| Apply["Effect.Apply"]
  Apply --> Notify["After-apply notifications"]
```

실제 구현 분석상 처리 순서는 Source 상태/유물 → Target 상태/유물 → 전역 Modifier → 취소 검사 → 적용 → 사후 통지입니다. 데이터 조회/변조를 다루는 별도 DataPipeline과 연결되지만 두 파이프라인의 책임은 다릅니다.

## 카드와 상태이상 연결

트리거 액션이 효과를 생성하고 대상·원천·변수를 담아 큐에 전달합니다. 출혈·방어·피해 같은 다양한 효과를 같은 실행 경로에 배치할 수 있습니다. 비동기 연출 대기를 포함한 전체 플레이 시간을 순수 계산 시간과 혼동하지 않아야 합니다.

## 확인된 한계와 후속 검증

- 큐가 static 범위인 부분의 여러 전투 세션 격리 여부
- 중간 예외/취소 후 후속 효과가 남는 상황
- 액션 순차 실행 중 부분 상태 변경의 원자성
- 연출/대기 시간과 효과 계산 시간의 분리 측정
- 효과 컨텍스트와 상태 핸들의 종료 시점 교차

화면의 수치 변화가 기대 규칙과 일치한다는 사실과 내부 Handler 호출을 런타임 추적했다는 주장은 구분합니다. 이 문서는 소스 구조 분석이며 전체 전투 시뮬레이션 테스트 기록이 아닙니다.

[카드 정의](05-data-driven-cards.md)
