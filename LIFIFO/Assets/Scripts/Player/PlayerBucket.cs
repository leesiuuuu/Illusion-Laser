using System.Collections.Generic;
using UnityEngine;

// 하나의 버킷. 색 데이터를 순서대로 담고, 연출용 BucketElement로 표현한다.
// 현재 모드(Stack/Queue)에 따라 꺼내는 끝과 정렬 방향이 갈린다.
public class PlayerBucket : MonoBehaviour
{
    [SerializeField] private BucketMode mode = BucketMode.Stack;
    [SerializeField] private BucketElement elementPrefab;
    [SerializeField] private Transform container;   // 플레이어 자식, 연출 요소들의 부모
    [SerializeField] private float spacing = 1f;

    private readonly List<BucketElement> elements = new();

    public bool HasBox => elements.Count > 0;
    public int Count => elements.Count;
    public BucketMode Mode => mode;

    // 변환장치 등이 모드를 바꿀 때 호출 (정렬 방향도 전환)
    public void SetMode(BucketMode value)
    {
        mode = value;
        Relayout();
    }

    // 현재 담긴 색을 순서대로 반환 (Undo 캡처용).
    public List<ElementColor> CaptureColors()
    {
        List<ElementColor> colors = new(elements.Count);
        foreach (BucketElement element in elements)
            colors.Add(element.Color);
        return colors;
    }

    // 색 목록·모드로 버킷을 그대로 재구성 (Undo 복원용).
    public void Rebuild(List<ElementColor> colors, BucketMode targetMode)
    {
        Clear();              // 비우기(내부에서 모드 Stack으로 초기화됨)
        mode = targetMode;    // 스냅샷 모드로 지정
        foreach (ElementColor color in colors)
            Push(color);      // 순서대로 다시 담기(현재 모드로 Relayout)
    }

    // 버킷 비우기 (재시작/전환). 연출 요소 파괴 + 모드 기본(Stack)으로 되돌림.
    public void Clear()
    {
        foreach (BucketElement element in elements)
            if (element != null)
                Destroy(element.gameObject);

        elements.Clear();
        mode = BucketMode.Stack;
    }

    // 담기: 색으로 연출 요소 생성, 항상 뒤에 추가
    public void Push(ElementColor color)
    {
        BucketElement element = Instantiate(elementPrefab, container);
        element.Init(color);
        elements.Add(element);
        Relayout();
    }

    // 다음에 꺼내질 색을 제거 없이 확인 (Stack=마지막, Queue=처음). (호출 전 HasBox 확인 필요)
    public ElementColor PeekColor()
    {
        int index = (mode == BucketMode.Stack) ? elements.Count - 1 : 0;
        return elements[index].Color;
    }

    // 꺼내기: Stack이면 뒤(마지막), Queue면 앞(처음)에서. 색 반환 + 연출 요소 제거.
    // (호출 전 HasBox 확인 필요)
    public ElementColor Take()
    {
        int index = (mode == BucketMode.Stack) ? elements.Count - 1 : 0;
        BucketElement element = elements[index];
        ElementColor color = element.Color;

        elements.RemoveAt(index);
        Destroy(element.gameObject);
        Relayout();
        return color;
    }

    // Stack=세로(+y), Queue=가로(+x)로 자식 재배치.
    // 그룹의 가운데를 원점에 두어, 모드 전환 시 중앙을 축으로 펼쳐지게 한다.
    private void Relayout()
    {
        float center = (elements.Count - 1) * spacing * 0.5f;
        for (int i = 0; i < elements.Count; i++)
        {
            float offset = i * spacing - center;
            elements[i].transform.localPosition = (mode == BucketMode.Stack)
                ? new Vector3(0f, offset, 0f)
                : new Vector3(offset, 0f, 0f);
        }
    }
}
