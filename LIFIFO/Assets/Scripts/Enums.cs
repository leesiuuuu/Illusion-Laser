public enum ElementColor
{
    Red,
    Blue,
    Yellow,
    Green,
    Pink,
    Orange,
    Cyan,
    Purple,
    White,
}

public enum ElementType
{
    Box,
    Ground,
    Goal,
}

public enum ActionType
{
    Move,
    PickUp,
    Place,
    Convert,
    Invaild,
}

public enum GroundType
{
    All,
    OnlyBlock,
}

public enum EntityType
{
    Normal,
    Stack,
    Queue
}

// 버킷의 현재 꺼내기 방식
public enum BucketMode
{
    Stack,   // LIFO: 뒤(마지막에 넣은 것)에서 꺼냄
    Queue    // FIFO: 앞(처음 넣은 것)에서 꺼냄
}