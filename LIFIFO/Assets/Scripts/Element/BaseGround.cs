using UnityEngine;

public class BaseGround : MonoBehaviour
{
    public Vector2Int Cell => cellPosition;
    public GroundType Type => groundType;

    [SerializeField] private Vector2Int cellPosition;
    [SerializeField] private GroundType groundType;
}
