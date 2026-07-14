# CLAUDE.md

이 파일은 이 저장소에서 작업하는 Claude Code(및 다른 AI)에게 주는 안내다.

## 프로젝트

**LIFIFO** — Unity 3D 그리드 퍼즐 게임.
플레이어가 마우스 마커로 인접 칸을 겨냥해 **이동/집기/놓기/변환**하고,
박스를 **하나의 버킷(Stack/Queue 모드)** 에 담고 꺼내며 푼다. (LIFO + FIFO = LIFIFO)

- 엔진: Unity (씬 `Assets/Scenes/SampleScene.unity`)
- 플러그인: **DOTween** (플레이어 점프 등 트윈)
- git 저장소 아님. 플랫폼: Windows.

## 문서 (먼저 읽기)

- **`Docs/System.md`** — 현재 구현 전체 구조(아키텍처·입력·버킷·레벨 파이프라인·TODO). **작업 전 반드시 확인.**

## 아키텍처 핵심 (3계층)

- **입력** `MouseSelector` — 마우스→인접 칸 마커, 색 피드백, 좌/우클릭. **판단하지 않고** 대상 칸만 컨트롤러에 넘김.
- **규칙/실행** `PlayerActionController` + `PlayerBucket` + `PlayerMovement` — 행동 판정·이동·버킷 처리.
- **상태(단일 진실)** `GridManager` (싱글턴) — 셀별 바닥/박스/변환장치를 **여기서만** 소유. 중복 저장 금지.

행동 판정은 `GridManager.GetActionType(cell)` **한 곳**만 본다(마커 색·실행 모두). 규칙을 다른 곳에 복제하지 말 것.

## 코드 위치

```
Assets/Scripts/
  Enums.cs                     # ActionType, GroundType, BucketMode, ElementColor 등
  Managers/GridManager.cs      # 셀 상태 단일 소유 + 판정
  Player/
    MouseSelector.cs           # 입력·마커 (플레이어와 별개인 마커 오브젝트에 부착)
    PlayerActionController.cs   # 행동 분기·실행
    PlayerBucket.cs            # 색 리스트 + Stack/Queue 모드 + 연출 배치
    PlayerMovement.cs          # DOJump 이동
  Element/
    Box.cs                     # 월드 박스 (색만)
    BucketElement.cs           # 버킷 연출 요소 (색만)
    BaseGround.cs              # (거의 빈 컴포넌트)
  Level/
    LevelData.cs               # ScriptableObject: FloorMap/EntityMap/ColorMap
    LevelParser.cs             # 문자열 3맵 → ParsedLevel
    LevelLoader.cs             # 생성·등록·배치
```

레벨 에셋: `Assets/Data/Map/New Level.asset` (테스트 맵). 프리팹: `Assets/Resources/Prefabs/`.

## 규칙·관례 (지킬 것)

- **주석·설명은 한국어.** 기존 코드 스타일(네이밍·주석 밀도)에 맞춘다.
- C# 파일은 **UTF-8 BOM**(파일 맨 앞 `﻿`)으로 시작한다. 새 파일도 동일하게.
- **좌표**: 셀은 `Vector2Int`(XZ 평면). 월드 변환은 `cell * gap`. 첫 줄 = 위쪽 y.
  - ⚠️ `LevelLoader.groundGap` 과 `MouseSelector.tileGap` 은 **같은 값**(현재 1.25)이어야 함.
- **점유 상태**(어느 칸에 박스/변환장치)는 `GridManager`만 저장. Box/Ground에 위치를 정답으로 저장하지 말 것.
- 색 반영은 `material.color`. **프로젝트가 URP면 `_BaseColor`** 로 바꿔야 할 수 있음.

## 입력 요약

- **좌클릭**: 대상 칸 `ActionType`대로 즉시 (Move/PickUp/Convert)
- **우클릭 홀드→릴리즈**: Place (박스 소지 + 놓을 수 있는 칸일 때)

## 씬 세팅 의존 (코드만으론 안 돌아감)

인스펙터 참조가 비면 `Instantiate ... is null` 등 런타임 에러가 난다. 확인:
- `MouseSelector`: camera/player/actionController/markerRenderer
- `CameraController`(선택): 카메라 오브젝트에 부착 + `levelLoader` 참조. 맵 중앙으로 카메라 자동 재조준(시점 유지). 없으면 카메라 고정.
- `PlayerActionController`: `mouseSelector`, `levelLoader`(박스 스폰/회수 위임 — 비면 집기/놓기 시 NRE)
- `PlayerBucket`: `elementPrefab`, `container`(플레이어 자식)
- `LevelLoader`: groundPrefab/boxPrefab/(converterPrefab)/(goalPrefab)/(ghostMaterial)/player/controller/levelRoot
- `GameManager`: `levelLoader` 참조 + `levels`(진행할 LevelData 배열, 최소 1개). **레벨 에셋은 이제 여기 넣는다**(LevelLoader가 아님).
- `UndoManager`(선택): `levelLoader`/`controller`/`bucket` 참조. 없으면 되돌리기만 비활성(게임은 정상).
- **HUD/UI는 캔버스를 직접 만들고 참조만 연결한다** (레거시 uGUI `Text` 사용). `LevelData.MoveLimit`(0=무제한)으로 레벨별 제한 설정.
  - `StageTitleUI`: `label`(Text) — 스테이지 제목 표시.
  - `MoveCounterUI`: `label`(Text) — 남은/사용 행동 수 표시.
  - `StageClearUI`: `clearCanvas`(비활성 시작). 클리어 시 표시 → **아무 키로 다음 레벨**.
  - `StageFailUI`: `failCanvas`(비활성 시작). 행동 횟수 소진 시 표시. 캔버스 안 **버튼 2개의 OnClick**에 연결 — `OnRetryButton`(다시하기=현재 레벨 재시작), `OnMainButton`(메인으로=`mainSceneName` 씬 로드, 비면 첫 레벨 폴백).
- `DebugOverlayUI`(권장, 배선 불필요): 빈 오브젝트에 붙이기만. **`F1`로 토글**하는 OnGUI 오버레이 — 버킷/그리드/게임 상태 실시간 출력 + 치트(레벨 스킵·재시작·되돌리기·즉시 클리어·강제 실패). 참조는 자동 탐색. (대회 §5 디버그·치트 요구 충족)
- `AllClearLoader`: `endingSceneName`. 전체 클리어 시 그 엔딩 씬 로드. ⚠️ 해당 씬을 **File > Build Settings > Scenes In Build**에 추가해야 로드됨(현재 씬도 함께).
- 씬에 `GridManager` 오브젝트 1개, `GameManager` 오브젝트 1개(**레벨 로드·재시작·전환을 GameManager가 주도** → 없으면 아무 레벨도 안 뜸), Box/BucketElement 프리팹에 해당 스크립트 부착
- 키: 재시작 `R`(`GameManager.restartKey`), 되돌리기 `Z`(`UndoManager.undoKey`)

## 주의

- 코드는 사용자가 직접 짜는 경우가 많다. 요청 없이 대규모로 갈아엎지 말고, 구조/방향 위주로 돕고 필요한 부분만 수정한다.
- 알려진 스텁/TODO는 `Docs/System.md` 7절 참고 (Goal 처리, 색 시각화, 죽은 데이터 정리 등).
