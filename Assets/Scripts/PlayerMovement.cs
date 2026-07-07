using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public Vector2 FaceDir = Vector2.zero;

    private void Update()
    {
        GetFaceDir();
    }

    private void GetFaceDir()
    {
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        FaceDir = (mouseWorld - transform.position).normalized;
    }
}