# 등록형 Container 및 독립 소유권 — Original source notes

**분류:** On-The-Rock 실제 원본 C# 파일 · 특정 Git 스냅샷 · 정적 소스 검토 대상

| 공개된 원본 파일 | 소스 커밋 접두 | 원본 Blob SHA-1 | 개인 구현 폴더 기준 상대 경로 |
| --- | --- | --- | --- |
| [`DataScope.cs`](original/DataScope.cs) | `edb225cc6233` | `5d8dfaa55575905bbc26b4d9d2bb0bffda1ae005` | `Data/Scope/DataScope.cs` |
| [`IScopeContainer.cs`](original/IScopeContainer.cs) | `edb225cc6233` | `09bb614587241c8a23e25f62408690d16daf114a` | `Data/Scope/IScopeContainer.cs` |
| [`ManagedObjectPoolContainer.cs`](original/ManagedObjectPoolContainer.cs) | `edb225cc6233` | `7500d264fec34f3784e487b2e9d8bd7fbfc59c39` | `Data/Containers/Pooling/ObjectPool/ManagedObjectPoolContainer.cs` |
| [`NativeMemoryContainer.cs`](original/NativeMemoryContainer.cs) | `edb225cc6233` | `da1092eef536d99a88d5328156c13c9d0f69244e` | `Data/Containers/Pooling/NativePool/NativeMemoryContainer.cs` |
| [`AddressableContainer.cs`](original/AddressableContainer.cs) | `edb225cc6233` | `33bcdacd05e9725b65979de750e4ad56a0878fba` | `Data/Containers/Addressable/AddressableContainer.cs` |
| [`GameStateContainer.cs`](original/GameStateContainer.cs) | `edb225cc6233` | `eb8770b84915f5a5c22d6a814b7f65ac8a7a5fa8` | `Data/Containers/State/GameStateContainer.cs` |

## 공개 형태 및 재현성

- 파일은 **원본 스냅샷**이며 GameObject, Unity API, 외부 패키지, 팀 프로젝트 내 다른 타입을 참조할 수 있습니다. 이 디렉터리만으로 독립 컴파일된다는 의미가 아닙니다.
- 출처 저장소는 **비공개**이므로 원본 GitHub URL 대신 원본 커밋/Blob SHA를 기록했습니다.
- 원본 파일의 의미와 코드 구조를 보존하며 텍스트 전송 시 UTF-8 BOM만 제거할 수 있습니다. 따라서 게시된 파일의 Git Blob SHA와 표기한 **원본** Blob SHA는 달라질 수 있습니다.
- 원본 코드에 임의의 Mock, 게임 매니저, 실제 카드 JSON을 삽입하지 않습니다. 독립 예제는 `samples/`에서 별도로 제공합니다.
- 허가 받은 본인 구현 코드의 공개 전시 목적이며, 라이선스 및 재사용 조건은 [권리 고지](../SOURCE_LICENSE.md)를 따릅니다.
- **검증 상태:** 원본 GitHub 파일 조회 및 파일 단위 검사. 전체 Unity 빌드/실행/회귀 테스트 미수행.

## 이 단계에서 확인할 것

`IScopeContainer` 등록/해제, Scope에서 컨테이너 구체 구현 제거, 등록 역순 종료, 상태/풀/Addressable 책임 분리를 핵심 비교 대상으로 합니다. `GameStateContainer.cs`는 Holder/Handle 단계와 같은 최종 스냅샷에 포함된 **컨테이너 예시**이며, 모든 파일이 같은 시점에 처음 작성되었다는 의미가 아닙니다.

> 개인정보 보호를 위해 공개 출처 표에서는 원래 프로젝트의 개인 이름 폴더를 생략했습니다. 위 경로는 해당 개인 구현 폴더 아래의 상대 경로이며 원본 코드 및 Blob SHA는 그대로입니다.

> 개인정보 보호를 위해 공개 출처 표에서 개인 이름 폴더를 생략했습니다. 경로는 개인 구현 디렉터리 기준이며 원본 코드와 SHA는 변경하지 않았습니다.
