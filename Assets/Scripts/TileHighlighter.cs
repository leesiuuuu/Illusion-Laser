using UnityEngine;


public class TileHighlighter : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Vector3 offset = Vector3.zero;
    [SerializeField] private Color invalidColor = Color.red;
    [SerializeField] private Color highlightColor = Color.yellow;
    [SerializeField] private Color pickUpColor = Color.blue;
    [SerializeField] private Color defaultColor = Color.white;
    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
    }

    public void HighlightTile(Vector2Int cellPos, ActionType actionType)
    {
        Vector3 worldPos = GridManager.Instance.GetWorldPos(cellPos) + offset;
        transform.position = worldPos;

        switch (actionType)
        {
            case ActionType.None:
                spriteRenderer.color = defaultColor;
                break;
            case ActionType.Move:
                spriteRenderer.color = highlightColor;
                break;
            case ActionType.PickUp:
                spriteRenderer.color = pickUpColor;
                break;
            case ActionType.Place:
                spriteRenderer.color = highlightColor;
                break;
            case ActionType.Invalid:
                spriteRenderer.color = invalidColor;
                break;
        }
    }
    public void ResetHighlight()
    {
        spriteRenderer.color = defaultColor;
    }
    public void HideHighlight()
    {
        spriteRenderer.color = Color.clear;
    }
}