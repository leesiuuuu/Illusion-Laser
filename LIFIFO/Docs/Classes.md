# LIFIFO 클래스 상세 문서 (내부 구현 이해용)

각 클래스의 **역할 · 상태(필드) · 메서드 내부 동작 · 주의점**을 정리한다.
전체 구조/흐름은 `System.md`, 이 문서는 "코드가 실제로 어떻게 도는가"에 초점.

## 계층 한눈에

| 계층 | 클래스 | 한 줄 |
|---|---|---|
| **입력** | `MouseSelector` | 마우스 → 인접 칸 마커 + 클릭 감지. 판단 안 하고 대상 칸만 넘김 |
| **규칙/실행** | `PlayerActionController` · `PlayerBucket` · `PlayerMovement` | 행동 판정·실행, 버킷 처리, 이동 |
| **상태(단일 진실)** | `GridManager` | 셀별 바닥/박스/변환장치/골/게이트/고스트 소유 + 판정 |
| **흐름(메타)** | `GameManager` · `UndoManager` | 레벨 진행·재시작·승리, 되돌리기 |
| **레벨 파이프라인** | `LevelData` → `LevelParser` → `LevelLoader` | 문자열 맵 → 파싱 → 생성·배치(+풀링) |
| **월드 요소** | `Box` · `GhostPath` · `BucketElement` · `BaseGround` | 색/길여부만 든 얇은 컴포넌트 |
| **유틸** | `PlacementUtil` · `ElementColorExtensions` · `SpawnPool` | 배치·색 변환·오브젝트 풀 |

**핵심 원칙 3가지** (읽기 전에 기억):
1. 셀 점유 상태는 **`GridManager`만** 소유. 다른 곳에 위치를 정답으로 저장하지 않는다.
2. 행동 판정은 **`GridManager.GetActionType` 한 곳**만 본다(마커 색·실행 둘 다).
3. 월드 오브젝트는 상태의 **투영(projection)** 일 뿐 — 그래서 리셋/되돌리기 때 풀에서 재구성 가능.

---

# 1. Enums.cs

순수 열거형 모음.

| enum | 값 | 쓰임 |
|---|---|---|
| `ElementColor` | Red, Blue, Yellow, Green, Pink | 박스·게이트·버킷 요소의 색 |
| `ActionType` | Move, PickUp, **Place**, Convert, Invaild | `GetActionType` 결과. (`Place`는 우클릭 별도 경로라 이 판정에선 안 씀 — 사실상 미사용) |
| `GroundType` | All, OnlyBlock | `All`=일반 걷는 바닥, `OnlyBlock`=고스트 길(박스 놓아야 걷는 칸) |
| `BucketMode` | Stack, Queue | 버킷 꺼내기 방식(LIFO/FIFO) |
| `ElementType` | Box, Ground, Goal | 현재 미사용(죽은 데이터) |
| `EntityType` | Normal, Stack, Queue | `ParsedBox.Tag`용이나 현재 미사용 |

> `Invaild`는 오타지만 코드 전반에서 이 철자로 통일돼 있으니 그대로 둔다.

---

# 2. Util.cs

## PlacementUtil (static)
오브젝트를 **바닥 윗면에 딱 얹는** 유틸.

- `const float GroundTopY = 0.5f` — 바닥 윗면 y. 바닥 프리팹이 "스케일1 큐브를 y=0"에 놓는 현재 세팅 기준(큐브가 -0.5~+0.5 차지 → 윗면 +0.5). **바닥 프리팹을 바꾸면 이 값도 바꿔야 함.**
- `SnapOnGround(GameObject)` — 자식 포함 모든 `Renderer`의 월드 경계(`bounds`)를 합쳐 **경계 하단(min.y)이 `GroundTopY`에 닿도록** y를 올린다.
  - 원리: `lift = GroundTopY - bounds.min.y` 만큼 transform을 위로. 프리팹 높이가 제각각이어도 자동으로 바닥에 앉는다.
  - ⚠ 렌더러가 활성 상태여야 `bounds`가 유효 → 풀에서 꺼내 `SetActive(true)` **후** 호출해야 함(그래서 `SpawnBox`가 그 순서로 함).

## ElementColorExtensions (static)
- `ToUnityColor(this ElementColor)` — enum 색 → `UnityEngine.Color`. Pink만 커스텀 RGB(1, 0.5, 0.7). 색 반영은 전부 이걸 거친다.

---

# 3. SpawnPool.cs

프리팹별 **재사용 풀**. 파괴/생성 반복 대신 비활성화 후 재사용(리셋 시 GC·인스턴스화 비용 절감).

**상태**
- `Stack<GameObject> idle` — 비활성 대기 목록.
- `List<GameObject> active` — 현재 활성 목록.

**메서드**
- `Get(position)` — `idle`에 있으면 꺼내 쓰고, 없으면 `Instantiate`. 위치 세팅 + `SetActive(true)` + `active`에 추가.
- `Release(go)` — 하나 회수: `SetActive(false)` + `active`에서 빼고 `idle`에 넣음. (예: 박스 집기)
- `ReturnAll()` — `active` 전부 비활성화 후 `idle`로. `active` 비움. (예: 레벨 리셋)
  - `go == null` 체크: 혹시 파괴된 참조가 섞여도 안전.

> **개별 반납 + 전체 반납을 둘 다 지원**하는 게 포인트. 박스는 집기(개별)·리셋(전체) 둘 다 필요해서 이 설계가 필수였다.

---

# 4. Managers

## 4-1. GridManager.cs — 셀 상태 단일 소유 + 판정 (싱글턴)

게임에서 **가장 중요한 클래스.** 어느 칸에 뭐가 있는지의 유일한 진실.

**상태 (전부 셀 좌표 키)**
| 필드 | 타입 | 의미 |
|---|---|---|
| `grounds` | `Dictionary<cell, GroundType>` | 바닥 유무 + 종류 |
| `boxes` | `Dictionary<cell, Box>` | 그 칸의 박스(월드 오브젝트 참조) |
| `converters` | `HashSet<cell>` | 변환장치 있는 칸 |
| `goals` | `HashSet<cell>` | 목표 칸 |
| `colorGates` | `Dictionary<cell, ElementColor>` | 그 색만 놓을 수 있는 게이트 |
| `ghostPaths` | `Dictionary<cell, GhostPath>` | 고스트 길 타일 참조 |
| `filledPaths` | `Dictionary<cell, ElementColor>` | 박스로 **채워진** 고스트 길 + 채운 색 |

**핵심 메서드**
- **`GetActionType(cell)`** — 좌클릭 판정의 **유일한 진실.** 우선순위:
  1. 바닥 없음 → `Invaild`
  2. 변환장치 → `Convert`
  3. 박스 있음 → `box.IsPath`면 `Move`(깐 길), 아니면 `PickUp`(원래 박스)
  4. 채워진 고스트 길(`filledPaths`) → `Move`
  5. 빈 `All` 바닥 → `Move` / 빈 `OnlyBlock`(안 채운 고스트) → `Invaild`
  - 마커 색도 실행도 전부 이 결과를 따르므로, 규칙을 바꾸려면 **여기만** 고친다.
- `IsPlaceable(cell)` — 놓기 가능한 칸인가 = `바닥 있음 && 박스 없음 && 변환장치 없음 && 채운 고스트 아님`. (색 일치 판단은 여기가 아니라 `CanPlace`에서 — 버킷을 알아야 하므로)
- 등록 API: `RegisterGround/Box/Converter/Goal/ColorGate/Ghost`, `RegisterFilledPath(cell, color)`.
- 조회 API: `TryGetBox`, `TryGetColorGate`, `TryGetGhost`, `IsGoal`, `RemoveBox`.
- **Undo용 접근자**: `Boxes`, `FilledPaths`, `GhostPaths`(읽기 전용 사전) — `UndoManager`가 현재 상태를 캡처할 때 순회용.
- `ClearDynamic()` — **동적 상태만**(boxes + filledPaths) 비움. 정적(바닥·골·게이트·고스트타일)은 유지 → 되돌리기 복원 때 재구성 전 정리에 씀.
- `ClearAll()` — 전부 비움. 레벨 재시작/전환 때(`LevelLoader.ClearLevel`이 호출).

> **주의**: `boxes`는 `Box` 컴포넌트를 참조하지만, 그 박스의 색/길여부는 언제든 `Box`에서 다시 읽을 수 있으므로 이 참조가 곧 "데이터"다. 월드 오브젝트가 상태의 투영인 이유.

## 4-2. GameManager.cs — 게임 흐름 주도 (싱글턴)

레벨 목록·승리 판정·재시작·다음 레벨을 담당하는 **메타 계층.**

**직렬화 필드**: `levelLoader`, `levels[]`(진행 순서), `nextLevelDelay`(클리어 후 대기), `restartKey`(기본 R).
**상태**: `IsCleared`, `CurrentIndex`. **이벤트**: `OnLevelClear`, `OnAllLevelsClear`(UI가 구독할 자리).

**흐름**
- `Start()` → `levels`가 있으면 `LoadLevel(0)`. (없으면 경고. **LevelLoader는 자동 로드 안 하므로 GameManager가 유일한 진입점**)
- `Update()` → `restartKey` 누르면 `Restart()`.
- **`LoadLevel(index)`** — 핵심. 순서: 진행 코루틴 취소 → 인덱스/클리어 세팅 → `levelLoader.ClearLevel()`(허물기) → `levelLoader.CreateLevel(levels[index])`(짓기) → `UndoManager.ClearHistory()`.
- `Restart()` = `LoadLevel(CurrentIndex)`. `LoadNext()` = 다음 인덱스, 없으면 `OnAllLevelsClear`.
- **`NotifyPlayerReached(cell)`** — `PlayerActionController.Move` 완료 콜백이 매 이동마다 호출. 이미 클리어면 무시, 목표 칸이면 `IsCleared=true` + `OnLevelClear` + `NextLevelAfterDelay` 코루틴(딜레이 후 `LoadNext`).

> 컨트롤러는 `GameManager.Instance?.NotifyPlayerReached`로 부르므로, GameManager가 없으면 승리 판정만 조용히 꺼진다(크래시 X).

## 4-3. UndoManager.cs — 무제한 되돌리기 (싱글턴)

**스냅샷 스택** 방식. 액션 직전 상태를 통째로 찍어두고, `Z`로 복원.

**직렬화 필드**: `levelLoader`, `controller`, `bucket`, `undoKey`(기본 Z).
**상태**: `Stack<GameStateSnapshot> history`.

**흐름**
- `PushSnapshot()` — 컨트롤러가 **각 액션(Move/PickUp/Place/Convert) 실행 직전**에 호출 → `Capture()` 결과를 push.
- `Update()` → `undoKey` 누르면 `Undo()`.
- `Undo()` — 스택 비었거나 이동 중이면 무시, 아니면 pop → `Restore()`.
- `ClearHistory()` — `GameManager.LoadLevel`이 호출(레벨 간 되돌리기 없음).

**Capture()** — 현재 상태를 순수 데이터로:
- `playerCell`(controller), `bucketMode`+`bucketColors`(bucket), `boxes`(GridManager.Boxes 순회 → cell/color/isPath), `filled`(GridManager.FilledPaths → cell/color).

**Restore(snap)** — 기존 인프라 재사용, 순서 중요:
1. 버킷 `bucket.Rebuild(colors, mode)`.
2. 박스: `levelLoader.ReturnAllBoxes()`(전부 풀 회수) → `grid.ClearDynamic()` → snap의 박스마다 `levelLoader.SpawnBox` + `RegisterBox`.
3. 고스트: snap의 채운 셀은 `ghost.SolidifyInstant`(트윈 없이 즉시) + `RegisterFilledPath`, 나머지 고스트 타일은 `ShowGhost`(반투명 복귀).
4. 플레이어 `levelLoader.PlacePlayer(playerCell)`.

**데이터 타입**: `GameStateSnapshot`(class), `BoxState`/`GhostFill`(struct). GameObject 없이 값만 담아 가볍다.

> 왜 스냅샷인가: 액션별 역연산을 짜는 대신 "상태 통째 복원"이라 버그가 적고, 이미 있는 풀·SpawnBox·고스트 API를 재활용해 새 코드가 거의 없다.

---

# 5. Player

## 5-1. MouseSelector.cs — 입력 + 마커 (마커 오브젝트에 부착)

**판단은 안 하고** 대상 칸과 클릭만 컨트롤러에 넘긴다. 마커 색은 `GetActionType` 결과 반영일 뿐.

**직렬화**: `mainCamera`, `player`, `tileGap`(=LevelLoader.groundGap 이어야 함), `markerHeight`, `actionController`, 마커 색 5종(move/pickUp/convert/invaild/hold).
**상태**: `targetCell`, `currentAction`, `isPlacing`(우클릭 홀드 중), `lastColor`(변화 시에만 색 갱신).

**Update()** — 이동 중이면 마커 숨기고 조기 종료. 아니면 `TileMovement → HandleInput → ApplyMarkerColor`.

- **`TileMovement()`** — 카메라 레이를 플레이어 높이의 `Plane`에 쏴 마우스 바닥 지점을 구하고, `지점-플레이어`의 XZ 방향과 상하좌우 4방향의 내적이 최대인 방향 `best`를 고른다. `targetCell = CurrentCell + best`, `currentAction = GetActionType(targetCell)`. 마커를 그 칸(높이 markerHeight)으로 이동. → **항상 인접 4칸 중 하나만 겨냥**되는 게 이 방식의 핵심.
- **`HandleInput()`** — 좌클릭(대상이 Invaild 아니면) → `RequestAction`. 우클릭 누름 + `CanPlace` → `isPlacing=true`. 우클릭 뗌 + 여전히 `CanPlace` → `RequestPlace`.
- **`ApplyMarkerColor()`** — 홀드 중이고 놓기 가능하면 holdColor(파랑), 아니면 액션별 색. 색이 바뀔 때만 material 갱신.

> `CanPlace`가 색 게이트 일치까지 보므로, 색이 안 맞으면 파란 홀드가 안 뜨고 놓기도 막힌다 — 추가 입력 코드 없이 피드백이 자동으로 맞는다.

## 5-2. PlayerActionController.cs — 행동 분기·실행

입력 요청을 받아 `GetActionType`대로 실행. 박스 스폰/회수는 `LevelLoader`에 위임.

**직렬화**: `mouseSelector`, `levelLoader`(박스 풀 위임). **컴포넌트**(Awake에서): `playerMovement`, `boxBucket`.
**공개 상태**: `IsMoving`, `HasBox`, `CurrentCell`.

- **`CanPlace(cell)`** — `버킷에 박스 있음 && IsPlaceable && (색 게이트면 PeekColor()==요구색)`. 놓기 판정의 유일한 진실(마커/실행 공용).
- `ResetState()` — 재시작/전환 시: `isMoving=false` + `playerMovement.Stop()`(트윈 정리) + `boxBucket.Clear()`. (`LevelLoader.ClearLevel`이 호출)
- **`RequestAction(cell, worldPos)`** — 이동 중이면 무시. `GetActionType`으로 분기 → `Move/PickUp/Convert`.
- `Move` — **`UndoManager.PushSnapshot()`** → `isMoving=true` → `playerMovement.MoveTo`. 완료 콜백에서 `CurrentCell` 갱신 + `isMoving=false` + `GameManager.NotifyPlayerReached`(승리 판정).
- `PickUp` — `TryGetBox` 성공 시 **PushSnapshot** → `RemoveBox` + `bucket.Push(색)` + `levelLoader.ReleaseBox(box)`(파괴 아님, 풀 회수).
- `Convert` — **PushSnapshot** → 버킷 모드 토글.
- `RequestPlace` → `Place` — **PushSnapshot** → `bucket.Take()`로 색 꺼냄. **고스트 길이면**: `ghost.Solidify(색)`(트윈) + `RegisterFilledPath(cell, 색)`, 박스 오브젝트 안 만듦. **일반 칸이면**: `levelLoader.SpawnBox(pos, 색, isPath:true)` + `RegisterBox`.

> 액션 4종 모두 실행 직전에 스냅샷을 찍는 게 되돌리기의 훅 지점.

## 5-3. PlayerMovement.cs — DOJump 이동

- `MoveTo(to, onComplete)` — `DOJump`으로 목표 XZ까지 점프. **y는 자기 현재 값 유지**(높이는 이동으로 안 바뀜). 완료 시 콜백.
- `Stop()` — `transform.DOKill()`. 재시작 중 트윈 꼬임 방지.

## 5-4. PlayerBucket.cs — 색 리스트 + 모드 + 연출

버킷 = **하나의 리스트 + 모드.** 색 데이터를 순서대로 담고 `BucketElement`로 연출.

**직렬화**: `mode`(초기값), `elementPrefab`, `container`(연출 부모), `spacing`.
**상태**: `List<BucketElement> elements`. **공개**: `HasBox`, `Count`, `Mode`.

- `Push(color)` — `elementPrefab`을 container 자식으로 생성 + `Init(color)` + 리스트 뒤에 추가 + `Relayout`. **항상 뒤에 담김.**
- `PeekColor()` — 다음 나올 색을 **제거 없이**: Stack이면 마지막, Queue면 처음. (색 게이트 판정용)
- `Take()` — 꺼내기: Stack=마지막 / Queue=처음 인덱스의 요소 색 반환 + 그 `BucketElement` 파괴 + `Relayout`. (LIFO/FIFO의 실제 분기점)
- `SetMode(value)` — 모드 바꾸고 `Relayout`(세로↔가로 재배치).
- `Relayout()` — Stack이면 세로(+y), Queue면 가로(+x)로 자식 `localPosition` 정렬. 그룹 중앙을 원점에 둬 전환 시 가운데 축으로 펼쳐짐.
- **Undo용**: `CaptureColors()`(현재 색 리스트 반환), `Rebuild(colors, mode)`(Clear 후 mode 지정 + 순서대로 Push).
- `Clear()` — 모든 `BucketElement` 파괴 + 리스트 비움 + 모드 Stack으로. (재시작/전환/Rebuild가 씀)

> `BucketElement`는 풀링 대상이 아니라 Push/Take/Clear 때 생성·파괴된다(작아서 그대로 둠). 확장 여지.

---

# 6. Element (얇은 월드 컴포넌트)

## Box.cs
- `BoxColor`(색), `IsPath`(놓아 깔린 길 박스인가 — true면 밟고 지나감, false면 집기).
- `Init(color, isPath=false)` — 색/길여부 세팅 + `meshRenderer.material.color` 반영. **URP면 `_BaseColor`로** 바꿔야 할 수 있음.

## BucketElement.cs
- `Color`만 보유. `Init(color)`로 material 색 반영. 버킷 안 연출 전용.

## GhostPath.cs — 고스트 길 타일 비주얼
OnlyBlock 바닥에 붙어 반투명↔채움 상태를 표현. DOTween으로 색 트윈.

**상태**: `rend`, `originalMaterial`(고스트 전 원본, 재사용 복원용), `ghostTint`/`ghostAlpha`(반투명 색·정도, Undo 복원용), `isSolid`.

- `EnsureRenderer()` — 렌더러 캐시 + **최초 1회 원본 머티리얼(sharedMaterial) 캐시**(고스트로 바꾸기 전에).
- `InitGhost(ghostMat, tint, alpha)` — `isSolid=false`로 초기화 + tint/alpha 저장. ghostMat 있으면 **타일별 인스턴스**(`new Material`)로 교체(반투명), 없으면 기존 머티리얼 틴트(불투명 폴백). 색을 tint+alpha로.
- `Solidify(color, dur=0.2)` — 놓았을 때 **트윈**으로 불투명 색 전환(`DOColor`). 이미 solid면 무시.
- `SolidifyInstant(color)` — 트윈 없이 즉시 채움(Undo 복원용). `DOKill` 후 색 세팅.
- `ShowGhost()` — 반투명 고스트로 되돌림(채운 걸 무를 때, Undo용).
- `SetPlain()` — **원본 머티리얼 복원**. 풀에서 재사용된 바닥이 이전엔 고스트였을 때 일반 바닥으로.

> 풀링과 얽히는 부분: 바닥은 재사용되므로, 재사용 시 `InitGhost`(고스트로) 또는 `SetPlain`(일반으로)으로 반드시 상태를 다시 맞춰야 이전 상태가 안 남는다. `LevelLoader.CreateLevel`이 그 분기를 함.

## BaseGround.cs
- `cellPosition`, `groundType`만 든 거의 빈 컴포넌트(`Cell`/`Type` 프로퍼티). 현재 로직에서 능동적으로 안 쓰임(바닥 프리팹에 붙어 있는 정도).

---

# 7. Level 파이프라인

## 7-1. LevelData.cs (ScriptableObject)
- `FloorMap`/`EntityMap`/`ColorMap`(3개 문자열 맵) + `LevelName`. 인스펙터 TextArea + Tooltip으로 문자 규칙 안내.
- 문자 규칙: Floor `#`=All, `R`=OnlyBlock. Entity `S/G/C/B/s/q`. Color `R/B/Y/G/P`.

## 7-2. LevelParser.cs — 문자열 3맵 → 셀 데이터
`Parse(data)`가 세 맵을 줄 단위로 쪼개 셀마다 순회.

- 좌표: `cell = (col, rowCount-1-row)` — **첫 줄이 위쪽(y 큰 쪽)**.
- `ParseFloor` — `#`→All, `R`→OnlyBlock. **R인데 ColorMap에 색이 있으면 `ColorGates`에 등록**(색 게이트).
- `ParseEntity` — `S`=StartCell, `G`=Goals, `C`=Converters, `B/s/q`=Boxes(색은 ColorMap에서). `s/q`의 태그(`EntityType`)는 저장되나 현재 미사용.
- `CharAt` — 맵마다 길이 달라도 범위 밖은 공백 취급(안전).
- 결과 `ParsedLevel`: `Grounds`, `Boxes(ParsedBox 리스트)`, `StartCell`, `Goals`, `Converters`, `ColorGates`.

> `LevelParser`는 순수 변환기(MonoBehaviour 아님). 오브젝트 생성은 안 한다.

## 7-3. LevelLoader.cs — 생성·배치·풀링 (빌더)

`ParsedLevel`을 받아 실제 오브젝트를 만들고 `GridManager`에 등록. **자동 로드 안 함 — GameManager가 호출.**

**직렬화**: `groundGap`(=tileGap이어야), 프리팹 4종(ground/box/converter/goal), 씬 참조(player/controller/levelRoot), `playerHeight`, 고스트 설정(ghostMaterial/ghostAlpha/defaultGhostColor).
**풀**(Awake 생성): `groundPool`, `boxPool`, `converterPool`, `goalPool`(각 프리팹별 `SpawnPool`, 부모=levelRoot).

- **`ClearLevel()`** — 네 풀 전부 `ReturnAll`(비활성화) + `GridManager.ClearAll()` + `controller.ResetState()`. **파괴 안 함.**
- **`CreateLevel(data)`** — `Parse` 후:
  - 바닥: `groundPool.Get` + `RegisterGround`. **OnlyBlock이면** 게이트 여부 확인→틴트 결정→`GhostPath` 붙이고(`GetComponent` 없으면 `AddComponent`) `InitGhost` + `RegisterGhost`. **All인데 재사용된 바닥에 GhostPath가 남아 있으면** `SetPlain`으로 복구.
  - 박스: `SpawnBox(...)` + `RegisterBox`.
  - 변환장치/골: 풀에서 Get + `SnapOnGround` + 등록(프리팹 없으면 등록만).
  - `PlacePlayer(StartCell)`.
- `PlacePlayer(cell)` — 플레이어를 그 칸 월드 위치(높이 playerHeight)로 + `controller.SetStartCell`. (레벨 시작 + Undo 복원 공용)
- **박스 스폰/회수(전 게임 공용)**: `SpawnBox(pos, color, isPath)` = 풀 Get → `Box.Init` → `SnapOnGround`. `ReleaseBox(box)` = 풀 Release. `ReturnAllBoxes()` = 풀 ReturnAll(Undo 복원 전 정리).
- `CellToWorld(cell)` = `(cell.x*gap, 0, cell.y*gap)`. (public — Undo가 복원 위치 계산에 씀)

> 박스 생명주기가 **여기 한 곳**에 모여 있다: 레벨 박스 생성, 놓은 길 박스 생성, 집기 회수, 리셋/Undo 회수 전부 `boxPool` 경유 → 풀 정합성 유지.

---

# 부록 A. 대표 시나리오 흐름

**집기 → 색 게이트에 놓기 → 골 도달**
1. 마우스로 박스 칸 겨냥 → `GetActionType`=PickUp → 마커 노랑. 좌클릭.
2. `PickUp`: **스냅샷** → `RemoveBox` + `bucket.Push(색)` + `ReleaseBox`(박스 비활성화).
3. 게이트 칸 겨냥, 우클릭 홀드: `CanPlace`가 `PeekColor()==게이트색` 확인 → 참이면 마커 파랑. 뗌.
4. `Place`: **스냅샷** → `Take()` → 고스트라 `Solidify(색)`(트윈) + `RegisterFilledPath`. 게이트가 그 색으로 채워지고 걷기 가능.
5. 채워진 칸 겨냥 → `GetActionType`=Move. 좌클릭 → `Move`(**스냅샷**) → 완료 시 `NotifyPlayerReached`. 골이면 `IsCleared` + 딜레이 후 `LoadNext`.

**되돌리기(Z)**
- pop한 스냅샷으로: 버킷 Rebuild → 박스 전부 풀 회수 후 스냅샷대로 재스폰 → 고스트 채움/반투명 재설정 → 플레이어 위치 복원. 한 번에 "그 액션 직전"으로.

# 부록 B. 자주 실수하는 지점

- **`groundGap`(LevelLoader) == `tileGap`(MouseSelector)** 이어야 마커와 이동 좌표가 맞는다(현재 1.25).
- **`PlacementUtil.GroundTopY=0.5`** 는 바닥 프리팹(스케일1 큐브 @ y=0) 가정. 바닥 바꾸면 같이 조정.
- 색 반영은 `material.color` — **URP면 `_BaseColor`** 로 교체 필요(Box/BucketElement/GhostPath/LevelLoader 게이트 틴트).
- 씬에 매니저 3종(GridManager/GameManager/UndoManager)과 인스펙터 참조가 안 맞으면 로드 실패/NRE. 레벨 에셋은 **GameManager.levels**에 넣는다(LevelLoader 아님).
