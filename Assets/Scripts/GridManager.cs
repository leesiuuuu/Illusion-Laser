using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap groundTilemap;

    [Header("타일맵 목록")]
    [SerializeField] private Tile groundTile;
    [SerializeField] private Tile goalTile;
    [SerializeField] private Tile roadTile;

    [Header("렌더링")]
    [SerializeField] private int sortStep = 100;   // 월드 Y → sortingOrder 변환 배율

    // 바닥/길 칸의 상태를 저장하는 딕셔너리(타일맵은 이 데이터를 반영함)
    public Dictionary<Vector2Int, CellData> cells = new Dictionary<Vector2Int, CellData>();

    // 물체가 있는 칸을 저장하기 위한 딕셔너리
    public Dictionary<Vector2Int, GridObject> occupants = new Dictionary<Vector2Int, GridObject>();

    // 순서-길: 요구 색 구멍(cell → 요구 타입). 아직 바닥이 아니라 cells와 별도로 관리
    public Dictionary<Vector2Int, BlockType> requirements = new Dictionary<Vector2Int, BlockType>();

    // 요구 구멍 위에 띄우는 색 고스트(cell → 시각용 GameObject)
    private Dictionary<Vector2Int, GameObject> ghosts = new Dictionary<Vector2Int, GameObject>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;

            if(grid == null) grid = GetComponent<Grid>();
        }
    }

    public Vector2Int GetCellPos(Vector3 worldPos)
    {
        Vector3Int cellPos = grid.WorldToCell(worldPos);
        return new Vector2Int(cellPos.x, cellPos.y);
    }

    public Vector3 GetWorldPos(Vector2Int cellPos)
    {
        Vector3 worldPos = grid.GetCellCenterWorld(new Vector3Int(cellPos.x, cellPos.y, 0));
        return worldPos;
    }

    // 화면보다 낮을수록(아래) 앞에 그린다.
    public int GetSortingOrder(Vector2Int cellPos)
    {
        float worldY = GetWorldPos(cellPos).y;
        return Mathf.RoundToInt(-worldY * sortStep);
    }

    public bool IsCellOccupied(Vector2Int cellPos)
    {
        return occupants.ContainsKey(cellPos);
    }

    public GridObject GetObjectAt(Vector2Int cell)
    {
        if (!IsCellOccupied(cell)) return null;
        return occupants[cell];
    }

    public void Register(Vector2Int cell, GridObject obj)
    {
        if (!IsCellOccupied(cell))
        {
            occupants.Add(cell, obj);
        }
    }

    public void Unregister(Vector2Int cell)
    {
        if (IsCellOccupied(cell))
        {
            occupants.Remove(cell);
        }
    }

    public bool HasTileAt(Vector2Int cell)
    {
        return cells.ContainsKey(cell);
    }

    public CellData GetCellData(Vector2Int cell)
    {
        return cells.TryGetValue(cell, out CellData data) ? data : null;
    }

    public bool IsWalkable(Vector2Int cell)
    {
        return HasTileAt(cell) && !IsCellOccupied(cell);
    }

    public bool IsPickable(Vector2Int cell)
    {
        if (!IsCellOccupied(cell)) return false;
        GridObject obj = GetObjectAt(cell);
        return obj != null;
    }

    public bool IsLayable(Vector2Int cell)
    {
        return (!IsCellOccupied(cell) && !HasTileAt(cell));
    }

    public void SetTile(TileType type, Vector2Int cell)
    {
        // 모델을 진실 소스로 갱신 (기존 칸이면 종류만 바꾸고 요구/충족 상태는 유지)
        if (cells.TryGetValue(cell, out CellData data))
            data.floor = type;
        else
            cells[cell] = new CellData(type);

        // 타일맵은 뷰로 동기화
        TileBase tile = type switch
        {
            TileType.Road => roadTile,
            TileType.Ground => groundTile,
            TileType.Goal => goalTile
        };

        groundTilemap.SetTile(new Vector3Int(cell.x, cell.y, 0), tile);
    }

    // 구멍에 블록을 놓아 그 칸을 걸을 수 있는 길로 승격시킨다. 블록 타입은 filledType에 기록(순서-길 판정용)
    public void LayRoad(Vector2Int cell, BlockType type)
    {
        if (cells.TryGetValue(cell, out CellData data))
        {
            data.floor = TileType.Road;
            data.filledType = type;
        }
        else
        {
            cells[cell] = new CellData(TileType.Road) { filledType = type };
        }

        groundTilemap.SetTile(new Vector3Int(cell.x, cell.y, 0), roadTile);

        // 요구가 충족된 구멍이면 고스트 제거
        if (ghosts.TryGetValue(cell, out GameObject g))
        {
            if (g != null) Destroy(g);
            ghosts.Remove(cell);
        }
    }

    // 순서-길: 이 구멍이 요구하는 색을 등록하고, 시각용 고스트를 연결
    public void SetRequirement(Vector2Int cell, BlockType type, GameObject ghost)
    {
        requirements[cell] = type;
        if (ghost != null) ghosts[cell] = ghost;
    }

    // 이 칸의 요구 색. 요구 없으면 None
    public BlockType GetRequirement(Vector2Int cell)
    {
        return requirements.TryGetValue(cell, out BlockType t) ? t : BlockType.None;
    }

    public void ClearAll()
    {
        groundTilemap.ClearAllTiles();

        foreach (GameObject g in ghosts.Values)
            if (g != null) Destroy(g);
        ghosts.Clear();

        cells.Clear();
        occupants.Clear();
        requirements.Clear();
    }
}
