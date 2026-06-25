using UnityEngine;

public class TestSoccer : MonoBehaviour
{
    public bool Moveable = false;
    public Vector3 direction = Vector3.right;
    public float Speed = 10f;

    // Update is called once per frame
    void Update()
    {
        if(Moveable)
        {
            transform.position += direction * Speed * Time.deltaTime;
        }
    }
}
