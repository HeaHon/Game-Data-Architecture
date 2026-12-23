# 01 · 초기 GameDatabaseManager / DataScope — On-The-Rock

**원본 스냅샷:** 2026년 9월, `35300b906fda`  
**원본 코드:** [GameDatabaseManager.cs](original/GameDatabaseManager.cs) · [DataScope.cs](original/DataScope.cs)  
**세부 출처:** [SOURCE_NOTE.md](SOURCE_NOTE.md)

최초로 확인 가능한 On-The-Rock의 데이터 관리자와 계층형 Scope 조합을 보존했습니다. 이 `GameDatabaseManager`는 이미 `StaticRoot`와 `Persistent`, `activeScopes`를 관리하며, `DataScope`는 `Dictionary<string, object>` 기반 로컬 상태 및 Addressable 접근을 담당합니다.

**중요:** SchoolEscape의 `Static / Runtime / Flags` 관리자 코드와 동일하지 않습니다. SchoolEscape의 개발 경험이 영향을 준 후속 구조로 설명하되, **SchoolEscape 코드를 On-The-Rock 원본으로 오인시키지 않습니다.**

### 초기 구조의 한계
- 게임 상태의 원본 객체가 외부에 직접 반환될 수 있음
- 상태 식별이 문자열 키에 의존
- 자원과 상태가 Scope 구체 API에 결합

[다음: Scope 확장](../02-data-scope/README.md) · [설계 변천 해설](../../docs/02-architecture-evolution.md)
