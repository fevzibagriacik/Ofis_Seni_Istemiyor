using UnityEditor;
using UnityEngine;

namespace OfisChibi.EditorTools
{
    // Builds the particle-effect prefabs from Antigravity's vfx sprites.
    // Each one plays a single burst and destroys itself when finished.
    public static class VfxFactory
    {
        const string Folder = "Assets/Prefabs/Vfx";
        const string MaterialPath = "Assets/Art/vfx/VfxParticle.mat";

        public static void CreateAll()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Vfx");
            var material = LoadOrCreateMaterial();
            Create("DustPuff", "vfx_dust_puff", material, burst: 6, lifetime: 0.4f, speed: 1f, size: 0.45f, endScale: 1.4f);
            Create("PickupSparkle", "vfx_pickup_sparkle", material, burst: 8, lifetime: 0.6f, speed: 1.5f, size: 0.35f, endScale: 0f);
            Create("SoundWave", "vfx_sound_wave", material, burst: 1, lifetime: 0.8f, speed: 0f, size: 0.8f, endScale: 3.5f);
        }

        public static ParticleSystem Load(string name) =>
            AssetDatabase.LoadAssetAtPath<ParticleSystem>($"{Folder}/{name}.prefab");

        static Material LoadOrCreateMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null) return material;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }

        static void Create(string name, string sprite, Material material, int burst, float lifetime, float speed, float size, float endScale)
        {
            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.duration = lifetime;
            main.loop = false;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy; // clean up after itself

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burst) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.15f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, endScale));

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLife.color = fade;

            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            sheet.AddSprite(AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/vfx/{sprite}.png"));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 60;

            PrefabUtility.SaveAsPrefabAsset(go, $"{Folder}/{name}.prefab");
            Object.DestroyImmediate(go);
        }
    }
}
