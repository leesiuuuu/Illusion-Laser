using UnityEngine;

/// <summary>격자 셀을 점유할 수 있는 오브젝트의 공통 표식.</summary>
public interface IGridObject
{
    Transform Transform { get; }
}
