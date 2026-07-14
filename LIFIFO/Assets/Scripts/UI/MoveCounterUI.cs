using UnityEngine;
using UnityEngine.UI;

// 남은/사용 행동 횟수를 화면에 표시(레거시 uGUI Text). GameManager.OnMovesChanged를 '구독'만 한다.
public class MoveCounterUI : MonoBehaviour
{
    [SerializeField] private Text label;
    [SerializeField] private string prefix = "행동 ";
    [Tooltip("켜면 '남은 수'를, 끄면 '사용 수 / 제한'을 표시.")]
    [SerializeField] private bool showRemaining = true;

    private void Start()
    {
        if (label == null)
            Debug.LogWarning("[MoveCounterUI] label(Text) 참조가 비어 있습니다.", this);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnMovesChanged += Refresh;
            Refresh(GameManager.Instance.MovesUsed, GameManager.Instance.MoveLimit);
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnMovesChanged -= Refresh;
    }

    private void Refresh(int used, int limit)
    {
        if (label == null) return;

        if (limit <= 0)                       // 무제한 레벨
            label.text = $"{prefix}{used}";
        else if (showRemaining)               // 남은 수 표시
            label.text = $"{prefix}{Mathf.Max(0, limit - used)} / {limit}";
        else                                  // 사용 / 제한 표시
            label.text = $"{prefix}{used} / {limit}";
    }
}
