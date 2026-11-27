using CardboardXR.Demos;
using CardboardXR.Demos.SoloLeveling;
using UnityEngine;

namespace ProjectBootstrap
{
    // System: its app library entry and its starter scene (see DemoSetup). The build adds the
    // entry and makes the scene once, then never overwrites either.
    class SoloLevelingSetup : DemoSetup
    {
        public override string Name => "SoloLeveling";

        public override DemoCatalog.Entry Entry => new()
        {
            Id = "system",
            Title = "System",
            Description = "A blue System window floats in front of you. Look and pinch.",
            Tagline = "Solo Leveling status window",
            Icon = "apps",
            Tint = new Color(0.10f, 0.45f, 0.95f),
            Requirements = new DemoRequirements { SixDof = Need.On, Passthrough = Need.On, Hands = Need.Off },
        };

        public override void BuildScene(string folder)
        {
            new GameObject("SoloLeveling Demo").AddComponent<SoloLevelingDemo>();

            // What the demo shows in VR, which passthrough hides: a dark floor with a faint grid every
            // half meter, for a sense of space and scale.
            var environment = DemoAssets.Environment();
            var grid = StereoBuilder.SaveAsset(DemoAssets.CreateGridTexture(), $"{folder}/Grid.asset");
            const float floorSize = 30f;
            DemoAssets.Floor(environment.transform,
                StereoBuilder.CreateMaterial("SoloLeveling Floor", DemoAssets.Unlit, Color.white, grid, floorSize / 0.5f, folder), floorSize);
        }
    }
}
