# 독립 예제 코드

이 디렉터리의 코드는 **개념을 설명하기 위해 별도 작성한 신규 예제**입니다. SchoolEscape/On-The-Rock 저장소에서 원본 코드를 그대로 추출한 것이 아니며, 실제 팀 게임 코드의 전체 기능이나 동작 동일성을 보증하지 않습니다.

| 예제 | 내용 | 실행/검증 |
| --- | --- | --- |
| [holder-handle](holder-handle/README.md) | 안정적 간접 참조, 교체·삭제·재등록 후 오래된 Handle 무효화 | .NET Console 예제 |
| [cards](cards/README.md) | JSON 카드 템플릿과 트리거/액션 스키마 | 설명용 JSON, 게임 실행기 없음 |

실제 구현 분석과 관계를 보려면 [Holder/Handle](../docs/04-holder-handle.md) 및 [카드 시스템](../docs/05-data-driven-cards.md)을 참고하세요. SQLiteMemoryEngine의 실제 연구 구현은 [기존 연구 저장소](https://github.com/HeaHon/SQLiteMemoryEngine)에 유지합니다.
