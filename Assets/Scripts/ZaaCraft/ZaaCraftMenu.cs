using UnityEngine;
using UnityEngine.UI;

// ZAACRAFT - ana menüde oyun modu seçimi
public class ZaaCraftMenu : MonoBehaviour
{
	Text label;

	void Start()
	{
		var root = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
		root.transform.SetParent(transform, false);
		var c = root.GetComponent<Canvas>();
		c.renderMode = RenderMode.ScreenSpaceOverlay;
		c.sortingOrder = 160;
		var s = root.GetComponent<CanvasScaler>();
		s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		s.referenceResolution = new Vector2(640f, 480f);
		s.screenMatchMode = CanvasScaler.ScreenMatchMode.Shrink;

		var b = new GameObject("Mode", typeof(RectTransform), typeof(Image), typeof(Button));
		b.transform.SetParent(root.transform, false);
		var r = b.GetComponent<RectTransform>();
		r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
		r.anchoredPosition = new Vector2(0f, -18f);
		r.sizeDelta = new Vector2(220f, 28f);
		b.GetComponent<Image>().color = new Color(0.17f, 0.13f, 0.2f, 0.92f);
		b.GetComponent<Button>().onClick.AddListener(delegate { ZaaCraftMode.Creative = !ZaaCraftMode.Creative; Show(); });

		var t = new GameObject("Text", typeof(RectTransform), typeof(Text));
		t.transform.SetParent(b.transform, false);
		var tr = t.GetComponent<RectTransform>();
		tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.sizeDelta = Vector2.zero;
		label = t.GetComponent<Text>();
		label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
		label.fontSize = 13; label.fontStyle = FontStyle.Bold;
		label.alignment = TextAnchor.MiddleCenter; label.color = Color.white; label.raycastTarget = false;
		Show();
	}

	void Show() { label.text = "ZAA CRAFT MODU: " + (ZaaCraftMode.Creative ? "YARATICI" : "HAYATTA KALMA"); }
}
