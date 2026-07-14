using UnityEngine;

// 스테이지 클리어 시 캔버스를 띄우고, 아무 키나 누르면 다음 스테이지로 넘어가는 UI.
// 아키텍처 원칙대로 GameManager.OnLevelClear를 '구독'만 한다(흐름 판단은 GameManager 소유).
public class StageClearUI : MonoBehaviour
{
    [SerializeField] private GameObject clearCanvas;   // 클리어 시 켤 캔버스 루트(비활성으로 시작)

    private bool waitingForKey = false;   // 클리어 후 키 입력 대기 중인가
    private bool shownThisFrame = false;  // 캔버스가 막 뜬 프레임의 입력은 무시(오작동 방지)

    private void Awake()
    {
        // 시작 시엔 항상 숨김
        if (clearCanvas != null) clearCanvas.SetActive(false);
    }

    // GameManager는 Awake에서 Instance를 세팅하므로, 모든 Awake 이후인 Start에서 구독한다.
    private void Start()
    {
        if (clearCanvas == null)
            Debug.LogWarning("[StageClearUI] clearCanvas 참조가 비어 있습니다. 인스펙터에서 캔버스를 연결하세요.", this);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnLevelClear += Show;
            Debug.Log("[StageClearUI] OnLevelClear 구독 완료.", this);
        }
        else
        {
            Debug.LogWarning("[StageClearUI] GameManager.Instance가 null이라 구독하지 못했습니다.", this);
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnLevelClear -= Show;
    }

    // 클리어 순간: 캔버스 켜고 키 대기 시작
    private void Show()
    {
        Debug.Log("[StageClearUI] Show() 호출됨 — 클리어 캔버스 표시.", this);
        if (clearCanvas != null) clearCanvas.SetActive(true);
        else Debug.LogWarning("[StageClearUI] clearCanvas가 null이라 표시할 캔버스가 없습니다.", this);
        waitingForKey = true;
        shownThisFrame = true;
    }

    private void Update()
    {
        if (!waitingForKey) return;

        // 캔버스가 뜬 바로 그 프레임의 입력은 무시(클리어를 유발한 입력이 그대로 넘김으로 이어지지 않게)
        if (shownThisFrame)
        {
            shownThisFrame = false;
            return;
        }

        // 아무 키(마우스 버튼 포함)나 누르면 다음 레벨로
        if (Input.anyKeyDown)
        {
            waitingForKey = false;
            if (clearCanvas != null) clearCanvas.SetActive(false);
            GameManager.Instance?.LoadNext();
        }
    }
}
