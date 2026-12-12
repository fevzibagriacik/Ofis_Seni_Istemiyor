using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using OfisChibi.AI.Pathfinding;
using OfisChibi.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OfisChibi.Tests
{
    // Catches a level that cannot be finished: a prop standing in a doorway, an item walled in.
    // From the player's start, the A* grid must reach every interactable, pickup and exit.
    public class LevelLayoutTests
    {
        [UnityTearDown]
        public IEnumerator ClearScene() => TestScenes.Clear();

        [UnityTest]
        public IEnumerator Kat1_EverythingIsReachable()
        {
            yield return SceneManager.LoadSceneAsync("DemoFloor");
            yield return null;
            AssertAllReachable();
        }

        [UnityTest]
        public IEnumerator Kat2_EverythingIsReachable_WithTheSecurityDoorOpen()
        {
            yield return SceneManager.LoadSceneAsync("Kat2");
            yield return null;
            Object.FindAnyObjectByType<SecurityDoor>().OpenFor(100f);
            Physics2D.SyncTransforms();
            Object.FindAnyObjectByType<NavGrid>().Build(); // the open door no longer blocks a cell
            AssertAllReachable();
        }

        static void AssertAllReachable()
        {
            var nav = Object.FindAnyObjectByType<NavGrid>();
            Vector2 start = GameObject.Find("Player").transform.position;
            float reach = Resources.FindObjectsOfTypeAll<PlayerAbilityConfig>()[0].interactRadius;

            var targets = new List<Component>();
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (behaviour is IInteractable || behaviour is Pickup || behaviour is LevelExit) targets.Add(behaviour);
            Assert.Greater(targets.Count, 5, "level has no interactables");

            var problems = new List<string>();
            foreach (var target in targets)
            {
                var collider = target.GetComponent<Collider2D>();
                var path = nav.FindPath(start, target.transform.position);
                if (path == null || path.Count == 0) { problems.Add($"{target.name}: no path"); continue; }
                Vector2 end = path[path.Count - 1];
                float gap = Vector2.Distance(end, collider.ClosestPoint(end));
                if (gap > reach) problems.Add($"{target.name}: closest walkable cell is {gap:0.00} away");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
