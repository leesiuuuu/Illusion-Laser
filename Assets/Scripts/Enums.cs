public enum ActionType
{
    None,
    Move,
    PickUp,
    Place,
    Invalid
}

public enum TileType
{
    Ground,
    Goal,
    Road,
}

public enum GridObjectType
{
    None,
    Block,
    Item,
    Obstacle,
}

public enum PocketType
{
    Stack,
    Queue
}

// 순서-길 기믹에서 블록/길 칸을 구분하는 타입
// None은 제약 없음 or 빈 칸
public enum BlockType
{
    None,
    Red,
    Green,
    Blue,
    Yellow
}