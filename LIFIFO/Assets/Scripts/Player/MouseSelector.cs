using UnityEngine;
using UnityEngine.EventSystems;

public class MouseSelector : MonoBehaviour
{
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Transform player;
    [SerializeField] private float tileGap = 1.25f;
    [SerializeField] private float markerHeight = 0.5f;   // 바닥 위 마커 표시 높이
    [SerializeField] private PlayerActionController actionController;

    [Header("마커 색")]
    [SerializeField] private MeshRenderer markerRenderer;
    [SerializeField] private Color moveColor = Color.green;
    [SerializeField] private Color pickUpColor = Color.yellow;
    [SerializeField] private Color convertColor = Color.magenta;
    [SerializeField] private Color invaildColor = Color.gray;
    [SerializeField] private Color holdColor = Color.blue;   // 우클릭 Place 홀드 중 색

    private readonly Vector2Int[] directions =
    {
        Vector2Int.left,
        Vector2Int.right,
        Vector2Int.up,
        Vector2Int.down,
    };

    private Vector2Int targetCell;
    private ActionType currentAction;
    private bool isPlacing;                                  // 우클릭 Place 홀드 중인지
    private Color lastColor = new Color(-1, -1, -1, -1);     // 첫 프레임에 무조건 갱신되게

    private void Update()
    {
        // 이동 중엔 마커 숨기고 판정/클릭도 멈춤
        if (actionController.IsMoving)
        {
            markerRenderer.enabled = false;
            isPlacing = false;
            return;
        }
        markerRenderer.enabled = true;

        TileMovement();
        HandleInput();
        ApplyMarkerColor();
    }

    private void HandleInput()
    {
        // UI(버튼 등)·디버그 패널 위를 가리키는 클릭은 게임 입력으로 처리하지 않는다(클릭 새어나감 방지)
        bool overUI = (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                      || DebugOverlayUI.IsMouseOverPanel;

        // 좌클릭: Move/PickUp 즉시 실행
        if (Input.GetMouseButtonDown(0) && !overUI && currentAction != ActionType.Invaild)
            actionController.RequestAction(targetCell, transform.position);

        // 우클릭 누름: 놓을 수 있으면 홀드 시작
        if (Input.GetMouseButtonDown(1) && !overUI && actionController.CanPlace(targetCell))
            isPlacing = true;

        // 우클릭 뗌: 홀드 중이고 여전히 놓을 수 있으면 놓기 실행
        if (Input.GetMouseButtonUp(1))
        {
            if (isPlacing && actionController.CanPlace(targetCell))
                actionController.RequestPlace(targetCell, transform.position);

            isPlacing = false;
        }
    }

    private void TileMovement()
    {
        Plane ground = new Plane(Vector3.up, player.position);
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

        if (ground.Raycast(ray, out float dist))
        {
            Vector3 hit = ray.GetPoint(dist);

            Vector3 flat = hit - player.position;
            Vector2 dir = new Vector2(flat.x, flat.z);

            Vector2Int best = directions[0];
            float bestDot = float.NegativeInfinity;

            foreach (var d in directions)
            {
                float dot = Vector2.Dot(dir, d);   // d가 Vector2Int라 자동 형변환됨
                if (dot > bestDot)
                {
                    bestDot = dot;
                    best = d;
                }
            }

            // 대상 칸과 그 칸에서 가능한 행동 판정 (click에서 이 값을 씀)
            targetCell = actionController.CurrentCell + best;
            currentAction = GridManager.Instance.GetActionType(targetCell);

            Vector3 result = new Vector3(
                player.position.x + best.x * tileGap,
                markerHeight,
                player.position.z + best.y * tileGap
            );
            transform.position = result;
        }
    }

    private void ApplyMarkerColor()
    {
        // 우클릭 홀드 중이고 여전히 놓을 수 있으면 홀드 색, 아니면 액션별 색
        Color target = (isPlacing && actionController.CanPlace(targetCell))
            ? holdColor
            : currentAction switch
            {
                ActionType.Move => moveColor,
                ActionType.PickUp => pickUpColor,
                ActionType.Convert => convertColor,
                _ => invaildColor,   // Invaild
            };

        if (target == lastColor) return;   // 바뀔 때만 갱신
        lastColor = target;
        markerRenderer.material.color = target;
    }
}