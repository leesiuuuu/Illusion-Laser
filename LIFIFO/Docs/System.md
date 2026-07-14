# LIFIFO 시스템 문서 (현재 구현 기준)

3D 그리드 퍼즐. 플레이어가 마커로 인접 칸을 겨냥해 **이동 / 집기 / 놓기 / 변환**하고,
박스를 **하나의 버킷(Stack/Queue 모드)**에 담고 꺼내며 푼다. (LIFO + FIFO = LIFIFO)

---

## 1. 아키텍처 3계층

| 계층 | 담당 | 클래스 |
|---|---|---|
| **입력** | 마커 위치·색, 클릭 감지 | `MouseSelector` |
| **규칙/실행** | 행동 판정 후 이동·버킷 처리 | `PlayerActionController`, `PlayerBucket`, `PlayerMovement` |
| **상태(단일 진실)** | 셀별 바닥/박스/변환장치 소유 | `GridManager` |

원칙:
- `MouseSelector`는 **판단하지 않음** — 대상 칸만 넘기고, 색은 `GridManager` 조회 결과를 반영만.
- 칸 점유(박스/변환장치/바닥)는 **`GridManager`만** 저장. 중복 저장 금지.
- 위치 판정은 **그리드 좌표(`Vector2Int`)** 로. 월드 거리 비교 X.

---

## 2. 입력 방식: 디렉셔널 마커

마우스가 가리키는 방향의 **인접 한 칸**에 마커를 놓는다 (항상 상하좌우 4칸 중 하나 → "인접 이동" 자연 보장).

매 프레임 (`MouseSelector.TileMovement`):
```
1. Plane(바닥면)에 카메라 레이 → 마우스가 가리키는 바닥 지점
2. dir = (지점 - 플레이어).XZ
3. 상하좌우 4방향 중 dir과 내적(Dot) 최대인 방향(best) 선택
4. targetCell = controller.CurrentCell + best
5. currentAction = GridManager.GetActionType(targetCell)
6. 마커를 해당 칸(높이 markerHeight)으로 이동
```
- 이동 중(`controller.IsMoving`)에는 마커 숨김 + 입력 무시.

---

## 3. 클릭 → 행동

| 입력 | 행동 |
|---|---|
| **좌클릭** | `RequestAction` → 대상 칸의 `ActionType`대로 즉시 실행 (Move/PickUp/Convert) |
| **우클릭 홀드→릴리즈** | Place — 누를 때 놓기 가능하면 홀드(색 변경), 뗄 때 `RequestPlace` |

### GetActionType 판정 우선순위
```
바닥 없음               → Invaild   (선택 불가)
변환장치 있음           → Convert
박스 있음               → PickUp    (원래 박스든 놓은 박스든 집기 — 놓은 박스도 다시 주움)
채워진 고스트 길        → Move      (박스로 채운 OnlyBlock = 걷기 가능)
빈 All 바닥             → Move
빈 OnlyBlock(고스트 길) → Invaild   (아직 안 채움. 놓기는 우클릭으로 가능)
```

> **박스는 언제나 집기(PickUp)**: 원래 박스든 플레이어가 놓은 박스든, 박스가 있는 칸은 좌클릭 시 집는다.
> - 즉 놓은 박스는 그 칸을 **막는다**(그 위로는 못 걷는다). 다시 주우면 칸이 열린다.
> - **길 놓기(다리)** 는 일반 칸 박스가 아니라 **고스트 길(OnlyBlock)** 이 담당한다: 맞는 박스를 놓으면 `Solidify`로 바닥이 채워져 걷게 되고(`filledPaths` → Move), 이건 집을 수 없다(바닥이 됨).
> - `Box.IsPath`는 여전히 "놓은 박스" 표식으로 남지만(스냅샷 왕복용) **행동 판정에는 더 이상 쓰지 않는다**.

### 놓기 가능 조건 (`CanPlace`)
```
버킷에 박스 있음(HasBox)  &&  IsPlaceable(cell)  &&  (색 게이트면 다음 나올 색 == 요구 색)
IsPlaceable = 바닥 있음 && 박스 없음 && 변환장치 없음
```

> **고스트 길 (OnlyBlock)**: "박스를 놓아야 걸을 수 있는 칸". `LevelLoader`가 OnlyBlock 바닥에 `GhostPath`를 붙여
> **반투명**(`ghostMaterial`, alpha `ghostAlpha`)으로 띄운다. 빈 상태(GetActionType=Invaild)면 못 걷는다.
>
> **색 게이트**: FloorMap `R`(OnlyBlock) + ColorMap 색 = "그 색만 놓을 수 있는 고스트 길". 고스트 틴트가 요구 색이 됨.
> - `LevelParser`가 `ColorGates`로 파싱 → `GridManager.colorGates`가 소유(`TryGetColorGate`). 색 없는 OnlyBlock은 아무 색이나 허용.
> - `CanPlace`는 게이트 칸이면 **버킷에서 다음 나올 색(`PeekColor`)** 이 요구 색과 같을 때만 true → 버킷(Stack/Queue) 순서를 맞춰야 놓을 수 있음.
>
> **채우기(Solidify)**: 맞는 박스를 놓으면 `Place`가 박스 오브젝트 대신 `GhostPath.Solidify(color)`로
> 타일을 그 색·불투명으로 **DOTween 전환**하고 `RegisterFilledPath`로 걷기 가능하게 만든다(색 게이트가 아닌 일반 칸에 놓으면 기존대로 길 박스 생성).
> - `ghostMaterial`은 **Standard 셰이더 + Rendering Mode=Fade**(빌트인 파이프라인). **미지정 시 `GhostPath`가 런타임에 투명 Standard(Fade) 머티리얼을 만들어 폴백** → 지정 안 해도 요구 색으로 반투명하게 뜬다.
> - 고스트 틴트 = 그 칸에 놓아야 하는 박스 색(색 게이트). ColorMap에서 그 `R` 칸에 색을 지정하면 그 색으로 반투명해진다.

### 마커 색 (액션별 피드백)
| 상태 | 색 필드 |
|---|---|
| Move | moveColor (초록) |
| PickUp | pickUpColor (노랑) |
| Convert | convertColor (마젠타) |
| Invaild | invaildColor (회색) |
| 우클릭 홀드 중(놓기 가능) | holdColor (파랑) |

---

## 4. 버킷 (핵심 메커니즘)

`PlayerBucket` = **하나의 리스트 + 모드(BucketMode)**.

```
담기(Push): 항상 뒤에 추가
꺼내기(Take): 모드에 따라
   · Stack 모드 → 뒤(마지막에 담은 것)   = LIFO
   · Queue 모드 → 앞(처음 담은 것)       = FIFO
```

버킷은 박스 오브젝트가 아니라 **색 데이터(ElementColor)만** 담고, 연출은 별도 `BucketElement`로 표현한다.

- **PickUp**: 월드 박스의 색만 읽어 `bucket.Push(color)` → **월드 박스는 `Destroy`**.
  버킷은 그 색으로 `BucketElement`를 컨테이너 자식으로 생성.
- **Place**: `bucket.Take()`로 색 꺼냄 → `BucketElement` `Destroy` → 그 색으로 **월드 박스 새로 `Instantiate`**(`boxPrefab`) → `RegisterBox`.

### 버킷 연출 (BucketElement)
- 플레이어 자식 **컨테이너** Transform 아래에 `BucketElement`들을 자식으로 배치.
- `PlayerBucket.Relayout()`이 모드에 따라 `localPosition` 정렬:
  - **Stack → 세로(+y)**: 요소 i → `(0, i*spacing, 0)`, 맨 위가 먼저 나옴(LIFO)
  - **Queue → 가로(+x)**: 요소 i → `(i*spacing, 0, 0)`, 맨 앞이 먼저 나옴(FIFO)
- 모드 전환(Convert) 시에도 `Relayout` → 세로↔가로 재배치.
- `BucketElement`는 색만 보유(`Init(color)`, material 색 반영).

### 변환장치 (모드 전환)
- 변환장치('C') 칸을 겨냥 + 좌클릭 → `Convert` → **버킷 모드 토글(Stack ↔ Queue)**.
- 변환장치는 바닥 위에 놓임(바닥 없는 칸이면 현재는 Invaild).

---

## 5. 레벨 파이프라인

```
LevelData (3개 문자열 맵)
   ▼  LevelParser.Parse
ParsedLevel  { Grounds, Boxes, StartCell, Goals, Converters }
   ▼  LevelLoader.CreateLevel
바닥/박스/변환장치 생성 + GridManager 등록 + 플레이어 시작 배치
```

### 3-map 문자 규칙 (첫 줄 = 위쪽 y, x = 열)
| 맵 | 문자 |
|---|---|
| FloorMap | `#`=All, `R`=OnlyBlock, 공백=없음 |
| EntityMap | `S`=시작, `G`=목표, `C`=변환장치, `B`/`s`/`q`=박스, 공백=없음 |
| ColorMap | `R`/`B`/`Y`/`G`/`P` = Red/Blue/Yellow/Green/Pink. 박스 칸=박스 색, `R`(OnlyBlock) 칸=색 게이트 요구 색 |

### 좌표 ↔ 월드
```
CellToWorld(cell) = (cell.x * groundGap, y, cell.y * groundGap)
```
- ⚠️ **`LevelLoader.groundGap` == `MouseSelector.tileGap`** (현재 1.25) 여야 마커/이동 좌표가 맞음.
- 높이: 바닥은 y=0에 놓인 스케일1 큐브라 **윗면이 y=+0.5**(`PlacementUtil.GroundTopY`). 플레이어는 `playerHeight`, 마커는 `markerHeight`.
- **박스·골·변환장치는 높이 상수를 쓰지 않고 `PlacementUtil.SnapOnGround`로 바닥 윗면에 얹는다**(렌더러 경계 하단을 `GroundTopY`에 맞춤). 프리팹 크기가 달라도 자동으로 앉음. ⚠ 바닥 프리팹 크기/배치를 바꾸면 `GroundTopY`도 맞출 것.

### 승리 조건 (Goal)
- EntityMap의 `G` → `GridManager`에 목표 칸으로 등록(`RegisterGoal`). `goalPrefab` 지정 시 비주얼도 생성.
- 플레이어 **이동이 끝날 때마다** `GameManager.NotifyPlayerReached(cell)` 호출 → 그 칸이 목표면 클리어(`OnLevelClear` 발생).
- 즉 "박스로 길을 깔아 목표 칸까지 도달"이 기본 승리 흐름.
- **다음 레벨 전환**: 자동(딜레이) 아님. 클리어 시 `StageClearUI`가 `OnLevelClear`를 구독해 **클리어 캔버스**를 띄우고,
  **아무 키(마우스 포함) 입력 시** 캔버스를 끄고 `GameManager.LoadNext()`를 호출한다. (대기 중엔 `R` 재시작 입력 무시)

### 실패 조건 (행동 횟수 제한)
- `LevelData.MoveLimit`(>0)이 그 레벨의 **최대 행동 수**. **이동/집기/놓기/변환 각각이 1회**로 카운트(`GameManager.ConsumeMove`).
- 매 행동 직후 `GameManager.CheckFail`: 미클리어 상태에서 `MovesUsed >= MoveLimit`이면 실패(`IsFailed`) → `OnLevelFail` 발생.
  - **승리 우선**: 마지막 이동이 목표 칸이면 `NotifyPlayerReached`가 먼저 클리어 처리(`IsResolved`) → 실패로 안 넘어감.
- **되돌리기(`Z`)는 횟수 환불**(`RefundMove`) — 오클릭 손해 방지. 단 승리/실패로 **판정이 끝난 뒤(`IsResolved`)엔 되돌리기·추가 입력·`R` 자동재시작 모두 차단**.
- 실패 시 `StageFailUI`가 `OnLevelFail`을 구독해 **실패 캔버스**를 띄운다. 캔버스의 **[다시하기]**(→`OnRetryButton`=`Restart()`) / **[메인으로]**(→`OnMainButton`=`mainSceneName` 씬 로드, 비면 첫 레벨 폴백) 버튼을 연결해 조작.
- `MoveLimit <= 0`이면 **무제한**(실패 없음). 남은/사용 횟수는 `MoveCounterUI`, 스테이지 제목은 `StageTitleUI`가 각각 `OnMovesChanged`/`OnLevelLoaded`를 구독해 **레거시 uGUI Text**로 표시.

---

## 6. 주요 클래스 요약

| 클래스 | 핵심 |
|---|---|
| `MouseSelector` | 마커 위치/색, 좌/우클릭 입력 → 컨트롤러 요청 |
| `PlayerActionController` | RequestAction/RequestPlace, Move/PickUp/Place/Convert, CurrentCell·IsMoving·HasBox, `boxPrefab` 생성 |
| `PlayerBucket` | 색 리스트(BucketElement) + 모드, Push(color)/Take()→color/SetMode/Relayout |
| `PlayerMovement` | `MoveTo(worldPos, onComplete)` — DOJump, y는 플레이어 자기 값 유지 |
| `GridManager` | grounds/boxes/converters/goals/colorGates/ghostPaths/filledPaths 소유, GetActionType/IsPlaceable/IsGoal/TryGetColorGate/TryGetGhost/등록 API (싱글턴) |
| `GhostPath` | 고스트 길 타일. `InitGhost`(반투명 세팅) / `Solidify(color)`(DOTween로 불투명 색 전환) |
| `GameManager` | **게임 흐름 주도**: `levels` 소유, `LoadLevel/Restart/LoadNext`, 승리 판정(`NotifyPlayerReached`) + **행동 횟수 제한·실패 판정**(`ConsumeMove/RefundMove/CheckFail`, `MoveLimit/MovesUsed/IsFailed/IsResolved`) + `CurrentLevelName` + `OnLevelClear`/`OnAllLevelsClear`/`OnLevelFail`/`OnMovesChanged`/`OnLevelLoaded`. 클리어 시 `StageClearUI`가 아무 키로 다음 레벨, 실패 시 `StageFailUI` 버튼, `R`키 재시작 (싱글턴) |
| `StageClearUI` | 클리어 UI. `OnLevelClear` 구독 → `clearCanvas` 활성화, **아무 키** 입력 시 캔버스 끄고 `LoadNext()`. 흐름 판단은 안 함(GameManager 소유) |
| `StageFailUI` | 실패 UI. `OnLevelFail` 구독 → `failCanvas` 활성화. **버튼 방식**: `OnRetryButton`(다시하기=`Restart`) / `OnMainButton`(메인으로=`mainSceneName` 씬 로드). 인스펙터에서 버튼 OnClick에 연결 |
| `MoveCounterUI` | 행동 횟수 표시(레거시 `Text`). `OnMovesChanged` 구독 → 사용/제한 또는 남은 수 갱신 |
| `StageTitleUI` | 스테이지 제목 표시(레거시 `Text`). `OnLevelLoaded` 구독 → `CurrentLevelName` 갱신 |
| `DebugOverlayUI` | 심사·디버그용 OnGUI 오버레이(`F1` 토글). 버킷(스택/큐)·그리드 2차원 덤프·게임 상태 **실시간 출력** + 치트(레벨 스킵/재시작/되돌리기/즉시 클리어/강제 실패). 매니저 상태를 **읽기만** 함. `IsMouseOverPanel`로 클릭 새어나감 차단 |
| `AllClearLoader` | 전체 클리어(`OnAllLevelsClear`) 구독 → `endingSceneName` 씬 로드. (씬은 Build Settings에 추가 필요) |
| `LevelLoader` | 빌더: `CreateLevel(data)` 생성 / `ClearLevel()` 허물기. 박스 스폰·회수(`SpawnBox`/`ReleaseBox`)도 소유. **자동 로드 안 함** — GameManager가 호출 |
| `SpawnPool` | 프리팹별 재사용 풀. `Get`/`Release`(개별)/`ReturnAll`(전체). **리셋 시 파괴 안 하고 비활성화·재사용** |
| `UndoManager` | 무제한 되돌리기(`Z`). 액션 직전 `PushSnapshot()`, `Undo()`로 스냅샷 복원(풀·SpawnBox·고스트 재사용). 레벨 로드 시 `ClearHistory` (싱글턴) |
| `Box` | 월드 박스. 색(`ElementColor`)만 보유, `Init(color)` |
| `BucketElement` | 버킷 연출 요소. 색만 보유, `Init(color)`로 material 색 반영 |
| `LevelData` | FloorMap/EntityMap/ColorMap/LevelName (ScriptableObject) |
| `LevelParser` / `ParsedLevel` / `ParsedBox` | 문자열 → 셀 데이터 |

### Enums
`ActionType{Move,PickUp,Place,Convert,Invaild}` · `GroundType{All,OnlyBlock}` ·
`BucketMode{Stack,Queue}` · `ElementColor{Red,Blue,Yellow,Green,Pink}` ·
`EntityType{Normal,Stack,Queue}`(사실상 미사용) · `ElementType{Box,Ground,Goal}`

---

## 7. 알려진 스텁 / TODO

- **색 반영은 material.color** — `Box.Init`은 아직 TODO, `BucketElement`는 반영됨. **URP면 `_BaseColor`** 로 바꿔야 함.
- **모드/버킷 UI 없음** — 현재 Stack/Queue 상태가 텍스트로는 안 보임(연출로만).
- **죽은 데이터** — `ParsedBox.Tag`, `EntityType`, `ActionType.Place` 값은 현재 미사용.
- **게임 흐름** — 재시작(`R`)·다음 레벨 전환(클리어 캔버스+아무 키, `StageClearUI`)·승리 판정·되돌리기(`Z`)·**행동 횟수 제한 및 실패 판정**(`LevelData.MoveLimit`, `StageFailUI` 다시하기/메인으로, `MoveCounterUI`, `StageTitleUI`)은 구현됨. UI는 **레거시 uGUI Text로 직접 배치 후 참조 연결**. **디버그/치트 오버레이(`DebugOverlayUI`, `F1`)** 도 구현됨(퍼즐 데이터 실시간 출력 + 레벨 스킵 등). **전체 클리어 시 `AllClearLoader`가 엔딩 씬 로드**. **남은 것**: 타이틀/메인 씬, 엔딩 씬 콘텐츠, 레벨 진행 저장, 사운드.
- **버킷 연출은 아직 Destroy** — `BucketElement`는 풀링 대상 아님(리셋/되돌리기 시 재생성). 필요하면 풀링으로 확장 가능.
- **변환장치 프리팹** — 없어도 등록·토글은 되지만 비주얼은 안 보임.
- **씬 세팅 의존** — 참조 연결, `groundGap==tileGap`, Box/BucketElement 프리팹 연결, `PlayerBucket.container` 지정 필요.
