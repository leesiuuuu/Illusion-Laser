using UnityEngine;

// 버킷 안에서 담긴 박스를 연출하는 요소. 색 데이터만 가진다.
[RequireComponent(typeof(MeshRenderer))]
public class BucketElement : MonoBehaviour
{
    public ElementColor Color { get; private set; }

    public void Init(ElementColor color)
    {
        Color = color;
        GetComponent<MeshRenderer>().material.color = color.ToUnityColor();
    }
}
