# 기술 문서 목차

이 문서는 게임 데이터 관리 아키텍처를 **문제 → 설계 선택 → 구현 → 확인한 결과 → 한계** 순서로 읽도록 구성했습니다.

## I. 발전 과정
1. [연구 관점과 프로젝트 경계](01-context.md)
2. [초기 관리자에서 Scope/Container로](02-architecture-evolution.md)
3. [Scope, 소유권과 해제](03-scope-lifecycle.md)
4. [Holder/Handle: 상태 교체와 참조](04-holder-handle.md)

## II. 게임 시스템
5. [데이터 주도 카드 설계](05-data-driven-cards.md)
6. [전투 효과 파이프라인](06-combat-pipeline.md)

## III. 데이터베이스 연구
7. [SQLiteMemoryEngine: A/B/C 결과](07-database-research.md)
8. [실험 방법, 통제와 검증 한계](08-experiment-method.md)

## IV. 후속 설계와 고찰
9. [DI · Data · Resource 모듈형 프레임워크](09-modular-framework.md)
10. [종합 고찰](10-conclusion.md)

## 실제 구현 원본 발췌
- [On-The-Rock 개인 구현 원본 C# 26개 파일 및 단계별 출처](../source-excerpts/README.md) — 원본은 Git 스냅샷 단위로 게시되어 있으며 전체 Unity 게임 빌드 패키지는 아닙니다.

## 참고
- [외부 참조와 증거 범위](references.md)
- [공개 검수 체크리스트](publishing-checklist.md)
- [코드 예제](../samples/README.md)

**해석 주의:** 기존 팀 게임의 구현 분석, SQLite 연구의 실측 결과, 향후 프레임워크 설계는 증거 수준이 서로 다릅니다. 완료된 구현과 설계안은 같은 실적처럼 합산하지 않습니다.
