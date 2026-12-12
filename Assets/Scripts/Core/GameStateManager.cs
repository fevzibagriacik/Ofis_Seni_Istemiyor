using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace OfisChibi.Core
{
    public enum GameState { Playing, Paused, Won, Lost }

    // The one place that knows whether the game is running, paused or over.
    // Pause freezes time; Won/Lost freeze time and the end panel offers a restart.
    public class GameStateManager : MonoBehaviour
    {
        [SerializeField] InputActionReference pauseAction;
        [SerializeField] string menuScene = "MainMenu";
        [Tooltip("Scene loaded after winning this level. Empty = this is the last level.")]
        [SerializeField] string nextScene = "";

        InputAction pause; // own copy of the action, like PlayerInputReader

        public GameState State { get; private set; } = GameState.Playing;
        public event Action<GameState> StateChanged;

        void Awake()
        {
            if (pauseAction != null) pause = pauseAction.action.Clone();
        }

        void OnEnable()
        {
            GameEvents.LevelCompleted += OnWon;
            GameEvents.SuspicionFull += OnLost;
            if (pause != null)
            {
                pause.performed += OnPausePressed;
                pause.Enable();
            }
        }

        void OnDisable()
        {
            GameEvents.LevelCompleted -= OnWon;
            GameEvents.SuspicionFull -= OnLost;
            if (pause != null)
            {
                pause.performed -= OnPausePressed;
                pause.Disable();
            }
        }

        void OnDestroy() => pause?.Dispose();

        void Start() => SetState(GameState.Playing);

        void OnPausePressed(InputAction.CallbackContext _) => TogglePause();

        public void TogglePause()
        {
            if (State == GameState.Playing) SetState(GameState.Paused);
            else if (State == GameState.Paused) SetState(GameState.Playing);
        }

        public void Resume() { if (State == GameState.Paused) SetState(GameState.Playing); }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public bool HasNextLevel => !string.IsNullOrEmpty(nextScene);

        public void LoadNextLevel()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(nextScene);
        }

        public void QuitToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuScene);
        }

        void OnWon() { if (State == GameState.Playing) SetState(GameState.Won); }
        void OnLost() { if (State == GameState.Playing) SetState(GameState.Lost); }

        void SetState(GameState next)
        {
            State = next;
            Time.timeScale = next == GameState.Playing ? 1f : 0f;
            StateChanged?.Invoke(next);
        }
    }
}
