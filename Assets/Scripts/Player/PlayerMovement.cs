using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public Vector2 FaceDir => faceDir;
    private Vector2 faceDir = Vector2.zero;

    private void Update()
    {
        GetFaceDir();
    }

    private void GetFaceDir()
    {
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        faceDir = (mousePos - transform.position).normalized;
    }
}