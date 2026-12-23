using System.Collections.Generic;
using UnityEngine;

// ZAACRAFT - bütün görsel ve sesler burada kodla çizilir / üretilir, dışarıdan dosya kullanılmaz
public static class ZcArt
{
	const int N = 16;
	const int Cols = 32;     // atlas: 32 sütun
	const int Rows = 4;      // 4 parlaklık satırı (üst, z yanı, x yanı, alt)
	static readonly float[] Shade = { 1f, 0.82f, 0.68f, 0.55f };

	// Atlas kareleri
	const int TCobble = 0, TPlanks = 1, TLog = 2, TLogTop = 3, TTable = 4, TTableTop = 5, TTnt = 6, TTntTop = 7, TChest = 8, TChestTop = 9, TIron = 10, TDiamond = 11, TDirt = 12;
	const int TFurnace = 13, TFurnaceTop = 14, TEnch = 15, TEnchTop = 16, TLamp = 17, TLampOn = 18, TWire = 19, TWireOn = 20, TLever = 21, TStone = 22, TZSkin = 23, TZCloth = 24, TZFace = 25, TBone = 26, TBoneFace = 27, TPatlakFace = 28;
	// Sadece görüntü için kullanılan numaralar
	public const int LampOn = 100, WireOn = 101, ZSkin = 110, ZCloth = 111, ZHead = 112, Bone = 113, BoneHead = 114, PatlakBody = 115;

	static Texture2D atlas;
	static readonly Dictionary<int, Texture2D> icons = new Dictionary<int, Texture2D>();
	static readonly Dictionary<int, Mesh> meshes = new Dictionary<int, Mesh>();
	static Texture2D[] cracks;

	static Color32 C(int hex) { return new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255); }
	static float Rnd(int x, int y, int s)
	{
		unchecked
		{
			int h = x * 374761393 + y * 668265263 + s * 1274126177;
			h = (h ^ (h >> 13)) * 1103515245;
			return ((h ^ (h >> 16)) & 0xffff) / 65535f;
		}
	}
	static Color32 Mul(Color32 c, float f)
	{
		return new Color32((byte)Mathf.Clamp(c.r * f, 0, 255), (byte)Mathf.Clamp(c.g * f, 0, 255), (byte)Mathf.Clamp(c.b * f, 0, 255), c.a);
	}

	static Color32 TilePixel(int tile, int x, int y)
	{
		float n = 0.88f + Rnd(x, y, tile) * 0.24f;
		int edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(N - 1 - x, N - 1 - y));
		switch (tile)
		{
			case TCobble:
			{
				// Rastgele taş hücreleri
				float d1 = 99f, d2 = 99f; int best = 0;
				for (int i = 0; i < 11; i++)
				{
					float px = Rnd(i, 3, 71) * N, py = Rnd(i, 9, 72) * N;
					float dx = Mathf.Abs(x - px), dy = Mathf.Abs(y - py);
					dx = Mathf.Min(dx, N - dx); dy = Mathf.Min(dy, N - dy);
					float d = dx * dx + dy * dy;
					if (d < d1) { d2 = d1; d1 = d; best = i; } else if (d < d2) d2 = d;
				}
				if (Mathf.Sqrt(d2) - Mathf.Sqrt(d1) < 0.9f) return Mul(C(0x5a5a5f), n);
				return Mul(C(0x8d8d92), n * (0.85f + Rnd(best, 1, 5) * 0.3f));
			}
			case TPlanks:
				if (y % 4 == 0) return Mul(C(0x6f4f2a), n);
				if ((x + (y / 4) * 7) % N == 0) return Mul(C(0x7a5830), n);
				return Mul(C(0xb98a50), 0.92f + Rnd(x / 3, y, 4) * 0.16f);
			case TLog:
				return Mul(x % 4 == 0 ? C(0x4a3520) : C(0x6e5232), 0.85f + Rnd(x, y / 3, 8) * 0.3f);
			case TLogTop:
				if (edge == 0) return Mul(C(0x5b4328), n);
				return Mul(edge % 2 == 0 ? C(0xa67c48) : C(0xc89c62), n);
			case TTable:
				if (y >= 12) return Mul(C(0x7c5427), n);
				if (x == 7 || x == 8 || edge == 0) return Mul(C(0x5e4020), n);
				if (y > 4 && y < 10 && (x == 3 || x == 12)) return Mul(C(0xbfc4c8), n);
				return Mul(C(0xa87a42), n);
			case TTableTop:
				if (edge == 0) return Mul(C(0x5e4020), n);
				if (x == 5 || x == 10 || y == 5 || y == 10) return Mul(C(0x80592c), n);
				return Mul(C(0xc4935a), n);
			case TTnt:
				if (y >= 5 && y <= 10)
				{
					string[] t = { "###.#..#.###", ".#..##.#..#.", ".#..#.##..#.", ".#..#..#..#." };
					int ty = 9 - y, tx = x - 2;
					if (ty >= 0 && ty < 4 && tx >= 0 && tx < 12 && t[ty][tx] == '#') return C(0x202020);
					return Mul(C(0xe8e4da), n);
				}
				return Mul(x % 4 == 3 ? C(0x9c2a20) : C(0xd4422f), n);
			case TTntTop:
				if ((x - 7) * (x - 7) + (y - 7) * (y - 7) < 6) return C(0x2a2a2a);
				return Mul(C(0xc23c2b), n);
			case TChest:
				if (edge == 0 || y == 10) return Mul(C(0x4d3414), n);
				if (x >= 7 && x <= 8 && y >= 8 && y <= 11) return C(0xd8d8d8);
				return Mul(C(0xb0792f), n);
			case TChestTop:
				return Mul(edge == 0 ? C(0x4d3414) : C(0xb0792f), n);
			case TIron:
				if (edge == 0) return Mul(C(0xa8a8a8), n);
				return Mul(y % 5 == 0 ? C(0xc2c2c2) : C(0xe2e2e2), 0.96f + Rnd(x, y, 2) * 0.06f);
			case TDiamond:
				if (edge == 0) return Mul(C(0x2f9d98), n);
				return Mul((x + y) % 6 == 0 ? C(0xc8fffb) : C(0x62dcd4), 0.92f + Rnd(x, y, 3) * 0.12f);
			case TFurnace:
				if (edge == 0) return Mul(C(0x4c4c50), n);
				if (x >= 4 && x <= 11 && y >= 2 && y <= 7) return y <= 4 ? Mul(C(0xf08a24), 0.8f + Rnd(x, y, 9) * 0.5f) : C(0x1c1c1e);
				return Mul(C(0x86868a), n);
			case TFurnaceTop:
				return Mul(edge == 0 ? C(0x4c4c50) : C(0x7a7a7e), n);
			case TEnch:
				if (y >= 12) return Mul(C(0x9c2440), n);
				return Mul((x + y * 2) % 7 == 0 ? C(0x7a4fd0) : C(0x2a2140), n);
			case TEnchTop:
			{
				int m = Mathf.Abs(x * 2 - 15) + Mathf.Abs(y * 2 - 15);
				if (m < 7) return Mul(C(0x7ff5ee), n);
				if (m < 11) return Mul(C(0x7a4fd0), n);
				return Mul(edge == 0 ? C(0x5c1428) : C(0x9c2440), n);
			}
			case TLamp:
			case TLampOn:
				if (edge == 0 || x == 7 || y == 7) return Mul(C(0x4a3020), n);
				return tile == TLamp ? Mul(C(0x7d5230), n) : Mul(C(0xffd873), 0.95f + Rnd(x, y, 3) * 0.1f);
			case TWire: return Mul(C(0x5e1010), n);
			case TWireOn: return Mul(C(0xff3020), n);
			case TLever: return Mul(y > 11 ? C(0xc83020) : C(0x7a5830), n);
			case TStone: return Mul(C(0x9a9a9e), 0.94f + Rnd(x / 2, y, 7) * 0.12f);
			case TZSkin: return Mul(C(0x6f9a62), n);
			case TZCloth: return Mul(x % 5 == 0 ? C(0x4d3b6b) : C(0x6a5290), n);
			case TZFace:
				if ((y == 8 || y == 9) && (x == 3 || x == 4 || x == 11 || x == 12)) return C(0xf4e04a);
				if (y >= 3 && y <= 4 && x >= 4 && x <= 11) return x % 2 == 0 ? C(0xe8e4da) : C(0x2a1a1a);
				return y > 12 ? Mul(C(0x33402c), n) : Mul(C(0x6f9a62), n);
			case TBone: return Mul(y % 4 == 0 ? C(0x8c8a80) : C(0xdcd9cc), n);
			case TBoneFace:
				if (y >= 7 && y <= 10 && ((x >= 2 && x <= 5) || (x >= 10 && x <= 13))) return C(0x1c1c20);
				if (y == 3 && x >= 3 && x <= 12) return C(0x4a4844);
				return Mul(C(0xdcd9cc), n);
			case TPatlakFace:
				if (y >= 9 && y <= 11 && ((x >= 3 && x <= 5) || (x >= 10 && x <= 12))) return C(0xffffff);
				if (y >= 4 && y <= 6 && x >= 4 && x <= 11) return (x + y) % 2 == 0 ? C(0x202020) : C(0xf0c030);
				return Mul(x % 4 == 3 ? C(0x9c2a20) : C(0xd4422f), n);
			default:
				return Mul(C(0x86603f), 0.8f + Rnd(x, y, 6) * 0.4f);
		}
	}

	static void Tiles(int id, out int side, out int top)
	{
		switch (id)
		{
			case ZcItems.Cobble: side = top = TCobble; break;
			case ZcItems.Planks: side = top = TPlanks; break;
			case ZcItems.Log: side = TLog; top = TLogTop; break;
			case ZcItems.Table: side = TTable; top = TTableTop; break;
			case ZcItems.Tnt: side = TTnt; top = TTntTop; break;
			case ZcItems.Chest: side = TChest; top = TChestTop; break;
			case ZcItems.IronBlock: side = top = TIron; break;
			case ZcItems.DiamondBlock: side = top = TDiamond; break;
			case ZcItems.Furnace: side = TFurnace; top = TFurnaceTop; break;
			case ZcItems.EnchantTable: side = TEnch; top = TEnchTop; break;
			case ZcItems.Lamp: side = top = TLamp; break;
			case LampOn: side = top = TLampOn; break;
			case ZcItems.Wire: side = top = TWire; break;
			case WireOn: side = top = TWireOn; break;
			case ZcItems.Lever: side = top = TLever; break;
			case ZcItems.Stone: side = top = TStone; break;
			case ZSkin: side = top = TZSkin; break;
			case ZCloth: side = top = TZCloth; break;
			case ZHead: side = TZFace; top = TZSkin; break;
			case Bone: side = top = TBone; break;
			case BoneHead: side = TBoneFace; top = TBone; break;
			case PatlakBody: side = TPatlakFace; top = TTntTop; break;
			default: side = top = TDirt; break;
		}
	}

	public static Texture2D Atlas()
	{
		if (atlas != null) return atlas;
		atlas = NewTex(N * Cols, N * Rows);
		var px = new Color32[N * Cols * N * Rows];
		for (int t = 0; t < Cols; t++)
			for (int s = 0; s < Rows; s++)
				for (int y = 0; y < N; y++)
					for (int x = 0; x < N; x++)
						px[(s * N + y) * N * Cols + t * N + x] = Mul(TilePixel(t, x, y), Shade[s]);
		atlas.SetPixels32(px); atlas.Apply();
		return atlas;
	}

	static Texture2D NewTex(int w, int h)
	{
		var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
		t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp;
		t.hideFlags = HideFlags.DontUnloadUnusedAsset;
		return t;
	}

	// 1x1x1 küp; yüzler atlastan
	public static Mesh BlockMesh(int id)
	{
		Mesh m;
		if (meshes.TryGetValue(id, out m) && m != null) return m;
		int side, top;
		Tiles(id, out side, out top);
		var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
		Face(v, n, uv, tr, Vector3.up, Vector3.right, Vector3.forward, top, 0);
		Face(v, n, uv, tr, Vector3.down, Vector3.right, Vector3.back, top, 3);
		Face(v, n, uv, tr, Vector3.back, Vector3.right, Vector3.up, side, 1);
		Face(v, n, uv, tr, Vector3.forward, Vector3.left, Vector3.up, side, 1);
		Face(v, n, uv, tr, Vector3.right, Vector3.forward, Vector3.up, side, 2);
		Face(v, n, uv, tr, Vector3.left, Vector3.back, Vector3.up, side, 2);
		m = new Mesh { name = "ZcBlock" + id };
		m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateBounds();
		m.hideFlags = HideFlags.DontUnloadUnusedAsset;
		meshes[id] = m;
		return m;
	}

	static void Face(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tr, Vector3 normal, Vector3 r, Vector3 u, int tile, int shade)
	{
		int b = v.Count;
		Vector3 c = normal * 0.5f;
		v.Add(c - r * 0.5f - u * 0.5f); v.Add(c + r * 0.5f - u * 0.5f); v.Add(c - r * 0.5f + u * 0.5f); v.Add(c + r * 0.5f + u * 0.5f);
		const float e = 0.02f; // komşu kareden renk sızmasın
		float x0 = (tile + e) / Cols, x1 = (tile + 1 - e) / Cols, y0 = (shade + e) / Rows, y1 = (shade + 1 - e) / Rows;
		uv.Add(new Vector2(x0, y0)); uv.Add(new Vector2(x1, y0)); uv.Add(new Vector2(x0, y1)); uv.Add(new Vector2(x1, y1));
		for (int i = 0; i < 4; i++) n.Add(normal);
		tr.Add(b); tr.Add(b + 2); tr.Add(b + 1); tr.Add(b + 2); tr.Add(b + 3); tr.Add(b + 1);
	}

	// ---------- Eşya ikonları ----------
	static readonly string[] PickShape = {
		"................", "................", "....MMMMMM......", "...MmmmmmmMM....", "....MM...MmmMM..", ".........HhMmM..", "........Hh.MmM..", ".......Hh...MmM.",
		"......Hh....MmM.", ".....Hh.....MmM.", "....Hh......MM..", "...Hh...........", "..Hh............", ".Hh.............", ".H..............", "................" };
	static readonly string[] AxeShape = {
		"................", "................", ".......MM.......", "......MmmM.HH...", ".....MmmmmMHh...", ".....MmmmmHh....", ".....MmmmHhM....", "......MMHhmM....",
		".......HhMM.....", "......Hh........", ".....Hh.........", "....Hh..........", "...Hh...........", "..Hh............", "..H.............", "................" };
	static readonly string[] SwordShape = {
		".............MMM", "............MmmM", "...........MmmM.", "..........MmmM..", ".........MmmM...", "........MmmM....", ".......MmmM.....", "..MM..MmmM......",
		"..MmMMmmM.......", "...MmMmM........", "...MmMM.........", "..HhMmM.........", ".Hh..MmM........", "Hh....MM........", "H...............", "................" };
	static readonly string[] StickShape = {
		"................", "................", "............HH..", "...........HhH..", "..........HhH...", ".........HhH....", "........HhH.....", ".......HhH......",
		"......HhH.......", ".....HhH........", "....HhH.........", "...HhH..........", "..HhH...........", "..HH............", "................", "................" };
	static readonly string[] IngotShape = {
		"................", "................", "................", "................", "......MMMMMMM...", ".....MmmmmmmM...", "....MmmmmmmMdM..", "...MmmmmmmMddM..",
		"..MMMMMMMMdddM..", "..MddddddMddM...", "..MddddddMdM....", "..MMMMMMMMM.....", "................", "................", "................", "................" };
	static readonly string[] GemShape = {
		"................", "................", "................", "....MMMMMMMM....", "...MmmdmmdmmM...", "..MmmdmmmmdmmM..", "..MMMMMMMMMMMM..", "...MdmmmmmmdM...",
		"....MdmmmmdM....", ".....MdmmdM.....", "......MddM......", ".......MM.......", "................", "................", "................", "................" };
	static readonly string[] PowderShape = {
		"................", "................", "................", "................", "................", ".......M........", "......MmM..M....", ".....MmdmM......",
		"....MmmmdmM.....", "...MmdmmmmmM....", "..MmmmmdmmdmM...", "..MdmmmmmmmmMM..", ".MMMMMMMMMMMMMM.", "................", "................", "................" };
	static readonly string[] AppleShape = {
		"................", ".........H......", "........H.GG....", ".......HHGGG....", "....MMMHMMMM....", "...MmmmMmmmmM...", "..MmwmmmmmmmmM..", "..MwwmmmmmmmmM..",
		"..MwmmmmmmmmdM..", "..MmmmmmmmmmdM..", "..MmmmmmmmmddM..", "...MmmmmmmddM...", "...MmmmmmdddM...", "....MMdMMdMM....", "................", "................" };
	static readonly string[] BreadShape = {
		"................", "................", "..........MMMM..", "........MMmmmmM.", ".......MmmwmmmM.", "......MmmmmwmmM.", ".....MmwmmmmmdM.", "....MmmmwmmmdM..",
		"...MmmmmmmmdM...", "..MmwmmmmmdM....", "..MmmwmmmdM.....", "..MmmmmmdM......", "..MdmmddM.......", "...MMMMM........", "................", "................" };

	static readonly string[] HelmetShape = {
		"................", "................", "................", "....MMMMMMMM....", "...MwwmmmmmmM...", "..MwmmmmmmmmdM..", "..MmmmmmmmmmdM..", "..MmmmmmmmmmdM..",
		"..MmmMMMMMMmdM..", "..MmmM....MmdM..", "..MmmM....MmdM..", "..MMMM....MMMM..", "................", "................", "................", "................" };
	static readonly string[] ChestShape = {
		"................", "..MMMM....MMMM..", ".MwmmmM..MmmmdM.", ".MmmmmmMMmmmmdM.", ".MmmmmmmmmmmmdM.", ".MMMmmmmmmmmMMM.", "...MwmmmmmmdM...", "...MmmmmmmmdM...",
		"...MmmmmmmmdM...", "...MmmmmmmmdM...", "...MmmmmmmmdM...", "...MmmmmmmmdM...", "...MmmmmmmddM...", "...MMMMMMMMMM...", "................", "................" };
	static readonly string[] LegsShape = {
		"................", "...MMMMMMMMMM...", "...MwmmmmmmdM...", "...MmmmmmmmdM...", "...MmmmmmmmdM...", "...MmmmMMmmdM...", "...MmmM..MmdM...", "...MmmM..MmdM...",
		"...MmmM..MmdM...", "...MmmM..MmdM...", "...MmmM..MmdM...", "...MmmM..MmdM...", "...MmmM..MmdM...", "...MMMM..MMMM...", "................", "................" };
	static readonly string[] BootsShape = {
		"................", "................", "................", "................", "...MMMM..MMMM...", "...MwmM..MmdM...", "...MmmM..MmdM...", "...MmmM..MmdM...",
		"...MmmM..MmdM...", ".MMMmmM..MmmMMM.", ".MwmmmM..MmmmdM.", ".MmmmmM..MmmmdM.", ".MMMMMM..MMMMMM.", "................", "................", "................" };
	static readonly string[] BowShape = {
		"................", ".....HHHHHH.....", "...HHhhhhww.....", "..Hhh....w......", ".Hh.....w.......", ".Hh....w........", "Hh....w.........", "Hh...w..........",
		"Hh..w...........", "Hh.w............", ".Hw.............", ".Hw.............", "..w.............", "................", "................", "................" };
	static readonly string[] ArrowShape = {
		"................", "............MMM.", "...........MmmM.", "...........HmmM.", "..........HhMM..", ".........Hh.....", "........Hh......", ".......Hh.......",
		"......Hh........", ".....Hh.........", "...wHh..........", "..wwh...........", "..wwww..........", "...ww...........", "................", "................" };
	static readonly string[] MeatShape = {
		"................", "................", "................", ".......MMMMM....", ".....MMmmmmmM...", "....MmmwwmmmmM..", "...MmmwmmmmmmM..", "...MmmmmmmmmdM..",
		"...MmmmmmmmddM..", "....MmmmmmddM...", "...wwMMmmddM....", "..wwwwwMMMM.....", "..wwww..........", "...ww...........", "................", "................" };

	static readonly int[] TierDark = { 0x6b4a22, 0x5c5c60, 0x8f8f94, 0x1f8d88 };
	static readonly int[] TierLight = { 0xb98a50, 0x9b9ba0, 0xeeeeee, 0x5fe8df };

	public static Texture2D Icon(int id)
	{
		Texture2D t;
		if (icons.TryGetValue(id, out t) && t != null) return t;
		ZcItem def = ZcItems.Get(id);
		t = NewTex(N, N);
		var px = new Color32[N * N];
		if (def != null && def.block)
		{
			int side, top;
			Tiles(id, out side, out top);
			// Eğik küp görünümü: üstte ince üst yüz, altta ön yüz
			for (int y = 0; y < N; y++)
				for (int x = 0; x < N; x++)
					px[y * N + x] = y >= 12 ? Mul(TilePixel(top, x, (y - 12) * 4), 1.12f) : Mul(TilePixel(side, x, y * 16 / 12), 0.86f);
		}
		else
		{
			string[] s = StickShape; int dark = 0x4f3517, light = 0x8a6231;
			if (def != null && def.tool != ZcTool.None)
			{
				int tier = (id - ZcItems.ToolBase) / 3;
				dark = TierDark[tier]; light = TierLight[tier];
				s = def.tool == ZcTool.Pickaxe ? PickShape : def.tool == ZcTool.Axe ? AxeShape : SwordShape;
			}
			else if (def != null && def.armor > 0)
			{
				int tier = (id - ZcItems.ArmorBase) / 4 + 2;
				dark = TierDark[tier]; light = TierLight[tier];
				s = def.piece == 0 ? HelmetShape : def.piece == 1 ? ChestShape : def.piece == 2 ? LegsShape : BootsShape;
			}
			else if (id == ZcItems.Coal) { s = PowderShape; dark = 0x101012; light = 0x38383c; }
			else if (id == ZcItems.Meat) { s = MeatShape; dark = 0x8c2030; light = 0xe86a78; }
			else if (id == ZcItems.CookedMeat) { s = MeatShape; dark = 0x5a2c10; light = 0xb0662c; }
			else if (id == ZcItems.Bow) { s = BowShape; dark = 0xb0b0b0; light = 0xf0f0f0; }
			else if (id == ZcItems.Arrow) { s = ArrowShape; dark = 0x5c5c60; light = 0xb8b8bc; }
			else if (id == ZcItems.Iron) { s = IngotShape; dark = 0x7d7d82; light = 0xe4e4e8; }
			else if (id == ZcItems.Diamond) { s = GemShape; dark = 0x1c8a86; light = 0x7ff5ee; }
			else if (id == ZcItems.Gunpowder) { s = PowderShape; dark = 0x3a3a3c; light = 0x77777a; }
			else if (id == ZcItems.Apple) { s = AppleShape; dark = 0x7a1410; light = 0xe0342a; }
			else if (id == ZcItems.Bread) { s = BreadShape; dark = 0x6d4312; light = 0xc98f3c; }
			for (int y = 0; y < N; y++)
				for (int x = 0; x < N; x++)
				{
					char c = s[N - 1 - y][x];
					Color32 p = new Color32(0, 0, 0, 0);
					if (c == 'M') p = C(dark);
					else if (c == 'm') p = C(light);
					else if (c == 'd') p = Color32.Lerp(C(dark), C(light), 0.5f);
					else if (c == 'w') p = Color32.Lerp(C(light), C(0xffffff), 0.55f);
					else if (c == 'H') p = C(0x4f3517);
					else if (c == 'h') p = C(0x8a6231);
					else if (c == 'G') p = C(0x4c9a2a);
					px[y * N + x] = p;
				}
		}
		t.SetPixels32(px); t.Apply();
		icons[id] = t;
		return t;
	}

	static readonly string[] HeartShape = { ".##.##.", "#######", "#######", "#######", ".#####.", "..###..", "...#..." };
	static readonly string[] FoodShape = { "...###.", "..#####", "..#####", "..#####", ".#.###.", "##.....", "##....." };

	// fill: 0 boş, 1 yarım, 2 dolu
	public static Texture2D StatIcon(bool heart, int fill)
	{
		int key = (heart ? 1000 : 1010) + fill;
		Texture2D t;
		if (icons.TryGetValue(key, out t) && t != null) return t;
		t = NewTex(9, 9);
		var px = new Color32[81];
		string[] s = heart ? HeartShape : FoodShape;
		for (int y = 0; y < 9; y++)
			for (int x = 0; x < 9; x++)
			{
				bool inside = Bit(s, x - 1, 7 - y), near = false;
				if (!inside) for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) near |= Bit(s, x - 1 + dx, 7 - y + dy);
				Color32 c = new Color32(0, 0, 0, 0);
				if (near) c = C(0x101010);
				if (inside)
				{
					bool lit = fill == 2 || (fill == 1 && (heart ? x < 5 : x >= 4));
					c = lit ? C(heart ? 0xe02020 : 0xb5702c) : C(0x3a3a3a);
					if (lit && x == 2 && y == 6 && heart) c = C(0xffb0b0);
				}
				px[y * 9 + x] = c;
			}
		t.SetPixels32(px); t.Apply();
		icons[key] = t;
		return t;
	}
	static bool Bit(string[] s, int x, int y) { return x >= 0 && y >= 0 && x < 7 && y < 7 && s[y][x] == '#'; }

	// Kırılma çatlakları (0-7)
	public static Texture2D Crack(int stage)
	{
		if (cracks == null || cracks[0] == null)
		{
			cracks = new Texture2D[8];
			for (int k = 0; k < 8; k++)
			{
				var t = NewTex(N, N);
				var px = new Color32[N * N];
				var r = new System.Random(5);
				for (int line = 0; line < 9; line++)
				{
					float a = (float)(r.NextDouble() * Mathf.PI * 2f), x = 8f, y = 8f;
					int len = (k + 1) * 10 / 8;
					for (int i = 0; i < 10; i++)
					{
						a += (float)(r.NextDouble() - 0.5) * 1.3f;
						x += Mathf.Cos(a); y += Mathf.Sin(a);
						int xi = (int)x, yi = (int)y;
						if (i <= len && line <= k + 1 && xi >= 0 && yi >= 0 && xi < N && yi < N) px[yi * N + xi] = new Color32(0, 0, 0, 190);
					}
				}
				t.SetPixels32(px); t.Apply();
				cracks[k] = t;
			}
		}
		return cracks[Mathf.Clamp(stage, 0, 7)];
	}

	// ---------- Sesler ----------
	public static AudioClip Noise(string name, float dur, float lowpass, float vol, int seed)
	{
		const int sr = 22050;
		int n = (int)(sr * dur);
		var d = new float[n];
		var r = new System.Random(seed);
		float y = 0f, peak = 0.0001f;
		for (int i = 0; i < n; i++)
		{
			float t = i / (float)n;
			y += ((float)r.NextDouble() * 2f - 1f - y) * lowpass;
			d[i] = y * Mathf.Pow(1f - t, 2f) * Mathf.Min(1f, i / 40f);
			peak = Mathf.Max(peak, Mathf.Abs(d[i]));
		}
		for (int i = 0; i < n; i++) d[i] *= vol / peak;
		var c = AudioClip.Create(name, n, 1, sr, false);
		c.SetData(d, 0);
		return c;
	}

	public static AudioClip Tone(string name, float dur, float f0, float f1, float vol, bool square)
	{
		const int sr = 22050;
		int n = (int)(sr * dur);
		var d = new float[n];
		float ph = 0f;
		for (int i = 0; i < n; i++)
		{
			float t = i / (float)n;
			ph += Mathf.Lerp(f0, f1, t) / sr;
			float s = Mathf.Sin(ph * Mathf.PI * 2f);
			if (square) s = Mathf.Sign(s) * 0.6f;
			d[i] = s * vol * (1f - t) * Mathf.Min(1f, i / 40f);
		}
		var c = AudioClip.Create(name, n, 1, sr, false);
		c.SetData(d, 0);
		return c;
	}
}
