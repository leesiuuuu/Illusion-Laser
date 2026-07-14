using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(PlayerBucket))]
public class PlayerActionController : MonoBehaviour
{
    [SerializeField] private MouseSelector mouseSelector;
    [SerializeField] private LevelLoader levelLoader;   // 박스 스폰/회수(풀) 위임

    private PlayerMovement playerMovement;
    private PlayerBucket boxBucket;

    private bool isMoving = false;

    public bool IsMoving => isMoving;
    public bool HasBox => boxBucket.HasBox;
    public Vector2Int CurrentCell { get; private set; }

    // 지금 이 칸에 놓을 수 있나 = 박스 소지 + 놓을 수 있는 칸 (+ 색 게이트면 색 일치)
    public bool CanPlace(Vector2Int cell)
    {
        if (!boxBucket.HasBox) return false;
        if (!GridManager.Instance.IsPlaceable(cell)) return false;

        // 색 게이트 칸이면, 다음에 나올 박스 색이 요구 색과 같아야 놓을 수 있음
        if (GridManager.Instance.TryGetColorGate(cell, out ElementColor required))
            return boxBucket.PeekColor() == required;

        return true;
    }

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        boxBucket = GetComponent<PlayerBucket>();
    }

    private void Start()
    {
        if (mouseSelector == null)
        {
            Debug.LogWarning("MouseSelector가 할당되지 않았습니다!");
        }
    }

    public void SetStartCell(Vector2Int cell) => CurrentCell = cell;

    // 레벨 재시작/전환 시 플레이어 상태 초기화 (이동 중단 + 버킷 비우기)
    public void ResetState()
    {
        isMoving = false;
        playerMovement.Stop();
        boxBucket.Clear();
    }

    public void RequestAction(Vector2Int targetCell, Vector3 worldPos)
    {
        if (isMoving) return;
        if (GameManager.Instance != null && GameManager.Instance.IsResolved) return;   // 승리/실패 후 입력 차단

        switch (GridManager.Instance.GetActionType(targetCell))
        {
            case ActionType.Move:
                Move(targetCell, worldPos);
                break;
            case ActionType.PickUp:
                PickUp(targetCell);
                break;
            case ActionType.Convert:
                Convert();
                break;
            default:   // Invaild
                break;
        }
    }

    // 변환장치 상호작용: 버킷 모드 토글 (Stack ↔ Queue)
    private void Convert()
    {
        UndoManager.Instance?.PushSnapshot();   // 변환 직전 상태 저장
        GameManager.Instance?.ConsumeMove();    // 변환도 한 행동
        boxBucket.SetMode(boxBucket.Mode == BucketMode.Stack
            ? BucketMode.Queue
            : BucketMode.Stack);
        GameManager.Instance?.CheckFail();
    }

    // 우클릭 릴리즈 시 호출. 박스 소지 + 놓을 수 있는 칸일 때만 놓기.
    public void RequestPlace(Vector2Int targetCell, Vector3 worldPos)
    {
        if (isMoving) return;
        if (GameManager.Instance != null && GameManager.Instance.IsResolved) return;   // 승리/실패 후 입력 차단
        if (!CanPlace(targetCell)) return;

        Place(targetCell, worldPos);
    }

    private void Move(Vector2Int targetCell, Vector3 worldPos)
    {
        UndoManager.Instance?.PushSnapshot();   // 이동 직전 상태 저장
        GameManager.Instance?.ConsumeMove();    // 이동 한 행동 소비
        isMoving = true;
        playerMovement.MoveTo(worldPos, () =>
        {
            CurrentCell = targetCell;
            isMoving = false;
            // 도달한 칸이 목표면 클리어 (GameManager 없으면 판정 생략)
            GameManager.Instance?.NotifyPlayerReached(CurrentCell);
            GameManager.Instance?.CheckFail();   // 목표가 아니면 제한 초과 검사
        });
    }

    private void PickUp(Vector2Int targetCell)
    {
        if (!GridManager.Instance.TryGetBox(targetCell, out Box box)) return;

        UndoManager.Instance?.PushSnapshot();   // 집기 직전 상태 저장
        GameManager.Instance?.ConsumeMove();    // 집기 한 행동 소비
        GridManager.Instance.RemoveBox(targetCell);
        boxBucket.Push(box.BoxColor);      // 색만 버킷으로
        levelLoader.ReleaseBox(box);       // 월드 박스는 풀로 회수(비활성화)
        GameManager.Instance?.CheckFail();
    }

    private void Place(Vector2Int targetCell, Vector3 worldPos)
    {
        if (!boxBucket.HasBox) return;

        UndoManager.Instance?.PushSnapshot();   // 놓기 직전 상태 저장
        GameManager.Instance?.ConsumeMove();    // 놓기 한 행동 소비
        ElementColor color = boxBucket.Take();

        // 고스트 길이면: 박스 오브젝트 대신 타일을 그 색으로 자연스럽게 채워 걷게 만든다.
        if (GridManager.Instance.TryGetGhost(targetCell, out GhostPath ghost))
        {
            ghost.Solidify(color.ToUnityColor());
            GridManager.Instance.RegisterFilledPath(targetCell, color);
            GameManager.Instance?.CheckFail();
            return;
        }

        // 일반 칸: 길 박스를 풀에서 스폰 (놓은 박스는 길 = 밟고 지나감)
        Vector3 pos = new Vector3(worldPos.x, 0f, worldPos.z);
        Box box = levelLoader.SpawnBox(pos, color, isPath: true);
        GridManager.Instance.RegisterBox(targetCell, box);
        GameManager.Instance?.CheckFail();
    }
}
