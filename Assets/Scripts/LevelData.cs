using UnityEngine;

[CreateAssetMenu(fileName = "New Level", menuName = "Level Data", order = 1)]
public class LevelData : ScriptableObject
{
    [TextArea]
    [Tooltip("바닥 레이어. 칸의 바닥 종류를 결정합니다.")]
    // . : 구멍 (타일 없음)
    // # : 바닥 타일
    // R : 길 타일
    // 1~4 : 요구 색 구멍 (그 색 블록을 깔아야 채워짐. 1=Red, 2=Green, 3=Blue, 4=Yellow)
    public string FloorMap;

    [TextArea]
    [Tooltip("엔티티 레이어. 바닥 위에 놓이는 마커/오브젝트입니다. 바닥 레이어와 같은 위치에 정렬됩니다.")]
    // . : 없음
    // P : 플레이어 시작 위치
    // G : 목표 위치
    // B : 블록 (무타입)
    // 1~4 : 색 블록 (1=Red, 2=Green, 3=Blue, 4=Yellow)
    // % : 상태 교환 위치
    public string EntityMap;

    public string MapName;

    public int basicCapacity = 5;
}