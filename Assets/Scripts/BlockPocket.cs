using System.Collections.Generic;
using UnityEngine;

public class BlockPocket : MonoBehaviour
{
    [SerializeField] private int capacity = 5;
    [SerializeField] PocketType currentType = PocketType.Stack;

    private const int defaultCapacity = 5;
    private readonly LinkedList<GridObject> items = new LinkedList<GridObject>();
    
    public PocketType CurrentType => currentType;
    public int Count => items.Count;
    public bool IsFull => items.Count >= capacity;
    public bool IsEmpty => items.Count <= 0;

    // 데크 사용 여부 확인 프로퍼티
    public bool IsDequeActive;

    public void Push(GridObject item)
    {
        if (IsFull) return;
        if(currentType == PocketType.Stack)
            items.AddFirst(item);
        else
            items.AddLast(item);
    }

    // 소비하지 않고 양 끝 블록만 확인 (배치 전 요구색 매칭용)
    public GridObject PeekLeft() => IsEmpty ? null : items.First.Value;
    public GridObject PeekRight() => IsEmpty ? null : items.Last.Value;

    public GridObject PopLeft()
    {
        if (IsEmpty) return null;
        var b = items.First.Value;

        items.RemoveFirst();
        return b;
    }

    public GridObject PopRight()
    {
        if (IsEmpty) return null;
        var b = items.Last.Value;

        items.RemoveLast();
        return b;
    }

    public void ToggleMode()
    {
          currentType = currentType == PocketType.Stack ? 
            PocketType.Queue : PocketType.Stack;
    }

    public void ResetCapacity()
    {
        capacity = defaultCapacity;
        items.Clear();
    }

    public void ResetCapacity(int newCapacity)
    {
        capacity = newCapacity;
        items.Clear();
    }
}