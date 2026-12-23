# 03 · 등록형 Container — On-The-Rock

**개발 단계:** Scope의 구체 책임 분리 / **코드 공개:** 검토 대기

### 공개 후보

- `Assets/01.Scripts/hansol/Data/Scope/IScopeContainer.cs`
- `Assets/01.Scripts/hansol/Data/Scope/DataScope.cs` (해당 시점 버전)
- `Assets/01.Scripts/hansol/Data/Containers/State/GameStateContainer.cs`
- `Assets/01.Scripts/hansol/Data/Containers/Pooling/ObjectPool/ManagedObjectPoolContainer.cs` (선별 설명)
- `Assets/01.Scripts/hansol/Data/Containers/Pooling/NativePool/NativeMemoryContainer.cs` (선별 설명)

확인한 최신 `DataScope.RegisterContainer<T>`는 타입 중복을 확인하고 `ScopeOwnership.TryClaim`으로 같은 인스턴스의 이중 소유를 피한 뒤, 등록 순서를 보존합니다. `Dispose()`는 자식 스코프와 등록한 소유 컨테이너를 정리합니다.

### 실패한 최적화 시도까지 보여주기

9월 28일 정적 제네릭 캐시 시도는 같은 `T`에 대해 스코프 간 공유 슬롯을 만드는 구조적 문제를 남겼습니다. Object Pool은 9월 29일, Native Pool은 10월 4일 인스턴스별 Dictionary로 바뀌었습니다.

포트폴리오에는 **문제 코드와 수정 코드의 짧은 비교**를 권장합니다. 단, 측정되지 않은 성능 배수나 실제 실행 중 재현되지 않은 현상을 확정적으로 쓰지 않습니다.

**다음 단계:** [Holder/Handle](../04-holder-handle/README.md)
