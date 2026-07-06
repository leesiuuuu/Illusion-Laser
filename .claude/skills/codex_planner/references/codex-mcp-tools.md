# Codex MCP 툴 레퍼런스 (Unity C# 기준)

## 연결 방법

### 공식: Codex CLI를 MCP 서버로
```bash
# 설치
npm install -g @openai/codex

# Claude Code .mcp.json에 추가
{
  "mcpServers": {
    "codex": {
      "command": "codex",
      "args": ["mcp", "serve"]
    }
  }
}
```

### 서드파티: codex-mcp-server
```bash
# https://github.com/tuannvm/codex-mcp-server
npm install -g codex-mcp-server

# Claude Code .mcp.json에 추가
{
  "mcpServers": {
    "codex": {
      "command": "codex-mcp-server",
      "env": {
        "OPENAI_API_KEY": "<your-key>"
      }
    }
  }
}
```

---

## 툴 목록

### `codex` — 새 세션 시작
| 파라미터 | 타입 | 설명 |
|---------|------|------|
| `prompt` | string (필수) | Codex에게 전달할 작업 지시 |
| `model` | string | 사용할 모델 (기본: `o4-mini`) |
| `sessionId` | string | 세션 식별자 (같은 ID면 컨텍스트 공유) |
| `fullAuto` | boolean | true면 승인 없이 자동 실행 |
| `sandbox` | string | 샌드박스 모드 (`workspace-write` 등) |

**응답에서 중요한 필드:**
- `structuredContent.threadId` — 다음 `codex-reply` 호출에 사용

### `codex-reply` — 기존 세션 이어서
| 파라미터 | 타입 | 설명 |
|---------|------|------|
| `threadId` | string (필수) | 이전 응답의 threadId |
| `prompt` | string (필수) | 후속 지시 |

### `review` (codex-mcp-server 전용)
```
review(base="main")           # PR 변경사항 리뷰
review(uncommitted=true)      # 커밋 안된 변경사항 리뷰
```

---

## 모델 선택 가이드

| 작업 유형 | 권장 모델 |
|----------|----------|
| 단순 MonoBehaviour, 유틸 클래스 | `o4-mini` |
| 복잡한 시스템 (AI, 물리, 네트워크) | `o3` |
| 아키텍처 설계 | `o3` + `reasoningEffort: "high"` |
| 빠른 반복/프로토타입 | `o4-mini` |

---

## Unity C# 프롬프트 패턴

### MonoBehaviour 컴포넌트
```
"Unity C# {파일명}.cs 작성.
MonoBehaviour 상속.
[SerializeField] 필드: {필드 목록}.
메서드: {메서드 시그니처 목록}.
{추가 조건 (예: Start에서 초기화, Update에서 입력 처리 등)}"
```

### ScriptableObject 데이터
```
"Unity C# {파일명}.cs 작성.
ScriptableObject 상속.
[CreateAssetMenu(menuName='...')] 어트리뷰트 포함.
필드: {필드 목록 (타입 명시)}"
```

### 싱글톤 매니저
```
"Unity C# {파일명}.cs 작성.
MonoBehaviour 싱글톤 패턴 (DontDestroyOnLoad 포함).
public static {ClassName} Instance.
{기능 메서드 목록}"
```

### 인터페이스 기반 시스템
```
"Unity C# {인터페이스명}.cs 작성.
메서드: {시그니처}.
이후 {구현클래스명}.cs에서 이 인터페이스 구현 예정"
```

---

## 세션 전략

### 연관 파일은 같은 세션 (컨텍스트 공유)
```
# 1단계: 인터페이스 정의
codex(prompt="IDamageable.cs 작성...", sessionId="combat-system")
# threadId: "thread-abc"

# 2단계: 인터페이스를 구현하는 클래스 (IDamageable 알고 있음)
codex-reply(threadId="thread-abc", prompt="Health.cs 작성, IDamageable 구현...")

# 3단계: Health 사용하는 클래스
codex-reply(threadId="thread-abc", prompt="Enemy.cs 작성, Health 컴포넌트 GetComponent로 참조...")
```

### 독립 유틸은 새 세션
```
# 별도 유틸 (다른 시스템과 독립적)
codex(prompt="MathExtensions.cs 작성. Vector3 유틸 메서드들...", sessionId="utils")
```

---

## Unity 특화 주의사항

| 상황 | Codex 지시 방법 |
|------|---------------|
| UI (uGUI) | "TextMeshProUGUI, Button, Image 사용. UnityEngine.UI 네임스페이스" |
| 물리 | "Rigidbody/Rigidbody2D. FixedUpdate에서 처리" |
| 코루틴 | "IEnumerator + StartCoroutine 패턴으로 작성" |
| 이벤트 | "UnityEvent 또는 C# event Action 사용" |
| 에디터 확장 | "Editor 폴더 내 CustomEditor 어트리뷰트 사용" |
| 어드레서블 | "Addressables.LoadAssetAsync<T> 비동기 로딩" |

---

## 오류 대응

| 오류 상황 | 대응 |
|---------|------|
| 네임스페이스 누락 | `codex-reply`로 "using UnityEngine.UI 등 필요한 네임스페이스 추가해줘" |
| GetComponent 남용 | `codex-reply`로 "[SerializeField]로 Inspector 직접 할당 방식으로 변경해줘" |
| 인터페이스 불일치 | `codex-reply`로 구체적인 시그니처 재지정 |
| Update 과부하 | `codex-reply`로 "이벤트 기반으로 리팩토링해줘" |