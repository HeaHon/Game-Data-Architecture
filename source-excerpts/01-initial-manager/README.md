# 01 · 초기 관리자 — SchoolEscape

**개발 단계:** 초기 데이터 중앙 관리 / **코드 공개:** 검토 대기

### 확인한 원본

| 파일(원본 프로젝트 내부의 상대 경로) | 핵심 역할 |
| --- | --- |
| `Assets/03.Script/HanSol/Data/GameDatabaseManager.cs` | MonoBehaviour Singleton, Static·Runtime·Flags 연결, 값 조회 |
| `Assets/03.Script/HanSol/Data/Database/StaticDatabase.cs` | 마스터·정의 데이터 저장 |
| `Assets/03.Script/HanSol/Data/Database/RuntimeDatabase.cs` | 런타임 상태 저장 |
| `Assets/03.Script/HanSol/Data/Database/FlagDatabase.cs` | 조건·플래그 상태 저장 |

원본 `GameDatabaseManager.cs`에 `Static`, `Runtime`, `Flags` 세 프로퍼티가 있고, `Resources.LoadAll<T>()`로 정의 데이터를 적재합니다. `GetObjectState(id)` 등 조회 경로는 상태가 없으면 새로 만들고 가변 객체를 반환합니다. `NotifyChanged()`가 Flags·변수 컨텍스트를 dirty 처리합니다.

**장점:** 초기 게임 제작 시 데이터 종류별 의미와 접근 위치가 명확함.

**한계:** 전역 매니저 중심 접근, 런타임 가변 상태 직접 반환, 데이터 종료 경계가 넓음.

**다음 단계:** [Scope로 수명 분리](../02-data-scope/README.md) · [전체 분석](../../docs/02-architecture-evolution.md)

> 출처 파일명을 제시하는 것은 원본 소스가 이미 공개되었다는 뜻이 아닙니다. 팀 프로젝트 전체 저장소의 접근 권한은 제한되어 있습니다.
