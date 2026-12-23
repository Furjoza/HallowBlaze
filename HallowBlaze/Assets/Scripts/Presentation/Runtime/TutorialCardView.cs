using System;
using UnityEngine;
using UnityEngine.UI;

namespace HallowBlaze.Presentation.Runtime
{
    /// <summary>Displays one illustrated, keyboard-accessible tutorial card over the live board.</summary>
    public static class TutorialCardView
    {
        /// <summary>Creates a modal card. Close is invoked by its confirmation button or Escape.</summary>
        public static GameObject Open(Transform parent, string title, string body, string illustrationKey,
            Sprite fallback, Font font, Action close)
        {
            var root = new GameObject("Tutorial card", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))
                { hideFlags = HideFlags.DontSave };
            root.transform.SetParent(parent, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 180;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(480f, 480f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            font ??= Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var backdrop = Image("Backdrop", root.transform, new Color32(9, 15, 17, 200));
            backdrop.rectTransform.anchorMin = Vector2.zero;
            backdrop.rectTransform.anchorMax = Vector2.one;
            backdrop.rectTransform.offsetMin = backdrop.rectTransform.offsetMax = Vector2.zero;
            var panel = Image("Card", root.transform, new Color32(26, 39, 38, 255));
            Place(panel.rectTransform, 0, 0, 416, 338);
            var artFrame = Image("Illustration background", panel.transform, new Color32(48, 65, 57, 255));
            Place(artFrame.rectTransform, 0, 82, 384, 144);
            var art = Image("Illustration", artFrame.transform, Color.white);
            var illustration = Resources.Load<Sprite>(illustrationKey);
            art.sprite = illustration != null ? illustration : fallback;
            art.enabled = art.sprite != null;
            art.preserveAspect = true;
            float width = illustration != null ? 384 : 112;
            float height = illustration != null ? 144 : 112;
            Place(art.rectTransform, 0, 0, width, height);

            Text("Title", panel.transform, font, title, 26, 0, -13, 374, 36, new Color32(245, 220, 159, 255));
            Text("Description", panel.transform, font, body, 19, 0, -65, 360, 66, new Color32(239, 239, 229, 255));
            var button = Image("Continue", panel.transform, new Color32(153, 202, 180, 255));
            Place(button.rectTransform, 0, -117, 156, 42);
            var control = button.gameObject.AddComponent<Button>();
            control.targetGraphic = button;
            control.onClick.AddListener(() => close());
            Text("Label", button.transform, font, "Continue", 20, 0, 0, 150, 40, new Color32(21, 40, 35, 255));
            Text("Save error", panel.transform, font, "Could not save your progress.", 15, 0, -151, 360, 20, new Color32(255, 190, 160, 255));
            panel.transform.Find("Save error").gameObject.SetActive(false);
            KeyboardMenuFocus.Attach(root, button.gameObject, close);
            return root;
        }

        /// <summary>Keeps the card open and offers another attempt to persist its acknowledgement.</summary>
        public static void ShowSaveFailure(GameObject root)
        {
            root.transform.Find("Card/Save error").gameObject.SetActive(true);
            root.transform.Find("Card/Continue/Label").GetComponent<Text>().text = "Retry";
        }

        private static Image Image(string name, Transform parent, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            return image;
        }

        private static void Text(string name, Transform parent, Font font, string value, int size,
            float x, float y, float width, float height, Color color)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(parent, false);
            label.font = font;
            label.fontSize = size;
            label.text = value;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            Place(label.rectTransform, x, y, width, height);
        }

        private static void Place(RectTransform transform, float x, float y, float width, float height)
        {
            transform.anchorMin = transform.anchorMax = new Vector2(0.5f, 0.5f);
            transform.anchoredPosition = new Vector2(x, y);
            transform.sizeDelta = new Vector2(width, height);
        }
    }
}