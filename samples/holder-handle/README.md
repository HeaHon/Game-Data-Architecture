# Holder / Handle의 핵심 불변식 — 독립 C# 예제

**분류: 새로 작성한 개념 검증용 코드. 기존 게임 원본이 아닙니다.**

`StateStore`가 상태 값을 소유하고, Handle은 내부 Holder를 통해 값 조회/갱신만 수행합니다. 예제는 값을 `int`로 한정해 가변 객체 참조가 외부에 노출되지 않도록 했습니다.

| 과정 | 기대 |
| --- | --- |
| Register(10) | 기존 Handle이 10을 읽음 |
| Replace(20) | **같은 Handle**이 20을 읽음 |
| Remove | 기존 Handle의 읽기/변경이 실패 |
| Register(30) | 새 Handle만 30 접근, 이전 Handle은 영구 무효 |
| Store.Dispose | 발급된 Handle 무효 |

## 실행

.NET SDK가 설치되어 있다면:

```bash
dotnet run --project samples/holder-handle
```

예제 실행은 논리 시나리오를 출력하고 조건이 어긋나면 예외를 발생시킵니다. Unity와 의존 관계가 없는 순수 C# 프로젝트이며, 실험실 수준의 동시성 테스트·성능 벤치마크는 제공하지 않습니다.

## 한계

- 단일 스레드 계약; 동시 읽기·교체 경쟁 및 재진입은 다루지 않음
- 원본 게임의 `GameStateContainer` / `LocalCardHandle`와 API 및 수명 관리가 다름
- GC/Dispose 외부 자원 관리, 데이터 도메인별 캡슐 자동 생성은 제외
- 일반 참조 타입 객체를 외부에 노출하지 않는 **제한된 접근 예시**임

[설계 문서](../../docs/04-holder-handle.md)
