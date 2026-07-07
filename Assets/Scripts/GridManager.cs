using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap groundTilemap;

    [Header("Rendering")]
    [SerializeField] private int sortStep = 100;   // 월드 Y → sortingOrder 변환 배율

    // 물체가 있는 칸을 저장하기 위한 딕셔너리
    public Dictionary<Vector2Int, GridObject> occupants = new Dictionary<Vector2Int, GridObject>();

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
        Vector3Int tilePos = new Vector3Int(cell.x, cell.y, 0);
        return groundTilemap.HasTile(tilePos);
    }
}
