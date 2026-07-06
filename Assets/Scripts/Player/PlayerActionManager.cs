using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
public class PlayerActionManager : MonoBehaviour
{
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private TileHighlighter highlighter;
    [SerializeField] private float switchMargin = 0.15f;

    private GridManager grid;
    private Vector2Int currentDir = Vector2Int.right;

    private static readonly Vector2Int[] Dirs =
    {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right,
        new Vector2Int(1, 1), new Vector2Int(1, -1),
        new Vector2Int(-1, 1), new Vector2Int(-1, -1)
    };

    private void Awake()
    {
        if (movement == null) movement = GetComponent<PlayerMovement>();
    }

    private void Start()
    {
        grid = GridManager.Instance;
    }

    private void Update()
    {
        Vector2Int target = ResolveTargetCell();
        ActionType action = Classify(target);

        if (highlighter != null)
            highlighter.HighlightTile(grid.CellToWorld(target), action);

        if (Input.GetMouseButtonDown(0))
            Execute(target, action);
    }

    private Vector2Int ResolveTargetCell()
    {
        Vector2Int origin = grid.WorldToCell(transform.position);
        Vector3 originWorld = grid.CellToWorld(origin);

        Vector2 face = movement.FaceDir;
        if (face.sqrMagnitude > 1e-6f) face = face.normalized;

        Vector2Int bestDir = Dirs[0];
        float bestDot = float.NegativeInfinity;
        float currentDot = float.NegativeInfinity;

        foreach (Vector2Int dir in Dirs)
        {
            Vector2 toCell = ((Vector2)(grid.CellToWorld(origin + dir) - originWorld)).normalized;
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

    private ActionType Classify(Vector2Int cell)
    {
        IGridObject obj = grid.GetAt(cell);
        if (obj == null) return ActionType.Move;
        if (obj is IPickable) return ActionType.PickUp;
        return ActionType.NotVaild;
    }

    private void Execute(Vector2Int cell, ActionType action)
    {
        switch (action)
        {
            case ActionType.Move:
                transform.position = grid.CellToWorld(cell);
                break;
            case ActionType.PickUp:
                PickUp(cell);
                break;
        }
    }

    private void PickUp(Vector2Int cell)
    {
        if (!(grid.GetAt(cell) is IPickable pickable)) return;

        Block block = pickable.Pick();
        grid.Remove(cell);
        block.gameObject.SetActive(false);
    }
}
