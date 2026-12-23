# 계층형 DataScope · 구체 리소스 관리 — Original source notes

**분류:** On-The-Rock 실제 원본 C# 파일 · 특정 Git 스냅샷 · 정적 소스 검토 대상

| 공개된 원본 파일 | 소스 커밋 접두 | 원본 Blob SHA-1 | 개인 구현 폴더 기준 상대 경로 |
| --- | --- | --- | --- |
| [`DataScope.cs`](original/DataScope.cs) | `d2b18796fa86` | `ddb76a3774d5debd129f3cbffdad6f8586bc5a0e` | `Data/Scope/DataScope.cs` |

## 공개 형태 및 재현성

- 파일은 **원본 스냅샷**이며 GameObject, Unity API, 외부 패키지, 팀 프로젝트 내 다른 타입을 참조할 수 있습니다. 이 디렉터리만으로 독립 컴파일된다는 의미가 아닙니다.
- 출처 저장소는 **비공개**이므로 원본 GitHub URL 대신 원본 커밋/Blob SHA를 기록했습니다.
- 원본 파일의 의미와 코드 구조를 보존하며 텍스트 전송 시 UTF-8 BOM만 제거할 수 있습니다. 따라서 게시된 파일의 Git Blob SHA와 표기한 **원본** Blob SHA는 달라질 수 있습니다.
- 원본 코드에 임의의 Mock, 게임 매니저, 실제 카드 JSON을 삽입하지 않습니다. 독립 예제는 `samples/`에서 별도로 제공합니다.
- 허가 받은 본인 구현 코드의 공개 전시 목적이며, 라이선스 및 재사용 조건은 [권리 고지](../SOURCE_LICENSE.md)를 따릅니다.
- **검증 상태:** 원본 GitHub 파일 조회 및 파일 단위 검사. 전체 Unity 빌드/실행/회귀 테스트 미수행.

## 역사적 차이

2026년 10월 초 버전은 `ConcurrentDictionary`, `AddressableContainer`, `ObjectPoolContainer`, `NativeMemoryContainer` 등을 **Scope가 직접 가진 설계**입니다. 최신 메인 스레드 전용 등록형 Scope가 아니며 서로 동일한 구현이라고 주장하지 않습니다.

> 개인정보 보호를 위해 공개 출처 표에서는 원래 프로젝트의 개인 이름 폴더를 생략했습니다. 위 경로는 해당 개인 구현 폴더 아래의 상대 경로이며 원본 코드 및 Blob SHA는 그대로입니다.
