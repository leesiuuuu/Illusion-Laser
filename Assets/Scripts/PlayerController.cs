using DG.Tweening;
using Unity.VisualScripting;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private Vector2Int startPosition;
    [SerializeField] private TileHighlighter tileHighlighter;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private BlockPocket blockPocket;

    [Header("Movement Settings")]
    [SerializeField] private float switchMargin = 0.15f;        // 경계 사이에서 떨림을 막아주는 임계값
    [SerializeField] private float jumpHeight = 0.5f;           // 점프 높이
    [SerializeField] private float jumpDuration = 0.25f;        // 점프 지속 시간

    // 타일 좌표계의 현재 위치를 저장하는 변수
    private Vector2Int currentPosition;

    // 현재 바라보는 방향을 저장하는 변수
    private Vector2Int currentDir;
    private GridManager grid;

    private bool isAnimating = false;

    private SpriteRenderer spriteRenderer;

    private static readonly Vector2Int[] directions = new Vector2Int[]
    {
        Vector2Int.up,      // Up
        Vector2Int.right,   // Right
        Vector2Int.down,    // Down
        Vector2Int.left     // Left
    };

    private void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void Start()
    {
        grid = GridManager.Instance;

        currentPosition = startPosition;
        transform.position = grid.GetWorldPos(currentPosition);
        UpdateSortingOrder(currentPosition);
    }

    // 셀 Y 기준으로 렌더 순서 갱신. 점프 위치가 아니라 논리적 셀로 계산해 hop 중 튐 방지
    private void UpdateSortingOrder(Vector2Int cell)
    {
        if (spriteRenderer != null)
            spriteRenderer.sortingOrder = grid.GetSortingOrder(cell);
    }

    // Update is called once per frame
    void Update()
    {
        if (isAnimating) return;

        Vector2Int target = ResolveTargetCell();
        ActionType actionType = Classify(target);

        if (tileHighlighter != null)
        {
            tileHighlighter.HighlightTile(target, actionType);
        }

        if (Input.GetMouseButtonDown(0))
        {
            Execute(target, actionType);
        }


        if (Input.GetKeyDown(KeyCode.Q))
            TryDeploy(target, blockPocket.PopLeft);
        //if (Input.GetKeyDown(KeyCode.E))
        //    TryDeploy(target, blockPocket.PopRight);
    }

    // 칸을 먼저 검사함, 이후 배치 가능할 때만 주머니에서 꺼낸다
    private void TryDeploy(Vector2Int cell, System.Func<GridObject> pop)
    {
        if (!grid.HasTileAt(cell) || grid.IsCellOccupied(cell)) return;  // 맵 밖 or 점유됨

        GridObject block = pop();
        if (block == null) return;   // 주머니가 비었음
        block.Deploy(cell);
    }

    private void Execute(Vector2Int target, ActionType actionType)
    {
        switch (actionType)
        {
            case ActionType.Move:
                currentPosition = target;
                UpdateSortingOrder(target);   // 목적지 줄 기준으로 미리 확정
                transform.DOJump(grid.GetWorldPos(target), jumpHeight, 1, jumpDuration)
                    .OnStart(() => isAnimating = true)
                    .OnComplete(() => isAnimating = false);
                break;
            case ActionType.PickUp:
                GridObject obj = grid.GetObjectAt(target);
                if (obj != null)
                {
                    obj.RemoveFromGrid();
                    obj.gameObject.SetActive(false);
                    blockPocket.Push(obj);
                }
                break;
        }
    }

    private ActionType Classify(Vector2Int cell)
    {
        GridObject obj = grid.GetObjectAt(cell);
        if(!grid.HasTileAt(cell)) return ActionType.Invalid;

        if (obj == null) return ActionType.Move;
        else return ActionType.PickUp;
    }

    private Vector2Int ResolveTargetCell()
    {
        Vector2Int origin = grid.GetCellPos(transform.position);
        Vector3 originWorld = grid.GetWorldPos(origin);

        Vector2 face = playerMovement.FaceDir;

        // face 백터의 길이가 거의 0일때 정규화를 진행
        if (face.sqrMagnitude > 1e-6f) face = face.normalized;

        Vector2Int bestDir = directions[0];

        float bestDot = float.NegativeInfinity;
        float currentDot = float.NegativeInfinity;

        // 마우스 방향과 가장 잘 맞는 방향을 찾기
        // 각 방향마다 맞는 dot을 계산
        foreach(Vector2Int dir in directions)
        {
            Vector2 toCell = ((Vector2)(grid.GetWorldPos(origin + dir) - originWorld)).normalized;
            float dot = Vector2.Dot(face, toCell);

            if (dir == currentDir) currentDot = dot;
            if (dot > bestDot)
            {
                bestDot = dot;
                bestDir = dir;
            }
        }

        if (bestDir != currentDir && bestDot > currentDot + switchMargin)
            currentDir = bestDir;

        return origin + currentDir;
    }

}
