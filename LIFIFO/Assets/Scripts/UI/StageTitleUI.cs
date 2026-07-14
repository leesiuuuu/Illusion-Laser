using UnityEngine;
using UnityEngine.UI;

// 현재 스테이지 제목을 화면에 표시(레거시 uGUI Text). GameManager.OnLevelLoaded를 '구독'만 한다.
public class StageTitleUI : MonoBehaviour
{
    [SerializeField] private Text label;

    private void Start()
    {
        if (label == null)
            Debug.LogWarning("[StageTitleUI] label(Text) 참조가 비어 있습니다.", this);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnLevelLoaded += Refresh;
            Refresh(GameManager.Instance.CurrentLevelName);
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnLevelLoaded -= Refresh;
    }

    private void Refresh(string title)
    {
        if (label != null) label.text = title;
    }
}
