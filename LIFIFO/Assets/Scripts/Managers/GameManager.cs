using System;
using UnityEngine;

// 게임 흐름의 상위 계층. 레벨 목록·승리 판정·재시작·다음 레벨 전환을 담당한다.
// 승리 조건: 플레이어가 목표(Goal) 칸에 도달.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("레벨 흐름")]
    [SerializeField] private LevelLoader levelLoader;
    [SerializeField] private LevelData[] levels;          // 순서대로 진행할 레벨들
    [SerializeField] private KeyCode restartKey = KeyCode.R;

    public bool IsCleared { get; private set; }
    public int CurrentIndex { get; private set; }
    public string CurrentLevelName { get; private set; }   // HUD 표시용 현재 스테이지 제목

    // 행동 횟수 제한(실패 판정)
    public int MoveLimit { get; private set; }   // 0 이하면 무제한
    public int MovesUsed { get; private set; }
    public bool HasMoveLimit => MoveLimit > 0;
    public int MovesRemaining => HasMoveLimit ? Mathf.Max(0, MoveLimit - MovesUsed) : int.MaxValue;
    public bool IsFailed { get; private set; }
    public bool IsResolved => IsCleared || IsFailed;   // 승리/실패로 판정이 끝난 상태

    // UI·연출이 구독하는 이벤트
    public event Action OnLevelClear;     // 한 레벨 클리어 시
    public event Action OnAllLevelsClear; // 마지막 레벨까지 다 깼을 때
    public event Action OnLevelFail;      // 행동 횟수 소진(실패) 시
    public event Action<int, int> OnMovesChanged;   // (사용한 수, 제한). UI 갱신용
    public event Action<string> OnLevelLoaded;      // 레벨 로드 시 (스테이지 제목). HUD 갱신용

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Debug.Log("GameManager 인스턴스 중복 확인, 해당 오브젝트를 삭제합니다.");
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (levels != null && levels.Length > 0)
            LoadLevel(0);
        else
            Debug.LogWarning("GameManager에 levels가 비어 있습니다.");
    }

    private void Update()
    {
        // 클리어/실패 후 대기 중엔 재시작 입력 무시 — '아무 키'는 다음 레벨/재시작용(StageClearUI·StageFailUI가 처리)
        if (!IsResolved && Input.GetKeyDown(restartKey))
            Restart();
    }

    // 지정 인덱스 레벨을 처음부터 로드 (기존 레벨은 허물고 새로 생성)
    public void LoadLevel(int index)
    {
        if (levelLoader == null || levels == null) return;
        if (index < 0 || index >= levels.Length) return;

        StopAllCoroutines();          // 대기 중이던 다음-레벨 코루틴 취소
        CurrentIndex = index;
        IsCleared = false;
        IsFailed = false;
        MovesUsed = 0;
        MoveLimit = levels[index].MoveLimit;
        CurrentLevelName = string.IsNullOrEmpty(levels[index].LevelName)
            ? $"Stage {index + 1}"
            : levels[index].LevelName;

        levelLoader.ClearLevel();     // 월드 오브젝트 + GridManager + 플레이어 상태 초기화
        levelLoader.CreateLevel(levels[index]);

        UndoManager.Instance?.ClearHistory();   // 새 레벨은 되돌리기 기록 초기화
        OnMovesChanged?.Invoke(MovesUsed, MoveLimit);
        OnLevelLoaded?.Invoke(CurrentLevelName);
    }

    // 현재 레벨 처음부터 다시 (재시작 = 현재 상태 초기화)
    public void Restart() => LoadLevel(CurrentIndex);

    // 다음 레벨로. 마지막이면 전체 클리어 알림.
    public void LoadNext()
    {
        int next = CurrentIndex + 1;
        if (next < levels.Length)
        {
            LoadLevel(next);
        }
        else
        {
            Debug.Log("모든 레벨 클리어!");
            OnAllLevelsClear?.Invoke();
        }
    }

    // 플레이어 이동이 끝날 때마다 호출된다. 도달한 칸이 목표면 클리어 처리.
    public void NotifyPlayerReached(Vector2Int cell)
    {
        if (IsResolved) return;
        if (!GridManager.Instance.IsGoal(cell)) return;

        IsCleared = true;
        Debug.Log($"레벨 {CurrentIndex} 클리어!");
        OnLevelClear?.Invoke();
        // 다음 레벨 전환은 StageClearUI가 '아무 키' 입력을 받아 LoadNext()를 호출해 처리한다.
    }

    // 한 행동(이동/집기/놓기/변환)을 소비한다. 판정이 끝난 상태면 무시.
    public void ConsumeMove()
    {
        if (IsResolved) return;
        MovesUsed++;
        OnMovesChanged?.Invoke(MovesUsed, MoveLimit);
    }

    // 되돌리기(Undo) 시 소비한 행동을 하나 환불한다.
    public void RefundMove()
    {
        if (MovesUsed <= 0) return;
        MovesUsed--;
        OnMovesChanged?.Invoke(MovesUsed, MoveLimit);
    }

    // 행동 직후 실패 여부 검사. 승리(NotifyPlayerReached)가 먼저 처리되므로 여기선 미클리어 + 제한 초과만 본다.
    public void CheckFail()
    {
        if (IsResolved) return;
        if (!HasMoveLimit) return;              // 무제한 레벨은 실패 없음
        if (MovesUsed < MoveLimit) return;      // 아직 여유 있음

        IsFailed = true;
        Debug.Log($"레벨 {CurrentIndex} 실패 — 행동 {MovesUsed}/{MoveLimit} 소진.");
        OnLevelFail?.Invoke();
    }

    // 치트(디버그): 즉시 클리어 처리.
    public void DebugForceClear()
    {
        if (IsResolved) return;
        IsCleared = true;
        OnLevelClear?.Invoke();
    }

    // 치트(디버그): 강제 실패 처리.
    public void DebugForceFail()
    {
        if (IsResolved) return;
        IsFailed = true;
        OnLevelFail?.Invoke();
    }
}
