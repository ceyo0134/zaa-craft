using System.Collections.Generic;
using UnityEngine;

// ZAACRAFT - bütün görsel ve sesler burada kodla çizilir / üretilir, dışarıdan dosya kullanılmaz
public static class ZcArt
{
	const int N = 32;        // boya kalemi tarzı, 32x32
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

	// Tarz: okul defterine boya kalemiyle çizim
	static readonly int Ink = 0x2b2233;

	static Color32 Crayon(int hex, int x, int y, int s)
	{
		// eğik tarama çizgileri + kâğıt dokusu
		float stroke = Rnd((x + y) / 3, (x - y + 64) / 11, s);
		Color32 c = Mul(C(hex), 0.9f + stroke * 0.2f);
		if (Rnd(x, y, s + 91) > 0.93f) c = Color32.Lerp(c, C(0xfff8e8), 0.45f);
		return c;
	}

	static float Seg(float x, float y, float ax, float ay, float bx, float by)
	{
		float dx = bx - ax, dy = by - ay;
		float t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / Mathf.Max(0.001f, dx * dx + dy * dy));
		float ex = x - ax - dx * t, ey = y - ay - dy * t;
		return Mathf.Sqrt(ex * ex + ey * ey);
	}
	static float Dist(float x, float y, float cx, float cy) { return Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)); }

	static Color32 TilePixel(int tile, int x, int y)
	{
		// elle çizilmiş gibi dalgalı kenar
		float wob = Mathf.Sin(x * 0.55f + tile) * 0.6f + Mathf.Sin(y * 0.47f + tile * 2) * 0.6f;
		float edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(N - 1 - x, N - 1 - y)) + wob * 0.5f;
		if (edge < 0.9f) return C(Ink);
		switch (tile)
		{
			case TCobble: // yuvarlak çakıl taşları
			{
				int row = y / 11, ox = (row % 2) * 8;
				int col = ((x + ox) / 16) % 2;
				float d = Dist((x + ox) % 16, y % 11, 7.5f, 5f);
				float e = Mathf.Sqrt(Mathf.Pow(((x + ox) % 16 - 7.5f) / 7.4f, 2) + Mathf.Pow((y % 11 - 5f) / 5.2f, 2));
				if (e > 1f) return Crayon(0x6b6478, x, y, tile);
				if (e > 0.82f || d < 0f) return C(Ink);
				return Crayon((row + col) % 2 == 0 ? 0xb7b0c6 : 0x9d97b0, x, y, tile);
			}
			case TPlanks: // dikey cetvel tahtaları
				if (x % 11 == 0) return C(Ink);
				if (Dist(x % 11, y, 5.5f, (x / 11) % 2 == 0 ? 26 : 6) < 1.8f) return C(0x5a3418);
				return Crayon((x / 11) % 2 == 0 ? 0xe8a95a : 0xd6924a, x, y, tile);
			case TLog:
				if (Seg(x, y % 16, 8, 2, 10, 11) < 1.2f || Seg(x, y % 16, 23, 6, 21, 15) < 1.2f) return C(0x3d2316);
				return Crayon(0x93603a, x, y, tile);
			case TLogTop: // spiral
			{
				float r = Dist(x, y, 15.5f, 15.5f), a = Mathf.Atan2(y - 15.5f, x - 15.5f);
				if (Mathf.Repeat(r - a * 0.8f, 5f) < 1.1f && r < 13) return C(0x7a4a24);
				return Crayon(r > 13 ? 0x93603a : 0xf0c285, x, y, tile);
			}
			case TTable: // çizgili defter masası
				if (y >= 24) return y == 24 ? C(Ink) : Crayon(0x3f8fd0, x, y, tile);
				if (Seg(x, y, 6, 0, 6, 23) < 2f || Seg(x, y, 25, 0, 25, 23) < 2f) return Crayon(0x7a4a24, x, y, tile);
				return Crayon(0xe8b870, x, y, tile);
			case TTableTop:
				if (Seg(x, y, 8, 8, 23, 23) < 1.8f) return C(0xe0483c);
				if (Seg(x, y, 8, 23, 23, 8) < 1.8f) return C(0x3f8fd0);
				return y % 6 == 0 ? C(0x8fbbe0) : Crayon(0xfbf3dc, x, y, tile);
			case TTnt: // havai fişek demeti
				if (y >= 12 && y <= 19)
				{
					if (y == 12 || y == 19) return C(Ink);
					if (Dist(x, y, 10, 15.5f) < 2 || Dist(x, y, 16, 15.5f) < 2 || Dist(x, y, 22, 15.5f) < 2) return C(0xe0483c);
					return Crayon(0xffd447, x, y, tile);
				}
				return x % 8 == 0 ? C(Ink) : Crayon((x / 8) % 2 == 0 ? 0xe0483c : 0xf2704f, x, y, tile);
			case TTntTop:
				if (Seg(x, y, 16, 16, 24, 25) < 1.6f) return C(Ink);
				if (Dist(x, y, 24, 25) < 3) return C(0xffd447);
				return Crayon(0xe0483c, x, y, tile);
			case TChest: // okul çantası
				if (y == 20) return C(Ink);
				if (x >= 12 && x <= 19 && y >= 15 && y <= 22) return Crayon(0xffd447, x, y, tile);
				if (Seg(x, y, 6, 4, 25, 4) < 1f) return C(Ink);
				return Crayon(y > 20 ? 0x2f9e6b : 0x3fb57e, x, y, tile);
			case TChestTop:
				return Crayon(Mathf.Abs(x - 16) < 3 ? 0xffd447 : 0x2f9e6b, x, y, tile);
			case TIron: // ataş deseni
				if (Mathf.Abs(Seg(x, y, 11, 11, 21, 21) - 5f) < 1.2f) return C(0x6a7590);
				return Crayon(0xdfe6f2, x, y, tile);
			case TDiamond: // yıldızlı
			{
				float a = Mathf.Atan2(y - 15.5f, x - 15.5f), r = Dist(x, y, 15.5f, 15.5f);
				float star = 7f + 4f * Mathf.Cos(a * 5f - Mathf.PI / 2f * 5f);
				if (Mathf.Abs(r - star) < 1.1f) return C(Ink);
				return Crayon(r < star ? 0xfff19a : 0x45c8d8, x, y, tile);
			}
			case TFurnace: // soba
				if (Dist(x, y, 16, 11) < 8 && y > 4)
				{
					if (y < 9 + 4 * Rnd(x / 3, 0, 5)) return Crayon(0xff9a2e, x, y, tile);
					return C(0x2b2233);
				}
				if (y == 23 || Dist(x, y, 9, 27) < 2 || Dist(x, y, 22, 27) < 2) return C(Ink);
				return Crayon(0x8a86a0, x, y, tile);
			case TFurnaceTop:
				return Crayon(Mathf.Abs(Dist(x, y, 16, 16) - 8) < 1.5f ? 0x4a4660 : 0x8a86a0, x, y, tile);
			case TEnch: // kalem kutusu
				if (y == 22) return C(Ink);
				if (Seg(x, y, 7, 7, 22, 16) < 2.2f) return C(0xffd447);
				if (Dist(x, y, 24, 17) < 2.2f) return C(0xf48fb1);
				return Crayon(0x8a5ad6, x, y, tile);
			case TEnchTop:
			{
				float r = Dist(x, y, 16, 16), a = Mathf.Atan2(y - 16, x - 16);
				if (r < 12 && Mathf.Repeat(r - a * 1.6f, 7f) < 2f) return C(0xfff19a);
				return Crayon(0x8a5ad6, x, y, tile);
			}
			case TLamp:
			case TLampOn: // ampul
				if (Dist(x, y, 16, 18) < 8 || (x >= 12 && x <= 19 && y >= 5 && y < 12))
				{
					if (y < 11) return y % 3 == 0 ? C(Ink) : C(0xa8a8b8);
					return Crayon(tile == TLampOn ? 0xfff06a : 0xc8c0a0, x, y, tile);
				}
				return Crayon(tile == TLampOn ? 0xf2a93b : 0x6a5a78, x, y, tile);
			case TWire: return Crayon(0x7a2450, x, y, tile);
			case TWireOn: return Crayon(0xff4fa0, x, y, tile);
			case TLever: return Crayon(y > 22 ? 0xe0483c : 0x3f8fd0, x, y, tile);
			case TStone:
				if (Seg(x, y, 5, 22, 13, 19) < 0.9f || Seg(x, y, 18, 9, 27, 12) < 0.9f || Seg(x, y, 13, 19, 15, 14) < 0.9f) return C(0x57506a);
				return Crayon(0xaaa4bc, x, y, tile);
			case TZSkin: return Crayon(0x9ad06a, x, y, tile);
			case TZCloth: return y % 8 < 3 ? Crayon(0xf2704f, x, y, tile) : Crayon(0x3f6fb0, x, y, tile);
			case TZFace: // tek büyük, bir küçük göz
				if (Dist(x, y, 11, 19) < 2.5f || Dist(x, y, 23, 18) < 1.6f) return C(Ink);
				if (Dist(x, y, 11, 19) < 6 || Dist(x, y, 23, 18) < 4) return C(0xffffff);
				if (Seg(x, y, 8, 8, 13, 6) < 1.3f || Seg(x, y, 13, 6, 18, 9) < 1.3f || Seg(x, y, 18, 9, 24, 7) < 1.3f) return C(Ink);
				return Crayon(0x9ad06a, x, y, tile);
			case TBone: return y % 8 == 0 ? C(0x8c86a0) : Crayon(0xf6f0dc, x, y, tile);
			case TBoneFace:
				if (Seg(x, y, 6, 22, 13, 16) < 1.4f || Seg(x, y, 6, 16, 13, 22) < 1.4f || Seg(x, y, 19, 22, 26, 16) < 1.4f || Seg(x, y, 19, 16, 26, 22) < 1.4f) return C(Ink);
				if (y >= 6 && y <= 11 && x >= 8 && x <= 23) return x % 4 == 0 || y == 6 || y == 11 ? C(Ink) : C(0xffffff);
				return Crayon(0xf6f0dc, x, y, tile);
			case TPatlakFace: // şaşkın balon
				if (Dist(x, y, 16, 9) < 4) return C(Ink);
				if (Dist(x, y, 10, 21) < 2 || Dist(x, y, 22, 21) < 2) return C(Ink);
				if (Dist(x, y, 10, 21) < 4.5f || Dist(x, y, 22, 21) < 4.5f) return C(0xffffff);
				return Crayon(0xff7a3c, x, y, tile);
			default:
				if (Dist(x, y, 9, 21) < 2 || Dist(x, y, 22, 12) < 2.5f || Dist(x, y, 13, 6) < 1.5f) return C(0x5a3418);
				return Crayon(0xb0764a, x, y, tile);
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

	// ---------- Eşya ikonları (vektör şekiller + mürekkep kenar) ----------
	static readonly int[] TierColor = { 0xd6924a, 0xaaa4bc, 0xdfe6f2, 0x45c8d8 };

	class Pad
	{
		public readonly Color32[] px = new Color32[N * N];
		public void Put(int hex, System.Func<float, float, bool> inside)
		{
			for (int y = 0; y < N; y++)
				for (int x = 0; x < N; x++)
					if (inside(x, y)) px[y * N + x] = Crayon(hex, x, y, hex & 255);
		}
		public void Line(int hex, float ax, float ay, float bx, float by, float w) { Put(hex, (x, y) => Seg(x, y, ax, ay, bx, by) <= w); }
		public void Dot(int hex, float cx, float cy, float r) { Put(hex, (x, y) => Dist(x, y, cx, cy) <= r); }
		public void Box(int hex, float x0, float y0, float x1, float y1) { Put(hex, (x, y) => x >= x0 && x <= x1 && y >= y0 && y <= y1); }
		public void Outline()
		{
			var src = (Color32[])px.Clone();
			for (int y = 0; y < N; y++)
				for (int x = 0; x < N; x++)
				{
					if (src[y * N + x].a != 0) continue;
					bool near = false;
					for (int dy = -1; dy <= 1; dy++)
						for (int dx = -1; dx <= 1; dx++)
						{
							int i = x + dx, j = y + dy;
							if (i >= 0 && j >= 0 && i < N && j < N) near |= src[j * N + i].a != 0;
						}
					if (near) px[y * N + x] = C(Ink);
				}
		}
	}

	public static Color32[] IconPixels(int id)
	{
		ZcItem def = ZcItems.Get(id);
		var p = new Pad();
		const int wood = 0x93603a;
		if (def != null && def.block)
		{
			// defterden kesilmiş çıkartma gibi: yuvarlak köşeli kare
			int side, top;
			Tiles(id, out side, out top);
			for (int y = 3; y < 29; y++)
				for (int x = 3; x < 29; x++)
				{
					float cx = Mathf.Clamp(x, 8, 23), cy = Mathf.Clamp(y, 8, 23);
					if (Dist(x, y, cx, cy) <= 5.2f) p.px[y * N + x] = TilePixel(side, (x - 3) * 31 / 25, (y - 3) * 31 / 25);
				}
		}
		else if (def != null && def.tool != ZcTool.None)
		{
			int col = TierColor[(id - ZcItems.ToolBase) / 3];
			if (def.tool == ZcTool.Pickaxe)
			{
				p.Line(wood, 16, 3, 16, 24, 2.2f);
				p.Line(col, 4, 19, 11, 26, 2.6f); p.Line(col, 11, 26, 21, 26, 2.6f); p.Line(col, 21, 26, 28, 19, 2.6f);
				p.Box(0xe0483c, 13, 21, 19, 23);
			}
			else if (def.tool == ZcTool.Axe)
			{
				p.Line(wood, 11, 3, 17, 28, 2.2f);
				p.Put(col, (x, y) => Dist(x, y, 17, 21) <= 10 && x >= 16 + (y - 21) * 0.24f);
				p.Box(0xe0483c, 13, 18, 18, 20);
			}
			else
			{
				p.Line(col, 12, 13, 21, 23, 3f); p.Line(col, 21, 23, 27, 28, 1.6f);
				p.Line(0xffd447, 7, 18, 18, 8, 2f);
				p.Line(wood, 11, 12, 6, 6, 2f); p.Dot(0xe0483c, 5, 5, 3);
			}
		}
		else if (def != null && def.armor > 0)
		{
			int col = TierColor[Mathf.Min(3, (id - ZcItems.ArmorBase) / 4 + 2)];
			if (def.piece == 0) // şapka
			{
				p.Put(col, (x, y) => Dist(x, y, 14, 12) <= 11 && y >= 12);
				p.Box(col, 14, 10, 29, 13); p.Box(0xe0483c, 3, 13, 25, 15); p.Dot(0xffd447, 14, 24, 2.5f);
			}
			else if (def.piece == 1) // yelek
			{
				p.Box(col, 7, 4, 24, 27); p.Put(0x000000, (x, y) => false);
				for (int y = 19; y < N; y++) for (int x = 0; x < N; x++) if (Dist(x, y, 15.5f, 29) < 7) p.px[y * N + x] = new Color32(0, 0, 0, 0);
				p.Line(0xffd447, 15.5f, 5, 15.5f, 21, 1.2f); p.Box(0xe0483c, 8, 8, 13, 11);
			}
			else if (def.piece == 2) // şort
			{
				p.Box(col, 6, 18, 25, 26); p.Box(col, 6, 6, 13, 18); p.Box(col, 18, 6, 25, 18); p.Box(0xe0483c, 6, 23, 25, 25);
			}
			else // spor ayakkabı
			{
				p.Box(col, 3, 9, 10, 23); p.Dot(col, 12, 12, 4); p.Box(col, 18, 9, 25, 23); p.Dot(col, 27, 12, 4);
				p.Box(0xe0483c, 3, 7, 15, 9); p.Box(0xe0483c, 18, 7, 30, 9);
			}
		}
		else if (id == ZcItems.Coal) { p.Dot(0x45405a, 12, 13, 8); p.Dot(0x332e44, 21, 17, 7); p.Dot(0x45405a, 16, 21, 5); p.Line(0xaaa4bc, 9, 16, 13, 18, 1); }
		else if (id == ZcItems.Meat || id == ZcItems.CookedMeat) // sosis
		{
			int col = id == ZcItems.Meat ? 0xf27c8c : 0xb8642e;
			p.Line(col, 8, 10, 23, 21, 6);
			p.Line(0xf6f0dc, 27, 24, 28, 25, 1.5f); p.Line(0xf6f0dc, 3, 6, 4, 7, 1.5f);
			p.Line(id == ZcItems.Meat ? 0xffc0c8 : 0x6a3416, 10, 15, 13, 11, 0.8f);
			p.Line(id == ZcItems.Meat ? 0xffc0c8 : 0x6a3416, 17, 20, 20, 15, 0.8f);
		}
		else if (id == ZcItems.Bow) // sapan
		{
			p.Line(wood, 16, 3, 16, 15, 2.5f); p.Line(wood, 16, 15, 7, 27, 2.2f); p.Line(wood, 16, 15, 25, 27, 2.2f);
			p.Line(0xe0483c, 7, 27, 16, 20, 1); p.Line(0xe0483c, 25, 27, 16, 20, 1);
		}
		else if (id == ZcItems.Arrow) // kâğıt uçak
		{
			// iki kanat: burun sağ üstte
			System.Func<float, float, float, float, float, float, float, float, bool> tri = (x, y, ax, ay, bx, by, cx, cy) =>
			{
				float d1 = (x - bx) * (ay - by) - (ax - bx) * (y - by), d2 = (x - cx) * (by - cy) - (bx - cx) * (y - cy), d3 = (x - ax) * (cy - ay) - (cx - ax) * (y - ay);
				return !((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0));
			};
			p.Put(0xfbf3dc, (x, y) => tri(x, y, 29, 28, 2, 19, 14, 14));
			p.Put(0x8fbbe0, (x, y) => tri(x, y, 29, 28, 14, 14, 20, 3));
			p.Line(0x3f8fd0, 29, 28, 14, 14, 0.8f);
		}
		else if (id == ZcItems.Iron) { p.Line(0xdfe6f2, 9, 6, 9, 22, 2); p.Line(0xdfe6f2, 9, 22, 22, 27, 2); p.Line(0xdfe6f2, 22, 27, 22, 8, 2); p.Line(0xdfe6f2, 22, 8, 15, 5, 2); p.Line(0xdfe6f2, 15, 5, 15, 20, 2); }
		else if (id == ZcItems.Diamond) // yıldız
		{
			p.Put(0x45c8d8, (x, y) => Dist(x, y, 15.5f, 15.5f) <= 9.5f + 4.5f * Mathf.Cos(Mathf.Atan2(y - 15.5f, x - 15.5f) * 5f - Mathf.PI * 2.5f));
			p.Dot(0xfff19a, 15.5f, 15.5f, 4);
		}
		else if (id == ZcItems.Gunpowder) { p.Dot(0x6b6478, 10, 9, 5); p.Dot(0x8a86a0, 17, 12, 6); p.Dot(0x6b6478, 23, 9, 5); p.Line(0xffd447, 17, 18, 23, 27, 1); p.Dot(0xff9a2e, 23, 27, 2.5f); }
		else if (id == ZcItems.Apple) // elma (ısırılmış)
		{
			p.Put(0x8ccf3f, (x, y) => (Dist(x, y, 12, 13) <= 9 || Dist(x, y, 20, 13) <= 9) && Dist(x, y, 29, 17) > 6);
			p.Line(wood, 16, 21, 18, 28, 1.3f); p.Dot(0x2f9e6b, 22, 26, 3);
		}
		else if (id == ZcItems.Bread) // sandviç
		{
			p.Put(0xf0c285, (x, y) => y >= 7 && x >= 3 && x <= 28 && y <= 27 - Mathf.Abs(x - 15.5f) * 0.7f);
			p.Box(0x8ccf3f, 3, 12, 28, 14); p.Box(0xe0483c, 3, 15, 27, 16);
		}
		else { p.Line(wood, 6, 6, 25, 25, 2.2f); p.Line(wood, 17, 17, 16, 24, 1.2f); }
		p.Outline();
		return p.px;
	}

	public static Texture2D Icon(int id)
	{
		Texture2D t;
		if (icons.TryGetValue(id, out t) && t != null) return t;
		t = NewTex(N, N);
		t.SetPixels32(IconPixels(id)); t.Apply();
		icons[id] = t;
		return t;
	}

	// can = yıldız, açlık = kurabiye.  fill: 0 boş, 1 yarım, 2 dolu
	public static Color32[] StatPixels(bool heart, int fill)
	{
		var p = new Pad();
		for (int y = 0; y < N; y++)
			for (int x = 0; x < N; x++)
			{
				float r = Dist(x, y, 15.5f, 15.5f);
				bool inside = heart
					? r <= 10f + 4f * Mathf.Cos(Mathf.Atan2(y - 15.5f, x - 15.5f) * 5f - Mathf.PI * 2.5f)
					: r <= 13f && Dist(x, y, 28, 27) > 7f;
				if (!inside) continue;
				bool lit = fill == 2 || (fill == 1 && x < 16);
				p.px[y * N + x] = Crayon(lit ? (heart ? 0xff5a6e : 0xd99a52) : 0x57506a, x, y, 3);
			}
		if (!heart && fill > 0) { p.Dot(0x5a3418, 10, 19, 2.2f); p.Dot(0x5a3418, 12, 9, 2.2f); if (fill == 2) { p.Dot(0x5a3418, 21, 13, 2.2f); p.Dot(0x5a3418, 17, 22, 1.8f); } }
		p.Outline();
		return p.px;
	}

	public static Texture2D StatIcon(bool heart, int fill)
	{
		int key = (heart ? 1000 : 1010) + fill;
		Texture2D t;
		if (icons.TryGetValue(key, out t) && t != null) return t;
		t = NewTex(N, N);
		t.SetPixels32(StatPixels(heart, fill)); t.Apply();
		icons[key] = t;
		return t;
	}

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
					float a = (float)(r.NextDouble() * Mathf.PI * 2f), x = N / 2, y = N / 2;
					int len = (k + 1) * 20 / 8;
					for (int i = 0; i < 20; i++)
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
