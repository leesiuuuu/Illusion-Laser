using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class Box : MonoBehaviour
{
    public ElementColor BoxColor { get; private set; }

    // 플레이어가 놓아서 깔린 '길' 박스인가. true면 집는 대신 밟고 지나감.
    // 레벨에 원래 놓인 박스는 false(집기).
    public bool IsPath { get; private set; }

    private MeshRenderer meshRenderer;

    public void Init(ElementColor color, bool isPath = false)
    {
        BoxColor = color;
        IsPath = isPath;
        if(meshRenderer == null)
            meshRenderer = GetComponent<MeshRenderer>();

        meshRenderer.material.color = color.ToUnityColor();
    }
}
