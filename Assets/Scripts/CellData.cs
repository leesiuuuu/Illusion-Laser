// 칸 단위 상태를 저장하는 클래스. GridManager의 진실 소스이며, 타일맵은 이 데이터를 반영하는 뷰다.
// 요구 색(순서-길)은 GridManager.requirements에서 별도 관리한다(요구 구멍은 아직 바닥이 아니라 cells에 없음).
public class CellData
{
    public TileType floor;              // 이 칸의 바닥 종류 (Ground/Road/Goal)
    public BlockType filledType;        // 길 승격 시 깔린 블록 타입. 순서-길 판정용

    public CellData(TileType floor)
    {
        this.floor = floor;
        filledType = BlockType.None;
    }
}
