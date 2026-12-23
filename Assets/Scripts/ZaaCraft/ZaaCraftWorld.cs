using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// ZAACRAFT - blok dünyası: konulan bloklar, kırılan okul duvarları, mobilyalar, TNT
public class ZcTarget
{
	public enum Kind { Block, Wall, Furniture }
	public Kind kind;
	public Object key;          // aynı hedef mi diye bakmak için
	public int cellIndex;
	public Vector3Int cell;
	public Vector3 center, size;
	public float hardness;
	public ZcTool tool;
	public ZaaCraftWorld.Wall wall;
	public GameObject go;

	public bool Same(ZcTarget o) { return o != null && o.kind == kind && o.key == key && o.cellIndex == cellIndex; }
}

public class ZaaCraftWorld : MonoBehaviour
{
	public const float BS = 2.5f;       // 1 blok = 2,5 birim (okul karesi 10 birim = 4 blok)
	const int MaxBlocks = 600;
	const int SolidMask = ~((1 << 5) | (1 << 8) | (1 << 9) | (1 << 11));

	public class Block { public int id; public GameObject go; public NavMeshObstacle obstacle; public int hits; public float fuse; public bool on; }
	public class Wall { public Transform t; public MeshFilter mf; public MeshCollider mc; public bool[] gone; }
	class Debris { public Transform t; public Vector3 v; public float life; }

	public readonly Dictionary<Vector3Int, Block> blocks = new Dictionary<Vector3Int, Block>();
	readonly Dictionary<Collider, Vector3Int> byCollider = new Dictionary<Collider, Vector3Int>();
	readonly Dictionary<Collider, Wall> walls = new Dictionary<Collider, Wall>();
	readonly Dictionary<Vector3Int, List<Wall>> wallsAt = new Dictionary<Vector3Int, List<Wall>>();
	readonly List<Debris> debris = new List<Debris>();
	readonly List<Vector3Int> fuses = new List<Vector3Int>();
	public Material blockMat;
	Camera cam;

	public System.Action<Vector3, float> onExplode;   // merkez, yarıçap

	public void Init(Camera c)
	{
		cam = c;
		Material source = null;
		foreach (MeshCollider mc in FindObjectsOfType<MeshCollider>())
		{
			if (mc.name != "Wall") continue;
			Vector3 s = mc.transform.lossyScale;
			if (Mathf.Abs(Mathf.Abs(s.x) - 10f) > 0.1f || Mathf.Abs(Mathf.Abs(s.y) - 10f) > 0.1f) continue;
			MeshFilter mf = mc.GetComponent<MeshFilter>();
			if (mf == null) continue;
			var w = new Wall { t = mc.transform, mf = mf, mc = mc };
			walls[mc] = w;
			Vector3Int k = Vector3Int.RoundToInt(mc.transform.position);
			List<Wall> l;
			if (!wallsAt.TryGetValue(k, out l)) wallsAt[k] = l = new List<Wall>();
			l.Add(w);
		}
		// Shader derlemede kesin bulunsun diye önce projede kullanılan "Diffuse" aranır
		Shader sh = Shader.Find("Legacy Shaders/Diffuse");
		if (sh != null) blockMat = new Material(sh);
		else
		{
			foreach (var w in walls.Values) { var r = w.mf.GetComponent<MeshRenderer>(); if (r != null) { source = r.sharedMaterial; break; } }
			blockMat = source != null ? new Material(source) : new Material(Shader.Find("Standard"));
		}
		blockMat.mainTexture = ZcArt.Atlas();
		blockMat.color = Color.white;
	}

	public static Vector3Int CellOf(Vector3 p) { return new Vector3Int(Mathf.FloorToInt(p.x / BS), Mathf.FloorToInt(p.y / BS), Mathf.FloorToInt(p.z / BS)); }
	public static Vector3 CenterOf(Vector3Int c) { return new Vector3((c.x + 0.5f) * BS, (c.y + 0.5f) * BS, (c.z + 0.5f) * BS); }

	public bool Aim(Ray ray, float reach, out RaycastHit hit)
	{
		return Physics.Raycast(ray, out hit, reach, SolidMask, QueryTriggerInteraction.Ignore);
	}

	public ZcTarget TargetFrom(RaycastHit hit)
	{
		Vector3Int cell;
		if (byCollider.TryGetValue(hit.collider, out cell))
		{
			Block b = blocks[cell];
			ZcItem def = ZcItems.Get(b.id);
			return new ZcTarget { kind = ZcTarget.Kind.Block, key = b.go, cell = cell, center = hit.collider.bounds.center, size = hit.collider.bounds.size, hardness = def.hardness, tool = def.bestTool, go = b.go };
		}
		Wall w;
		if (walls.TryGetValue(hit.collider, out w))
		{
			int i = CellIndex(w, hit.point);
			Vector3 c = CellCenter(w, i);
			Vector3 n = w.t.forward;
			Vector3 size = Mathf.Abs(n.x) > 0.5f ? new Vector3(0.1f, BS, BS) : new Vector3(BS, BS, 0.1f);
			return new ZcTarget { kind = ZcTarget.Kind.Wall, key = w.t.gameObject, cellIndex = i, center = c, size = size, hardness = 1.5f, tool = ZcTool.Pickaxe, wall = w };
		}
		string nm = hit.collider.name;
		bool locker = nm == "Locker";
		if (locker || nm == "Chair" || nm == "Desk" || nm == "StudentDesk")
		{
			Bounds b = hit.collider.bounds;
			return new ZcTarget { kind = ZcTarget.Kind.Furniture, key = hit.collider.gameObject, center = b.center, size = b.size, hardness = locker ? 2.5f : 1f, tool = locker ? ZcTool.Pickaxe : ZcTool.Axe, go = hit.collider.gameObject };
		}
		return null;
	}

	// ---------- Bloklar ----------
	public int IdAt(Vector3Int c) { Block b; return blocks.TryGetValue(c, out b) ? b.id : 0; }

	public bool Place(Vector3Int c, int id)
	{
		if (c.y < 0 || c.y > 19 || blocks.ContainsKey(c) || blocks.Count >= MaxBlocks) return false;
		var go = new GameObject("ZcBlock");
		go.transform.SetParent(transform, false);
		go.transform.position = CenterOf(c);
		go.transform.localScale = Vector3.one * BS;
		bool thin = id == ZcItems.Wire || id == ZcItems.Lever;
		if (id == ZcItems.Wire)
		{
			go.transform.localScale = new Vector3(BS, 0.12f, BS);
			go.transform.position = CenterOf(c) - Vector3.up * (BS * 0.5f - 0.06f);
		}
		else if (id == ZcItems.Lever)
		{
			go.transform.localScale = new Vector3(0.45f, 1.4f, 0.45f);
			go.transform.position = CenterOf(c) - Vector3.up * (BS * 0.5f - 0.7f);
		}
		go.AddComponent<MeshFilter>().sharedMesh = ZcArt.BlockMesh(id);
		var r = go.AddComponent<MeshRenderer>();
		r.sharedMaterial = blockMat;
		r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		r.receiveShadows = false;
		var col = go.AddComponent<BoxCollider>();
		var b = new Block { id = id, go = go };
		if (c.y <= 1 && !thin)
		{
			// Karakterler bloğun içinden geçmesin, etrafından dolaşsın
			b.obstacle = go.AddComponent<NavMeshObstacle>();
			b.obstacle.shape = NavMeshObstacleShape.Box;
			b.obstacle.size = Vector3.one;
			b.obstacle.carving = true;
			b.obstacle.carveOnlyStationary = false;
		}
		blocks[c] = b;
		byCollider[col] = c;
		if (IsPowerPart(id)) UpdatePower();
		return true;
	}

	public void RemoveBlock(Vector3Int c, bool fx)
	{
		Block b;
		if (!blocks.TryGetValue(c, out b)) return;
		if (fx) Burst(CenterOf(c), b.id, 6, 9f);
		byCollider.Remove(b.go.GetComponent<Collider>());
		blocks.Remove(c);
		b.go.SetActive(false);
		Destroy(b.go);
		if (IsPowerPart(b.id)) UpdatePower();
	}

	// ---------- Kızıltaş: şalter -> tel (en çok 15 blok) -> lamba / TNT ----------
	static readonly Vector3Int[] Sides = { new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(0, 1, 0), new Vector3Int(0, -1, 0), new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };
	static bool IsPowerPart(int id) { return id == ZcItems.Wire || id == ZcItems.Lever || id == ZcItems.Lamp || id == ZcItems.Tnt; }

	public void ToggleLever(Vector3Int c)
	{
		Block b;
		if (!blocks.TryGetValue(c, out b) || b.id != ZcItems.Lever) return;
		b.on = !b.on;
		b.go.transform.rotation = Quaternion.Euler(b.on ? 35f : 0f, 0f, 0f);
		UpdatePower();
	}

	void UpdatePower()
	{
		var power = new Dictionary<Vector3Int, int>();
		var queue = new Queue<Vector3Int>();
		foreach (var kv in blocks)
			if (kv.Value.id == ZcItems.Lever && kv.Value.on) { power[kv.Key] = 16; queue.Enqueue(kv.Key); }
		while (queue.Count > 0)
		{
			Vector3Int c = queue.Dequeue();
			int p = power[c] - 1;
			if (p <= 0) continue;
			foreach (Vector3Int s in Sides)
			{
				Block b;
				if (power.ContainsKey(c + s) || !blocks.TryGetValue(c + s, out b) || !IsPowerPart(b.id)) continue;
				power[c + s] = p;
				if (b.id == ZcItems.Wire) queue.Enqueue(c + s); // yalnız tel akımı ileri taşır
			}
		}
		foreach (var kv in blocks)
		{
			Block b = kv.Value;
			bool on = power.ContainsKey(kv.Key);
			if (b.id == ZcItems.Tnt) { if (on) Ignite(kv.Key, 4f); }
			else if ((b.id == ZcItems.Wire || b.id == ZcItems.Lamp) && b.on != on)
			{
				b.on = on;
				int look = on ? (b.id == ZcItems.Wire ? ZcArt.WireOn : ZcArt.LampOn) : b.id;
				b.go.GetComponent<MeshFilter>().sharedMesh = ZcArt.BlockMesh(look);
			}
		}
	}

	public void ClearBlocks()
	{
		foreach (var c in new List<Vector3Int>(blocks.Keys)) RemoveBlock(c, false);
		fuses.Clear();
	}

	public bool Near(int id, Vector3 p, float dist)
	{
		foreach (var kv in blocks)
			if (kv.Value.id == id && (CenterOf(kv.Key) - p).sqrMagnitude < dist * dist) return true;
		return false;
	}

	// Baldi cetvelini vurunca önündeki bloğa hasar verir. Blok kırılırsa true.
	public bool BaldiSlap(Vector3 from, Vector3 player)
	{
		Vector3Int best = default(Vector3Int);
		float bestScore = float.MaxValue;
		Vector3 dir = player - from; dir.y = 0f; dir.Normalize();
		foreach (var kv in blocks)
		{
			if (kv.Key.y > 2) continue;
			Vector3 d = CenterOf(kv.Key) - from; d.y = 0f;
			float m = d.magnitude;
			if (m > 7f || Vector3.Dot(d.normalized, dir) < 0.2f) continue;
			float score = m + kv.Key.y * 0.5f;
			if (score < bestScore) { bestScore = score; best = kv.Key; }
		}
		if (bestScore == float.MaxValue) return false;
		Block b = blocks[best];
		b.hits++;
		Burst(CenterOf(best), b.id, 2, 6f);
		int need = b.id == ZcItems.DiamondBlock ? 6 : b.id == ZcItems.IronBlock ? 4 : 2;
		if (b.hits < need) return false;
		RemoveBlock(best, true);
		return true;
	}

	// ---------- Okul duvarları (4x4 parça) ----------
	static int CellIndex(Wall w, Vector3 p)
	{
		Vector3 l = w.t.InverseTransformPoint(p);
		int x = Mathf.Clamp(Mathf.FloorToInt((l.x + 0.5f) * 4f), 0, 3), y = Mathf.Clamp(Mathf.FloorToInt((l.y + 0.5f) * 4f), 0, 3);
		return y * 4 + x;
	}
	static Vector3 CellCenter(Wall w, int i)
	{
		return w.t.TransformPoint(new Vector3((i % 4 + 0.5f) / 4f - 0.5f, (i / 4 + 0.5f) / 4f - 0.5f, 0f));
	}

	// Dış duvarlar kırılamaz: iki tarafında da okul zemini olmalı
	public bool WallBreakable(Wall w)
	{
		Vector3 n = w.t.forward, c = w.t.position;
		return HasFloor(c + n * 5f) && HasFloor(c - n * 5f);
	}
	static bool HasFloor(Vector3 p)
	{
		foreach (RaycastHit h in Physics.RaycastAll(p, Vector3.down, 6f, 1, QueryTriggerInteraction.Ignore))
			if (h.collider.name == "Floor") return true;
		return false;
	}

	public void BreakWall(Wall w, int index)
	{
		Vector3 c = CellCenter(w, index);
		cam.useOcclusionCulling = false; // hazır görünürlük verisi delikleri bilmiyor
		Remove(w, index);
		List<Wall> l;
		if (wallsAt.TryGetValue(Vector3Int.RoundToInt(w.t.position), out l))
			foreach (Wall o in l)
				if (o != w && Mathf.Abs(Vector3.Dot(o.t.forward, w.t.forward)) > 0.9f) Remove(o, CellIndex(o, c));
		Burst(c, ZcItems.Cobble, 6, 9f);
	}

	static void Remove(Wall w, int index)
	{
		if (w.gone == null) w.gone = new bool[16];
		if (w.gone[index]) return;
		w.gone[index] = true;
		var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
		for (int i = 0; i < 16; i++)
		{
			if (w.gone[i]) continue;
			float x0 = (i % 4) / 4f, y0 = (i / 4) / 4f;
			int b = v.Count;
			for (int k = 0; k < 4; k++)
			{
				float x = x0 + (k & 1) * 0.25f, y = y0 + (k >> 1) * 0.25f;
				v.Add(new Vector3(x - 0.5f, y - 0.5f, 0f)); n.Add(Vector3.back); uv.Add(new Vector2(x, y));
			}
			tr.Add(b); tr.Add(b + 3); tr.Add(b + 1); tr.Add(b + 3); tr.Add(b); tr.Add(b + 2);
		}
		if (v.Count == 0) { w.t.gameObject.SetActive(false); return; }
		var m = new Mesh { name = "ZcWall" };
		m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tr, 0);
		m.RecalculateBounds(); m.RecalculateTangents();
		Mesh old = w.mf.sharedMesh;
		w.mf.sharedMesh = m;
		w.mc.sharedMesh = null; w.mc.sharedMesh = m;
		if (old != null && old.name == "ZcWall") Destroy(old);
	}

	// ---------- TNT ----------
	public void Ignite(Vector3Int c, float time)
	{
		Block b;
		if (!blocks.TryGetValue(c, out b) || b.id != ZcItems.Tnt || b.fuse > 0f) return;
		b.fuse = time;
		fuses.Add(c);
	}

	void Explode(Vector3Int c)
	{
		RemoveBlock(c, false);
		ExplodeAt(CenterOf(c), BS * 2.6f);
	}

	public void ExplodeAt(Vector3 p, float r)
	{
		foreach (var k in new List<Vector3Int>(blocks.Keys))
		{
			if ((CenterOf(k) - p).magnitude > r) continue;
			if (!blocks.ContainsKey(k)) continue;
			if (blocks[k].id == ZcItems.Tnt) Ignite(k, 0.3f);
			else RemoveBlock(k, true);
		}
		foreach (Wall w in walls.Values)
		{
			if (w.t == null || (w.t.position - p).magnitude > r + 7.1f || !w.t.gameObject.activeInHierarchy) continue;
			bool ok = false, tested = false;
			for (int i = 0; i < 16; i++)
			{
				if ((w.gone != null && w.gone[i]) || (CellCenter(w, i) - p).magnitude > r) continue;
				if (!tested) { tested = true; ok = WallBreakable(w); }
				if (!ok) break;
				BreakWall(w, i);
			}
		}
		Burst(p, ZcItems.IronBlock, 14, 22f);
		if (onExplode != null) onExplode(p, r * 1.4f);
	}

	// ---------- Parçacıklar ----------
	public void Burst(Vector3 p, int id, int count, float force)
	{
		for (int i = 0; i < count && debris.Count < 60; i++)
		{
			var go = new GameObject("ZcDebris");
			go.transform.SetParent(transform, false);
			go.transform.position = p + Random.insideUnitSphere * 0.9f;
			go.transform.rotation = Random.rotation;
			go.transform.localScale = Vector3.one * Random.Range(0.25f, 0.5f);
			go.AddComponent<MeshFilter>().sharedMesh = ZcArt.BlockMesh(id);
			go.AddComponent<MeshRenderer>().sharedMaterial = blockMat;
			debris.Add(new Debris { t = go.transform, v = Random.insideUnitSphere * force + Vector3.up * force * 0.6f, life = Random.Range(0.4f, 0.8f) });
		}
	}

	void Update()
	{
		float dt = Time.deltaTime;
		if (dt <= 0f) return;
		for (int i = debris.Count - 1; i >= 0; i--)
		{
			Debris d = debris[i];
			d.life -= dt;
			if (d.life <= 0f || d.t == null) { if (d.t != null) Destroy(d.t.gameObject); debris.RemoveAt(i); continue; }
			d.v.y -= 50f * dt;
			Vector3 p = d.t.position + d.v * dt;
			if (p.y < 0.15f) { p.y = 0.15f; d.v = Vector3.zero; }
			d.t.position = p;
		}
		for (int i = fuses.Count - 1; i >= 0; i--)
		{
			Vector3Int c = fuses[i];
			Block b;
			if (!blocks.TryGetValue(c, out b)) { fuses.RemoveAt(i); continue; }
			b.fuse -= dt;
			b.go.transform.localScale = Vector3.one * BS * (1f + 0.06f * Mathf.Abs(Mathf.Sin(b.fuse * 9f)));
			if (b.fuse > 0f) continue;
			fuses.RemoveAt(i);
			Explode(c);
			break; // zincirleme patlama listeyi değiştirebilir, kalanlar sonraki karede
		}
	}
}
