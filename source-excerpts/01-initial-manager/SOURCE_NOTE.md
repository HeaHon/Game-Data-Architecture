# 초기 중앙 관리자 및 첫 Scope — Original source notes

**분류:** On-The-Rock 실제 원본 C# 파일 · 특정 Git 스냅샷 · 정적 소스 검토 대상

| 공개된 원본 파일 | 소스 커밋 접두 | 원본 Blob SHA-1 | 개인 구현 폴더 기준 상대 경로 |
| --- | --- | --- | --- |
| [`GameDatabaseManager.cs`](original/GameDatabaseManager.cs) | `35300b906fda` | `9bea82f782be523443d72283281ef9a8e054c937` | `Data/GameDatabaseManager.cs` |
| [`DataScope.cs`](original/DataScope.cs) | `35300b906fda` | `a60359e05c451e79a77b01689e8cb9d86e87b4a7` | `Data/Scope/DataScope.cs` |

## 공개 형태 및 재현성

- 파일은 **원본 스냅샷**이며 GameObject, Unity API, 외부 패키지, 팀 프로젝트 내 다른 타입을 참조할 수 있습니다. 이 디렉터리만으로 독립 컴파일된다는 의미가 아닙니다.
- 출처 저장소는 **비공개**이므로 원본 GitHub URL 대신 원본 커밋/Blob SHA를 기록했습니다.
- 원본 파일의 의미와 코드 구조를 보존하며 텍스트 전송 시 UTF-8 BOM만 제거할 수 있습니다. 따라서 게시된 파일의 Git Blob SHA와 표기한 **원본** Blob SHA는 달라질 수 있습니다.
- 원본 코드에 임의의 Mock, 게임 매니저, 실제 카드 JSON을 삽입하지 않습니다. 독립 예제는 `samples/`에서 별도로 제공합니다.
- 허가 받은 본인 구현 코드의 공개 전시 목적이며, 라이선스 및 재사용 조건은 [권리 고지](../SOURCE_LICENSE.md)를 따릅니다.
- **검증 상태:** 원본 GitHub 파일 조회 및 파일 단위 검사. 전체 Unity 빌드/실행/회귀 테스트 미수행.

## 시점 구분

2026년 9월 초기 On-The-Rock 소스의 `GameDatabaseManager`는 이미 `StaticRoot / Persistent`와 ID별 Scope를 관리합니다. **SchoolEscape의 Static/Runtime/Flags 관리자와 동일한 코드는 아닙니다.** 이 단계를 'On-The-Rock에 존재하는 가장 이른 확인 가능한 데이터 관리자 구현'으로 설명하고, SchoolEscape 원본은 이 저장소에 복제하지 않습니다.

> 개인정보 보호를 위해 공개 출처 표에서는 원래 프로젝트의 개인 이름 폴더를 생략했습니다. 위 경로는 해당 개인 구현 폴더 아래의 상대 경로이며 원본 코드 및 Blob SHA는 그대로입니다.
