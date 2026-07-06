using UnityEngine;

public enum ActionType
{
    None,
    Move,
    PickUp,
    Interact,
    NotVaild
}

public class TileHighlighter : MonoBehaviour
{
    [SerializeField] private SpriteRenderer tileSpriteRenderer;
    [SerializeField] private Color moveColor;
    [SerializeField] private Color pickUpColor;
    [SerializeField] private Color interactColor;
    [SerializeField] private Color notVaildColor;

    private Transform tileTransform;

    private void Start()
    {
        if (tileSpriteRenderer != null)
        {
            tileTransform = tileSpriteRenderer.transform;
        }
        else
        {
            Debug.LogError("타일스프라이트렌더러가 없음!");
        }
    }

    public void HighlightTile(Vector3 position, ActionType actionType)
    {
        if (tileSpriteRenderer == null || tileTransform == null)
        {
            Debug.LogError("타일스프라이트렌더러 또는 타일트랜스폼이 없음!");
            return;
        }
        tileTransform.position = position;
        switch (actionType)
        {
            case ActionType.Move:
                tileSpriteRenderer.color = moveColor;
                break;
            case ActionType.PickUp:
                tileSpriteRenderer.color = pickUpColor;
                break;
            case ActionType.Interact:
                tileSpriteRenderer.color = interactColor;
                break;
            case ActionType.NotVaild:
                tileSpriteRenderer.color = notVaildColor;
                break;
            default:
                tileSpriteRenderer.color = Color.clear;
                break;
        }
    }
}