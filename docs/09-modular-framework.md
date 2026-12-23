# 09. Modular Game Framework Architecture

> **상태: 후속 설계 v0.1.0 (2026-12-22).** 실제 프레임워크가 완성되거나 기존 On-The-Rock에 DI가 적용되었다는 뜻이 아닙니다.

## 9.1 분리할 문제

| 프레임워크 | 책임 |
| --- | --- |
| DI | 객체 생성·구성·주입, 인스턴스 공유 및 선택적 종료 책임 |
| Data | 상태 소유·교체·제거·무효화, 가변 원본을 숨긴 접근 캡슐 |
| Resource | 객체·Native 메모리·에셋의 획득·대여·반환 및 자원 수명 |

```mermaid
flowchart TB
  App["Application / Game"] --> Root["Composition Root"]
  Root --> DI["DI Framework"]
  Root --> Data["Data Framework"]
  Root --> Resource["Resource Framework"]
  DI --> DotNet[".NET / C#"]
  Data --> DotNet
  Resource --> DotNet
  Resource -. optional .-> Unity["Unity Integration"]
  DI -. optional .-> Unity
```

세 Core가 서로 직접 참조하지 않고, 애플리케이션에서 필요한 조합만 선택합니다. DI/데이터/자원의 소유권 트리는 별도로 존재하며 일대일로 강제하지 않습니다.

## 9.2 Data: 저장보다 안전한 전달

```text
DataContext → DataStore → DataHolder → Actual Data
Application → Domain Handle ────────────┘
```

목표는 가변 원본을 외부에 주는 대신 **허용된 연산을 수행하는 도메인별 Handle**을 제공하는 것입니다. 등록 시 원본 보유, 외부 별칭, 읽기/쓰기 캡슐과 불변 스냅숏의 경계를 검증해야 합니다.

- Replace: 같은 Holder를 유지하면서 원본만 교체
- Remove: Holder 무효화
- Re-register: 새 Holder 발급, 과거 Handle은 그대로 무효
- Handle: 비소유 접근 수단; 자체 해제 수명 없음

C#에서 원본 참조를 이미 보유한 등록자까지 자동으로 봉쇄할 수는 없습니다. 이 설계는 Reflection/unsafe까지 격리하는 보안 샌드박스가 아니라 **신뢰된 구현 경계의 API 계약**입니다.

## 9.3 DI: Owned / Borrowed / Tracked

| 정책 | Resolve/주입 | 종료 책임 |
| --- | --- | --- |
| Owned | 가능 | DI Scope가 보유 |
| Borrowed | 가능 | 외부 소유자가 보유, DI가 Dispose하지 않음 |
| Tracked | 선택적 | 외부가 종료 책임을 DI에 위임 |

Handle만 `Borrowed`로 주입하고, 필요할 경우 실제 Holder를 소유한 `DataContext`의 종료 계약을 `Tracked`로 연결합니다. 같은 원본에 중복 해제 책임을 부여하지 않습니다.

## 9.4 Resource: Handle과 Lease

`ResourceHandle`은 비소유 식별·접근을, `ResourceLease`는 반납해야 할 **사용 권한**을 표현합니다. Pool/Allocator/Asset Provider가 실제 재사용·해제를 관리합니다. 공유된 에셋은 특정 Lease 하나를 반환했다고 곧바로 해제할 수 없습니다. 이중 반환과 슬롯 재사용 이후 오래된 Handle 접근을 검증할 계획입니다.

## 9.5 실제 개발과의 구분

미정 사항은 DI Lifetime/초기화 실패, 데이터 캡슐 구현, 세대 기반 슬롯, Resource Lease 복사 및 반환, Unity AOT/IL2CPP, 비동기 종료와 테스트 비용 등입니다. 샘플 코드는 구현 방향의 예시일 뿐 **전체 프레임워크의 API를 확정하지 않습니다.**

상세한 구현 계획은 별도 원본 설계 문서에서 관리합니다. 현재 저장소에서는 외부 공개 범위에 적합한 핵심 계약만 요약합니다.

[Holder/Handle](04-holder-handle.md) · [종합 고찰](10-conclusion.md)
