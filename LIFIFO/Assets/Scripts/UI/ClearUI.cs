using UnityEngine;
using UnityEngine.SceneManagement;

public class ClearUI : MonoBehaviour
{
    public void GoMain()
    {
        SceneManager.LoadScene("MainScene");
    }
}