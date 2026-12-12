using OfisChibi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace OfisChibi.UI
{
    // Win / lose panel. Texts come from Antigravity's teslim/001 (README, demo scenario 8-9).
    public class EndScreen : MonoBehaviour
    {
        [SerializeField] GameStateManager game;
        [SerializeField] GameObject panel;
        [SerializeField] Text title;
        [SerializeField] Button restartButton;
        [SerializeField] Button menuButton;
        [SerializeField] string wonText = "STAJ ONAYLANDI";
        [SerializeField] string lostText = "Hafta sonu da gel, kadro konuşalım";

        void OnEnable()
        {
            game.StateChanged += Show;
            restartButton.onClick.AddListener(game.Restart);
            menuButton.onClick.AddListener(game.QuitToMenu);
        }

        void OnDisable()
        {
            game.StateChanged -= Show;
            restartButton.onClick.RemoveListener(game.Restart);
            menuButton.onClick.RemoveListener(game.QuitToMenu);
        }

        void Show(GameState state)
        {
            bool over = state == GameState.Won || state == GameState.Lost;
            panel.SetActive(over);
            if (over) title.text = state == GameState.Won ? wonText : lostText;
        }
    }
}
