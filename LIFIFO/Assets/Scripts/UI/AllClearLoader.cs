using UnityEngine;
using UnityEngine.SceneManagement;

// 마지막 레벨까지 모두 클리어하면(OnAllLevelsClear) 지정한 엔딩/크레딧 씬을 로드한다.
// 아키텍처 원칙대로 GameManager 이벤트를 '구독'만 한다(흐름 판단은 GameManager 소유).
// ⚠️ endingSceneName 씬은 File > Build Settings의 'Scenes In Build'에 추가돼 있어야 로드된다.
public class AllClearLoader : MonoBehaviour
{
    [Tooltip("전체 클리어 시 로드할 엔딩/크레딧 씬 이름. Build Settings에 추가돼 있어야 함.")]
    [SerializeField] private string endingSceneName = "";

    // GameManager는 Awake에서 Instance를 세팅하므로, 모든 Awake 이후인 Start에서 구독한다.
    private void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnAllLevelsClear += LoadEnding;
        else
            Debug.LogWarning("[AllClearLoader] GameManager.Instance가 null이라 구독하지 못했습니다.", this);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnAllLevelsClear -= LoadEnding;
    }

    private void LoadEnding()
    {
        if (string.IsNullOrEmpty(endingSceneName))
        {
            Debug.LogWarning("[AllClearLoader] endingSceneName이 비어 있습니다. 인스펙터에서 엔딩 씬 이름을 지정하세요.", this);
            return;
        }

        SceneManager.LoadScene(endingSceneName);
    }
}
