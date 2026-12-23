using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ZAA BOSS SAVAŞI
// Zaa modu (School sahnesi, hikaye modu): 3 çıkıştan sonra 4. çıkışa yaklaşınca Zaa yolu keser.
// İlk eşya fırlatılınca 3 sn kaçış süresi, sonra şarkı başlar ve kovalamaca başlar.
// 20 can, her eşya 2 can (10 isabet). Elde tek eşya. Her 2 sn haritada rastgele eşya çıkar, eşyalar silinmez.
// Yakalanırsan ana menü. Kazanırsan çıkış açılır.
[DefaultExecutionOrder(1000)]
public class ZaaBossFight : MonoBehaviour
{
	public static bool Active;
	public const string UnlockKey = "ZaaBossUnlocked";
	public const string DirectKey = "ZaaBossDirect";

	const string BossScene = "School";
	const string MenuScene = "MainMenu";
	const int MaxHp = 20;
	const int Damage = 2;
	const float TriggerDistance = 70f;
	const float SpawnEvery = 2f;
	const int MaxPickups = 25;
	const float PickupRadius = 5f;
	const float CatchRadius = 4f;
	const float ThrowSpeed = 160f;
	const float CountdownTime = 3f;
	const float StunTime = 0.8f;
	const float LoopStart = 1.254f;
	const float LoopEnd = 138.066f;

	// Şarkıdaki vuruş zamanları (99.4 BPM, analizle çıkarıldı)
	static readonly float[] Beats = { 1.254f, 1.858f, 2.461f, 3.065f, 3.669f, 4.272f, 4.876f, 5.457f, 6.060f, 6.664f, 7.268f, 7.872f, 8.475f, 9.056f, 9.660f, 10.263f, 10.867f, 11.471f, 12.074f, 12.655f, 13.259f, 13.862f, 14.466f, 15.070f, 15.650f, 16.254f, 16.858f, 17.461f, 18.065f, 18.669f, 19.273f, 19.876f, 20.457f, 21.060f, 21.664f, 22.268f, 22.872f, 23.452f, 24.056f, 24.660f, 25.263f, 25.867f, 26.471f, 27.074f, 27.655f, 28.259f, 28.862f, 29.327f, 29.907f, 30.511f, 31.115f, 31.718f, 32.322f, 32.926f, 33.530f, 34.110f, 34.714f, 35.318f, 35.921f, 36.664f, 37.268f, 37.872f, 38.475f, 39.056f, 39.660f, 40.263f, 40.867f, 41.471f, 42.051f, 42.655f, 43.259f, 43.862f, 44.466f, 45.070f, 45.674f, 46.277f, 46.858f, 47.462f, 48.065f, 48.669f, 49.273f, 49.853f, 50.457f, 51.061f, 51.664f, 52.268f, 52.872f, 53.476f, 54.056f, 54.660f, 55.263f, 55.867f, 56.471f, 57.075f, 57.678f, 58.259f, 58.863f, 59.466f, 60.070f, 60.674f, 61.254f, 61.858f, 62.462f, 63.065f, 63.669f, 64.273f, 64.853f, 65.457f, 66.061f, 66.664f, 67.268f, 67.872f, 68.452f, 69.056f, 69.660f, 70.264f, 70.867f, 71.471f, 72.075f, 72.655f, 73.259f, 73.863f, 74.466f, 75.070f, 75.674f, 76.254f, 76.858f, 77.462f, 78.065f, 78.669f, 79.273f, 79.877f, 80.457f, 81.061f, 81.665f, 82.268f, 82.872f, 83.476f, 84.056f, 84.660f, 85.264f, 85.867f, 86.471f, 87.052f, 87.655f, 88.259f, 88.863f, 89.466f, 90.070f, 90.674f, 91.278f, 91.858f, 92.462f, 93.066f, 93.669f, 94.250f, 94.854f, 95.457f, 96.061f, 96.665f, 97.268f, 97.872f, 98.476f, 99.080f, 99.660f, 100.264f, 100.867f, 101.471f, 102.052f, 102.655f, 103.259f, 103.886f, 104.467f, 105.070f, 105.651f, 106.138f, 106.719f, 107.323f, 107.926f, 108.530f, 109.134f, 109.738f, 110.341f, 110.922f, 111.525f, 112.129f, 112.710f, 113.313f, 114.056f, 114.660f, 115.264f, 115.868f, 116.471f, 117.052f, 117.656f, 118.259f, 118.863f, 119.467f, 120.070f, 120.674f, 121.255f, 121.858f, 122.462f, 123.066f, 123.669f, 124.273f, 124.854f, 125.457f, 126.061f, 126.665f, 127.269f, 127.872f, 128.476f, 129.057f, 129.660f, 130.264f, 130.868f, 131.471f, 132.075f, 132.656f, 133.259f, 133.863f, 134.467f, 135.070f, 135.674f, 136.255f, 136.858f, 137.462f, 138.066f };
	// İsabet sayısına göre oyuncu hız çarpanı ve Zaa'nın oyuncu koşu hızına oranı
	static readonly float[] PlayerMult = { 1f, 1f, 1.1f, 1.2f, 1.3f, 1.4f, 1.5f, 1.6f, 1.75f, 1.9f, 1.9f };
	static readonly float[] BossRatio = { 0.8f, 0.8f, 0.85f, 0.9f, 0.95f, 1f, 1.03f, 1.06f, 1.1f, 1.12f, 1.12f };

	enum State { Waiting, Intro, Countdown, Fight, Won, Lost }

	class Pickup { public GameObject go; public Transform item; public Transform glow; public int id; public float baseY; public float t; }
	class Thrown { public GameObject go; public SpriteRenderer sr; public Vector3 vel; public float life; public bool dead; public float spin; public int id; }

	State state = State.Waiting;
	GameControllerScript gc;
	PlayerScript player;
	Camera cam;
	Transform camT;
	RectTransform hudRect;

	AudioSource music, sfx;
	AudioClip songClip, hitClip, blipClip;
	readonly List<AudioSource> muted = new List<AudioSource>();
	bool pausedByUs;

	GameObject boss;
	NavMeshAgent agent;
	SpriteRenderer bossSprite;
	float stun, repath, flash, deathTimer;

	int hp = MaxHp, hits, heldItem;
	float timer, spawnTimer, labelTimer, heldPop;
	readonly List<int> validIds = new List<int>();
	readonly Dictionary<int, Sprite> spriteCache = new Dictionary<int, Sprite>();
	readonly List<Pickup> pickups = new List<Pickup>();
	readonly List<Thrown> thrown = new List<Thrown>();
	readonly List<Collider> exitColliders = new List<Collider>();
	Sprite glowSprite;
	NearExitTriggerScript[] nearExits;

	float baseWalk, baseRun, baseSens, baseFov;
	float beatKick, hitKick;
	int lastBeat = -1;

	GameObject itemSlotsGO;
	RectTransform itemSlotsRect, hpRoot;
	Image[] hpSegs;
	RawImage heldImg;
	Text centerLabel;
	Font font;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	static void Boot()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
		SceneManager.sceneLoaded += OnSceneLoaded;
		OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
	}

	static void OnSceneLoaded(Scene s, LoadSceneMode m)
	{
		Active = false;
		if (s.name != BossScene || FindObjectOfType<ZaaBossFight>() != null) return;
		new GameObject("ZaaBossFight").AddComponent<ZaaBossFight>();
	}

	void Start()
	{
		gc = FindObjectOfType<GameControllerScript>();
		if (gc == null || PlayerPrefs.GetString("CurrentMode") != "story") { enabled = false; return; }
		player = gc.player;
		cam = gc.playerCamera != null ? gc.playerCamera : Camera.main;
		camT = cam.transform;
		songClip = Resources.Load<AudioClip>("ZaaBoss/ZaaBossSong");
		hitClip = Resources.Load<AudioClip>("ZaaBoss/ZaaBossHit");
		blipClip = MakeBlip();
		music = gameObject.AddComponent<AudioSource>();
		music.playOnAwake = false; music.loop = true; music.spatialBlend = 0f; music.clip = songClip; music.volume = 0.9f;
		sfx = gameObject.AddComponent<AudioSource>();
		sfx.playOnAwake = false; sfx.spatialBlend = 0f;
		glowSprite = MakeGlowSprite();
		font = Resources.GetBuiltinResource<Font>("Arial.ttf");
		if (gc.itemTextures != null)
			for (int i = 1; i < gc.itemTextures.Length; i++)
				if (gc.itemTextures[i] is Texture2D) validIds.Add(i);
		if (validIds.Count == 0) validIds.Add(0);
		PlayerPrefs.DeleteKey(DirectKey); // eski BOSS butonundan kalan bayrağı temizle
	}

	void Update()
	{
		if (gc == null) return;
		HandlePause();
		switch (state)
		{
			case State.Waiting:
				if (gc.finaleMode && gc.exitsReached >= 3 && !player.gameOver) TryTrigger();
				return;
			case State.Intro:
				HandleThrowInput();
				break;
			case State.Countdown:
				HandleThrowInput();
				timer -= Time.deltaTime;
				int n = Mathf.CeilToInt(timer);
				if (timer > 0f) ShowLabel(n.ToString(), 0.2f, new Color(1f, 0.85f, 0.2f));
				else StartFight();
				break;
			case State.Fight:
				HandleThrowInput();
				UpdateChase();
				if (music.isPlaying && music.time >= LoopEnd) music.time = LoopStart + (music.time - LoopEnd);
				break;
			case State.Won:
				UpdateDeath();
				break;
			case State.Lost:
				return;
		}

		if (state == State.Intro || state == State.Countdown || state == State.Fight)
		{
			player.stamina = player.maxStamina;
			spawnTimer -= Time.deltaTime;
			if (spawnTimer <= 0f) { spawnTimer = SpawnEvery; SpawnPickup(); }
		}
		ApplySpeeds();
		UpdatePickups();
		UpdateThrown();
		UpdateUI();
		UpdateBossFlash();
	}

	void LateUpdate()
	{
		if (state != State.Fight && state != State.Countdown && state != State.Won) return;
		float dt = Time.deltaTime;
		if (state == State.Fight && music.isPlaying)
		{
			int bi = BeatIndex(music.time);
			if (bi != lastBeat)
			{
				if (bi >= 0) beatKick = Mathf.Max(beatKick, bi % 4 == 0 ? 1f : 0.55f);
				lastBeat = bi;
			}
		}
		beatKick *= Mathf.Exp(-dt * 14f);
		hitKick *= Mathf.Exp(-dt * 6f);
		float inten = Mathf.Lerp(0.10f, 0.32f, Mathf.Clamp01(hits / 9f));
		float amp = beatKick * inten + hitKick * 0.35f;
		if (amp < 0.001f) return;
		Vector3 off = camT.up * (-amp * 0.6f) + Random.insideUnitSphere * amp * 0.4f;
		Quaternion rot = Quaternion.Euler(Random.Range(-1f, 1f) * amp * 4f, Random.Range(-1f, 1f) * amp * 2f, Random.Range(-1f, 1f) * amp * 5f);
		camT.position += off;
		camT.rotation = camT.rotation * rot;
	}

	// ---------- Başlatma ----------
	void TryTrigger()
	{
		if (nearExits == null) nearExits = FindObjectsOfType<NearExitTriggerScript>();
		NearExitTriggerScript remaining = null;
		float bestY = float.MinValue;
		foreach (var n in nearExits)
		{
			if (n.es == null) continue;
			float y = n.es.transform.position.y;
			if (y > bestY + 0.01f) { bestY = y; remaining = n; }
		}
		if (remaining == null) return;
		Vector3 exitPos = remaining.transform.position;
		Vector3 d = exitPos - player.transform.position; d.y = 0f;
		if (d.magnitude <= TriggerDistance) BeginBoss(exitPos);
	}

	void BeginBoss(Vector3 exitPos)
	{
		Active = true;
		state = State.Intro;
		PlayerPrefs.SetInt(UnlockKey, 1);
		PlayerPrefs.Save();
		spawnTimer = SpawnEvery;
		baseWalk = player.walkSpeed; baseRun = player.runSpeed; baseSens = player.mouseSensitivity; baseFov = cam.fieldOfView;

		if (player.jumpRope) player.DeactivateJumpRope();

		// Zaa'yı (oyundaki Baldi objesi) kopyala
		Vector3 spawn = BossSpawnPoint(exitPos);
		if (gc.baldi != null)
		{
			gc.baldi.SetActive(false);
			boss = Instantiate(gc.baldi, spawn, Quaternion.identity);
			foreach (var mb in boss.GetComponents<MonoBehaviour>()) DestroyImmediate(mb);
			boss.name = "ZaaBoss";
			boss.SetActive(true);
			agent = boss.GetComponent<NavMeshAgent>();
			if (agent != null)
			{
				agent.enabled = true;
				agent.Warp(spawn);
				agent.speed = 0f; agent.acceleration = 300f; agent.angularSpeed = 720f;
				agent.autoBraking = false; agent.stoppingDistance = 0f;
				if (agent.isOnNavMesh) agent.isStopped = true;
			}
			bossSprite = boss.GetComponentInChildren<SpriteRenderer>(true);
			if (bossSprite != null) { bossSprite.gameObject.SetActive(true); bossSprite.enabled = true; }
			foreach (var a in boss.GetComponentsInChildren<AudioSource>(true)) a.mute = true;
		}

		// Diğer tüm karakterleri kapat
		GameObject[] npcs = { gc.baldi, gc.baldiTutor, gc.principal, gc.crafters, gc.playtime, gc.gottaSweep, gc.bully, gc.firstPrize, gc.TestEnemy };
		foreach (var o in npcs) if (o != null) o.SetActive(false);
		if (gc.GameCustomer != null && gc.GameCustomer.ExtraBaldis != null)
			foreach (var b in gc.GameCustomer.ExtraBaldis)
			{
				if (b == null) continue;
				if (b.Baldi != null) b.Baldi.SetActive(false);
				if (b.TutorBaldi != null) b.TutorBaldi.SetActive(false);
			}
		foreach (var a in FindObjectsOfType<NavMeshAgent>())
			if (boss == null || a.gameObject != boss) a.gameObject.SetActive(false);

		// Bütün sesleri sustur
		foreach (var a in FindObjectsOfType<AudioSource>())
			if (a != music && a != sfx && !a.mute) { a.mute = true; muted.Add(a); }

		// Çıkışı kapat
		foreach (var e in FindObjectsOfType<ExitTriggerScript>())
			foreach (var c in e.GetComponents<Collider>())
				if (c.enabled) { c.enabled = false; exitColliders.Add(c); }

		BuildUI();
		heldItem = RandomItem();
		heldPop = 0f;
		ShowLabel("ZAA'YA FIRLAT!", 3f, Color.white);
	}

	Vector3 BossSpawnPoint(Vector3 exitPos)
	{
		Vector3 from = SampleNav(player.transform.position);
		Vector3 to = SampleNav(exitPos);
		var path = new NavMeshPath();
		if (NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) && path.corners.Length >= 2)
		{
			float total = 0f;
			for (int i = 1; i < path.corners.Length; i++) total += Vector3.Distance(path.corners[i - 1], path.corners[i]);
			float want = total > 22f ? Mathf.Clamp(total * 0.6f, 18f, total - 4f) : Mathf.Min(total, Mathf.Max(6f, total * 0.7f));
			float acc = 0f;
			for (int i = 1; i < path.corners.Length; i++)
			{
				float seg = Vector3.Distance(path.corners[i - 1], path.corners[i]);
				if (acc + seg >= want) return Vector3.Lerp(path.corners[i - 1], path.corners[i], (want - acc) / Mathf.Max(seg, 0.001f));
				acc += seg;
			}
			return path.corners[path.corners.Length - 1];
		}
		Vector3 dir = player.transform.position - exitPos; dir.y = 0f;
		return SampleNav(exitPos + dir.normalized * 15f);
	}

	void StartCountdown()
	{
		state = State.Countdown;
		timer = CountdownTime;
	}

	void StartFight()
	{
		state = State.Fight;
		if (songClip != null) { music.time = 0f; music.Play(); }
		lastBeat = -1;
		ShowLabel("KAÇ!", 0.8f, new Color(1f, 0.3f, 0.3f));
	}

	// ---------- Kovalamaca ----------
	void UpdateChase()
	{
		if (agent == null || !agent.isOnNavMesh) return;
		if (stun > 0f)
		{
			stun -= Time.deltaTime;
			agent.isStopped = true;
			return;
		}
		agent.isStopped = false;
		int h = Mathf.Clamp(hits, 0, PlayerMult.Length - 1);
		agent.speed = baseRun * 6f * PlayerMult[h] * BossRatio[h];
		repath -= Time.deltaTime;
		if (repath <= 0f) { repath = 0.1f; agent.SetDestination(player.transform.position); }

		Vector3 d = boss.transform.position - player.transform.position;
		float dy = Mathf.Abs(d.y); d.y = 0f;
		if (d.magnitude < CatchRadius && dy < 8f) Lose();
	}

	void ApplySpeeds()
	{
		if (state == State.Waiting || state == State.Lost) return;
		int h = Mathf.Clamp(hits, 0, PlayerMult.Length - 1);
		float m = PlayerMult[h];
		player.walkSpeed = baseWalk * m;
		player.runSpeed = baseRun * m;
		player.mouseSensitivity = baseSens * Mathf.Pow(m, 0.35f);
		cam.fieldOfView = baseFov + Mathf.Clamp((m - 1f) * 6f, 0f, 6f);
	}

	void Lose()
	{
		state = State.Lost;
		Active = false;
		music.Stop();
		Time.timeScale = 1f;
		if (gc.cursorController != null) gc.cursorController.UnlockCursor();
		SceneManager.LoadScene(MenuScene);
	}

	void HitBoss()
	{
		hp = Mathf.Max(0, hp - Damage);
		hits++;
		if (hitClip != null) sfx.PlayOneShot(hitClip, 1f);
		flash = 0.35f;
		hitKick = 1.5f;
		if (state == State.Fight) stun = StunTime;
		if (hp <= 0) Win();
	}

	void Win()
	{
		state = State.Won;
		deathTimer = 1.6f;
		if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
		foreach (var c in exitColliders) if (c != null) c.enabled = true;
		foreach (var p in pickups) if (p.go != null) Destroy(p.go);
		pickups.Clear();
		heldItem = 0;
		ShowLabel("ZAA YENİLDİ!\nÇIKIŞA KOŞ!", 4f, new Color(0.4f, 1f, 0.4f));
	}

	void UpdateDeath()
	{
		if (music.isPlaying) music.volume = Mathf.MoveTowards(music.volume, 0f, Time.deltaTime * 0.6f);
		if (music.isPlaying && music.volume <= 0f) music.Stop();
		if (boss == null) return;
		deathTimer -= Time.deltaTime;
		if (bossSprite != null) bossSprite.enabled = Mathf.Repeat(deathTimer * 14f, 1f) > 0.4f;
		boss.transform.position += Random.insideUnitSphere * 0.15f;
		if (deathTimer <= 0f) { Destroy(boss); boss = null; }
	}

	void UpdateBossFlash()
	{
		if (bossSprite == null || state == State.Won) return;
		if (flash > 0f)
		{
			flash -= Time.deltaTime;
			bossSprite.color = Color.Lerp(Color.white, new Color(1f, 0.2f, 0.2f), Mathf.Clamp01(flash / 0.35f));
			if (bossSprite.transform.parent != null) bossSprite.transform.localPosition = new Vector3(0f, 1.5f, 0f) + Random.insideUnitSphere * 0.25f * (flash / 0.35f);
		}
		else bossSprite.color = Color.white;
	}

	// ---------- Fırlatma ----------
	void HandleThrowInput()
	{
		if (Time.timeScale == 0f || heldItem == 0) return;
		var im = Singleton<InputManager>.Instance;
		if (im == null || !im.GetActionKeyDown(InputAction.Interact)) return;
		if (LookingAtDoor()) return;
		Throw();
	}

	bool LookingAtDoor()
	{
		RaycastHit hit;
		if (Physics.Raycast(camT.position, camT.forward, out hit, 20f, ~0, QueryTriggerInteraction.Collide))
			return hit.collider.GetComponentInParent<DoorScript>() != null;
		return false;
	}

	void Throw()
	{
		var go = new GameObject("ZaaThrown");
		var sr = go.AddComponent<SpriteRenderer>();
		sr.sprite = ItemSprite(heldItem);
		go.transform.position = camT.position + camT.forward * 2.5f - Vector3.up * 0.6f;
		int h = Mathf.Clamp(hits, 0, PlayerMult.Length - 1);
		Vector3 vel = camT.forward * (ThrowSpeed + baseRun * 3f * PlayerMult[h]) + Vector3.up * 4f;
		thrown.Add(new Thrown { go = go, sr = sr, vel = vel, spin = Random.Range(-720f, 720f), id = heldItem });
		heldItem = 0;
		if (state == State.Intro) StartCountdown();
	}

	void UpdateThrown()
	{
		float dt = Time.deltaTime;
		for (int i = thrown.Count - 1; i >= 0; i--)
		{
			var t = thrown[i];
			if (t.go == null) { thrown.RemoveAt(i); continue; }
			t.life += dt;
			Vector3 pos = t.go.transform.position;
			if (!t.dead)
			{
				bool homing = false;
				if (boss != null && bossSprite != null && state != State.Won)
				{
					Vector3 to = bossSprite.bounds.center - pos;
					if (to.magnitude < 160f && Vector3.Angle(t.vel, to) < 35f)
					{
						t.vel = Vector3.RotateTowards(t.vel, to.normalized * t.vel.magnitude, 4f * dt, 0f);
						homing = true;
					}
				}
				if (!homing) t.vel.y -= 18f * dt;
				Vector3 step = t.vel * dt;
				Vector3 end = pos + step;
				RaycastHit hit;
				bool wall = Physics.Raycast(pos, step.normalized, out hit, step.magnitude, ~0, QueryTriggerInteraction.Ignore);
				if (wall) end = hit.point - step.normalized * 0.5f;

				if (boss != null && bossSprite != null && state != State.Won)
				{
					Vector3 c = bossSprite.bounds.center;
					Vector3 q = ClosestOnSegment(pos, end, c);
					Vector3 d = c - q; float dy = Mathf.Abs(d.y); d.y = 0f;
					if (d.magnitude < 4.5f && dy < 6f)
					{
						HitBoss();
						Destroy(t.go); thrown.RemoveAt(i);
						continue;
					}
				}
				pos = end;
				if (wall || t.life > 2.5f)
				{
					// Iskalanan eşya silinmez, yere düşüp tekrar alınabilir olur
					DropAsPickup(pos, t.id);
					Destroy(t.go); thrown.RemoveAt(i);
					continue;
				}
			}
			t.go.transform.position = pos;
			t.go.transform.rotation = camT.rotation * Quaternion.Euler(0f, 0f, t.life * t.spin);
		}
	}

	// ---------- Haritadaki eşyalar ----------
	void SpawnPickup()
	{
		if (pickups.Count >= MaxPickups) return;
		Vector3 pp = player.transform.position;
		var path = new NavMeshPath();
		for (int tries = 0; tries < 20; tries++)
		{
			Vector2 r = Random.insideUnitCircle.normalized * Random.Range(25f, 85f);
			Vector3 cand = pp + new Vector3(r.x, 0f, r.y);
			NavMeshHit nh;
			if (!NavMesh.SamplePosition(cand, out nh, 10f, NavMesh.AllAreas)) continue;
			if (boss != null)
			{
				Vector3 db = nh.position - boss.transform.position; db.y = 0f;
				if (db.magnitude < 20f) continue;
			}
			if (!NavMesh.CalculatePath(SampleNav(pp), nh.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
			CreatePickup(nh.position + Vector3.up * 2.5f, RandomItem());
			sfx.PlayOneShot(blipClip, 0.5f);
			return;
		}
	}

	void DropAsPickup(Vector3 pos, int id)
	{
		if (state == State.Won || id == 0) return;
		NavMeshHit nh;
		if (NavMesh.SamplePosition(pos, out nh, 15f, NavMesh.AllAreas)) pos = nh.position + Vector3.up * 2.5f;
		CreatePickup(pos, id);
	}

	void CreatePickup(Vector3 pos, int id)
	{
		var go = new GameObject("ZaaPickup");
		go.transform.position = pos;
		var glow = new GameObject("Glow");
		glow.transform.SetParent(go.transform, false);
		var gs = glow.AddComponent<SpriteRenderer>();
		gs.sprite = glowSprite; gs.color = new Color(1f, 0.9f, 0.3f, 0.6f);
		glow.transform.localScale = Vector3.one * 4f;
		var item = new GameObject("Item");
		item.transform.SetParent(go.transform, false);
		var isr = item.AddComponent<SpriteRenderer>();
		isr.sprite = ItemSprite(id); isr.sortingOrder = 1;
		pickups.Add(new Pickup { go = go, item = item.transform, glow = glow.transform, id = id, baseY = pos.y, t = Random.value * 6f });
	}

	void UpdatePickups()
	{
		Vector3 pp = player.transform.position;
		for (int i = pickups.Count - 1; i >= 0; i--)
		{
			var p = pickups[i];
			if (p.go == null) { pickups.RemoveAt(i); continue; }
			p.t += Time.deltaTime;
			Vector3 pos = p.go.transform.position;
			pos.y = p.baseY + Mathf.Sin(p.t * 2f) * 0.5f;
			p.go.transform.position = pos;
			Quaternion face = camT.rotation;
			p.item.rotation = face * Quaternion.Euler(0f, 0f, Mathf.Sin(p.t * 1.5f) * 10f);
			p.glow.rotation = face;
			p.glow.localScale = Vector3.one * (4f + Mathf.Sin(p.t * 4f) * 0.4f);
			if (heldItem == 0 && state != State.Won)
			{
				Vector3 d = pos - pp; d.y = 0f;
				if (d.magnitude < PickupRadius)
				{
					heldItem = p.id; heldPop = 0f;
					sfx.PlayOneShot(blipClip, 0.8f);
					Destroy(p.go); pickups.RemoveAt(i);
				}
			}
		}
	}

	// ---------- Arayüz ----------
	void BuildUI()
	{
		Canvas hud = player.hud != null ? player.hud : FindObjectOfType<Canvas>();
		hudRect = hud.GetComponent<RectTransform>();

		// Envanteri gizle
		if (gc.itemSlot != null && gc.itemSlot.Length > 0 && gc.itemSlot[0] != null)
		{
			itemSlotsRect = gc.itemSlot[0].transform.parent as RectTransform;
			if (itemSlotsRect != null) { itemSlotsGO = itemSlotsRect.gameObject; }
		}
		if (gc.itemSelect != null) gc.itemSelect.gameObject.SetActive(false);
		if (gc.itemText != null) gc.itemText.gameObject.SetActive(false);

		// Mobil eşya butonlarını gizle
		var rig = GameObject.Find("CF2-Rig");
		if (rig != null)
		{
			foreach (var t in rig.GetComponentsInChildren<Transform>(true))
				if (t.name == "Item0" || t.name == "Item1" || t.name == "Item2" || t.name == "Item3" || t.name == "Item4") t.gameObject.SetActive(false);
			foreach (var b in rig.GetComponentsInChildren<Button>(true))
				for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
					if (b.onClick.GetPersistentMethodName(i) == "UseItem") b.gameObject.SetActive(false);
		}

		// Can barı (envanterin yerinde)
		hpRoot = new GameObject("ZaaHpBar", typeof(RectTransform)).GetComponent<RectTransform>();
		hpRoot.SetParent(itemSlotsRect != null ? itemSlotsRect.parent : hudRect, false);
		CopyRect(hpRoot, itemSlotsRect);
		var bg = hpRoot.gameObject.AddComponent<Image>();
		bg.color = new Color(0f, 0f, 0f, 0.65f); bg.raycastTarget = false;
		hpSegs = new Image[MaxHp];
		for (int i = 0; i < MaxHp; i++)
		{
			var s = new GameObject("Seg" + i, typeof(RectTransform)).GetComponent<RectTransform>();
			s.SetParent(hpRoot, false);
			float w = 1f / MaxHp;
			s.anchorMin = new Vector2(i * w, 0f); s.anchorMax = new Vector2((i + 1) * w, 1f);
			s.offsetMin = new Vector2(1.5f, 4f); s.offsetMax = new Vector2(-1.5f, -4f);
			var img = s.gameObject.AddComponent<Image>();
			img.color = new Color(0.9f, 0.1f, 0.1f); img.raycastTarget = false;
			hpSegs[i] = img;
		}
		var nameT = MakeText(hpRoot, "ZAA", 1f, TextAnchor.LowerLeft);
		nameT.rectTransform.anchorMin = new Vector2(0f, 1f); nameT.rectTransform.anchorMax = new Vector2(1f, 1f);
		nameT.rectTransform.pivot = new Vector2(0.5f, 0f);
		nameT.rectTransform.sizeDelta = new Vector2(0f, 24f); nameT.rectTransform.anchoredPosition = new Vector2(0f, 2f);
		nameT.fontSize = 18;
		if (itemSlotsGO != null) itemSlotsGO.SetActive(false);

		// Eldeki eşya (ortada, altta)
		heldImg = new GameObject("ZaaHeldItem", typeof(RectTransform)).AddComponent<RawImage>();
		heldImg.rectTransform.SetParent(hudRect, false);
		heldImg.rectTransform.SetAsFirstSibling();
		heldImg.rectTransform.anchorMin = heldImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
		heldImg.rectTransform.pivot = new Vector2(0.5f, 0f);
		heldImg.raycastTarget = false;

		// Ortadaki yazı
		centerLabel = MakeText(hudRect, "", 1f, TextAnchor.MiddleCenter);
		centerLabel.rectTransform.anchorMin = new Vector2(0f, 0.55f); centerLabel.rectTransform.anchorMax = new Vector2(1f, 0.8f);
		centerLabel.rectTransform.offsetMin = centerLabel.rectTransform.offsetMax = Vector2.zero;
		centerLabel.resizeTextForBestFit = true; centerLabel.resizeTextMinSize = 10; centerLabel.resizeTextMaxSize = 80;
	}

	Text MakeText(RectTransform parent, string s, float alpha, TextAnchor anchor)
	{
		var t = new GameObject("ZaaText", typeof(RectTransform)).AddComponent<Text>();
		t.rectTransform.SetParent(parent, false);
		t.font = font; t.text = s; t.alignment = anchor; t.fontStyle = FontStyle.Bold;
		t.color = new Color(1f, 1f, 1f, alpha); t.raycastTarget = false;
		t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
		var o = t.gameObject.AddComponent<Outline>(); o.effectColor = Color.black; o.effectDistance = new Vector2(2f, -2f);
		return t;
	}

	static void CopyRect(RectTransform dst, RectTransform src)
	{
		if (src == null)
		{
			dst.anchorMin = dst.anchorMax = new Vector2(1f, 1f); dst.pivot = new Vector2(1f, 1f);
			dst.sizeDelta = new Vector2(220f, 34f); dst.anchoredPosition = new Vector2(-10f, -10f);
			return;
		}
		dst.anchorMin = src.anchorMin; dst.anchorMax = src.anchorMax; dst.pivot = src.pivot;
		dst.sizeDelta = src.sizeDelta; dst.anchoredPosition = src.anchoredPosition;
		dst.localScale = src.localScale; dst.localRotation = src.localRotation;
	}

	void ShowLabel(string s, float time, Color c)
	{
		if (centerLabel == null) return;
		centerLabel.text = s; centerLabel.color = c; labelTimer = time;
	}

	void UpdateUI()
	{
		if (hpRoot == null) return;
		if (itemSlotsRect != null) CopyRect(hpRoot, itemSlotsRect);
		for (int i = 0; i < hpSegs.Length; i++)
			hpSegs[i].color = i < hp ? new Color(0.9f, 0.1f, 0.1f) : new Color(0.2f, 0.2f, 0.2f, 0.8f);
		if (flash > 0f) hpRoot.anchoredPosition += Random.insideUnitCircle * 4f;

		float H = Mathf.Max(hudRect.rect.height, 100f);
		if (heldItem != 0 && state != State.Won)
		{
			heldImg.enabled = true;
			var tex = gc.itemTextures[heldItem];
			if (heldImg.texture != tex) heldImg.texture = tex;
			heldPop = Mathf.Min(1f, heldPop + Time.deltaTime / 0.15f);
			float size = H * 0.2f * Mathf.Lerp(0.6f, 1f, heldPop);
			heldImg.rectTransform.sizeDelta = new Vector2(size, size);
			heldImg.rectTransform.anchoredPosition = new Vector2(0f, H * 0.03f + Mathf.Sin(Time.time * 1.8f) * H * 0.012f);
			heldImg.color = new Color(1f, 1f, 1f, 0.95f);
		}
		else heldImg.enabled = false;

		if (labelTimer > 0f)
		{
			labelTimer -= Time.deltaTime;
			if (labelTimer <= 0f) centerLabel.text = "";
		}
	}

	// ---------- Yardımcılar ----------
	void HandlePause()
	{
		if (music == null) return;
		if (Time.timeScale == 0f && music.isPlaying) { music.Pause(); pausedByUs = true; }
		else if (Time.timeScale > 0f && pausedByUs) { music.UnPause(); pausedByUs = false; }
	}

	int RandomItem() { return validIds[Random.Range(0, validIds.Count)]; }

	Sprite ItemSprite(int id)
	{
		Sprite s;
		if (spriteCache.TryGetValue(id, out s)) return s;
		var tex = (gc.itemTextures != null && id < gc.itemTextures.Length) ? gc.itemTextures[id] as Texture2D : null;
		if (tex == null) return glowSprite;
		s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), Mathf.Max(tex.width, tex.height) / 2.6f);
		spriteCache[id] = s;
		return s;
	}

	static Vector3 ClosestOnSegment(Vector3 a, Vector3 b, Vector3 p)
	{
		Vector3 ab = b - a;
		float len2 = ab.sqrMagnitude;
		if (len2 < 0.0001f) return a;
		return a + ab * Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2);
	}

	static Vector3 SampleNav(Vector3 p)
	{
		NavMeshHit h;
		return NavMesh.SamplePosition(p, out h, 20f, NavMesh.AllAreas) ? h.position : p;
	}

	static int BeatIndex(float t)
	{
		int lo = 0, hi = Beats.Length - 1, ans = -1;
		while (lo <= hi)
		{
			int mid = (lo + hi) / 2;
			if (Beats[mid] <= t) { ans = mid; lo = mid + 1; } else hi = mid - 1;
		}
		return ans;
	}

	static Sprite MakeGlowSprite()
	{
		const int N = 64;
		var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
		tex.wrapMode = TextureWrapMode.Clamp;
		var px = new Color[N * N];
		for (int y = 0; y < N; y++)
			for (int x = 0; x < N; x++)
			{
				float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
				float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
				px[y * N + x] = new Color(1f, 1f, 1f, a * a);
			}
		tex.SetPixels(px); tex.Apply();
		return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
	}

	static AudioClip MakeBlip()
	{
		const int sr = 44100; const float dur = 0.12f;
		int n = (int)(sr * dur);
		var d = new float[n];
		float phase = 0f;
		for (int i = 0; i < n; i++)
		{
			float t = i / (float)sr;
			float f = Mathf.Lerp(600f, 1400f, t / dur);
			phase += 2f * Mathf.PI * f / sr;
			d[i] = Mathf.Sin(phase) * 0.35f * (1f - t / dur);
		}
		var c = AudioClip.Create("ZaaBlip", n, 1, sr, false);
		c.SetData(d, 0);
		return c;
	}
}
