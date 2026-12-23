# Game Data Architecture

> 게임 데이터 관리 아키텍처의 발전과 연구  
> **Evolution · Implementation · Research · Architecture**

게임 개발 과정에서 **데이터의 정의, 소유권, 접근, 생명주기, 실행 및 복구** 문제를 어떻게 다루었는지 정리한 기술 포트폴리오입니다. 초기 데이터 관리자에서 Scope/Container/Holder 기반 구조로의 발전, 카드·전투 시스템의 데이터 주도 설계, 인메모리 DB를 런타임 상태의 원본으로 사용하는 연구, 후속 모듈형 프레임워크 설계를 연결합니다.

이 저장소는 팀 게임 프로젝트 전체를 공개하거나 재현하는 저장소가 **아닙니다.** 허락받은 **개인 구현 C# 원본 발췌**, 별도 작성한 독립 예제, 기술 분석 문서, 공개 연구 프로젝트 참조를 구분하여 제공합니다.

## 읽는 순서

| 주제 | 핵심 질문 | 자료의 성격 |
| --- | --- | --- |
| [연구 관점](docs/01-context.md) | 왜 데이터 관리 구조를 바꾸었는가? | 개발 회고 |
| [아키텍처 발전](docs/02-architecture-evolution.md) | 전역 관리자에서 등록형 Scope로 어떻게 발전했는가? | 원본 코드 기반 정적 분석 |
| [Scope와 생명주기](docs/03-scope-lifecycle.md) | 누가 소유하고, 언제 해제하는가? | 구현 구조 분석 |
| [Holder / Handle](docs/04-holder-handle.md) | 상태 교체 후 오래된 참조를 어떻게 다루는가? | 구현 구조 분석 |
| [데이터 주도 카드](docs/05-data-driven-cards.md) | JSON 정의를 어떻게 런타임 행동으로 변환하는가? | 구현 구조 분석 |
| [전투 파이프라인](docs/06-combat-pipeline.md) | 효과와 변조를 어떤 순서로 실행하는가? | 구현 구조 분석 |
| [SQLiteMemoryEngine](docs/07-database-research.md) | DB를 게임 런타임 상태의 원본으로 쓸 수 있는가? | 실측 연구 |
| [실험 조건과 한계](docs/08-experiment-method.md) | 어떤 조건에서 무엇을 검증했는가? | 검증 범위 |
| [모듈형 프레임워크](docs/09-modular-framework.md) | DI/Data/Resource를 어떻게 독립 설계하는가? | **구현 전 설계** |
| [종합 고찰](docs/10-conclusion.md) | 무엇을 얻었고 무엇이 남았는가? | 회고 |

**웹으로 둘러보기:** [Game Data Architecture Portfolio](https://heahon.github.io/Game-Data-Architecture-Web/) — 개발 단계 비교, 설계 구조도, 원본 C# 및 연구 결과 시각화.

전체 기술 문서 목차는 [docs/README.md](docs/README.md)에 있습니다.

## 실제 구현의 변천사별 출처 정리

[실제 C# 원본 26개 파일과 단계별 출처](source-excerpts/README.md)를 On-The-Rock의 초기 관리자 → DataScope → Container → Holder/Handle → 데이터 주도 카드 → 전투 파이프라인 순서로 정리했습니다. **원본 파일은 작성자의 공개 허락을 받은 개인 구현 범위이며, 각 Git 시점의 원본 코드와 기술 설명을 연결**합니다. SchoolEscape의 원본 소스는 포함하지 않습니다.

## 코드와 연구 자료

- [Samples](samples/README.md): 팀 소스코드를 복제하지 않은 **교육·설명용 독립 코드 예제**. 원 프로젝트의 원본 구현을 그대로 옮긴 것이 아니며, 별도 완성 게임도 아닙니다.
- [SQLiteMemoryEngine — 연구 원본](https://github.com/HeaHon/SQLiteMemoryEngine): 데이터셋, 연구 A(Master), B(Runtime), C(Save/Recovery) 구현 및 실험 자료를 포함하는 별도 공개 저장소.
- [웹 기술 포트폴리오 — 실제 배포 사이트](https://heahon.github.io/Game-Data-Architecture-Web/): 설계 변천사 비교, 26개 C# 원본 탐색, 카드·전투 처리 흐름, SQLite 실험 지표를 브라우저에서 살펴볼 수 있습니다.

## 기술적 발전의 흐름

```mermaid
flowchart LR
  A["초기 데이터 관리자\nStatic / Runtime / Flags"] --> B["DataScope\n생명주기 범위"]
  B --> C["등록형 Container\n소유권과 해제 순서"]
  C --> D["Holder / Handle\n상태와 접근 분리"]
  D --> E["후속 범용 설계\nDI / Data / Resource"]
  D -. "연구 문제 확장" .-> F["SQLiteMemoryEngine\nDB 단일 원본 상태 실험"]
```

위 그림은 **설계 주제의 연결**을 표현합니다. 별도 연구 프로젝트 사이의 Git 이력이나 동일 제품으로의 통합을 뜻하지 않습니다.

## 검증 상태를 읽는 법

- **구현 분석:** 기존 게임 소스 및 변경 이력을 기준으로 구성한 정적 분석입니다. 별도 Unity 실행·전체 회귀 테스트를 수행했다고 주장하지 않습니다.
- **실측 연구:** 지정된 Unity Standalone/데이터셋/워크로드에서 기록한 결과에 한정됩니다. 측정하지 않은 규모나 전체 게임 프레임 성능으로 일반화하지 않습니다.
- **후속 설계:** Modular Framework는 아직 구현·벤치마크를 완료한 시스템이 아닙니다.
- **Sample:** 실제 게임 소스의 원문이 아닌, 특정 개념을 보이기 위한 신규 예제입니다.

## 공개 범위

팀 프로젝트 전체, 팀 에셋, 상용 라이브러리, 카드 원본 JSON, 내부 자료, 개인정보가 포함된 개발 기록은 공개하지 않습니다. 허락받은 개인 구현 C# 원본 발췌는 **별도의 사용 권리 안내**와 함께 공개합니다. 자세한 기준: [공개 검수 체크리스트](docs/publishing-checklist.md).

**원본 코드 권리:** [포트폴리오 전시용 별도 고지](source-excerpts/SOURCE_LICENSE.md) (루트 MIT 라이선스의 재사용 허락과 구분)

**기술 스택:** Unity · C# · .NET · JSON · SQLite · LiteDB · Addressables · UniTask (프로젝트별 적용 범위 상이)

[참조 및 증거 범위](docs/references.md) · [샘플 안내](samples/README.md) · [자료 기여/수정 원칙](docs/contributing.md)
