using UnityEngine;

[CreateAssetMenu(fileName ="New Level", menuName ="New Level Data")]
public class LevelData : ScriptableObject
{
    [TextArea(5, 50)]
    [Tooltip("바닥 데이터를 나타내는 문자열입니다. \n" +
        "#: 일반 바닥\n" +
        "R: 바닥(물체 배치 전용)")]
    public string FloorMap;
    [TextArea(5, 50)]
    [Tooltip("바닥 위에 있는 요소들을 나타내는 문자열입니다. \n" +
        "S: 플레이어 시작 지점\n" +
        "G: 플레이어 목표 지점\n" +
        "B: 일반 박스\n" +
        "C: 변환 장치\n" +
        "s: 스택 태그 박스\n" +
        "q: 큐 태그 박스\n")]
    public string EntityMap;

    [TextArea(5, 50)]
    [Tooltip("박스의 색을 나타내는 문자열입니다. (박스가 있는 칸에서만 의미) \n" +
        "R: Red\n" +
        "B: Blue\n" +
        "Y: Yellow\n" +
        "G: Green\n" +
        "P: Pink\n")]
    public string ColorMap;

    [Tooltip("이 레벨의 최대 행동 횟수(이동/집기/놓기/변환 각 1회). 0 이하면 무제한.")]
    public int MoveLimit;

    public string LevelName;
}
