using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private Tilemap boxTilemap;

    private Grid grid;
    private readonly Dictionary<Vector2Int, IGridObject> cells =
        new Dictionary<Vector2Int, IGridObject>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (grid == null) grid = GetComponent<Grid>();
    }

    /// <summary>월드 좌표를 셀 좌표로. 등각 역변환은 Unity Grid가 처리한다.</summary>
    public Vector2Int WorldToCell(Vector3 world)
    {
        Vector3Int c = grid.WorldToCell(world);
        return new Vector2Int(c.x, c.y);
    }

    /// <summary>셀 좌표를 셀 '중심'의 월드 좌표로. 오브젝트 배치·이동 목표에 사용한다.</summary>
    public Vector3 CellToWorld(Vector2Int cell)
    {
        return grid.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0));
    }

    /// <summary>해당 셀의 점유 오브젝트. 없으면 null.</summary>
    public IGridObject GetAt(Vector2Int cell)
        => cells.TryGetValue(cell, out IGridObject obj) ? obj : null;

    public bool IsEmpty(Vector2Int cell) => !cells.ContainsKey(cell);

    public void Place(Vector2Int cell, IGridObject obj) => cells[cell] = obj;

    public void Remove(Vector2Int cell) => cells.Remove(cell);
}
