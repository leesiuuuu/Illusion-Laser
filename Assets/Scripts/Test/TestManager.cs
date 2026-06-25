using UnityEngine;

public class TestManager : MonoBehaviour
{
    public TestScript TestScript1;
    public TestScript TestScript2;

    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        Vector2 a = new Vector2(TestScript1.Pos.x, TestScript1.Pos.y);
        Vector2 b = new Vector2(TestScript2.Pos.x, TestScript2.Pos.y);
        if (Vector2.Distance(a, b) <= 0.06f)
        {
            Debug.Log("정렬됨!");
        }
    }
}
