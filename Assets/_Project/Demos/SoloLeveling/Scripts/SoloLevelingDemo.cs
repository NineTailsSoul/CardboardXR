using CardboardXR.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardboardXR.Demos.SoloLeveling
{
    // System: a blue Solo Leveling style status window floats in front of you, in passthrough.
    // Look at the Level up button and pinch. Logs [SoloLeveling].
    public class SoloLevelingDemo : Demo
    {
        const string k_Name = "Sung Jinwoo";
        const float k_Distance = 1.5f;
        const float k_NotifySeconds = 4f;
        // Panel size in dp, and the thin border.
        const float k_Width = 480f;
        const float k_Height = 440f;
        const float k_Line = 2f;

        static readonly Color k_Fill = new Color(0.02f, 0.07f, 0.16f, 0.80f);
        static readonly Color k_Border = new Color(0.25f, 0.65f, 1f, 1f);
        static readonly Color k_Label = new Color(0.55f, 0.75f, 1f, 1f);
        static readonly Color k_Value = new Color(0.80f, 0.95f, 1f, 1f);
        static readonly Color k_Glow = new Color(0.10f, 0.50f, 1f, 1f);

        CoreServices m_Core;
        RectTransform m_Panel;
        SystemStatus m_Status;
        TMP_Text m_Level;
        TMP_Text m_Hp;
        TMP_Text m_Mp;
        TMP_Text m_Strength;
        TMP_Text m_Agility;
        TMP_Text m_Sense;
        TMP_Text m_Notification;
        float m_NotifyUntil;

        public override void OnDemoEnter(CoreServices core)
        {
            m_Core = core;
            // Nothing is placed on surfaces in this demo.
            core.Placer.ObjectPrefab = null;
            m_Status = SoloLevelingRules.Start();
            BuildPanel();
            Refresh();
            Debug.Log("[SoloLeveling] Ready");
        }

        // The panel is a child of this demo, so the scene unload removes it.
        public override void OnDemoExit(CoreServices core)
        {
            Debug.Log($"[SoloLeveling] Leaving at level {m_Status.Level}");
        }

        void Update()
        {
            // Clear the notification after a few seconds.
            if (m_Notification != null && m_NotifyUntil > 0f && Time.time > m_NotifyUntil)
            {
                m_Notification.text = "";
                m_NotifyUntil = 0f;
            }
        }

        void LevelUp()
        {
            var next = SoloLevelingRules.LevelUp(m_Status);
            if (next.Level == m_Status.Level)
            {
                Notify("[Notification] Max level reached");
                Debug.Log("[SoloLeveling] Max level reached");
                return;
            }
            m_Status = next;
            Refresh();
            Notify("[Notification] You have leveled up");
            Debug.Log($"[SoloLeveling] Level up: level {m_Status.Level}, HP {m_Status.MaxHp}, MP {m_Status.MaxMp}, " +
            $"STR {m_Status.Strength}, AGI {m_Status.Agility}, SENSE {m_Status.Sense}");
        }

        void Notify(string text)
        {
            m_Notification.text = text;
            m_NotifyUntil = Time.time + k_NotifySeconds;
        }

        void Refresh()
        {
            m_Level.text = m_Status.Level.ToString();
            m_Hp.text = $"{m_Status.MaxHp} / {m_Status.MaxHp}";
            m_Mp.text = $"{m_Status.MaxMp} / {m_Status.MaxMp}";
            m_Strength.text = m_Status.Strength.ToString();
            m_Agility.text = m_Status.Agility.ToString();
            m_Sense.text = m_Status.Sense.ToString();
        }

        // Sizes are in dp. The middle of the panel is (0, 0).
        void BuildPanel()
        {
            var size = new Vector2(k_Width, k_Height);
            // The panel itself is clear: the fill and the border below are drawn by hand, so the
            // corners are square like the System window.
            m_Panel = WorldUi.Panel("SoloLeveling Panel", transform, size, k_Distance, Color.clear);

            var fill = Line("Fill", Vector2.zero, size, k_Fill);
            fill.transform.SetAsFirstSibling();
            Line("Border Top", new Vector2(0f, k_Height / 2f - k_Line / 2f), new Vector2(k_Width, k_Line), k_Border);
            Line("Border Bottom", new Vector2(0f, -k_Height / 2f + k_Line / 2f), new Vector2(k_Width, k_Line), k_Border);
            Line("Border Left", new Vector2(-k_Width / 2f + k_Line / 2f, 0f), new Vector2(k_Line, k_Height), k_Border);
            Line("Border Right", new Vector2(k_Width / 2f - k_Line / 2f, 0f), new Vector2(k_Line, k_Height), k_Border);

            var title = M3.Text("Title", m_Panel, "STATUS", M3Theme.Type.HeadlineSmall, new Vector2(0f, 188f),
                                new Vector2(432f, 32f), k_Value);
            Glow(title, k_Glow);
            Line("Title Line", new Vector2(0f, 166f), new Vector2(432f, 1f), k_Border);

            AddRow("Name", 124f, k_Name);
            m_Level = AddRow("Level", 94f, "");
            m_Hp = AddRow("HP", 64f, "");
            m_Mp = AddRow("MP", 34f, "");
            m_Strength = AddRow("Strength", 4f, "");
            m_Agility = AddRow("Agility", -26f, "");
            m_Sense = AddRow("Sense", -56f, "");

            m_Notification = M3.Text("Notification", m_Panel, "", M3Theme.Type.BodyLarge, new Vector2(0f, -108f),
                                     new Vector2(432f, 48f), k_Value);
            Glow(m_Notification, k_Glow);

            M3.Button("Level up", m_Panel, "Level up", M3Button.Variant.Filled, new Vector2(0f, -172f), LevelUp, width: 200f);

            WorldUi.PlaceInFront(m_Panel, m_Core.Head, k_Distance, -15f);
        }

        // One status line: the label at the left, the value at the right.
        TMP_Text AddRow(string label, float y, string value)
        {
            M3.Text(label + " Label", m_Panel, label, M3Theme.Type.BodyLarge, new Vector2(-110f, y),
                    new Vector2(200f, 28f), k_Label, alignment: TextAlignmentOptions.Left);
            return M3.Text(label + " Value", m_Panel, value, M3Theme.Type.BodyLarge, new Vector2(110f, y),
                           new Vector2(200f, 28f), k_Value, alignment: TextAlignmentOptions.Right);
        }

        // A flat colored rectangle inside the panel. It takes no clicks, so the button still works.
        Image Line(string name, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = m_Panel.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(m_Panel, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // A soft blue outline around the letters. Only used on two texts, to keep it light.
        static void Glow(TMP_Text text, Color color)
        {
            text.outlineWidth = 0.25f;
            text.outlineColor = (Color32)color;
        }
    }
}
