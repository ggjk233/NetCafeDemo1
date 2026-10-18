using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PausePanel : MonoBehaviour
{
    private void OnEnable()
    {
        Time.timeScale = 0;
    }

    public void ClosePausePanel()
    {
        Time.timeScale = 1;
        gameObject.SetActive(false);
    }

    public void RestartLevel()
    {
        Time.timeScale = 1;
        LevelManager.Instance.Restart();
    }

    public void BackToMenu()
    {
        Time.timeScale = 1;
        if (UIManager.Instance != null)
        {
            Destroy(UIManager.Instance.gameObject);
        }
        if (ToastManager.Instance != null)
        {
            Destroy(ToastManager.Instance.gameObject);
        }
        if (MoneyManager.Instance != null)
        {
            Destroy(MoneyManager.Instance.gameObject);
        }
        SceneTransitionManager.Instance.LoadSceneByIndex(0);
    }

}
