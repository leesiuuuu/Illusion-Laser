using System.Linq;
using System.Text;
using UnityEngine;

// 심사·디버그용 OnGUI 오버레이 (대회 §5: 퍼즐 데이터 실시간 출력 + 레벨 강제 스킵 등 치트).
// 싱글턴/플레이어 컴포넌트에서 상태를 '읽기만' 해서 그린다(상태 소유·판단은 각 매니저).
// F1로 토글. 씬의 빈 오브젝트에 이 컴포넌트만 붙이면 된다(참조는 자동 탐색).
public class DebugOverlayUI : MonoBehaviour
{
    // MouseSelector가 참조: 이 패널 위를 클릭하면 게임 입력을 무시하게 한다.
    public static bool IsMouseOverPanel { get; private set; }

    [SerializeField] private KeyCode toggleKey = KeyCode.F1;
    [SerializeField] private bool visibleOnStart = false;

    private bool visible;
    private Rect panelRect = new Rect(10, 10, 400, 660);
    private Vector2 scroll;
    private GUIStyle cellStyle;

    private PlayerBucket bucket;
    private PlayerActionController controller;

    private void Awake()
    {
        visible = visibleOnStart;
        FindRefs();
    }

    private void FindRefs()
    {
        if (bucket == null) bucket = FindObjectOfType<PlayerBucket>();
        if (controller == null) controller = FindObjectOfType<PlayerActionController>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey)) visible = !visible;

        // 패널 위 마우스 판정(게임 클릭 새어나감 방지). GUI 좌표는 상단 원점이라 y를 뒤집는다.
        if (visible)
        {
            Vector2 m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            IsMouseOverPanel = panelRect.Contains(m);
        }
        else
        {
            IsMouseOverPanel = false;
        }
    }

    private void OnGUI()
    {
        if (!visible)
        {
            GUI.Label(new Rect(10, 10, 200, 24), $"[{toggleKey}] 디버그");
            return;
        }

        if (cellStyle == null)
            cellStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fixedWidth = 16 };

        FindRefs();

        GUILayout.BeginArea(panelRect, GUI.skin.box);
        scroll = GUILayout.BeginScrollView(scroll);

        GUILayout.Label($"=== DEBUG  ([{toggleKey}] 닫기) ===");
        DrawGameState();
        GUILayout.Space(4);
        DrawBucket();
        GUILayout.Space(4);
        DrawGrid();
        GUILayout.Space(4);
        DrawCheats();

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    // ── 게임 상태 ────────────────────────────────────────────────
    private void DrawGameState()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) { GUILayout.Label("(GameManager 없음)"); return; }

        GUILayout.Label($"Stage {gm.CurrentIndex + 1} · {gm.CurrentLevelName}");
        string moves = gm.MoveLimit > 0 ? $"{gm.MovesUsed} / {gm.MoveLimit}" : $"{gm.MovesUsed} (무제한)";
        string state = gm.IsCleared ? "CLEAR" : (gm.IsFailed ? "FAIL" : "플레이 중");
        GUILayout.Label($"행동 {moves}   상태 {state}");
        if (controller != null) GUILayout.Label($"플레이어 셀 {controller.CurrentCell}");
    }

    // ── 버킷(스택/큐) ────────────────────────────────────────────
    private void DrawBucket()
    {
        GUILayout.Label("── 버킷 ──");
        if (bucket == null) { GUILayout.Label("(버킷 없음)"); return; }

        string mode = bucket.Mode == BucketMode.Stack ? "Stack (LIFO)" : "Queue (FIFO)";
        var colors = bucket.CaptureColors();

        if (colors.Count == 0)
        {
            GUILayout.Label($"모드 {mode} · 비어있음");
            return;
        }

        int peek = bucket.Mode == BucketMode.Stack ? colors.Count - 1 : 0;   // 다음에 나올 위치
        StringBuilder sb = new();
        for (int i = 0; i < colors.Count; i++)
        {
            char c = ColorLetter(colors[i]);
            sb.Append(i == peek ? $"[{c}]" : $" {c} ");
        }
        GUILayout.Label($"모드 {mode}");
        GUILayout.Label($"내용 {sb}");
        GUILayout.Label($"다음 나올 색 ▷ {ColorLetter(colors[peek])}");
    }

    // ── 그리드 덤프(2차원 배열 시각화) ───────────────────────────
    private void DrawGrid()
    {
        GUILayout.Label("── 그리드 ──");
        GridManager grid = GridManager.Instance;
        if (grid == null || grid.Grounds.Count == 0) { GUILayout.Label("(그리드 없음)"); return; }

        int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        foreach (Vector2Int cell in grid.Grounds.Keys)
        {
            if (cell.x < minX) minX = cell.x;
            if (cell.x > maxX) maxX = cell.x;
            if (cell.y < minY) minY = cell.y;
            if (cell.y > maxY) maxY = cell.y;
        }

        Vector2Int player = controller != null ? controller.CurrentCell : new Vector2Int(int.MinValue, int.MinValue);

        // 첫 줄 = 위쪽(y 큰 쪽)이 되도록 y를 내림차순으로 그린다.
        for (int y = maxY; y >= minY; y--)
        {
            GUILayout.BeginHorizontal();
            for (int x = minX; x <= maxX; x++)
            {
                (string s, Color col) = CellSymbol(new Vector2Int(x, y), grid, player);
                Color prev = GUI.color;
                GUI.color = col;
                GUILayout.Label(s, cellStyle);
                GUI.color = prev;
            }
            GUILayout.EndHorizontal();
        }

        GUILayout.Label("범례: @플레이어  !골  %변환  R박스  r게이트  =길  .바닥");
    }

    // 셀 → (심볼, 색). 우선순위: 플레이어 > 골 > 변환장치 > 박스 > 채운길 > 게이트 > 바닥
    private (string, Color) CellSymbol(Vector2Int cell, GridManager grid, Vector2Int player)
    {
        if (cell == player) return ("@", Color.white);
        if (grid.Goals.Contains(cell)) return ("!", Color.green);
        if (grid.Converters.Contains(cell)) return ("%", Color.magenta);

        if (grid.Boxes.TryGetValue(cell, out Box b))
            return (ColorLetter(b.BoxColor).ToString(), b.BoxColor.ToUnityColor());

        if (grid.FilledPaths.TryGetValue(cell, out ElementColor fc))
            return ("=", fc.ToUnityColor());

        if (grid.ColorGates.TryGetValue(cell, out ElementColor gc))
            return (char.ToLower(ColorLetter(gc)).ToString(), Dim(gc.ToUnityColor()));

        if (grid.Grounds.TryGetValue(cell, out GroundType gt))
            return gt == GroundType.OnlyBlock ? ("o", Color.gray) : (".", new Color(0.55f, 0.55f, 0.55f));

        return (" ", Color.clear);
    }

    // ── 치트 ─────────────────────────────────────────────────────
    private void DrawCheats()
    {
        GUILayout.Label("── 치트 ──");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("레벨 스킵")) GameManager.Instance?.LoadNext();
        if (GUILayout.Button("재시작")) GameManager.Instance?.Restart();
        if (GUILayout.Button("되돌리기")) UndoManager.Instance?.Undo();
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("즉시 클리어")) GameManager.Instance?.DebugForceClear();
        if (GUILayout.Button("강제 실패")) GameManager.Instance?.DebugForceFail();
        GUILayout.EndHorizontal();
    }

    // ── 유틸 ─────────────────────────────────────────────────────
    private static char ColorLetter(ElementColor c) => c switch
    {
        ElementColor.Red => 'R',
        ElementColor.Blue => 'B',
        ElementColor.Yellow => 'Y',
        ElementColor.Green => 'G',
        ElementColor.Pink => 'P',
        ElementColor.Orange => 'O',
        ElementColor.Cyan => 'C',
        ElementColor.Purple => 'U',
        ElementColor.White => 'W',
        _ => '?',
    };

    private static Color Dim(Color c) => new Color(c.r * 0.55f, c.g * 0.55f, c.b * 0.55f, 1f);
}
