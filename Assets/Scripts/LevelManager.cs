using UnityEngine;

// 스테이지 진행/클리어 판정. 씬 오브젝트 없이 동작하는 정적 코어.
// 클리어 연출·다음 스테이지 전환은 OnStageCleared 이벤트로 훅을 건다.
public static class LevelManager
{
    private static Vector2Int goalCell;
    private static bool cleared;

    public static bool Cleared => cleared;

    // 클리어 시 발생 (UI/전환 연출이 구독)
    public static event System.Action OnStageCleared;

    // 레벨 로드 시 목표 칸 등록 + 상태 초기화
    public static void SetGoal(Vector2Int cell)
    {
        goalCell = cell;
        cleared = false;
    }

    // 플레이어가 이동을 마칠 때 호출 — 목표 칸에 도달하면 클리어
    public static void OnPlayerMoved(Vector2Int cell)
    {
        if (cleared) return;
        if (cell == goalCell) Clear();
    }

    private static void Clear()
    {
        cleared = true;
        Debug.Log("[LevelManager] 스테이지 클리어!");
        OnStageCleared?.Invoke();
    }
}
