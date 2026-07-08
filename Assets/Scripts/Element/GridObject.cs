using UnityEngine;
using DG.Tweening;

public class GridObject : MonoBehaviour
{
    public Vector2Int CellPosition { get; private set; }

    [SerializeField] private GridObjectType type;
    [SerializeField] private BlockType blockType = BlockType.None;   // 순서-길 판정용 블록 타입
    public BlockType Type => blockType;
    public void SetType(BlockType t) => blockType = t;   // 스폰 시 레벨 데이터가 타입 지정

    [SerializeField] private Transform visual;
    [SerializeField] private Vector3 offset = Vector3.zero;   // 시각적으로 위로 띄우는 연출값
    [SerializeField] private float dropHeight = 0.5f;
    [SerializeField] private float dropDuration = 0.25f;
    [SerializeField] private Ease dropEase;

    protected SpriteRenderer spriteRenderer;
    private Tween dropTween;

    protected virtual void Awake()
    {
        // SpriteRenderer는 visual 자식에 있음. 없으면 자기 계층에서 탐색
        spriteRenderer = visual != null
            ? visual.GetComponentInChildren<SpriteRenderer>()
            : GetComponentInChildren<SpriteRenderer>();
    }

    protected virtual void Start()
    {
        Vector2Int cell = GridManager.Instance.GetCellPos(transform.position);
        PlaceAt(cell);
    }

    // 주머니에서 꺼낸 블록을 되살려 셀에 다시 까는 진입점
    public void Deploy(Vector2Int cell)
    {
        gameObject.SetActive(true);
        PlaceAt(cell);
        PlayDropTween();
    }

    private void PlayDropTween()
    {
        if (visual == null) return;

        dropTween?.Kill();
        visual.localPosition = offset + Vector3.up * dropHeight;
        dropTween = visual.DOLocalMove(offset, dropDuration).SetEase(dropEase);
    }

    private void OnDisable()
    {
        dropTween?.Kill();
    }

    public void PlaceAt(Vector2Int cell)
    {
        CellPosition = cell;
        // 루트는 셀 중앙에 고정
        transform.position = GridManager.Instance.GetWorldPos(cell);

        // 연출용 offset은 겉모습
        if (visual != null) visual.localPosition = offset;

        // 셀 월드 Y 기준으로 렌더 순서 갱신
        if (spriteRenderer != null)
            spriteRenderer.sortingOrder = GridManager.Instance.GetSortingOrder(cell);

        GridManager.Instance.Register(cell, this);
    }

    public void RemoveFromGrid()
    {
        GridManager.Instance.Unregister(CellPosition);
    }
}