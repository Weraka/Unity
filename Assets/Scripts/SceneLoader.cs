using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    public void Load(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public void Quit()
    {
        Application.Quit();
    }

    public void Choice(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public void Lounge(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }
}
