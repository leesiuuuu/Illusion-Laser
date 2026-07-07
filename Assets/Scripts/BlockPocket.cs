using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BlockPocket : MonoBehaviour
{
    [SerializeField] private uint capacity = 5;
    [SerializeField] PocketType currentType = PocketType.Stack;

    private readonly LinkedList<GridObject> items = new LinkedList<GridObject>();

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
}