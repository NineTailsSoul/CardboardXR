using CardboardXR.UI;
using TMPro;
using UnityEngine;

namespace CardboardXR.Demos.Car
{
    // Car: look at the floor and pinch to put a real size car in your room. Move car takes it
    // down so you can place it again. Phase 2 (turning it, opening doors) comes later. Logs [Car].
    public class CarDemo : Demo
    {
        [SerializeField] GameObject m_CarPrefab;

        CoreServices m_Core;
        RectTransform m_Panel;
        TMP_Text m_Hint;
        bool m_Placed;

        public override void OnDemoEnter(CoreServices core)
        {
            m_Core = core;
            core.Placer.ObjectPrefab = m_CarPrefab;
            core.Placer.Placed += OnPlaced;
            BuildPanel();
            UpdateHint();
            Debug.Log(m_CarPrefab == null
            ? "[Car] No car prefab: the model was not found when the scene was made"
            : "[Car] Ready: look at the floor and pinch to place the car");
        }

        public override void OnDemoExit(CoreServices core)
        {
            core.Placer.Placed -= OnPlaced;
        }

        void OnPlaced(GameObject placed)
        {
            // Standing on the floor: its origin is the floor under the middle of the car.
            placed.transform.localPosition = Vector3.zero;
            m_Placed = true;
            m_Core.Placer.ObjectPrefab = null;
            var distance = Vector3.Distance(m_Core.Head.position, placed.transform.position);
            Debug.Log($"[Car] Placed {distance:F1} m away");
            UpdateHint();
        }

        // Takes the car down so it can be placed somewhere else.
        void Move()
        {
            if (!m_Placed)
                return;
            m_Core.Placer.RemoveAll();
            m_Core.Placer.ObjectPrefab = m_CarPrefab;
            m_Placed = false;
            Debug.Log("[Car] Taken down to move it");
            UpdateHint();
        }

        void UpdateHint()
        {
            if (!m_Placed)
                m_Hint.text = "Look at the floor about 4 m away and pinch to place the car.\nNo highlight on the floor? Look down at it for a moment.";
            else
                m_Hint.text = "Walk around the car.\nMove car puts it down somewhere else.";
        }

        // A small Material panel ahead and a little above, clear of the floor where the car goes.
        void BuildPanel()
        {
            const float distance = 1.5f;
            m_Panel = WorldUi.Panel("Car Panel", transform, new Vector2(440f, 192f), distance);
            m_Hint = M3.Text("Hint", m_Panel, "", M3Theme.Type.BodyLarge, new Vector2(0f, 36f), new Vector2(392f, 72f));
            M3.Button("Move car", m_Panel, "Move car", M3Button.Variant.Tonal, new Vector2(0f, -44f), Move, "open_with");
            WorldUi.PlaceInFront(m_Panel, m_Core.Head, distance, 8f, -25f);
        }
    }
}
