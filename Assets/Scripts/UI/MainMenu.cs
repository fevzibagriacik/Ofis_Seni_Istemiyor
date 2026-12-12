using UnityEngine;
using UnityEngine.SceneManagement;

namespace OfisChibi.UI
{
    // Title screen: start the game, open the sound settings, quit.
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] string gameScene = "DemoFloor";
        [SerializeField] GameObject settingsPanel;

        void Start() => settingsPanel.SetActive(false);

        public void Play() => SceneManager.LoadScene(gameScene);
        public void ToggleSettings() => settingsPanel.SetActive(!settingsPanel.activeSelf);

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
