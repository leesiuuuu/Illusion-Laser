using UnityEngine;

// 카메라를 항상 맵 중앙에 맞춘다.
// 씬에서 잡아둔 카메라의 각도·높이·거리는 그대로 두고, 시선이 겨냥하는 바닥 지점이
// 맵 중앙이 되도록 카메라를 평행 이동시킨다. 맵 크기가 달라져도 같은 프레이밍으로 중앙에 잡힌다.
// 씬 세팅: 카메라 오브젝트에 부착하고 levelLoader 참조를 연결할 것.
[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    [SerializeField] private LevelLoader levelLoader;   // 레벨 생성 알림 구독용

    private void OnEnable()
    {
        if (levelLoader != null)
            levelLoader.OnLevelBuilt += CenterOn;
    }

    private void OnDisable()
    {
        if (levelLoader != null)
            levelLoader.OnLevelBuilt -= CenterOn;
    }

    // 카메라 시선이 바닥면(y = center.y)과 만나는 지점이 맵 중앙(center)이 되도록 평행 이동.
    // 회전·높이·거리는 유지되고 겨냥점만 중앙으로 옮겨진다.
    private void CenterOn(Vector3 center)
    {
        Vector3 fwd = transform.forward;

        if (Mathf.Abs(fwd.y) > 0.0001f)
        {
            // 현재 높이를 유지하면서 시선이 center를 통과하도록 하는 위치.
            float t = (center.y - transform.position.y) / fwd.y;
            transform.position = center - fwd * t;
        }
        else
        {
            // 시선이 수평이면 XZ만 중앙 정렬 (높이는 유지).
            transform.position = new Vector3(center.x, transform.position.y, center.z);
        }
    }
}
