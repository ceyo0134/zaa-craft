using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Basılı tutulabilen dokunmatik tuş. Üstünde kaydırınca kamera da döner.
public class ZcHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
	public bool held;
	public System.Action<Vector2> onDrag;
	public Image image;
	bool pressed;

	public bool ConsumePress() { bool p = pressed; pressed = false; return p; }
	public void OnPointerDown(PointerEventData e) { held = true; pressed = true; Tint(); }
	public void OnPointerUp(PointerEventData e) { held = false; Tint(); }
	public void OnDrag(PointerEventData e) { if (onDrag != null) onDrag(e.delta); }
	void OnDisable() { held = false; pressed = false; Tint(); }
	void Tint() { if (image != null) image.color = held ? new Color(1f, 1f, 1f, 0.55f) : new Color(0f, 0f, 0f, 0.45f); }
}

// ZAACRAFT - ekran: kısayol çubuğu, kalpler, açlık, dokunmatik tuşlar, çanta ve üretim
public class ZaaCraftUI : MonoBehaviour
{
	const float Slot = 25f, BagSlot = 31f;

	public ZcHoldButton jump, hit, use;
	public bool BagOpen { get { return bag != null && bag.activeSelf; } }

	class SlotView { public Image bg; public RawImage icon; public Text count; public Image wear; }
	class RecipeView { public ZcRecipe r; public CanvasGroup group; public Text need; }

	ZaaCraftMode mode;
	Font font;
	GameObject root, bag;
	readonly SlotView[] bar = new SlotView[ZcInventory.HotbarSize];
	readonly SlotView[] grid = new SlotView[ZcInventory.Size];
	readonly SlotView[] armor = new SlotView[4];
	Text stats; string lastStats;
	readonly RawImage[] hearts = new RawImage[10], foods = new RawImage[10];
	readonly List<RecipeView> recipes = new List<RecipeView>();
	RawImage held; Image flash, progress, enemyFill; GameObject progressBg, enemy; Text toast, itemName, enemyName, bagTitle;
	GameObject creativeView; Text modeText;
	int moveFrom = -1, lastHp = -1, lastFood = -1, lastSelected = -1, lastHeldId = -1;
	bool lastTable, lastFurnace;
	float toastT, nameT, flashT, enemyT, swing;

	public void Build(ZaaCraftMode m)
	{
		mode = m;
		font = Resources.GetBuiltinResource<Font>("Arial.ttf");
		root = new GameObject("ZaaCraftCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
		root.transform.SetParent(transform, false);
		Canvas c = root.GetComponent<Canvas>();
		c.renderMode = RenderMode.ScreenSpaceOverlay;
		c.sortingOrder = 150; // mobil kontrollerin (100) üstünde
		CanvasScaler s = root.GetComponent<CanvasScaler>(); // mobil kontrollerle aynı ölçek
		s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		s.referenceResolution = new Vector2(640f, 480f);
		s.screenMatchMode = CanvasScaler.ScreenMatchMode.Shrink;
		Transform rt = root.transform;

		flash = Panel(rt, "Hurt", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1f, 0f, 0f, 0f), false);
		Vector2 bottom = new Vector2(0.5f, 0f), br = new Vector2(1f, 0f), mid = new Vector2(0.5f, 0.5f), top = new Vector2(0.5f, 1f);

		held = Raw(rt, "Held", bottom, new Vector2(10f, 78f), new Vector2(60f, 60f));

		// "Arkaya bak" tuşu üst sıraya alınır, yerine kısayol çubuğu gelir
		GameObject rig = GameObject.Find("CF2-Rig");
		if (rig != null)
			foreach (RectTransform r in rig.GetComponentsInChildren<RectTransform>(true))
				if (r.name == "Mirror")
				{
					r.anchoredPosition = new Vector2(-250f, 137f);
					r.localScale = Vector3.one * 0.77f;
				}

		jump = Hold(rt, "ZIPLA", br, new Vector2(-46f, 137f));
		hit = Hold(rt, "KIR\nVUR", br, new Vector2(-114f, 137f));
		use = Hold(rt, "KOY\nYE", br, new Vector2(-182f, 137f));

		for (int i = 0; i < bar.Length; i++)
		{
			int k = i;
			bar[i] = MakeSlot(rt, bottom, new Vector2(-128f + i * Slot, 17f), Slot, delegate { mode.inv.selected = k; mode.inv.dirty = true; });
		}
		TextButton(rt, "ÇANTA", bottom, new Vector2(103f, 17f), new Vector2(32f, 25f), 8, delegate { if (BagOpen) CloseBag(); else OpenBag(); });

		for (int i = 0; i < 10; i++)
		{
			hearts[i] = Raw(rt, "Heart", bottom, new Vector2(-135f + i * 10f, 37f), new Vector2(10f, 10f));
			foods[i] = Raw(rt, "Food", bottom, new Vector2(91f - i * 10f, 37f), new Vector2(10f, 10f));
		}
		stats = Label(rt, "", bottom, new Vector2(-17f, 37f), new Vector2(44f, 12f), 7);
		stats.color = new Color(0.6f, 1f, 0.4f);
		itemName = Label(rt, "", bottom, new Vector2(-20f, 50f), new Vector2(200f, 14f), 10);

		progressBg = Panel(rt, "Progress", mid, mid, new Vector2(0f, -16f), new Vector2(52f, 5f), new Color(0f, 0f, 0f, 0.6f), false).gameObject;
		progress = Panel(progressBg.transform, "Fill", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-2f, -2f), Color.white, false);

		enemy = Panel(rt, "Enemy", top, top, new Vector2(0f, -48f), new Vector2(130f, 8f), new Color(0f, 0f, 0f, 0.6f), false).gameObject;
		enemyFill = Panel(enemy.transform, "Fill", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-2f, -2f), new Color(0.85f, 0.15f, 0.15f), false);
		enemyName = Label(enemy.transform, "", mid, new Vector2(0f, 10f), new Vector2(130f, 12f), 9);

		toast = Label(rt, "", mid, new Vector2(0f, 48f), new Vector2(420f, 32f), 13);
		BuildBag(rt);
		Refresh();
	}

	// ---------- Çanta ----------
	void BuildBag(Transform rt)
	{
		Vector2 mid = new Vector2(0.5f, 0.5f);
		Image dim = Panel(rt, "Bag", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.6f), true);
		bag = dim.gameObject;
		Image box = Panel(dim.transform, "Box", mid, mid, Vector2.zero, new Vector2(590f, 250f), new Color(0.2f, 0.2f, 0.22f, 0.97f), true);
		Transform b = box.transform;
		bagTitle = Label(b, "ÇANTA", mid, new Vector2(-200f, 110f), new Vector2(180f, 18f), 12);
		Label(b, "Eşyaya, sonra yeni yerine dokun", mid, new Vector2(-200f, 93f), new Vector2(180f, 14f), 8);
		for (int i = 0; i < 4; i++)
		{
			int k = i;
			armor[i] = MakeSlot(b, mid, new Vector2(-96f + i * 26f, 102f), 26f, delegate { if (!mode.inv.TakeOff(k) && !mode.inv.armor[k].Empty) Toast("Çantada yer yok", 1.5f); });
		}
		for (int i = 0; i < ZcInventory.Size; i++)
		{
			int k = i;
			int row = i < 9 ? 3 : i / 9 - 1; // ilk 9 (kısayol çubuğu) en altta
			Vector2 p = new Vector2(-272f + (i % 9) * BagSlot, 62f - row * (BagSlot + 2f) - (row == 3 ? 10f : 0f));
			grid[i] = MakeSlot(b, mid, p, BagSlot, delegate { TapSlot(k); });
		}
		TextButton(b, "SEÇİLENİ AT", mid, new Vector2(-222f, -98f), new Vector2(100f, 24f), 9, delegate
		{
			if (moveFrom < 0) return;
			mode.inv.slots[moveFrom] = default(ZcStack);
			moveFrom = -1; mode.inv.dirty = true;
		});
		TextButton(b, "KAPAT", mid, new Vector2(-52f, -98f), new Vector2(100f, 24f), 10, delegate { CloseBag(); });

		// Üretim listesi (kaydırılabilir)
		Image view = Panel(b, "Recipes", mid, mid, new Vector2(145f, 0f), new Vector2(285f, 236f), new Color(0f, 0f, 0f, 0.35f), true);
		view.gameObject.AddComponent<RectMask2D>();
		var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
		content.SetParent(view.transform, false);
		content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f); content.pivot = new Vector2(0.5f, 1f);
		const float h = 32f;
		content.sizeDelta = new Vector2(0f, ZcItems.Recipes.Count * h);
		content.anchoredPosition = Vector2.zero;
		var sr = view.gameObject.AddComponent<ScrollRect>();
		sr.content = content; sr.viewport = view.rectTransform; sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 20f;
		Vector2 topMid = new Vector2(0.5f, 1f), left = new Vector2(0f, 0.5f);
		for (int i = 0; i < ZcItems.Recipes.Count; i++)
		{
			ZcRecipe r = ZcItems.Recipes[i];
			Image row = Panel(content, "Recipe", topMid, topMid, new Vector2(0f, -h * (i + 0.5f)), new Vector2(277f, h - 3f), new Color(1f, 1f, 1f, 0.13f), true);
			Button btn = row.gameObject.AddComponent<Button>();
			btn.targetGraphic = row;
			btn.onClick.AddListener(delegate { Craft(r); });
			Raw(row.transform, "Icon", left, new Vector2(17f, 0f), new Vector2(24f, 24f)).texture = ZcArt.Icon(r.result);
			Text n = Label(row.transform, ZcItems.Get(r.result).name + (r.count > 1 ? " x" + r.count : ""), left, new Vector2(152f, 6f), new Vector2(238f, 14f), 10);
			n.alignment = TextAnchor.MiddleLeft;
			Text need = Label(row.transform, "", left, new Vector2(152f, -7f), new Vector2(238f, 13f), 8);
			need.alignment = TextAnchor.MiddleLeft;
			recipes.Add(new RecipeView { r = r, group = row.gameObject.AddComponent<CanvasGroup>(), need = need });
		}
		BuildCreative(b);
		TextButton(b, "", mid, new Vector2(-137f, -98f), new Vector2(62f, 24f), 8, delegate { moveFrom = -1; mode.ToggleGameMode(); });
		modeText = b.GetChild(b.childCount - 1).GetComponentInChildren<Text>();
		bag.SetActive(false);
	}

	// Yaratıcı modda tariflerin yerine bütün eşyalar
	void BuildCreative(Transform b)
	{
		Vector2 mid = new Vector2(0.5f, 0.5f), topMid = new Vector2(0.5f, 1f);
		Image view = Panel(b, "Creative", mid, mid, new Vector2(145f, 0f), new Vector2(285f, 236f), new Color(0.12f, 0.1f, 0.18f, 1f), true);
		creativeView = view.gameObject;
		view.gameObject.AddComponent<RectMask2D>();
		var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
		content.SetParent(view.transform, false);
		content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f); content.pivot = new Vector2(0.5f, 1f);
		content.anchoredPosition = Vector2.zero;
		const int cols = 8;
		int n = 0;
		for (int id = 1; id < 100; id++)
		{
			if (ZcItems.Get(id) == null) continue;
			int item = id;
			SlotView v = MakeSlot(content, topMid, new Vector2((n % cols - (cols - 1) * 0.5f) * 34f, -18f - (n / cols) * 34f), 34f, delegate { mode.TakeCreative(item); });
			v.icon.texture = ZcArt.Icon(id);
			v.wear.enabled = false;
			n++;
		}
		content.sizeDelta = new Vector2(0f, ((n + cols - 1) / cols) * 34f + 4f);
		var sr = view.gameObject.AddComponent<ScrollRect>();
		sr.content = content; sr.viewport = view.rectTransform; sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped;
	}

	public void OpenBag() { bag.SetActive(true); moveFrom = -1; mode.inv.dirty = true; }
	public void CloseBag() { bag.SetActive(false); moveFrom = -1; mode.inv.dirty = true; }

	void TapSlot(int k)
	{
		if (moveFrom < 0) { if (!mode.inv.slots[k].Empty) moveFrom = k; }
		else { mode.inv.Move(moveFrom, k); moveFrom = -1; }
		mode.inv.dirty = true;
	}

	void Craft(ZcRecipe r)
	{
		moveFrom = -1;
		bool t = mode.TableNear, f = mode.FurnaceNear;
		if (mode.inv.Craft(r, t, f))
		{
			if (r.station == 2) { mode.StartSmelt(r); Toast("Fırına kondu: " + ZcItems.Get(r.result).name, 1.5f); }
			else Toast(ZcItems.Get(r.result).name + " yapıldı!", 1.5f);
		}
		else if (r.station == 2 && !f) Toast("Önce yakınına Fırın koy", 2f);
		else if (r.station == 1 && !t) Toast("Önce yakınına Çalışma Masası koy", 2f);
		else Toast(mode.inv.CanCraft(r, t, f) ? "Çantada yer yok" : "Malzeme yetmiyor", 1.5f);
	}

	// ---------- Güncelleme ----------
	public void SetVisible(bool v) { if (root.activeSelf != v) root.SetActive(v); }
	public void Toast(string s, float t) { toast.text = s; toastT = t; }
	public void HurtFlash() { flashT = 0.35f; }
	public void Swing() { if (swing <= 0f) swing = 1f; }
	public void EnemyBar(string n, float f)
	{
		enemyName.text = n; enemyT = 3f;
		enemyFill.rectTransform.anchorMax = new Vector2(f, 1f);
	}

	void LateUpdate()
	{
		if (root == null || !root.activeSelf) return;
		float dt = Time.deltaTime;
		if (toastT > 0f) { toastT -= dt; if (toastT <= 0f) toast.text = ""; }
		if (nameT > 0f) { nameT -= dt; if (nameT <= 0f) itemName.text = ""; }
		flashT = Mathf.Max(0f, flashT - dt);
		flash.color = new Color(1f, 0f, 0f, flashT * 1.1f);
		enemyT -= dt;
		enemy.SetActive(enemyT > 0f);
		progressBg.SetActive(mode.mineProgress > 0f);
		progress.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(mode.mineProgress), 1f);

		swing = Mathf.Max(0f, swing - dt * 4f);
		float a = Mathf.Sin(swing * Mathf.PI);
		held.rectTransform.anchoredPosition = new Vector2(10f - a * 14f, 78f + a * 10f);
		held.rectTransform.localRotation = Quaternion.Euler(0f, 0f, a * 40f);

		string st = "Sv " + mode.Level + (mode.inv.ArmorPoints > 0 ? "\nZırh " + mode.inv.ArmorPoints : "");
		if (st != lastStats) { lastStats = st; stats.text = st; }

		int h = Mathf.CeilToInt(mode.hp), f = Mathf.CeilToInt(mode.food);
		if (h != lastHp || f != lastFood)
		{
			lastHp = h; lastFood = f;
			for (int i = 0; i < 10; i++)
			{
				hearts[i].texture = ZcArt.StatIcon(true, Mathf.Clamp(h - i * 2, 0, 2));
				foods[i].texture = ZcArt.StatIcon(false, Mathf.Clamp(f - i * 2, 0, 2));
			}
		}
		if (mode.inv.dirty || (BagOpen && (lastTable != mode.TableNear || lastFurnace != mode.FurnaceNear))) Refresh();
	}

	void Refresh()
	{
		ZcInventory inv = mode.inv;
		inv.dirty = false;
		lastTable = mode.TableNear; lastFurnace = mode.FurnaceNear;
		for (int i = 0; i < bar.Length; i++) Show(bar[i], inv.slots[i], i == inv.selected);
		ZcItem it = inv.HeldItem;
		held.enabled = it != null;
		if (it != null) held.texture = ZcArt.Icon(it.id);
		int heldId = it != null ? it.id : 0;
		if (inv.selected != lastSelected || heldId != lastHeldId)
		{
			lastSelected = inv.selected; lastHeldId = heldId;
			itemName.text = it != null ? it.name + (inv.Held.ench > 0 ? " +" + inv.Held.ench : "") : ""; nameT = 2f;
		}
		if (!BagOpen) return;
		creativeView.SetActive(ZaaCraftMode.Creative);
		modeText.text = ZaaCraftMode.Creative ? "YARATICI" : "HAYATTA\nKALMA";
		for (int i = 0; i < 4; i++) Show(armor[i], inv.armor[i], false);
		for (int i = 0; i < grid.Length; i++) Show(grid[i], inv.slots[i], i == moveFrom);
		bagTitle.text = moveFrom >= 0 ? ZcItems.Get(inv.slots[moveFrom].id).name : "ÇANTA";
		foreach (RecipeView v in recipes)
		{
			string s = "";
			for (int i = 0; i < v.r.need.Length; i += 2)
				s += (i > 0 ? "  +  " : "") + ZcItems.Get(v.r.need[i]).name + " " + inv.Count(v.r.need[i]) + "/" + v.r.need[i + 1];
			if (v.r.station == 1 && !mode.TableNear) s += "   (masa gerekli)";
			if (v.r.station == 2) s += mode.FurnaceNear ? "   (fırında)" : "   (fırın gerekli)";
			v.need.text = s;
			v.group.alpha = inv.CanCraft(v.r, mode.TableNear, mode.FurnaceNear) ? 1f : 0.45f;
		}
	}

	static void Show(SlotView v, ZcStack s, bool selected)
	{
		v.bg.color = selected ? new Color(1f, 1f, 1f, 0.75f) : new Color(0.1f, 0.1f, 0.1f, 0.6f);
		v.icon.enabled = !s.Empty;
		v.count.text = !s.Empty && s.count > 1 ? s.count.ToString() : "";
		ZcItem def = s.Empty ? null : ZcItems.Get(s.id);
		if (def != null) v.icon.texture = ZcArt.Icon(s.id);
		bool worn = def != null && def.durability > 0 && s.wear > 0;
		v.wear.enabled = worn;
		if (worn)
		{
			float f = 1f - s.wear / (float)def.durability;
			v.wear.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.12f, 0.88f, f), 0.14f);
			v.wear.color = Color.Lerp(Color.red, Color.green, f);
		}
	}

	// ---------- Parça üreticiler ----------
	static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pos, Vector2 size)
	{
		var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
		r.SetParent(parent, false);
		r.anchorMin = min; r.anchorMax = max; r.pivot = new Vector2(0.5f, 0.5f);
		r.anchoredPosition = pos; r.sizeDelta = size;
		return r;
	}

	static Image Panel(Transform p, string n, Vector2 min, Vector2 max, Vector2 pos, Vector2 size, Color c, bool touch)
	{
		Image i = Rect(p, n, min, max, pos, size).gameObject.AddComponent<Image>();
		i.color = c; i.raycastTarget = touch;
		return i;
	}

	static RawImage Raw(Transform p, string n, Vector2 anchor, Vector2 pos, Vector2 size)
	{
		RawImage i = Rect(p, n, anchor, anchor, pos, size).gameObject.AddComponent<RawImage>();
		i.raycastTarget = false;
		return i;
	}

	Text Label(Transform p, string s, Vector2 anchor, Vector2 pos, Vector2 size, int fs)
	{
		Text t = Rect(p, "Text", anchor, anchor, pos, size).gameObject.AddComponent<Text>();
		t.font = font; t.text = s; t.fontSize = fs; t.fontStyle = FontStyle.Bold; t.alignment = TextAnchor.MiddleCenter;
		t.color = Color.white; t.raycastTarget = false;
		t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
		Outline o = t.gameObject.AddComponent<Outline>();
		o.effectColor = new Color(0f, 0f, 0f, 0.9f); o.effectDistance = new Vector2(0.7f, -0.7f);
		return t;
	}

	ZcHoldButton Hold(Transform p, string s, Vector2 anchor, Vector2 pos)
	{
		Image i = Panel(p, s, anchor, anchor, pos, new Vector2(58f, 54f), new Color(0f, 0f, 0f, 0.45f), true);
		ZcHoldButton b = i.gameObject.AddComponent<ZcHoldButton>();
		b.image = i; b.onDrag = mode.Look;
		Label(i.transform, s, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 40f), 12);
		return b;
	}

	void TextButton(Transform p, string s, Vector2 anchor, Vector2 pos, Vector2 size, int fs, UnityEngine.Events.UnityAction act)
	{
		Image i = Panel(p, s, anchor, anchor, pos, size, new Color(0.35f, 0.35f, 0.4f, 0.95f), true);
		Button b = i.gameObject.AddComponent<Button>();
		b.targetGraphic = i; b.onClick.AddListener(act);
		Label(i.transform, s, new Vector2(0.5f, 0.5f), Vector2.zero, size, fs);
	}

	SlotView MakeSlot(Transform p, Vector2 anchor, Vector2 pos, float size, UnityEngine.Events.UnityAction act)
	{
		var v = new SlotView();
		v.bg = Panel(p, "Slot", anchor, anchor, pos, new Vector2(size - 1f, size - 1f), new Color(0.1f, 0.1f, 0.1f, 0.6f), true);
		Button b = v.bg.gameObject.AddComponent<Button>();
		b.transition = Selectable.Transition.None; b.onClick.AddListener(act);
		v.icon = Raw(v.bg.transform, "Icon", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.72f, size * 0.72f));
		v.count = Label(v.bg.transform, "", new Vector2(0.5f, 0f), new Vector2(-1f, 6f), new Vector2(size - 3f, 10f), 9);
		v.count.alignment = TextAnchor.LowerRight;
		v.wear = Panel(v.bg.transform, "Wear", new Vector2(0.12f, 0.07f), new Vector2(0.88f, 0.14f), Vector2.zero, Vector2.zero, Color.green, false);
		return v;
	}
}
