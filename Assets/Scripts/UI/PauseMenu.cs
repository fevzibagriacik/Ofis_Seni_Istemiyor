using OfisChibi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace OfisChibi.UI
{
    // Escape / Start: pause panel with Resume and Restart.
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] GameStateManager game;
        [SerializeField] GameObject panel;
        [SerializeField] Button resumeButton;
        [SerializeField] Button restartButton;

        void OnEnable()
        {
            game.StateChanged += Show;
            resumeButton.onClick.AddListener(game.Resume);
            restartButton.onClick.AddListener(game.Restart);
        }

        void OnDisable()
        {
            game.StateChanged -= Show;
            resumeButton.onClick.RemoveListener(game.Resume);
            restartButton.onClick.RemoveListener(game.Restart);
        }

        void Show(GameState state) => panel.SetActive(state == GameState.Paused);
    }
}
