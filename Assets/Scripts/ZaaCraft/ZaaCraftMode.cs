using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// ZAACRAFT - Zaaa Basics Mobil içinde Minecraft mekanikleri
// Okul sahnelerinde kendiliğinden başlar; sahne dosyalarında değişiklik gerekmez.
[DefaultExecutionOrder(-50)]
public class ZaaCraftMode : MonoBehaviour
{
	public static ZaaCraftMode Instance;
	public static bool On { get { return Instance != null && Instance.ready; } }
	// Oyun modu: 0 hayatta kalma, 1 yaratıcı
	public static bool Creative
	{
		get { return PlayerPrefs.GetInt("ZcCreative", 0) == 1; }
		set { PlayerPrefs.SetInt("ZcCreative", value ? 1 : 0); PlayerPrefs.Save(); }
	}
	public void ToggleGameMode()
	{
		Creative = !Creative;
		StopMining();
		if (Creative) { hp = MaxHp; food = MaxFood; }
		inv.dirty = true;
		ui.Toast(Creative ? "Yaratıcı mod" : "Hayatta kalma modu", 2f);
	}
	// yaratıcı envanterden seçili kutuya alır
	public void TakeCreative(int id)
	{
		inv.slots[inv.selected] = new ZcStack(id, ZcItems.Get(id).maxStack);
		inv.dirty = true;
		sfx.PlayOneShot(sPop);
	}
	const float Fov = 70f;
	float baseFov, bobPhase, bobAmount;
	Vector3 lastPos;
	// yürürken kafa sallanması
	public static Vector3 Bob(Transform view)
	{
		if (!On || ZaaBossFight.Active) return Vector3.zero;
		float a = Instance.bobAmount * BS, p = Instance.bobPhase;
		return view.right * (Mathf.Sin(p) * a * 0.04f) + Vector3.up * (-Mathf.Abs(Mathf.Cos(p)) * a * 0.06f);
	}
	void StepCamera(float dt)
	{
		Vector3 move = player.transform.position - lastPos; move.y = 0f;
		lastPos = player.transform.position;
		float speed = dt > 0f ? move.magnitude / dt / BS : 0f;   // blok / saniye
		if (speed > 40f) speed = 0f;                              // ışınlanma
		bobAmount = Mathf.Lerp(bobAmount, grounded ? Mathf.Clamp01(speed / 4f) : 0f, 10f * dt);
		if (grounded) bobPhase += Mathf.Min(speed, 7f) * dt * 1.9f;
		float want = Fov * (speed > 6.5f ? 1.15f : 1f);           // koşarken genişler
		cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, want, 8f * dt);
	}
	public static float Pitch { get { return On && !ZaaBossFight.Active ? Instance.pitch : 0f; } }

	const float BS = ZaaCraftWorld.BS;
	const float Reach = BS * 4.5f;          // blok erişimi
	const float AttackReach = BS * 3.6f;    // vuruş erişimi
	const float Gravity = 80f, JumpSpeed = 22.8f;   // yaklaşık 1,25 blok zıplama
	const float RespawnTime = 30f;
	public const int MaxHp = 20, MaxFood = 20;

	class Npc
	{
		public GameObject go; public string label; public float hp, max; public Vector3 home;
		public int loot, lootCount; public float respawn, flash; public SpriteRenderer[] sr;
		public ZaaCraftMob mob; // Zaaa karakteri değil, sonradan doğan canavar
	}

	public GameControllerScript gc;
	public PlayerScript player;
	public readonly ZcInventory inv = new ZcInventory();
	public ZaaCraftWorld world;
	public float hp = MaxHp, food = MaxFood;
	public float mineProgress;
	public bool TableNear { get; private set; }
	public bool FurnaceNear { get; private set; }
	public int xp;
	public int Level { get { return xp / 10; } }
	class Smelt { public ZcRecipe r; public float t; }
	readonly List<Smelt> smelting = new List<Smelt>();
	class Shot { public Transform t; public Vector3 v; public float life; public bool mine; public float dmg; }
	readonly List<Shot> shots = new List<Shot>();
	float mobT = 20f, bowCd;

	ZaaCraftUI ui;
	Camera cam;
	readonly List<Npc> npcs = new List<Npc>();
	bool ready, bossSeen;
	float pitch, baseY, vy, peakY;
	bool grounded = true;
	float attackCd, regenT, exhaustion, starveT, placeCd, tableT, baldiCd, digSoundT;
	int lastNotebooks;
	ZcTarget mining;
	Transform highlight; MeshRenderer highlightR; Material highlightMat;
	AudioSource sfx;
	AudioClip sDig, sBreak, sPlace, sHit, sHurt, sPop, sEat, sBoom, sFuse, sSnap;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	static void Boot()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
		SceneManager.sceneLoaded += OnSceneLoaded;
		OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
	}

	static void OnSceneLoaded(Scene s, LoadSceneMode m)
	{
		if (s.name == "MainMenu") { new GameObject("ZaaCraftMenu").AddComponent<ZaaCraftMenu>(); return; }
		if (Instance != null) return;
		if (s.name != "School" && s.name != "School2" && s.name != "SchoolBlur") return;
		new GameObject("ZaaCraft").AddComponent<ZaaCraftMode>();
	}

	void Awake() { Instance = this; }
	void OnDestroy() { if (Instance == this) Instance = null; }

	void Start()
	{
		gc = FindObjectOfType<GameControllerScript>();
		if (gc == null || gc.player == null || gc.player.cc == null) { enabled = false; return; }
		player = gc.player;
		cam = gc.playerCamera != null ? gc.playerCamera : Camera.main;
		baseY = player.transform.position.y;
		peakY = baseY;
		SetupBody();
		baseFov = cam.fieldOfView;
		cam.fieldOfView = Fov;
		lastPos = player.transform.position;

		world = gameObject.AddComponent<ZaaCraftWorld>();
		world.Init(cam);
		world.onExplode = OnExplode;

		AddNpc(gc.baldi, "Baldi", 100, ZcItems.Diamond, 2);
		if (gc.GameCustomer != null && gc.GameCustomer.ExtraBaldis != null)
			foreach (Baldis b in gc.GameCustomer.ExtraBaldis) if (b != null) AddNpc(b.Baldi, "Baldi", 100, ZcItems.Diamond, 1);
		AddNpc(gc.principal, "Müdür", 75, ZcItems.Iron, 3);
		AddNpc(gc.playtime, "Playtime", 50, ZcItems.Apple, 3);
		AddNpc(gc.gottaSweep, "Süpürge", 100, ZcItems.Stick, 8);
		AddNpc(gc.bully, "Zorba", 75, ZcItems.Gunpowder, 3);
		AddNpc(gc.firstPrize, "1. Ödül", 150, ZcItems.Iron, 6);
		AddNpc(gc.crafters, "Crafters", 75, ZcItems.Gunpowder, 4);

		sfx = gameObject.AddComponent<AudioSource>();
		sfx.playOnAwake = false; sfx.spatialBlend = 0f;
		sDig = ZcArt.Noise("ZcDig", 0.12f, 0.25f, 0.35f, 1);
		sBreak = ZcArt.Noise("ZcBreak", 0.25f, 0.3f, 0.6f, 2);
		sPlace = ZcArt.Noise("ZcPlace", 0.14f, 0.12f, 0.7f, 3);
		sHit = ZcArt.Noise("ZcHit", 0.13f, 0.5f, 0.6f, 4);
		sHurt = ZcArt.Tone("ZcHurt", 0.22f, 330f, 140f, 0.5f, true);
		sPop = ZcArt.Tone("ZcPop", 0.09f, 500f, 1100f, 0.35f, false);
		sEat = ZcArt.Noise("ZcEat", 0.3f, 0.6f, 0.45f, 5);
		sBoom = ZcArt.Noise("ZcBoom", 1.3f, 0.06f, 1f, 6);
		sFuse = ZcArt.Noise("ZcFuse", 0.8f, 0.9f, 0.3f, 7);
		sSnap = ZcArt.Noise("ZcSnap", 0.18f, 0.8f, 0.6f, 8);

		BuildHighlight();
		ui = gameObject.AddComponent<ZaaCraftUI>();
		ui.Build(this);
		lastNotebooks = gc.notebooks;
		PlaceStarterChest();
		ready = true;
		ui.Toast("ZAACRAFT: Yanındaki sandığı aç!", 5f);
	}

	// Uzun oyuncu gövdesini Minecraft boyuna indir: 1,8 blok yükseklik, 0,6 blok genişlik
	void SetupBody()
	{
		CharacterController cc = player.cc;
		float sy = Mathf.Max(0.01f, player.transform.lossyScale.y);
		const float h = BS * 1.8f;
		cc.radius = BS * 0.3f;
		cc.height = h / sy;
		cc.center = new Vector3(0f, (0.2f + h * 0.5f - baseY) / sy, 0f);
		CameraScript cs = cam.GetComponent<CameraScript>();
		if (cs != null) cs.offset = new Vector3(0f, BS * 1.62f + 0.2f - baseY, 0f);
	}

	void AddNpc(GameObject go, string label, float max, int loot, int count)
	{
		if (go == null) return;
		foreach (Npc o in npcs) if (o.go == go) return;
		npcs.Add(new Npc { go = go, label = label, hp = max, max = max, home = go.transform.position, loot = loot, lootCount = count, sr = go.GetComponentsInChildren<SpriteRenderer>(true) });
	}

	void PlaceStarterChest()
	{
		Vector3 p = player.transform.position; p.y = 1f;
		Vector3[] dirs = { player.transform.right, -player.transform.right, player.transform.forward, -player.transform.forward };
		for (int dist = 2; dist >= 1; dist--)
			foreach (Vector3 d in dirs)
			{
				Vector3Int c = ZaaCraftWorld.CellOf(p + d * BS * dist); c.y = 0;
				Vector3 center = ZaaCraftWorld.CenterOf(c);
				if (Physics.Linecast(p, center, 1, QueryTriggerInteraction.Ignore)) continue;
				if (Physics.CheckBox(center, Vector3.one * BS * 0.45f, Quaternion.identity, 1 | (1 << 2), QueryTriggerInteraction.Ignore)) continue;
				if (OverlapsPlayer(c)) continue;
				if (world.Place(c, ZcItems.Chest)) return;
			}
		GiveStarterItems(); // sandığa yer yoksa eşyaları doğrudan ver
	}

	void GiveStarterItems()
	{
		Give(ZcItems.Pick(0), 1); Give(ZcItems.Axe(0), 1);
		Give(ZcItems.Log, Random.Range(3, 6)); Give(ZcItems.Stick, Random.Range(2, 6));
		Give(ZcItems.Apple, Random.Range(2, 4)); Give(ZcItems.Bread, Random.Range(1, 3));
	}

	void Give(int id, int count)
	{
		if (inv.Add(id, count) > 0) ui.Toast("Çanta dolu!", 1.5f);
		sfx.PlayOneShot(sPop);
	}

	// ---------- Ana döngü ----------
	void Update()
	{
		if (!ready) return;
		if (player.gameOver) { ui.SetVisible(false); highlight.gameObject.SetActive(false); return; }

		if (ZaaBossFight.Active)
		{
			// Boss savaşı kendi kurallarıyla oynanır
			if (!bossSeen) { bossSeen = true; world.ClearBlocks(); ClearMobs(); ui.SetVisible(false); StopMining(); cam.fieldOfView = baseFov; }
			StepVertical(false);
			return;
		}

		bool playing = Time.timeScale > 0f;
		ui.SetVisible(playing);
		if (!playing) { StopMining(); return; }

		float dt = Time.deltaTime;
		attackCd -= dt; placeCd -= dt; baldiCd -= dt; bowCd -= dt;
		StepVertical(ui.jump.held || Input.GetKey(KeyCode.J));
		StepCamera(dt);
		if (!ui.BagOpen)
		{
			pitch = Mathf.Clamp(pitch - ControlFreak2.CF2Input.GetAxis("Mouse Y") * player.mouseSensitivity, -90f, 90f);
			StepHands(dt);
		}
		else StopMining();
		StepHunger(dt);
		StepNpcs(dt);
		StepMobs(dt);
		StepShots(dt);
		StepSmelting(dt);

		tableT -= dt;
		if (tableT <= 0f)
		{
			tableT = 0.3f;
			TableNear = world.Near(ZcItems.Table, player.transform.position, BS * 5f);
			FurnaceNear = world.Near(ZcItems.Furnace, player.transform.position, BS * 5f);
		}
		if (gc.notebooks > lastNotebooks)
		{
			Give(ZcItems.Diamond, gc.notebooks - lastNotebooks);
			ui.Toast("Defter ödülü: +1 Elmas", 2.5f);
			lastNotebooks = gc.notebooks;
		}
	}

	// Kırma/zıplama tuşunu basılı tutup kaydırınca da etrafa bakılır
	public void Look(Vector2 delta)
	{
		if (!ready || Time.timeScale == 0f) return;
		player.AddLook(delta.x / Screen.width * 200f);
		pitch = Mathf.Clamp(pitch - delta.y / Screen.height * 90f, -90f, 90f);
	}

	// ---------- Zıplama ve yer çekimi ----------
	void StepVertical(bool wantJump)
	{
		float dt = Mathf.Min(Time.deltaTime, 0.05f);
		CharacterController cc = player.cc;
		if (dt <= 0f) return;
		if (!cc.enabled || player.fliparoo != 0f) { vy = 0f; peakY = baseY; return; }
		float y = player.transform.position.y;
		if (wantJump && grounded && !player.jumpRope) { vy = JumpSpeed; grounded = false; exhaustion += 0.1f; }
		if (y <= baseY + 0.001f && vy <= 0f)
		{
			vy = 0f; grounded = true; peakY = baseY; player.height = baseY;
			return;
		}
		vy = Mathf.Max(vy - Gravity * dt, -90f);
		float dy = Mathf.Max(vy * dt, baseY - y);
		CollisionFlags f = cc.Move(Vector3.up * dy);
		y = player.transform.position.y;
		peakY = Mathf.Max(peakY, y);
		if (vy > 0f && (f & CollisionFlags.Above) != 0) vy = 0f;
		if (vy <= 0f && ((f & CollisionFlags.Below) != 0 || y <= baseY + 0.001f))
		{
			float fall = (peakY - y) / BS;
			if (!grounded && fall > 3.3f) Hurt(Mathf.Floor(fall - 3f), false);
			grounded = true; vy = 0f; peakY = y;
		}
		else grounded = false;
		player.height = Mathf.Max(y, baseY);
	}

	// ---------- Kırma, vurma, koyma ----------
	Ray AimRay() { return new Ray(cam.transform.position, cam.transform.forward); }

	void StepHands(float dt)
	{
		RaycastHit hit;
		Ray ray = AimRay();
		bool has = world.Aim(ray, Reach, out hit);
		ZcTarget t = has ? world.TargetFrom(hit) : null;
		float wallDist = has ? hit.distance : Reach;

		bool hold = ui.hit.held || Input.GetKey(KeyCode.R);
		bool usePressed = ui.use.ConsumePress() || Input.GetKeyDown(KeyCode.F);
		bool useHeld = ui.use.held || Input.GetKey(KeyCode.F);

		if (hold)
		{
			Npc n = FindNpc(ray, Mathf.Min(AttackReach, wallDist));
			if (n != null) { StopMining(); if (attackCd <= 0f) Attack(n); }
			else if (t != null) Mine(t, dt);
			else StopMining();
			ui.Swing();
		}
		else StopMining();

		ShowHighlight(t);

		if (usePressed) Use(t, has, hit);
		else if (useHeld && placeCd <= 0f && inv.HeldItem != null && inv.HeldItem.block) PlaceHeld(has, hit);
	}

	void StopMining() { mining = null; mineProgress = 0f; }

	void Mine(ZcTarget t, float dt)
	{
		if (!t.Same(mining))
		{
			mining = t; mineProgress = 0f;
			if (t.kind == ZcTarget.Kind.Wall && !world.WallBreakable(t.wall)) t.hardness = -1f;
		}
		else t = mining;
		if (t.hardness < 0f) { ui.Toast("Dış duvar kırılamaz", 1f); return; }
		ZcItem held = inv.HeldItem;
		mineProgress += dt / ZcItems.BreakTime(t.hardness, t.tool, held, inv.Held.ench);
		digSoundT -= dt;
		if (digSoundT <= 0f) { digSoundT = 0.22f; sfx.PlayOneShot(sDig); }
		if (Creative)
		{
			if (attackCd > 0f) { mineProgress = 0f; return; }
			attackCd = 0.25f; mineProgress = 1f;
		}
		if (mineProgress < 1f) return;

		bool rightTool = held != null && held.tool == t.tool;
		mining = null; mineProgress = 0f;
		exhaustion += 0.05f;
		xp++;
		sfx.PlayOneShot(sBreak);
		if (t.kind == ZcTarget.Kind.Block)
		{
			int id = world.IdAt(t.cell);
			world.RemoveBlock(t.cell, true);
			if (id == ZcItems.Chest) { GiveStarterItems(); ui.Toast("Sandık kırıldı, içindekiler alındı", 2f); }
			else if (id != 0 && (rightTool || t.tool != ZcTool.Pickaxe)) Give(id, 1);
		}
		else if (t.kind == ZcTarget.Kind.Wall)
		{
			world.BreakWall(t.wall, t.cellIndex);
			if (rightTool) Give(ZcItems.Cobble, 1); else ui.Toast("Taş almak için kazma kullan", 1.5f);
			Noise(t.center, 1f); // duvar kırmak gürültü yapar
		}
		else
		{
			bool locker = t.tool == ZcTool.Pickaxe;
			t.go.SetActive(false);
			world.Burst(t.center, locker ? ZcItems.IronBlock : ZcItems.Planks, 8, 9f);
			if (locker)
			{
				Give(ZcItems.Iron, 1);
				if (Random.value < 0.35f) Give(ZcItems.Gunpowder, 1);
				if (Random.value < 0.35f) Give(ZcItems.Wire, 3);
			}
			else Give(ZcItems.Planks, t.go.name == "Desk" ? 4 : 2);
		}
		if (!Creative && held != null && inv.WearHeld(1)) ToolBroke(held);
	}

	void ToolBroke(ZcItem it) { sfx.PlayOneShot(sSnap); ui.Toast(it.name + " kırıldı!", 2f); }

	void Noise(Vector3 p, float priority)
	{
		foreach (Npc n in npcs)
		{
			if (!n.go.activeInHierarchy) continue;
			BaldiScript b = n.go.GetComponent<BaldiScript>();
			if (b != null && b.isActiveAndEnabled) b.Hear(p, priority);
		}
	}

	void Use(ZcTarget t, bool has, RaycastHit hit)
	{
		if (t != null && t.kind == ZcTarget.Kind.Block)
		{
			int id = world.IdAt(t.cell);
			if (id == ZcItems.Table) { TableNear = true; ui.OpenBag(); return; }
			if (id == ZcItems.Furnace) { FurnaceNear = true; ui.OpenBag(); ui.Toast("Fırın tarifleri listenin altında", 2f); return; }
			if (id == ZcItems.Lever) { world.ToggleLever(t.cell); sfx.PlayOneShot(sPlace); return; }
			if (id == ZcItems.EnchantTable) { Enchant(); return; }
			if (id == ZcItems.Chest)
			{
				world.RemoveBlock(t.cell, true);
				GiveStarterItems();
				ui.Toast("Kazma ve balta aldın! Masaları balta, duvarları kazmayla kır", 4f);
				return;
			}
			if (id == ZcItems.Tnt) { world.Ignite(t.cell, 4f); sfx.PlayOneShot(sFuse); ui.Toast("KAÇ!", 1.5f); return; }
		}
		ZcItem held = inv.HeldItem;
		if (held == null) return;
		if (held.armor > 0)
		{
			inv.EquipHeld();
			sfx.PlayOneShot(sPlace);
			ui.Toast(held.name + " giyildi (zırh " + inv.ArmorPoints + ")", 1.5f);
			return;
		}
		if (held.id == ZcItems.Bow)
		{
			if (bowCd > 0f) return;
			if (inv.Count(ZcItems.Arrow) < 1) { ui.Toast("Ok yok", 1f); return; }
			bowCd = 0.8f;
			inv.Remove(ZcItems.Arrow, 1);
			Shoot(cam.transform.position + cam.transform.forward, cam.transform.forward * 75f, true, 8f + inv.Held.ench * 2f);
			if (inv.WearHeld(1)) ToolBroke(held);
			return;
		}
		if (held.food > 0)
		{
			if (food >= MaxFood && hp >= MaxHp) { ui.Toast("Tokum", 1f); return; }
			food = Mathf.Min(MaxFood, food + held.food);
			inv.UseHeld();
			sfx.PlayOneShot(sEat);
			return;
		}
		if (held.block) PlaceHeld(has, hit);
	}

	void PlaceHeld(bool has, RaycastHit hit)
	{
		placeCd = 0.25f;
		if (!has) return;
		Vector3Int c = ZaaCraftWorld.CellOf(hit.point + hit.normal * 0.3f);
		if (world.IdAt(c) != 0) c += Vector3Int.RoundToInt(hit.normal); // ince bloğun (tel, şalter) yanına/üstüne
		if (inv.Held.id != ZcItems.Wire && OverlapsPlayer(c)) return;
		Vector3 center = ZaaCraftWorld.CenterOf(c);
		foreach (Npc n in npcs)
		{
			if (!n.go.activeInHierarchy) continue;
			Vector3 d = n.go.transform.position - center;
			if (new Vector2(d.x, d.z).magnitude < 2.4f && center.y < 9f && Mathf.Abs(d.y) < 12f) return;
		}
		if (!world.Place(c, inv.Held.id)) return;
		if (!Creative) inv.UseHeld();
		sfx.PlayOneShot(sPlace);
	}

	bool OverlapsPlayer(Vector3Int c)
	{
		Bounds b = new Bounds(ZaaCraftWorld.CenterOf(c), Vector3.one * (BS - 0.1f));
		float feet = player.transform.position.y - baseY + 0.2f;
		Vector3 p = player.transform.position;
		return b.Intersects(new Bounds(new Vector3(p.x, feet + BS * 0.9f, p.z), new Vector3(BS * 0.62f, BS * 1.8f, BS * 0.62f)));
	}

	// ---------- Karakterlerle savaş ----------
	Npc FindNpc(Ray ray, float reach)
	{
		Npc best = null;
		float bestD = reach;
		foreach (Npc n in npcs)
		{
			if (!n.go.activeInHierarchy) continue;
			if (n.mob != null)
			{
				float md;
				if (n.mob.Box.IntersectRay(ray, out md) && md < bestD) { bestD = Mathf.Max(0f, md); best = n; }
				continue;
			}
			foreach (SpriteRenderer s in n.sr)
			{
				if (s == null || !s.enabled || !s.gameObject.activeInHierarchy) continue;
				Bounds b = s.bounds;
				// Görüntü düz olduğu için kutuyu biraz kalınlaştırıp daralt
				b = new Bounds(b.center, new Vector3(Mathf.Clamp(b.size.x, 1.5f, 4f), b.size.y, Mathf.Clamp(b.size.z, 1.5f, 4f)));
				float d;
				if (b.IntersectRay(ray, out d) && d < bestD) { bestD = Mathf.Max(0f, d); best = n; }
			}
		}
		return best;
	}

	void Attack(Npc n)
	{
		attackCd = 0.5f;
		ZcItem held = inv.HeldItem;
		float dmg = (held != null ? held.damage : 1) + inv.Held.ench * 1.25f;
		if (!grounded && vy < 0f) dmg *= 1.5f; // düşerken kritik vuruş
		exhaustion += 0.1f;
		if (held != null && inv.WearHeld(held.tool == ZcTool.Sword ? 1 : 2)) ToolBroke(held);
		if (gc.spoopMode && n.mob == null && n.go != gc.principal) player.ResetGuilt("bullying", 1f);
		DamageNpc(n, dmg, player.transform.position, 4f);
	}

	void DamageNpc(Npc n, float dmg, Vector3 from, float push)
	{
		n.hp -= dmg;
		n.flash = 0.25f;
		sfx.PlayOneShot(sHit);
		NavMeshAgent agent = n.go.GetComponent<NavMeshAgent>();
		Vector3 d = n.go.transform.position - from; d.y = 0f;
		if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Move(d.normalized * push);
		BaldiScript bs = n.go.GetComponent<BaldiScript>();
		if (bs != null) bs.timeToMove += 0.25f;
		ui.EnemyBar(n.label, Mathf.Clamp01(n.hp / n.max));
		if (n.hp > 0f) return;

		xp += n.mob != null ? 5 : 15;
		if (n.mob != null) { KillMob(n); return; }
		Give(n.loot, n.lootCount);
		ui.Toast(n.label + " yenildi! +" + n.lootCount + " " + ZcItems.Get(n.loot).name, 3f);
		RestoreTint(n);
		n.hp = n.max;
		if (n.go == gc.playtime && player.jumpRope) player.DeactivateJumpRope();
		player.sweeping = false; player.hugging = false;
		BullyScript bully = n.go.GetComponent<BullyScript>();
		if (bully != null)
		{
			// Zorba yok olmak için kendi saklanma düzenini kullanır
			n.go.transform.position -= Vector3.up * 20f;
			bully.active = false; bully.spoken = false; bully.activeTime = 0f; bully.guilt = 0f; bully.waitTime = 90f;
			return;
		}
		n.go.SetActive(false);
		n.respawn = RespawnTime;
	}

	static void RestoreTint(Npc n)
	{
		n.flash = 0f;
		if (n.mob != null) { n.mob.Tint(Color.white); return; }
		foreach (SpriteRenderer s in n.sr) if (s != null) s.color = Color.white;
	}

	void StepNpcs(float dt)
	{
		foreach (Npc n in npcs)
		{
			if (n.respawn > 0f)
			{
				n.respawn -= dt;
				if (n.respawn <= 0f)
				{
					n.go.SetActive(true);
					NavMeshAgent a = n.go.GetComponent<NavMeshAgent>();
					if (a != null) a.Warp(n.home);
				}
				continue;
			}
			if (n.flash > 0f)
			{
				n.flash -= dt;
				if (n.flash <= 0f) RestoreTint(n);
				else if (n.mob != null) n.mob.Tint(new Color(1f, 0.4f, 0.4f));
				else foreach (SpriteRenderer s in n.sr) if (s != null) s.color = new Color(1f, 0.4f, 0.4f);
			}
			if (n.go.activeInHierarchy && n.go.GetComponent<BaldiScript>() != null) TryBaldiHit(n);
		}
	}

	// Baldi artık tek dokunuşta bitirmez: 3 kalp götürür
	void TryBaldiHit(Npc n)
	{
		if (baldiCd > 0f || gc.debugMode) return;
		Vector3 p = player.transform.position, b = n.go.transform.position;
		if (new Vector2(p.x - b.x, p.z - b.z).magnitude > 3.6f) return;
		if (p.y - baseY > BS * 2.4f) return; // yeterince yüksekteysen yetişemez
		if (Physics.Linecast(new Vector3(b.x, 3.5f, b.z), new Vector3(p.x, p.y - 0.8f, p.z), 1, QueryTriggerInteraction.Ignore)) return;
		baldiCd = 1.3f;
		BaldiScript bs = n.go.GetComponent<BaldiScript>();
		bs.timeToMove = Mathf.Max(bs.timeToMove, 1.1f); // kaçma fırsatı
		Hurt(6f);
	}

	// PlayerScript çağırır: true dönerse eski "tek dokunuşta oyun bitti" kuralı çalışmaz
	public static bool HandlesBaldiTouch() { return On && !ZaaBossFight.Active; }

	// BaldiScript her cetvel vuruşunda çağırır
	public static void OnBaldiSlap(Transform baldi)
	{
		if (!On || ZaaBossFight.Active) return;
		if (Instance.world.BaldiSlap(baldi.position, Instance.player.transform.position)) Instance.sfx.PlayOneShot(Instance.sBreak);
	}

	// Karakterlerin görüş ışını: kısalan oyuncu gövdesinin üstünden geçmesin
	public static Vector3 SightDirection(Vector3 origin, Transform target, Vector3 normal)
	{
		return On ? target.position - origin : normal;
	}

	// ---------- Canavarlar ----------
	void StepMobs(float dt)
	{
		mobT -= dt;
		if (mobT <= 0f && gc.spoopMode)
		{
			mobT = 22f;
			int alive = 0;
			foreach (Npc n in npcs) if (n.mob != null) alive++;
			if (alive < 4) SpawnMob();
		}
		for (int i = npcs.Count - 1; i >= 0; i--)
		{
			Npc n = npcs[i];
			if (n.mob == null) continue;
			if (n.go == null) { npcs.RemoveAt(i); continue; }
			ZaaCraftMob.Act act = n.mob.Step(dt, player.transform.position, player.walkSpeed * 5f);
			if (act == ZaaCraftMob.Act.Hit) Hurt(3f);
			else if (act == ZaaCraftMob.Act.Shoot)
			{
				Vector3 from = n.go.transform.position + Vector3.up * 3.6f;
				Shoot(from, (player.transform.position - from).normalized * 45f, false, 3f);
			}
			else if (act == ZaaCraftMob.Act.Explode)
			{
				Vector3 p = n.go.transform.position + Vector3.up * 1.5f;
				npcs.RemoveAt(i);
				Destroy(n.go);
				world.ExplodeAt(p, BS * 1.8f);
				break; // patlama listeden başka canavarları da silmiş olabilir
			}
		}
	}

	void SpawnMob()
	{
		NavMeshAgent like = gc.baldi != null ? gc.baldi.GetComponent<NavMeshAgent>() : null;
		for (int tries = 0; tries < 20; tries++)
		{
			Vector2 r = Random.insideUnitCircle.normalized * Random.Range(35f, 75f);
			NavMeshHit nh;
			if (!NavMesh.SamplePosition(player.transform.position + new Vector3(r.x, -baseY, r.y), out nh, 6f, NavMesh.AllAreas)) continue;
			// Oyuncunun gözünün önünde doğmasın
			if (!Physics.Linecast(nh.position + Vector3.up * 3f, player.transform.position, 1, QueryTriggerInteraction.Ignore)) continue;
			ZaaCraftMob m = ZaaCraftMob.Create((ZaaCraftMob.Kind)Random.Range(0, 3), nh.position, world.blockMat, like != null ? like.agentTypeID : 0);
			m.transform.SetParent(transform, true);
			npcs.Add(new Npc { go = m.gameObject, label = m.Label, hp = m.MaxHp, max = m.MaxHp, home = nh.position, sr = new SpriteRenderer[0], mob = m });
			return;
		}
	}

	void KillMob(Npc n)
	{
		world.Burst(n.go.transform.position + Vector3.up * 2f, n.mob.PieceId, 8, 9f);
		if (n.mob.kind == ZaaCraftMob.Kind.Zombi) Give(ZcItems.Meat, Random.Range(1, 3));
		else if (n.mob.kind == ZaaCraftMob.Kind.Iskelet) Give(ZcItems.Arrow, Random.Range(2, 6));
		else Give(ZcItems.Gunpowder, Random.Range(1, 3));
		npcs.Remove(n);
		Destroy(n.go);
	}

	void ClearMobs()
	{
		for (int i = npcs.Count - 1; i >= 0; i--)
			if (npcs[i].mob != null) { Destroy(npcs[i].go); npcs.RemoveAt(i); }
		foreach (Shot s in shots) if (s.t != null) Destroy(s.t.gameObject);
		shots.Clear();
	}

	// ---------- Oklar ----------
	void Shoot(Vector3 from, Vector3 vel, bool mine, float dmg)
	{
		var go = new GameObject("ZcArrow");
		go.transform.SetParent(transform, false);
		go.transform.position = from;
		go.transform.rotation = Quaternion.LookRotation(vel);
		go.transform.localScale = new Vector3(0.12f, 0.12f, 1.4f);
		go.AddComponent<MeshFilter>().sharedMesh = ZcArt.BlockMesh(ZcItems.Planks);
		go.AddComponent<MeshRenderer>().sharedMaterial = world.blockMat;
		shots.Add(new Shot { t = go.transform, v = vel, life = 3f, mine = mine, dmg = dmg });
		sfx.PlayOneShot(sPlace);
	}

	void StepShots(float dt)
	{
		for (int i = shots.Count - 1; i >= 0; i--)
		{
			Shot s = shots[i];
			s.life -= dt;
			if (s.mine) s.v.y -= 12f * dt;
			Vector3 p = s.t.position, step = s.v * dt;
			float len = step.magnitude;
			RaycastHit hit;
			bool wall = world.Aim(new Ray(p, step), len, out hit);
			if (wall) len = hit.distance;
			bool done = wall || s.life <= 0f;
			if (s.mine)
			{
				Npc n = FindNpc(new Ray(p, step), len);
				if (n != null)
				{
					if (gc.spoopMode && n.mob == null && n.go != gc.principal) player.ResetGuilt("bullying", 1f);
					DamageNpc(n, s.dmg, p, 2f);
					done = true;
				}
			}
			else
			{
				Vector3 d = player.transform.position + Vector3.down - p;
				float along = Mathf.Clamp(Vector3.Dot(d, step.normalized), 0f, len);
				if ((d - step.normalized * along).magnitude < 1.3f) { Hurt(s.dmg); done = true; }
			}
			if (done) { Destroy(s.t.gameObject); shots.RemoveAt(i); continue; }
			s.t.position = p + step;
			s.t.rotation = Quaternion.LookRotation(s.v);
		}
	}

	// ---------- Fırın ve büyü ----------
	public void StartSmelt(ZcRecipe r)
	{
		smelting.Add(new Smelt { r = r, t = 5f });
		sfx.PlayOneShot(sFuse);
	}

	void StepSmelting(float dt)
	{
		if (smelting.Count == 0) return;
		smelting[0].t -= dt; // fırın sırayla pişirir
		if (smelting[0].t > 0f) return;
		ZcRecipe r = smelting[0].r;
		smelting.RemoveAt(0);
		Give(r.result, r.count);
		ui.Toast("Fırın: " + ZcItems.Get(r.result).name + " hazır", 2f);
	}

	void Enchant()
	{
		ZcItem it = inv.HeldItem;
		if (it == null || it.durability <= 0) { ui.Toast("Büyülemek için eline alet, kılıç, yay veya zırh al", 2.5f); return; }
		if (inv.Held.ench >= 3) { ui.Toast("Zaten en yüksek büyüde", 1.5f); return; }
		int cost = 2 + inv.Held.ench * 2;
		if (Level < cost) { ui.Toast(cost + " seviye gerekli (sende " + Level + ")", 2f); return; }
		inv.EnchantHeld();
		xp -= cost * 10;
		sfx.PlayOneShot(sPop);
		ui.Toast(it.name + " büyülendi: +" + inv.Held.ench, 2.5f);
	}

	void OnExplode(Vector3 p, float r)
	{
		sfx.PlayOneShot(sBoom);
		Noise(p, 3f);
		foreach (Npc n in npcs.ToArray())
		{
			if (!n.go.activeInHierarchy) continue;
			float d = (n.go.transform.position + Vector3.up * 2f - p).magnitude;
			if (d < r) DamageNpc(n, Mathf.Lerp(80f, 20f, d / r), p, 8f);
		}
		float pd = (player.transform.position - p).magnitude;
		if (pd < r) Hurt(Mathf.Lerp(18f, 3f, pd / r));
	}

	// ---------- Can ve açlık ----------
	public void Hurt(float dmg, bool armor = true)
	{
		if (dmg <= 0f || gc.debugMode || player.gameOver || Creative) return;
		if (armor && inv.ArmorPoints > 0)
		{
			dmg = inv.Protect(dmg);
			string broke = inv.WearArmor();
			if (broke != null) { sfx.PlayOneShot(sSnap); ui.Toast(broke + " kırıldı!", 2f); }
		}
		hp -= dmg;
		sfx.PlayOneShot(sHurt);
		ui.HurtFlash();
		if (hp > 0f) return;
		hp = 0f;
		ui.CloseBag();
		player.gameOver = true;
		RenderSettings.skybox = player.blackSky;
		player.StartCoroutine(player.KeepTheHudOff());
	}

	void StepHunger(float dt)
	{
		if (Creative) { hp = MaxHp; food = MaxFood; exhaustion = 0f; return; }
		Vector3 v = player.cc.velocity; v.y = 0f;
		if (v.magnitude > 1f)
			exhaustion += dt * (Singleton<InputManager>.Instance.GetActionKey(InputAction.Run) ? 0.22f : 0.05f);
		if (exhaustion >= 4f) { exhaustion -= 4f; food = Mathf.Max(0f, food - 1f); }
		if (hp < MaxHp && food >= 16f)
		{
			regenT += dt;
			if (regenT >= 3f) { regenT = 0f; hp = Mathf.Min(MaxHp, hp + 1f); exhaustion += 1.5f; }
		}
		else regenT = 0f;
		if (food <= 0f && hp > 2f)
		{
			starveT += dt;
			if (starveT >= 4f) { starveT = 0f; Hurt(1f, false); }
		}
	}

	// ---------- Bakılan bloğun çerçevesi ----------
	void BuildHighlight()
	{
		var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
		go.name = "ZcHighlight";
		Collider c = go.GetComponent<Collider>();
		c.enabled = false; Destroy(c);
		highlight = go.transform;
		highlight.SetParent(transform, false);
		highlightR = go.GetComponent<MeshRenderer>();
		highlightMat = new Material(Shader.Find("Sprites/Default"));
		highlightR.sharedMaterial = highlightMat;
		highlightR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		go.SetActive(false);
	}

	void ShowHighlight(ZcTarget t)
	{
		highlight.gameObject.SetActive(t != null);
		if (t == null) return;
		highlight.position = t.center;
		highlight.localScale = t.size + Vector3.one * 0.06f;
		if (mining != null && mineProgress > 0f)
		{
			highlightMat.mainTexture = ZcArt.Crack((int)(mineProgress * 8f));
			highlightMat.color = Color.white;
		}
		else
		{
			highlightMat.mainTexture = Texture2D.whiteTexture;
			highlightMat.color = new Color(1f, 1f, 1f, 0.12f);
		}
	}
}
