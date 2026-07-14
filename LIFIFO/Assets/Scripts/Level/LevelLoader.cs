using System;
using UnityEngine;

public class LevelLoader : MonoBehaviour
{
    [SerializeField] private float groundGap = 1.25f;

    [Header("프리팹")]
    [SerializeField] private GameObject groundPrefab;
    [SerializeField] private GameObject boxPrefab;
    [SerializeField] private GameObject converterPrefab;
    [SerializeField] private GameObject goalPrefab;

    [Header("씬 참조")]
    [SerializeField] private Transform player;
    [SerializeField] private PlayerActionController controller;
    [SerializeField] private Transform levelRoot;

    [SerializeField] private float playerHeight = 1f;

    [Header("고스트 길")]
    [SerializeField] private Material ghostMaterial;                 // 반투명 머티리얼(Standard, Rendering Mode=Fade). 없으면 불투명 틴트로 폴백
    [SerializeField, Range(0f, 1f)] private float ghostAlpha = 0.35f; // 놓기 전 반투명 정도
    [SerializeField] private Color defaultGhostColor = Color.white;   // 색 게이트가 아닌 고스트 길 틴트

    // 프리팹별 재사용 풀 (파괴/생성 대신 비활성화·재사용)
    private SpawnPool groundPool;
    private SpawnPool boxPool;
    private SpawnPool converterPool;
    private SpawnPool goalPool;

    // 방금 만든 레벨(바닥 전체)의 월드 중앙. 카메라 재조준 등에서 사용.
    public Vector3 LevelCenter { get; private set; }
    // 레벨 생성이 끝나면 맵 중앙을 담아 발생 (CameraController가 구독).
    public event Action<Vector3> OnLevelBuilt;

    private void Awake()
    {
        groundPool = new SpawnPool(groundPrefab, levelRoot);
        boxPool = new SpawnPool(boxPrefab, levelRoot);
        if (converterPrefab != null) converterPool = new SpawnPool(converterPrefab, levelRoot);
        if (goalPrefab != null) goalPool = new SpawnPool(goalPrefab, levelRoot);
    }

    // 생성된 월드 오브젝트를 풀로 반납(비활성화) + 그리드/플레이어 상태 초기화 (재시작/전환용).
    public void ClearLevel()
    {
        groundPool.ReturnAll();
        boxPool.ReturnAll();
        converterPool?.ReturnAll();
        goalPool?.ReturnAll();

        GridManager.Instance.ClearAll();

        if (controller != null)
            controller.ResetState();
    }

    public void CreateLevel(LevelData data)
    {
        ParsedLevel level = new LevelParser().Parse(data);

        // 바닥 생성 + 등록
        foreach (var pair in level.Grounds)
        {
            Vector2Int cell = pair.Key;
            GroundType type = pair.Value;

            GameObject ground = groundPool.Get(CellToWorld(cell));
            GridManager.Instance.RegisterGround(cell, type);

            // OnlyBlock = 고스트 길: 박스를 놓아야 걸을 수 있는 칸. 반투명으로 표시.
            if (type == GroundType.OnlyBlock)
            {
                bool isGate = level.ColorGates.TryGetValue(cell, out ElementColor gateColor);
                if (isGate)
                    GridManager.Instance.RegisterColorGate(cell, gateColor);

                // 색 게이트면 요구 색, 아니면 기본 고스트 색으로 틴트
                Color tint = isGate ? gateColor.ToUnityColor() : defaultGhostColor;

                // 재사용된 바닥엔 이미 GhostPath가 있을 수 있음
                GhostPath ghost = ground.GetComponent<GhostPath>();
                if (ghost == null) ghost = ground.AddComponent<GhostPath>();
                ghost.InitGhost(ghostMaterial, tint, ghostAlpha);
                GridManager.Instance.RegisterGhost(cell, ghost);
            }
            else if (ground.TryGetComponent(out GhostPath oldGhost))
            {
                // 재사용된 바닥이 이전엔 고스트였다면 일반 바닥 모습으로 복귀
                oldGhost.SetPlain();
            }
        }

        // 박스 생성 + 등록 (바닥 윗면에 스냅)
        foreach (var box in level.Boxes)
        {
            Box boxComponent = SpawnBox(CellToWorld(box.Cell), box.Color, isPath: false);
            GridManager.Instance.RegisterBox(box.Cell, boxComponent);
        }

        // 변환장치 생성 + 등록 (바닥 윗면에 스냅)
        foreach (var cell in level.Converters)
        {
            if (converterPool != null)
            {
                GameObject obj = converterPool.Get(CellToWorld(cell));
                PlacementUtil.SnapOnGround(obj);
            }
            GridManager.Instance.RegisterConverter(cell);
        }

        // 목표 칸 등록 (승리 판정용). 프리팹이 있으면 비주얼도 바닥 윗면에 스냅.
        foreach (var cell in level.Goals)
        {
            if (goalPool != null)
            {
                GameObject obj = goalPool.Get(CellToWorld(cell));
                PlacementUtil.SnapOnGround(obj);
            }
            GridManager.Instance.RegisterGoal(cell);
        }

        // 플레이어 시작 배치
        PlacePlayer(level.StartCell);

        // 맵 중앙 계산 후 알림 (카메라가 이 중앙으로 재조준)
        LevelCenter = ComputeCenter(level.Grounds.Keys);
        OnLevelBuilt?.Invoke(LevelCenter);
    }

    // 바닥 칸들의 최소~최대 셀 범위 중앙을 월드 좌표로 변환. 바닥이 없으면 원점.
    private Vector3 ComputeCenter(System.Collections.Generic.ICollection<Vector2Int> cells)
    {
        if (cells.Count == 0) return Vector3.zero;

        int minX = int.MaxValue, maxX = int.MinValue;
        int minY = int.MaxValue, maxY = int.MinValue;
        foreach (var cell in cells)
        {
            if (cell.x < minX) minX = cell.x;
            if (cell.x > maxX) maxX = cell.x;
            if (cell.y < minY) minY = cell.y;
            if (cell.y > maxY) maxY = cell.y;
        }

        return new Vector3((minX + maxX) * 0.5f * groundGap, 0f, (minY + maxY) * 0.5f * groundGap);
    }

    // 플레이어를 특정 칸에 배치 (레벨 시작 + Undo 복원 공용).
    public void PlacePlayer(Vector2Int cell)
    {
        Vector3 p = CellToWorld(cell);
        player.position = new Vector3(p.x, playerHeight, p.z);
        controller.SetStartCell(cell);
    }

    // 활성 박스 전부 풀로 회수 (Undo 복원 시 재구성 전 정리).
    public void ReturnAllBoxes() => boxPool.ReturnAll();

    // 박스를 풀에서 꺼내 색·길여부 세팅 후 바닥 윗면에 얹어 반환 (레벨 박스 + 놓은 길 박스 공용).
    public Box SpawnBox(Vector3 position, ElementColor color, bool isPath)
    {
        GameObject obj = boxPool.Get(position);
        Box box = obj.GetComponent<Box>();
        box.Init(color, isPath);
        PlacementUtil.SnapOnGround(obj);
        return box;
    }

    // 박스 하나를 풀로 회수(비활성화). 집기 등에서 사용.
    public void ReleaseBox(Box box)
    {
        if (box != null) boxPool.Release(box.gameObject);
    }

    public Vector3 CellToWorld(Vector2Int cell)
    {
        return new Vector3(cell.x * groundGap, 0f, cell.y * groundGap);
    }
}
