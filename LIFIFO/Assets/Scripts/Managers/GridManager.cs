using System.Collections.Generic;
using UnityEngine;

// 박스를 가지고 있는 셀의 정보와 셀의 데이터를 불러올 수 있는 클래스
public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    private readonly Dictionary<Vector2Int, GroundType> grounds = new();
    private readonly Dictionary<Vector2Int, Box> boxes = new();
    private readonly HashSet<Vector2Int> converters = new();
    private readonly HashSet<Vector2Int> goals = new();
    private readonly Dictionary<Vector2Int, ElementColor> colorGates = new();
    private readonly Dictionary<Vector2Int, GhostPath> ghostPaths = new();
    private readonly Dictionary<Vector2Int, ElementColor> filledPaths = new();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Debug.Log("인스턴스 중복 확인, 해당 오브젝트를 삭제합니다.");
            Destroy(gameObject);
        }
    }

    // 좌클릭 판정: 이동/집기/변환. (Place는 우클릭+박스 소지로 분리됨)
    public ActionType GetActionType(Vector2Int cell)
    {
        if (!grounds.TryGetValue(cell, out GroundType groundType))
            return ActionType.Invaild;

        if (converters.Contains(cell))
            return ActionType.Convert;

        // 박스가 있으면 (원래 박스든 놓은 박스든) 집기. 놓은 박스도 다시 주울 수 있다.
        if (boxes.ContainsKey(cell))
            return ActionType.PickUp;

        // 박스로 채워진 고스트 길 = 걷기 가능.
        if (filledPaths.ContainsKey(cell))
            return ActionType.Move;

        // 일반 바닥만 이동 가능. OnlyBlock 빈칸(아직 안 채운 고스트 길)은 좌클릭 이동 불가.
        return groundType == GroundType.All
            ? ActionType.Move
            : ActionType.Invaild;
    }

    // 박스를 놓을 수 있는 칸인가 = 바닥 있고 박스/변환장치 없고, 이미 채워진 고스트 길도 아님
    public bool IsPlaceable(Vector2Int cell)
        => grounds.ContainsKey(cell) && !boxes.ContainsKey(cell) && !converters.Contains(cell) && !filledPaths.ContainsKey(cell);


    public void RegisterGround(Vector2Int cell, GroundType type) => grounds[cell] = type;

    public void RegisterBox(Vector2Int cell, Box box) => boxes[cell] = box;

    public void RegisterConverter(Vector2Int cell) => converters.Add(cell);

    public void RegisterGoal(Vector2Int cell) => goals.Add(cell);

    // 승리 판정용: 이 칸이 목표 칸인가
    public bool IsGoal(Vector2Int cell) => goals.Contains(cell);

    public void RegisterColorGate(Vector2Int cell, ElementColor color) => colorGates[cell] = color;

    // 색 게이트면 요구 색을 반환. 색 제약이 없는 칸이면 false.
    public bool TryGetColorGate(Vector2Int cell, out ElementColor color) => colorGates.TryGetValue(cell, out color);

    public void RegisterGhost(Vector2Int cell, GhostPath ghost) => ghostPaths[cell] = ghost;

    // 이 칸이 고스트 길이면 그 타일을 반환.
    public bool TryGetGhost(Vector2Int cell, out GhostPath ghost) => ghostPaths.TryGetValue(cell, out ghost);

    // 고스트 길을 박스로 채워 걷기 가능 상태로 표시 (+ 채운 색 기록).
    public void RegisterFilledPath(Vector2Int cell, ElementColor color) => filledPaths[cell] = color;

    // 되돌리기(Undo) 캡처/복원용 접근자
    public IReadOnlyDictionary<Vector2Int, Box> Boxes => boxes;
    public IReadOnlyDictionary<Vector2Int, ElementColor> FilledPaths => filledPaths;
    public IReadOnlyDictionary<Vector2Int, GhostPath> GhostPaths => ghostPaths;

    // 디버그 오버레이용 읽기 전용 접근자 (상태 소유는 그대로 GridManager)
    public IReadOnlyDictionary<Vector2Int, GroundType> Grounds => grounds;
    public IReadOnlyCollection<Vector2Int> Converters => converters;
    public IReadOnlyCollection<Vector2Int> Goals => goals;
    public IReadOnlyDictionary<Vector2Int, ElementColor> ColorGates => colorGates;

    // 동적 상태만 비운다 (박스/채운 고스트). 정적(바닥·골·변환장치·색게이트·고스트타일)은 유지.
    public void ClearDynamic()
    {
        boxes.Clear();
        filledPaths.Clear();
    }

    public bool TryGetBox(Vector2Int cell, out Box box) => boxes.TryGetValue(cell, out box);

    public void RemoveBox(Vector2Int cell) => boxes.Remove(cell);

    // 모든 셀 상태를 비운다 (레벨 재시작/전환 시). 월드 오브젝트 파괴는 LevelLoader가 담당.
    public void ClearAll()
    {
        grounds.Clear();
        boxes.Clear();
        converters.Clear();
        goals.Clear();
        colorGates.Clear();
        ghostPaths.Clear();
        filledPaths.Clear();
    }
}
