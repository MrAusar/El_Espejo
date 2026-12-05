
using UnityEngine;

public class ApplicationExit : MonoBehaviour
{
    public void ExitApplication()
    {
        Debug.Log("Cerrando El Espejo del Gerente...");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
