# 04 · Holder / Handle — On-The-Rock

**개발 단계:** 상태 객체와 외부 접근 수단 분리 / **코드 공개:** 검토 대기

### 출처가 확인된 코드 후보

- `Assets/01.Scripts/hansol/Data/Containers/State/StateHolder.cs`
- `Assets/01.Scripts/hansol/Data/Containers/State/StateKey.cs`
- `Assets/01.Scripts/hansol/Data/Containers/State/GameStateContainer.cs`
- `Assets/01.Scripts/hansol/Data/Containers/State/Handles/LocalCardHandle.cs`

최신 `StateHolder<TState>`는 내부 `state`를 가리키고 `Replace(next)`에서는 이전 상태를 반환해 **소유자가 해제하도록** 합니다. `Invalidate()`는 원본 연결을 끊고 기존 Handle을 무효화합니다. `GameStateContainer`는 같은 키를 교체할 때 Holder를 유지하고, 제거할 때 Holder를 무효화한 다음 상태를 해제합니다.

```text
새 상태로 교체: Handle A ─► Holder A ─► State B
기존 상태 삭제: Handle A ─► Holder A ─► null
같은 키 재등록: Handle B ─► Holder B ─► State C
```

11월의 재조회/카드 UI 임시 조정과 12월의 간접 참조 도입은 서로 다른 단계입니다. 포트폴리오에서는 문제와 최종 해결책 사이의 전환을 구분해 보여줍니다.

**주의:** 일부 기존 Handle은 `CardObject` 등 가변 원본 참조를 노출하므로 원천적인 캡슐화가 완벽하게 달성됐다고 주장하지 않습니다.

[현재 공개된 독립 .NET 예제](../../samples/holder-handle/README.md) · [기술 해설](../../docs/04-holder-handle.md)
