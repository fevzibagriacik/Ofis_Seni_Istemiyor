using OfisChibi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace OfisChibi.UI
{
    // Win / lose panel. Texts come from Antigravity (teslim/002 README, section 2); each level sets its own win text.
    // After a level that has a next one, "Devam" replaces "Yeniden Başla".
    public class EndScreen : MonoBehaviour
    {
        [SerializeField] GameStateManager game;
        [SerializeField] GameObject panel;
        [SerializeField] Text title;
        [SerializeField] Button restartButton;
        [SerializeField] Button menuButton;
        [SerializeField] Button continueButton;
        [SerializeField] string wonText = "STAJ ONAYLANDI";
        [SerializeField] string lostText = "Kadroya alındın. Yeni yerin: lobi, sandalye no 0112.";

        void OnEnable()
        {
            game.StateChanged += Show;
            restartButton.onClick.AddListener(game.Restart);
            menuButton.onClick.AddListener(game.QuitToMenu);
            continueButton.onClick.AddListener(game.LoadNextLevel);
        }

        void OnDisable()
        {
            game.StateChanged -= Show;
            restartButton.onClick.RemoveListener(game.Restart);
            menuButton.onClick.RemoveListener(game.QuitToMenu);
            continueButton.onClick.RemoveListener(game.LoadNextLevel);
        }

        void Show(GameState state)
        {
            bool over = state == GameState.Won || state == GameState.Lost;
            panel.SetActive(over);
            if (!over) return;
            title.text = state == GameState.Won ? wonText : lostText;
            bool next = state == GameState.Won && game.HasNextLevel;
            continueButton.gameObject.SetActive(next);
            restartButton.gameObject.SetActive(!next);
        }
    }
}
