using UnityEngine;

public class TestCameraClass : MonoBehaviour
{
    public Transform Pivot;
    public Camera MainCamera;
    public float MoveSpeed = 10f;

    private void Update()
    {
        if (Input.GetMouseButton(0))
        {
            MoveCamera();
        }
    }
    private void MoveCamera()
    {
        float xValue = Input.GetAxisRaw("Mouse X");
        float yValue = Input.GetAxisRaw("Mouse Y");

        MainCamera.transform.RotateAround(Pivot.position, 
            Vector3.up, 
            xValue * MoveSpeed * Time.deltaTime);

        MainCamera.transform.RotateAround(Pivot.position, 
            MainCamera.transform.right, 
            -yValue * MoveSpeed * Time.deltaTime);
    }


    private void LateUpdate()
    {
        MainCamera.transform.LookAt(Pivot);    
    }
}