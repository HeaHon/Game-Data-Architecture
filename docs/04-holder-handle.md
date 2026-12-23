# 04. Holder / Handle — 상태와 접근 권한의 분리

## 문제

상태 객체 `A`를 소비자가 직접 가지고 있을 때 관리자가 상태를 `B`로 교체하면 기존 소비자는 여전히 `A`를 참조할 수 있습니다. 특히 카드 목록·UI·이벤트 등록처럼 참조가 오래 유지되는 경우 상태 재구성이 곧 참조 갱신을 의미하지 않습니다.

## 안정적 간접 참조

```mermaid
flowchart LR
  H["Consumer / Handle"] --> S["Stable Holder"]
  S --> A["State A"]
```

```text
교체 전  Handle A → Holder A → State A
교체 후  Handle A → Holder A → State B
삭제 후  Handle A → Holder A → null
재등록  Handle A → Holder A → null
        Handle B → Holder B → State C
```

| 연산 | 동일 Holder 유지 | 이전 Handle의 의미 |
| --- | :---: | --- |
| Replace | 예 | 새 상태로 접근 |
| Remove | 아니요: 기존 Holder 무효화 | 무효 |
| Re-register | 새 Holder 발급 | 이전 Handle은 부활하지 않음 |
| Context/Store 종료 | 기존 Holder 무효화 | 무효 |

핸들 자체는 데이터를 소유하지 않으며 Dispose의 책임이 없습니다. 소유권을 가진 **관리자/Container/Holder**가 상태를 교체하거나 무효화합니다.

## 기존 구현에서 확인한 형태

- 타입 키 `StateKey<T>`로 문자열만 이용한 상태 식별을 개선했습니다.
- `StateHolder<T>`는 원본 상태를 연결하고 교체·무효화할 수 있습니다.
- `LocalCardHandle`은 값 타입 비소유 접근자로, 목록 복사와 게임 전용 변경 연산을 제공합니다.
- 상태 원본의 종료와 교체는 소유자의 책임이며, 읽기 경로에서 null/무효 상태를 검사합니다.

이 구조가 **모든 가변 참조를 감추었다는 뜻은 아닙니다.** 기존 구현에는 `CardObject` 참조를 내보내는 API가 있어 외부 객체 보관을 완전히 방지하지는 못합니다. 오래된 리스트 버퍼도 자동으로 갱신되지 않습니다.

## 사용 비용과 의미

초기에 어떤 Scope/Store의 Holder를 사용할지 찾은 후, 정상 접근은 Holder를 통한 간접 조회로 설명할 수 있습니다. 다만 동일 키로 더 가까운 Scope에 새 항목이 생겨도 기존 Handle이 자동으로 재탐색하지는 않습니다. 복사한 목록의 생성 비용도 별도로 존재합니다. 실측 성능 수치는 제공하지 않습니다.

## 별도 샘플

[독립 실행 예제](../samples/holder-handle/README.md)는 **이 원리를 독립적으로 재작성한 C# 예제**입니다. 기존 게임 원본 코드를 복사한 것이 아닙니다. 편의상 원본 상태 객체 전체 접근 대신 값 타입 조회/변경에 한정했으므로 후속 Data Framework 설계의 전체 보안 계약을 구현한 것은 아닙니다.

[미래 Data Framework 설계](09-modular-framework.md)
