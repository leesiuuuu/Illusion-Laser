using UnityEngine;
using UnityEngine.SceneManagement;

// 행동 횟수를 모두 소진하면(실패) 캔버스를 띄운다.
// 캔버스 안의 [다시하기]/[메인으로] 버튼의 OnClick에 아래 public 메서드를 연결해 쓴다.
// 아키텍처 원칙대로 GameManager.OnLevelFail을 '구독'만 한다(흐름 판단은 GameManager 소유).
public class StageFailUI : MonoBehaviour
{
    [SerializeField] private GameObject failCanvas;   // 실패 시 켤 캔버스 루트(비활성으로 시작)

    [Tooltip("[메인으로] 버튼이 불러올 씬 이름. 비우면 Stage 1(첫 레벨)로 재시작.")]
    [SerializeField] private string mainSceneName = "";

    private void Awake()
    {
        if (failCanvas != null) failCanvas.SetActive(false);
    }

    // GameManager는 Awake에서 Instance를 세팅하므로, 모든 Awake 이후인 Start에서 구독한다.
    private void Start()
    {
        if (failCanvas == null)
            Debug.LogWarning("[StageFailUI] failCanvas 참조가 비어 있습니다. 인스펙터에서 캔버스를 연결하세요.", this);

        if (GameManager.Instance != null)
            GameManager.Instance.OnLevelFail += Show;
        else
            Debug.LogWarning("[StageFailUI] GameManager.Instance가 null이라 구독하지 못했습니다.", this);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnLevelFail -= Show;
    }

    // 실패 순간: 캔버스 켜기
    private void Show()
    {
        if (failCanvas != null) failCanvas.SetActive(true);
        else Debug.LogWarning("[StageFailUI] failCanvas가 null이라 표시할 캔버스가 없습니다.", this);
    }

    // ── 버튼 OnClick에 연결할 메서드 ──────────────────────────────

    // [다시하기]: 현재 스테이지를 처음부터 다시.
    public void OnRetryButton()
    {
        if (failCanvas != null) failCanvas.SetActive(false);
        GameManager.Instance?.Restart();
    }

    // [메인으로]: 메인 씬 로드. 씬 이름이 없으면 첫 레벨로 재시작(폴백).
    public void OnMainButton()
    {
        if (failCanvas != null) failCanvas.SetActive(false);

        if (!string.IsNullOrEmpty(mainSceneName))
        {
            SceneManager.LoadScene(mainSceneName);
        }
        else
        {
            Debug.LogWarning("[StageFailUI] mainSceneName이 비어 있어 첫 레벨로 재시작합니다. 메인 씬을 만들면 이름을 지정하세요.", this);
            GameManager.Instance?.LoadLevel(0);
        }
    }
}
