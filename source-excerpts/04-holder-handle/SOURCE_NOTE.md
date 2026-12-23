# 상태 Holder/Handle — Original source notes

**분류:** On-The-Rock 실제 원본 C# 파일 · 특정 Git 스냅샷 · 정적 소스 검토 대상

| 공개된 원본 파일 | 소스 커밋 접두 | 원본 Blob SHA-1 | 개인 구현 디렉터리 기준 상대 경로 |
| --- | --- | --- | --- |
| [`StateHolder.cs`](original/StateHolder.cs) | `edb225cc6233` | `e47783d92d084c74316f5e6127faf71f5f19ba9e` | `Data/Containers/State/StateHolder.cs` |
| [`StateKey.cs`](original/StateKey.cs) | `edb225cc6233` | `6f15251644afc7b9348dc61030f4c0c2965a669e` | `Data/Containers/State/StateKey.cs` |
| [`LocalCardHandle.cs`](original/LocalCardHandle.cs) | `edb225cc6233` | `2ca237004cf8baacea2174ac362d96cf40fcd471` | `Data/Containers/State/Handles/LocalCardHandle.cs` |

## 공개 형태 및 재현성

- 파일은 **원본 스냅샷**이며 GameObject, Unity API, 외부 패키지, 팀 프로젝트 내 다른 타입을 참조할 수 있습니다. 이 디렉터리만으로 독립 컴파일된다는 의미가 아닙니다.
- 출처 저장소는 **비공개**이므로 원본 GitHub URL 대신 원본 커밋/Blob SHA를 기록했습니다.
- 원본 파일의 의미와 코드 구조를 보존하며 텍스트 전송 시 UTF-8 BOM만 제거할 수 있습니다. 따라서 게시된 파일의 Git Blob SHA와 표기한 **원본** Blob SHA는 달라질 수 있습니다.
- 원본 코드에 임의의 Mock, 게임 매니저, 실제 카드 JSON을 삽입하지 않습니다. 독립 예제는 `samples/`에서 별도로 제공합니다.
- 허가 받은 본인 구현 코드의 공개 전시 목적이며, 라이선스 및 재사용 조건은 [권리 고지](../SOURCE_LICENSE.md)를 따릅니다.
- **검증 상태:** 원본 GitHub 파일 조회 및 파일 단위 검사. 전체 Unity 빌드/실행/회귀 테스트 미수행.

## 이 단계에서 확인할 것

`StateHolder` 교체는 기존 Handle이 새 원본을 읽도록 하는 안정적 간접 참조이고, 제거는 이전 Holder의 **영구 무효화**입니다. 변경 후에도 `LocalCardHandle`의 `CardObject` 등 외부 참조를 포함한 API가 있다면 전체 원본 비노출 설계가 이미 구현됐다고 주장하지 않습니다.

[컨테이너와의 연결](../03-registered-container/SOURCE_NOTE.md)

> 개인정보 보호를 위해 공개 출처 표에서 개인 이름 폴더를 생략했습니다. 경로는 개인 구현 디렉터리 기준이며 원본 코드와 SHA는 변경하지 않았습니다.
