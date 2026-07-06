/// <summary>클릭으로 주워 컨테이너에 담을 수 있는 오브젝트(블록 등).</summary>
public interface IPickable : IGridObject
{
    /// <summary>줍힐 블록을 반환한다. 필드에서의 제거는 호출측이 처리한다.</summary>
    Block Pick();
}
