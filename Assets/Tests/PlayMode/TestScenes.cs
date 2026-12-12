using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OfisChibi.Tests
{
    // Every test ends by swapping DemoFloor for an empty scene. Its objects are then disabled
    // while the test's input setup is still in place, so no enabled input action or running
    // NPC leaks into the next test (InputTestFixture resets the whole input system between tests).
    public static class TestScenes
    {
        static int count;

        public static IEnumerator Clear()
        {
            Time.timeScale = 1f;
            var empty = SceneManager.CreateScene("TestEmpty" + count++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene != empty) yield return SceneManager.UnloadSceneAsync(scene);
            }
        }
    }
}
