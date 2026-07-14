using System.Collections.Generic;
using UnityEngine;

// 한 액션 직전 상태를 스냅샷으로 쌓아두고, Z키로 무제한 되돌린다.
// 복원은 기존 풀링·SpawnBox·고스트 API를 재사용해 '동적 상태만' 재구성한다.
public class UndoManager : MonoBehaviour
{
    public static UndoManager Instance { get; private set; }

    [SerializeField] private LevelLoader levelLoader;
    [SerializeField] private PlayerActionController controller;
    [SerializeField] private PlayerBucket bucket;
    [SerializeField] private KeyCode undoKey = KeyCode.Z;

    private readonly Stack<GameStateSnapshot> history = new();

    public bool CanUndo => history.Count > 0;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Debug.Log("UndoManager 인스턴스 중복 확인, 해당 오브젝트를 삭제합니다.");
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(undoKey))
            Undo();
    }

    // 레벨 로드/재시작 시 호출 (레벨 간 되돌리기 없음)
    public void ClearHistory() => history.Clear();

    // 액션 실행 직전에 호출 → 현재 상태를 저장
    public void PushSnapshot() => history.Push(Capture());

    public void Undo()
    {
        if (history.Count == 0) return;
        if (controller.IsMoving) return;   // 이동 중엔 무시
        if (GameManager.Instance != null && GameManager.Instance.IsResolved) return;   // 승리/실패 후엔 되돌리기 대신 다음/재시작

        Restore(history.Pop());
        GameManager.Instance?.RefundMove();   // 되돌린 행동만큼 횟수 환불
    }

    // 현재 동적 상태(플레이어 칸 + 버킷 + 박스 + 채운 고스트)를 찍는다.
    private GameStateSnapshot Capture()
    {
        GridManager grid = GridManager.Instance;

        GameStateSnapshot snap = new()
        {
            playerCell = controller.CurrentCell,
            bucketMode = bucket.Mode,
            bucketColors = bucket.CaptureColors(),
            boxes = new List<BoxState>(),
            filled = new List<GhostFill>(),
        };

        foreach (var kv in grid.Boxes)
            snap.boxes.Add(new BoxState { cell = kv.Key, color = kv.Value.BoxColor, isPath = kv.Value.IsPath });

        foreach (var kv in grid.FilledPaths)
            snap.filled.Add(new GhostFill { cell = kv.Key, color = kv.Value });

        return snap;
    }

    // 스냅샷대로 상태를 되돌린다.
    private void Restore(GameStateSnapshot snap)
    {
        GridManager grid = GridManager.Instance;

        // 1) 버킷 재구성
        bucket.Rebuild(snap.bucketColors, snap.bucketMode);

        // 2) 박스: 전부 풀 회수 후 스냅샷대로 재생성
        levelLoader.ReturnAllBoxes();
        grid.ClearDynamic();            // boxes + filledPaths 비우기 (정적/고스트타일 유지)

        foreach (BoxState b in snap.boxes)
        {
            Box box = levelLoader.SpawnBox(levelLoader.CellToWorld(b.cell), b.color, b.isPath);
            grid.RegisterBox(b.cell, box);
        }

        // 3) 고스트 길: 채운 셀은 즉시 채우고, 나머지는 반투명으로 되돌림
        HashSet<Vector2Int> filledCells = new();
        foreach (GhostFill f in snap.filled)
        {
            filledCells.Add(f.cell);
            if (grid.TryGetGhost(f.cell, out GhostPath ghost))
                ghost.SolidifyInstant(f.color.ToUnityColor());
            grid.RegisterFilledPath(f.cell, f.color);
        }

        foreach (var kv in grid.GhostPaths)
            if (!filledCells.Contains(kv.Key))
                kv.Value.ShowGhost();

        // 4) 플레이어 위치
        levelLoader.PlacePlayer(snap.playerCell);
    }
}

public class GameStateSnapshot
{
    public Vector2Int playerCell;
    public BucketMode bucketMode;
    public List<ElementColor> bucketColors;
    public List<BoxState> boxes;
    public List<GhostFill> filled;
}

public struct BoxState
{
    public Vector2Int cell;
    public ElementColor color;
    public bool isPath;
}

public struct GhostFill
{
    public Vector2Int cell;
    public ElementColor color;
}
