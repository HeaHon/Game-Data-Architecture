# 공개용 원본 코드 구성 · Architecture Evolution

이 디렉터리는 **개인 구현 코드의 원본 발췌를 기술적 변천사 순서로 배치하기 위한 목록**입니다.

현재는 원본 팀 프로젝트의 소스코드 파일을 이 공개 저장소로 복제하지 않았습니다. `samples/`의 신규 예제와 구별하기 위해 원본이 실제로 올라올 때만 이 디렉터리의 단계별 하위 폴더에 넣습니다. GitHub의 Draft PR/브랜치도 공개 접근 가능하므로, 공개 권한이 확정되기 전에는 원본을 여기에 커밋하지 않습니다.

## 흐름

| 단계 | 주제 | 개인 구현의 관찰 지점 | 실 코드 공개 상태 |
| --- | --- | --- | --- |
| [01](01-initial-manager/README.md) | 초기 관리자 (SchoolEscape) | Static / Runtime / Flags 분리, Resources 적재, 원본 상태 전달 | 검토 대기 |
| [02](02-data-scope/README.md) | DataScope | 계층형 Scope·수명·부모 탐색·종료 | 검토 대기 |
| [03](03-registered-container/README.md) | Container | 책임 분리, 등록, 소유권, 역순 종료, 정적 캐시 제거 | 검토 대기 |
| [04](04-holder-handle/README.md) | Holder/Handle | 참조 교체·무효화·재등록, 게임 전용 접근 캡슐 | 검토 대기 |
| [05](05-data-driven/README.md) | 카드 데이터 주도화 | Template/Instance, 변수/등급, 트리거와 액션 Handler | 검토 대기 |
| [06](06-combat/README.md) | 전투 파이프라인 | Effect Context, FIFO Queue, modifier 실행 순서 | 검토 대기 |

연구의 측정 코드는 이곳에 복제하지 않고 [SQLiteMemoryEngine 원본](https://github.com/HeaHon/SQLiteMemoryEngine)을 참조합니다. DI·Data·Resource 후속 프레임워크는 **미구현 설계**이므로 실제 완성 소스코드처럼 배치하지 않습니다.

## 공개될 파일의 표기 규칙

각 코드 파일에는 별도 `SOURCE_NOTE.md`를 둬 다음을 기록합니다.

- **출처:** 프로젝트, 원래 상대 경로, 확인한 브랜치/커밋 또는 Blob SHA
- **수정 유형:** 원문 보존 / 의존성 절단·편집 / 재작성
- **개인 구현 범위:** 작성한 기능과 다른 구성원·서드파티 의존성
- **빌드 상태:** 전체 게임 의존 코드 조각 / 독립 빌드 샘플 / 실행 검증 여부
- **공개 권한:** 허가 주체와 범위(팀 프로젝트·저작권·기밀·에셋 재배포)
- **익명화:** 주석, 이름/이메일, 경로, 에셋, 키, 로그, namespace 변경 목록

이력을 증명할 때는 커밋 날짜·내용을 설명 문서에 정리하되, **팀 저장소의 Git history를 복사하지 않습니다.**

## 원본 발췌와 새로운 예제의 차이

- `source-excerpts/` (이 디렉터리): 기존 게임 프로젝트에 실제 존재하는 파일의 **출처 확인된 발췌**, 권한 검토 후만 게시
- `samples/`: 포트폴리오 설명을 위해 따로 작성한 **독립 예제**. 실제 게임 원본이 아님

코드가 없는 현재에도 단계별 문서가 기술 변화와 확인할 소스를 설명합니다.
