using UnityEngine;

public class Block : MonoBehaviour, IPickable
{
    public Color BlockColor;
    public BlockTag Tag = BlockTag.NONE;

    public Transform Transform => transform;

    /// <summary>줍기. 자기 자신을 컨테이너로 넘긴다(필드 제거는 호출측이 처리).</summary>
    public Block Pick() => this;
}

public enum BlockTag
{
    NONE,
    S,
    Q
}
