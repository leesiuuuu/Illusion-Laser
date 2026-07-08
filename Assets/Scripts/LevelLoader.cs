using System.Collections.Generic;
using UnityEngine;

public class LevelLoader : MonoBehaviour
{
    [SerializeField] private PlayerController playerController;
    [SerializeField] private BlockPocket blockPocket;

    [Header("Prefabs")]
    [SerializeField] private GameObject blockPrefab;
    [SerializeField] private GameObject switchPrefab;

    [Header("테스트")]
    [SerializeField] private LevelData startLevel;   // Play 시 자동 로드할 레벨 (인스펙터에서 할당)

    // 이전 레벨에서 생성한 오브젝트들
    private readonly List<GameObject> spawned = new();

    private void Start()
    {
        if (startLevel != null) LoadLevel(startLevel);
    }

    [ContextMenu("Load Test Level")]
    private void LoadTestLevel() => LoadLevel(startLevel);

    public void LoadLevel(LevelData data)
    {
        if (data == null)
        {
            Debug.LogWarning("레벨 데이터가 할당되지 않았습니다!");
            return;
        }

        // 레벨 데이터 파싱
        ParsedLevel parsedLevel = LevelParser.Parse(data.FloorMap, data.EntityMap, data.basicCapacity);
        ClearPrevious();

        // 순차적으로 생성
        foreach(Vector2Int cell in parsedLevel.GroundCells)
        {
            // 바닥 생성
            GridManager.Instance.SetTile(TileType.Ground, cell);
        }

        // 길 타일 생성 (바닥 위에 덮어씀)
        foreach (Vector2Int cell in parsedLevel.RoadCells)
        {
            GridManager.Instance.SetTile(TileType.Road, cell);
        }

        // 목표 지점 타일 생성
        GridManager.Instance.SetTile(TileType.Goal, parsedLevel.GoalCell);

        // 오브젝트 생성
        foreach(var (cell, type) in parsedLevel.Objects)
        {
            SpawnObject(cell, type);
        }

        // 순서-길: 요구 색 구멍 등록 + 고스트 표시
        foreach (var (cell, type) in parsedLevel.RequiredCells)
        {
            GameObject ghost = CreateGhost(cell, type);
            GridManager.Instance.SetRequirement(cell, type, ghost);
        }

        // 플레이어 시작 위치 설정
        playerController.SetStart(parsedLevel.PlayerStart);

        // 최대 보유량 설정
        blockPocket.ResetCapacity(parsedLevel.Capacity);

        // 레벨 매니저에 목표 등록 (클리어 판정용)
        LevelManager.SetGoal(parsedLevel.GoalCell);
    }

    private void ClearPrevious()
    {
        foreach (GameObject go in spawned)
            if (go != null) Destroy(go);
        spawned.Clear();

        GridManager.Instance.ClearAll();
    }

    private void SpawnObject(Vector2Int cell, char type)
    {
        if (type == '%')
        {
            Spawn(switchPrefab, cell);
            return;
        }

        // 블록: 문자로 타입 지정 (B=무타입, 1~4=색). Start()가 색을 칠하기 전에 타입 주입
        if (TryGetBlockType(type, out BlockType blockType))
        {
            GameObject go = Spawn(blockPrefab, cell);
            if (go != null) go.GetComponent<GridObject>()?.SetType(blockType);
        }
    }

    private GameObject Spawn(GameObject prefab, Vector2Int cell)
    {
        if (prefab == null)
        {
            Debug.LogWarning($"[LevelLoader] 프리팹이 할당되지 않아 {cell} 스폰을 건너뜀");
            return null;
        }

        Vector3 worldPos = GridManager.Instance.GetWorldPos(cell);
        GameObject go = Instantiate(prefab, worldPos, Quaternion.identity);
        go.GetComponent<GridObject>()?.PlaceAt(cell);
        spawned.Add(go);
        return go;
    }

    // 요구 구멍 위에 반투명 색 마커 생성. 블록 프리팹을 재활용하되 GridObject를 꺼 등록/자동색칠을 막는다(순수 시각용)
    private GameObject CreateGhost(Vector2Int cell, BlockType type)
    {
        if (blockPrefab == null) return null;

        Vector3 worldPos = GridManager.Instance.GetWorldPos(cell);
        GameObject go = Instantiate(blockPrefab, worldPos, Quaternion.identity);
        go.name = $"Ghost_{cell.x}_{cell.y}";

        // 격자 등록/색칠(Start)을 막아 점유물로 안 잡히게 함
        GridObject gridObj = go.GetComponent<GridObject>();
        if (gridObj != null) gridObj.enabled = false;

        SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            Color c = BlockPalette.ColorOf(type);
            c.a = 0.4f;
            sr.color = c;
        }
        return go;
    }

    // 엔티티 문자를 블록 타입으로 변환. 블록 문자가 아니면 false
    private static bool TryGetBlockType(char c, out BlockType type)
    {
        type = c switch
        {
            '1' => BlockType.Red,
            '2' => BlockType.Green,
            '3' => BlockType.Blue,
            '4' => BlockType.Yellow,
            _   => BlockType.None,
        };
        return c is 'B' or '1' or '2' or '3' or '4';
    }
}

// 레벨 데이터를 파싱한 데이터 저장
public class ParsedLevel
{
    public HashSet<Vector2Int> GroundCells = new();
    public HashSet<Vector2Int> RoadCells = new();
    public List<(Vector2Int cell, BlockType type)> RequiredCells = new();   // 순서-길: 요구 색 구멍
    public List<(Vector2Int cell, char type)> Objects = new();
    public Vector2Int PlayerStart;
    public Vector2Int GoalCell;
    public int Capacity;
}

// 레벨 데이터를 문자열로부터 파싱하는 클래스
public static class LevelParser
{
    public static ParsedLevel Parse(string floorMap, string entityMap, int capacity)
    {
        var result = new ParsedLevel { Capacity = capacity };

        string[] floorLines = SplitLines(floorMap, out int floorHeight);
        string[] entityLines = SplitLines(entityMap, out int entityHeight);

        // 두 레이어를 같은 좌표계에 정렬하기 위해 공유 높이 사용 (아래 정렬)
        int height = Mathf.Max(floorHeight, entityHeight);

        // 바닥 레이어의 종류 결정
        for (int row = 0; row < floorHeight; row++)
        {
            string line = floorLines[row];
            for (int col = 0; col < line.Length; col++)
            {
                char c = line[col];
                if (c == '.' || c == ' ') continue;   // 구멍/여백은 바닥 없음

                Vector2Int cell = new Vector2Int(col, height - 1 - row);
                switch (c)
                {
                    case '#':
                        result.GroundCells.Add(cell);
                        break;
                    case 'R':
                        result.RoadCells.Add(cell);
                        break;
                    case '1':
                    case '2':
                    case '3':
                    case '4':
                        // 요구 색 구멍: 바닥은 없음(cells에 안 들어감), 요구 색만 등록
                        result.RequiredCells.Add((cell, DigitToType(c)));
                        break;
                    default:
                        Debug.LogWarning($"[LevelParser] 바닥 레이어 알 수 없는 문자 '{c}' : ({col},{row})");
                        break;
                }
            }
        }

        // 바닥 위에 놓이는 마커/오브젝트(엔티티들)
        bool hasPlayer = false, hasGoal = false;
        for (int row = 0; row < entityHeight; row++)
        {
            string line = entityLines[row];
            for (int col = 0; col < line.Length; col++)
            {
                char c = line[col];
                if (c == '.' || c == ' ') continue;   // 없음

                Vector2Int cell = new Vector2Int(col, height - 1 - row);

                // 엔티티가 바닥에 있는지 확인
                if (!result.GroundCells.Contains(cell) && !result.RoadCells.Contains(cell))
                    Debug.LogWarning($"[LevelParser] 바닥 없는 칸에 엔티티 '{c}' : ({col},{row})");

                switch (c)
                {
                    case 'B':
                    case '1':
                    case '2':
                    case '3':
                    case '4':
                    case '%':
                        result.Objects.Add((cell, c));
                        break;
                    case 'P':
                        result.PlayerStart = cell;
                        hasPlayer = true;
                        break;
                    case 'G':
                        result.GoalCell = cell;
                        hasGoal = true;
                        break;
                    default:
                        Debug.LogWarning($"[LevelParser] 엔티티 레이어 알 수 없는 문자 '{c}' : ({col},{row})");
                        break;
                }
            }
        }

        if (!hasPlayer) Debug.LogError("[LevelParser] 시작점 P가 없음");
        if (!hasGoal) Debug.LogError("[LevelParser] 목표 G가 없음");

        return result;
    }

    // 바닥/엔티티 색 숫자를 BlockType으로 변환 (1=Red, 2=Green, 3=Blue, 4=Yellow)
    private static BlockType DigitToType(char c) => c switch
    {
        '1' => BlockType.Red,
        '2' => BlockType.Green,
        '3' => BlockType.Blue,
        '4' => BlockType.Yellow,
        _   => BlockType.None,
    };

    // 개행 통일 후 줄 배열로 분리, 빈 줄을 제외한 실제 높이를 out으로 반환
    private static string[] SplitLines(string map, out int height)
    {
        map = (map ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n");
        string[] lines = map.Split('\n');

        int h = lines.Length;
        while (h > 0 && string.IsNullOrWhiteSpace(lines[h - 1])) h--;
        height = h;
        return lines;
    }
}