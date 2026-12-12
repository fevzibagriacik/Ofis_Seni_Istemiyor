using OfisChibi.AI;
using UnityEditor;
using UnityEngine;

namespace OfisChibi.EditorTools
{
    // Creates the two NPC config assets with starting values. After that they are tuned by hand
    // in the Inspector; this never overwrites an existing asset.
    // Personalities follow Antigravity's teslim/001 README (section 3).
    public static class NpcConfigFactory
    {
        const string Folder = "Assets/Settings/Gameplay";

        public static NpcConfig LoadOrCreate(string npcName)
        {
            string path = $"{Folder}/NpcConfig_{npcName}.asset";
            var config = AssetDatabase.LoadAssetAtPath<NpcConfig>(path);
            if (config != null) return config;

            config = ScriptableObject.CreateInstance<NpcConfig>();
            if (npcName == "HR") ApplyHr(config);
            else ApplyMicromanager(config);
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        // Wanders the whole open office, follows every sound from the kitchen, falls for the busy act,
        // stops to take notes when an excuse hits him. Slower but stubborn.
        static void ApplyMicromanager(NpcConfig c)
        {
            c.walkSpeed = 1.6f;
            c.chaseSpeed = 2.8f;
            c.viewDistance = 5.5f;
            c.viewAngle = 110f;
            c.hearingMultiplier = 1.5f;
            c.investigateWait = 3f;
            c.giveUpAfter = 3f;
            c.distractedTime = 3f;
            c.fooledByBusyFake = true;
            c.excuseReaction = ExcuseReaction.TakeNotes;
        }

        // Guards the manager's door: short route, narrow but sharp eyes, fast bursts, gives up quickly
        // and goes back to the door. Not fooled by the busy act; backs off from an excuse note.
        static void ApplyHr(NpcConfig c)
        {
            c.walkSpeed = 1.4f;
            c.chaseSpeed = 3.3f;
            c.viewDistance = 4.5f;
            c.viewAngle = 90f;
            c.hearingMultiplier = 1f;
            c.investigateWait = 2f;
            c.giveUpAfter = 1.5f;
            c.distractedTime = 2.5f;
            c.fooledByBusyFake = false;
            c.excuseReaction = ExcuseReaction.Retreat;
        }
    }
}
