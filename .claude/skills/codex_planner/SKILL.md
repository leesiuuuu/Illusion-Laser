---
name: codex-planner
description: Claude가 계획을 수립하고 Codex CLI(codex-plugin-cc)가 코드를 구현하는 투-에이전트 코딩 워크플로우 스킬. "코드 짜줘", "구현해줘", "만들어줘", "개발해줘", "작성해줘" 등 코드 생성 요청이 있을 때 반드시 이 스킬을 사용한다. 특히 여러 파일이나 모듈이 필요한 복잡한 구현 작업, 아키텍처 설계가 필요한 작업, 단계별 구현이 필요한 작업에서 항상 트리거된다. Claude Code에서 codex-plugin-cc가 설치된 경우 코드 생성 작업은 항상 이 스킬을 통해 처리한다.
---

# Codex Planner Skill

Claude(설계자) → Codex CLI(구현자) 구조로 코드를 생성하는 워크플로우.

**전제 조건**: Claude Code에 `codex-plugin-cc` 플러그인이 설치되어 있어야 한다.
미설치 시 사용자에게 안내:
```
/plugin marketplace add openai/codex-plugin-cc
/plugin install codex@openai-codex
/reload-plugins
/codex:setup
```

---

## 워크플로우

### Phase 1: Claude의 계획 수립

요청을 받으면 다음을 분석하고 계획을 작성한다:

1. **요구사항 분석** — 핵심 기능, 입출력, 기술 스택, 엣지 케이스 파악
2. **구현 계획 출력**:

```
## 구현 계획

### 프로젝트 구조
<파일/폴더 트리>

### 구현 단계
1. [단계명]: [설명] → 파일: <파일경로>
2. [단계명]: [설명] → 파일: <파일경로>
...

### Codex 위임 프롬프트
"<Codex에게 전달할 전체 구현 지시사항>"
```

3. **사용자 승인** 후 Phase 2 진행

---

### Phase 2: Codex에 구현 위임

계획이 확정되면 Claude Code에서 실행할 명령어를 제시한다.

#### 기본 위임 (즉시 결과 필요 시)
```
/codex:rescue <구현 지시사항>
```

#### 백그라운드 위임 (긴 작업)
```
/codex:rescue --background <구현 지시사항>
/codex:status          # 진행 상황 확인
/codex:result          # 완료 후 결과 조회
```

#### 특정 모델 지정
```
/codex:rescue --model gpt-5.4-mini <지시사항>
/codex:rescue --model spark <지시사항>   # 빠른 처리
```

**Codex 프롬프트 작성 원칙:**
- 구현할 파일 경로와 이름 명시
- 함수 시그니처, 인터페이스 구체적으로 기술
- 기술 스택 및 언어 명시
- 모듈 간 연관관계 설명
- 입출력 예시 포함

---

### Phase 3: 리뷰 및 마무리

구현 완료 후:

1. **코드 리뷰** (선택):
```
/codex:review                          # 현재 변경사항 리뷰
/codex:review --base main              # main 브랜치 기준 리뷰
/codex:adversarial-review              # 설계 비판적 검토
```

2. **수정 필요 시** — 이전 세션 이어서:
```
/codex:rescue --resume <수정 지시사항>
```

3. **결과 확인 및 실행 방법** 안내

---

## 작업 규모별 가이드

| 규모 | 방식 | 명령어 |
|------|------|--------|
| 단일 파일, 간단한 함수 | 즉시 실행 | `/codex:rescue <task>` |
| 다중 파일, 중간 복잡도 | 백그라운드 | `/codex:rescue --background <task>` |
| 대규모 리팩토링/아키텍처 | 백그라운드 + 리뷰 | rescue → status → result → review |

---

## 예시

### 예시 1: Unity 인벤토리 시스템

사용자: "Unity로 아이템 인벤토리 시스템 만들어줘"

Claude의 계획:
```
## 구현 계획

### 프로젝트 구조
Assets/Scripts/Inventory/
├── Item.cs
├── Inventory.cs
├── InventorySlot.cs
└── InventoryUI.cs

### 구현 단계
1. Item.cs: ScriptableObject 기반 아이템 정의
2. Inventory.cs: 아이템 추가/제거/조회 로직
3. InventorySlot.cs: 슬롯 UI 이벤트 처리
4. InventoryUI.cs: 슬롯 풀링 및 UI 갱신

### Codex 위임 프롬프트
"Unity C# 인벤토리 시스템 구현. Assets/Scripts/Inventory/ 경로에 4개 파일 생성:
1. Item.cs - ScriptableObject 상속, itemName/icon/maxStack/itemType 필드
2. Inventory.cs - MonoBehaviour, List<ItemStack> 관리, AddItem/RemoveItem/HasItem, UnityEvent OnInventoryChanged
3. InventorySlot.cs - IPointerClickHandler/IBeginDragHandler/IDropHandler 구현
4. InventoryUI.cs - OnInventoryChanged 구독, 슬롯 오브젝트 풀링으로 그리드 갱신"
```

Claude Code에서 실행:
```
/codex:rescue --background Unity C# 인벤토리 시스템 구현 ...
```

### 예시 2: 간단한 유틸리티

사용자: "Python CSV 파싱 유틸 만들어줘"

```
/codex:rescue utils/csv_parser.py 구현. 표준 라이브러리만 사용. parse_csv(path, delimiter=',') -> list[dict]. 인코딩 자동 감지, 빈 행 스킵, 헤더 정규화 포함.
```