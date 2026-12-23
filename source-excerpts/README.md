# Original C# source excerpts — On-The-Rock

이 디렉터리에는 On-The-Rock의 **사용자가 직접 구현하고 포트폴리오 공개 허락을 받은 시스템 원본 코드 26개 파일**을, 주요 설계 단계의 Git 스냅샷으로 나누어 보관합니다. SchoolEscape 원본 코드는 이곳에 없습니다.

**읽는 방법:** 각 단계 `README.md`는 배경 설명, `SOURCE_NOTE.md`는 공개 파일 링크와 **원본 커밋·Blob SHA**, `original/`은 해당 Git 시점의 C# 코드입니다.

| 단계 | 기술적 관점 | 원본 파일 | 주요 Git 시점 |
| --- | --- | ---: | --- |
| [01 초기 관리자](01-initial-manager/README.md) | 가장 이른 확인 가능한 On-The-Rock의 GameDatabaseManager / DataScope | 2 | 2026-09, `35300b906fda` |
| [02 DataScope](02-data-scope/README.md) | 계층형 Scope와 구체 리소스 수명 관리 | 1 | 2026-10, `d2b18796fa86` |
| [03 등록형 Container](03-registered-container/README.md) | 컨테이너 등록·소유권·해제 순서 | 6 | 2026-12, `edb225cc6233` |
| [04 Holder/Handle](04-holder-handle/README.md) | Stable Indirection 및 무효화 | 3 | 2026-12, `edb225cc6233` |
| [05 Data-Driven](05-data-driven/README.md) | CardFactory, 인스턴스/변수, Action Processor | 6 | 2026-12, `edb225cc6233` |
| [06 Combat](06-combat/README.md) | CombatPipeline, Effect/Modifier, DataPipeline | 8 | 2026-12, `edb225cc6233` |

## 원본과 예제의 차이

- **`source-excerpts/*/original/`:** 원본 게임에서 가져온 C# 파일. 원본 컴포넌트 구조를 확인할 수 있지만 프로젝트 전체 의존성은 없습니다. 파일 그대로 별도 Unity 프로젝트에서 빌드 가능한 패키지로 제공하는 것이 아닙니다.
- **[`samples/`](../samples/README.md):** 실제 게임 코드가 아닌 별도 작성한 교육·설명용 예제. 카드 JSON도 가상 내용만 사용합니다.
- **SQLite 연구:** 실제 연구 코드는 [SQLiteMemoryEngine](https://github.com/HeaHon/SQLiteMemoryEngine)에 있고 이곳에 중복하지 않습니다.
- **DI/Data/Resource:** [후속 아키텍처 설계](../docs/09-modular-framework.md)로서, 원본 게임에 해당 프레임워크를 구현했다고 주장하지 않습니다.

## 검증과 권리

각 파일의 출처는 [기계 판독 가능한 원본 파일 목록](SOURCE_MANIFEST.json)과 단계별 `SOURCE_NOTE.md`에서 추적할 수 있습니다. 컴파일 또는 Unity 재실행은 별도 검증이 필요합니다. 원본 코드에는 Unity, UniTask, Addressables, Newtonsoft.Json 등 외부 패키지 및 게임 내 미포함 타입의 호출이 남아 있습니다.

이 파일은 포트폴리오 공개 목적의 **원본 게임 발췌**입니다. 저장소의 일반 MIT 고지와 원본 팀 코드 재사용 허락을 동일시하지 마세요. [원본 코드 별도 권리 고지](SOURCE_LICENSE.md).

기존 `source-excerpts/01~06`의 설명 문서는 발췌 전 공개 후보를 정리한 기록이므로, 실제 게시된 파일 및 정확한 출처는 각 단계의 `SOURCE_NOTE.md`를 기준으로 해석해 주세요.
