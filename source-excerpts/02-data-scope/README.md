# 02 · DataScope — On-The-Rock

**개발 단계:** 데이터 수명 분리 / **코드 공개:** 원본 C# 게시 완료

### 실제 게시한 원본 및 추가 설명 후보 (개인 작성 영역, 의존성·권한 검사 필요)

- `On-The-Rock 개인 구현 디렉터리/Data/Scope/DataScope.cs`
- `On-The-Rock 개인 구현 디렉터리/Data/GameDatabaseManager.cs`
- `On-The-Rock 개인 구현 디렉터리/Data/Scope/ScopeIds.cs`

최신 develop 소스의 `DataScope`는 `Parent`, 자식 목록, 타입별 등록 컨테이너를 보유합니다. 관리자에서는 `StaticRoot`와 `Persistent`를 만들고 Scope ID를 인덱싱하며, 생성·종료를 일정한 경로로 조절합니다.

**설계 의도:** 전역 객체 하나에 모든 런타임 상태의 생명주기를 묶지 않고, 화면/세션 단위의 정리가 가능하도록 만들기.

**구현 주의:** 최신 구현은 메인 스레드 전용이며, 등록형 Container는 다음 단계의 발전 결과이므로 02 단계의 원형과 동일하다고 표시해서는 안 됩니다. 원본을 게시할 때 반드시 출처 커밋을 고정하고 *그 당시*의 코드를 제시해야 합니다.

**다음 단계:** [등록형 Container](../03-registered-container/README.md) · [Scope 해제 분석](../../docs/03-scope-lifecycle.md)

## 실제 게시한 원본

[이 단계의 C# 원본 및 고정 출처 목록](SOURCE_NOTE.md). 이 단계의 원본 파일만으로 전체 게임을 독립 실행할 수 있는 것은 아닙니다.
