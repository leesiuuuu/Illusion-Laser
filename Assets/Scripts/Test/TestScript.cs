using UnityEngine;

public class TestScript : MonoBehaviour
{
    public Vector3 Pos;
    // Update is called once per frame
    void Update()
    {
        Pos = Camera.main.WorldToViewportPoint(transform.position);
        // Debug.Log(Pos);
    }
}
