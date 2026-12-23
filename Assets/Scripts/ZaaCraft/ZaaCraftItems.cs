using System.Collections.Generic;

// ZAACRAFT - eşyalar, envanter ve üretim tarifleri (Unity'ye bağlı değil, saf mantık)
public enum ZcTool { None, Pickaxe, Axe, Sword }

public class ZcItem
{
	public int id;
	public string name;
	public bool block;
	public float hardness;      // blok kırma zorluğu
	public ZcTool bestTool;     // bloğu hızlı kıran alet
	public ZcTool tool;         // bu eşya bir aletse türü
	public float speed = 1f;    // alet hızı
	public int damage = 1;      // vuruş hasarı (yarım kalp)
	public int durability;      // 0 = kırılmaz
	public int food;            // açlık puanı
	public int armor;           // zırh puanı (0 = zırh değil)
	public int piece;           // 0 kask, 1 göğüslük, 2 pantolon, 3 bot
	public int maxStack = 64;
}

public struct ZcStack
{
	public int id, count, wear, ench;
	public bool Empty { get { return id == 0 || count <= 0; } }
	public ZcStack(int id, int count) { this.id = id; this.count = count; wear = 0; ench = 0; }
}

public class ZcRecipe
{
	public int result, count;
	public int station;         // 0 elde, 1 çalışma masası, 2 fırın (5 sn sürer)
	public int[] need;          // id, adet, id, adet...
	public ZcRecipe(int result, int count, int station, params int[] need)
	{
		this.result = result; this.count = count; this.station = station; this.need = need;
	}
}

public static class ZcItems
{
	// Bloklar (1-19)
	public const int Cobble = 1, Planks = 2, Log = 3, Table = 4, Tnt = 5, Chest = 6, IronBlock = 7, DiamondBlock = 8, Dirt = 9;
	public const int Furnace = 10, EnchantTable = 11, Lamp = 12, Wire = 13, Lever = 14, Stone = 15;
	// Malzemeler
	public const int Stick = 20, Iron = 21, Diamond = 22, Gunpowder = 23, Apple = 24, Bread = 25, Coal = 26, Meat = 27, CookedMeat = 28;
	public const int ArmorBase = 50, Bow = 60, Arrow = 61;
	static readonly string[] PieceNames = { "Kask", "Göğüslük", "Pantolon", "Bot" };
	static readonly int[] PieceCost = { 5, 8, 7, 4 };
	static readonly int[,] PiecePoints = { { 2, 6, 5, 2 }, { 3, 8, 6, 3 } };
	static readonly int[,] PieceUses = { { 165, 240, 225, 195 }, { 363, 528, 495, 429 } };
	// Aletler: 30 + kademe * 3 + (0 kazma, 1 balta, 2 kılıç)
	public const int ToolBase = 30;
	public static readonly string[] TierNames = { "Tahta", "Taş", "Demir", "Elmas" };
	static readonly int[] TierMaterial = { Planks, Cobble, Iron, Diamond };
	static readonly float[] TierSpeed = { 2f, 4f, 6f, 8f };
	static readonly int[] TierUses = { 59, 131, 250, 1561 };

	public static readonly Dictionary<int, ZcItem> All = new Dictionary<int, ZcItem>();
	public static readonly List<ZcRecipe> Recipes = new List<ZcRecipe>();

	static ZcItems()
	{
		Block(Cobble, "Kırıktaş", 1.2f, ZcTool.Pickaxe);
		Block(Planks, "Tahta", 1.2f, ZcTool.Axe);
		Block(Log, "Kütük", 1.2f, ZcTool.Axe);
		Block(Table, "Çalışma Masası", 1.2f, ZcTool.Axe);
		Block(Tnt, "TNT", 0.1f, ZcTool.None);
		Block(Chest, "Sandık", 1.2f, ZcTool.Axe);
		Block(IronBlock, "Demir Bloğu", 4f, ZcTool.Pickaxe);
		Block(DiamondBlock, "Elmas Bloğu", 5f, ZcTool.Pickaxe);
		Block(Dirt, "Toprak", 0.5f, ZcTool.None);
		Block(Furnace, "Fırın", 1.8f, ZcTool.Pickaxe);
		Block(EnchantTable, "Büyü Masası", 2.5f, ZcTool.Pickaxe);
		Block(Lamp, "Kızıltaş Lambası", 0.4f, ZcTool.None);
		Block(Wire, "Kızıltaş", 0.05f, ZcTool.None);
		Block(Lever, "Şalter", 0.3f, ZcTool.None);
		Block(Stone, "Taş", 1.2f, ZcTool.Pickaxe);
		Add(new ZcItem { id = Coal, name = "Kömür" });
		Add(new ZcItem { id = Meat, name = "Çiğ Et", food = 2 });
		Add(new ZcItem { id = CookedMeat, name = "Pişmiş Et", food = 8 });
		Add(new ZcItem { id = Bow, name = "Yay", durability = 384, maxStack = 1 });
		Add(new ZcItem { id = Arrow, name = "Ok" });
		for (int t = 0; t < 2; t++)
			for (int p = 0; p < 4; p++)
				Add(new ZcItem { id = Armor(t, p), name = TierNames[t + 2] + " " + PieceNames[p], armor = PiecePoints[t, p], piece = p, durability = PieceUses[t, p], maxStack = 1 });
		Add(new ZcItem { id = Stick, name = "Çubuk" });
		Add(new ZcItem { id = Iron, name = "Demir" });
		Add(new ZcItem { id = Diamond, name = "Elmas" });
		Add(new ZcItem { id = Gunpowder, name = "Barut" });
		Add(new ZcItem { id = Apple, name = "Elma", food = 4 });
		Add(new ZcItem { id = Bread, name = "Ekmek", food = 5 });
		for (int t = 0; t < 4; t++)
		{
			Add(new ZcItem { id = Pick(t), name = TierNames[t] + " Kazma", tool = ZcTool.Pickaxe, speed = TierSpeed[t], damage = 2 + t, durability = TierUses[t], maxStack = 1 });
			Add(new ZcItem { id = Axe(t), name = TierNames[t] + " Balta", tool = ZcTool.Axe, speed = TierSpeed[t], damage = 3 + t, durability = TierUses[t], maxStack = 1 });
			Add(new ZcItem { id = Sword(t), name = TierNames[t] + " Kılıç", tool = ZcTool.Sword, damage = 4 + t, durability = TierUses[t], maxStack = 1 });
		}

		Recipes.Add(new ZcRecipe(Planks, 4, 0, Log, 1));
		Recipes.Add(new ZcRecipe(Stick, 4, 0, Planks, 2));
		Recipes.Add(new ZcRecipe(Table, 1, 0, Planks, 4));
		for (int t = 0; t < 4; t++)
		{
			Recipes.Add(new ZcRecipe(Pick(t), 1, 1, TierMaterial[t], 3, Stick, 2));
			Recipes.Add(new ZcRecipe(Axe(t), 1, 1, TierMaterial[t], 3, Stick, 2));
			Recipes.Add(new ZcRecipe(Sword(t), 1, 1, TierMaterial[t], 2, Stick, 1));
		}
		for (int t = 0; t < 2; t++)
			for (int p = 0; p < 4; p++) Recipes.Add(new ZcRecipe(Armor(t, p), 1, 1, TierMaterial[t + 2], PieceCost[p]));
		Recipes.Add(new ZcRecipe(Furnace, 1, 1, Cobble, 8));
		Recipes.Add(new ZcRecipe(EnchantTable, 1, 1, Diamond, 2, Stone, 4));
		Recipes.Add(new ZcRecipe(Bow, 1, 1, Stick, 5));
		Recipes.Add(new ZcRecipe(Arrow, 4, 1, Stick, 1, Cobble, 1));
		Recipes.Add(new ZcRecipe(Lever, 1, 0, Stick, 1, Cobble, 1));
		Recipes.Add(new ZcRecipe(Lamp, 1, 1, Wire, 2, Iron, 1));
		Recipes.Add(new ZcRecipe(Coal, 2, 2, Log, 1, Planks, 1));
		Recipes.Add(new ZcRecipe(Stone, 4, 2, Cobble, 4, Coal, 1));
		Recipes.Add(new ZcRecipe(CookedMeat, 2, 2, Meat, 2, Coal, 1));
		Recipes.Add(new ZcRecipe(Tnt, 1, 1, Gunpowder, 3, Cobble, 2));
		Recipes.Add(new ZcRecipe(IronBlock, 1, 1, Iron, 9));
		Recipes.Add(new ZcRecipe(Iron, 9, 0, IronBlock, 1));
		Recipes.Add(new ZcRecipe(DiamondBlock, 1, 1, Diamond, 9));
		Recipes.Add(new ZcRecipe(Diamond, 9, 0, DiamondBlock, 1));
	}

	public static int Armor(int tier, int piece) { return ArmorBase + tier * 4 + piece; }
	public static int Pick(int tier) { return ToolBase + tier * 3; }
	public static int Axe(int tier) { return ToolBase + tier * 3 + 1; }
	public static int Sword(int tier) { return ToolBase + tier * 3 + 2; }

	public static ZcItem Get(int id)
	{
		ZcItem i;
		return All.TryGetValue(id, out i) ? i : null;
	}

	// Kırma süresi (saniye). Doğru alet: zorluk*1.5/hız, elle: zorluk*3
	public static float BreakTime(float hardness, ZcTool best, ZcItem held, int ench = 0)
	{
		if (best != ZcTool.None && held != null && held.tool == best) return hardness * 1.5f / (held.speed * (1f + 0.3f * ench));
		return hardness * 3f;
	}

	static void Add(ZcItem i) { All[i.id] = i; }
	static void Block(int id, string name, float hard, ZcTool best)
	{
		Add(new ZcItem { id = id, name = name, block = true, hardness = hard, bestTool = best });
	}
}

public class ZcInventory
{
	public const int HotbarSize = 9;
	public const int Size = 36;
	public readonly ZcStack[] slots = new ZcStack[Size];
	public readonly ZcStack[] armor = new ZcStack[4];
	public int selected;
	public bool dirty = true;

	public ZcStack Held { get { return slots[selected]; } }
	public ZcItem HeldItem { get { return Held.Empty ? null : ZcItems.Get(Held.id); } }

	public int Count(int id)
	{
		int n = 0;
		for (int i = 0; i < Size; i++) if (slots[i].id == id) n += slots[i].count;
		return n;
	}

	// Sığmayan adedi döndürür
	public int Add(int id, int count)
	{
		ZcItem def = ZcItems.Get(id);
		if (def == null || count <= 0) return 0;
		dirty = true;
		for (int i = 0; i < Size && count > 0; i++)
		{
			if (slots[i].Empty || slots[i].id != id || slots[i].count >= def.maxStack) continue;
			int n = System.Math.Min(count, def.maxStack - slots[i].count);
			slots[i].count += n; count -= n;
		}
		for (int i = 0; i < Size && count > 0; i++)
		{
			if (!slots[i].Empty) continue;
			int n = System.Math.Min(count, def.maxStack);
			slots[i] = new ZcStack(id, n); count -= n;
		}
		return count;
	}

	public bool Remove(int id, int count)
	{
		if (Count(id) < count) return false;
		dirty = true;
		for (int i = Size - 1; i >= 0 && count > 0; i--)
		{
			if (slots[i].Empty || slots[i].id != id) continue;
			int n = System.Math.Min(count, slots[i].count);
			slots[i].count -= n; count -= n;
			if (slots[i].count <= 0) slots[i] = default(ZcStack);
		}
		return true;
	}

	public void UseHeld()
	{
		dirty = true;
		slots[selected].count--;
		if (slots[selected].count <= 0) slots[selected] = default(ZcStack);
	}

	public int ArmorPoints
	{
		get { int n = 0; foreach (ZcStack a in armor) if (!a.Empty) n += ZcItems.Get(a.id).armor; return n; }
	}

	// Zırhtan sonra kalan hasar: her puan %4, her büyü seviyesi %3 azaltır
	public float Protect(float dmg)
	{
		int ench = 0;
		foreach (ZcStack a in armor) if (!a.Empty) ench += a.ench;
		return dmg * System.Math.Max(0.1f, 1f - ArmorPoints * 0.04f - ench * 0.03f);
	}

	// Kırılan parça olursa adını döndürür
	public string WearArmor()
	{
		string broke = null;
		for (int i = 0; i < 4; i++)
		{
			if (armor[i].Empty) continue;
			dirty = true;
			armor[i].wear++;
			ZcItem d = ZcItems.Get(armor[i].id);
			if (armor[i].wear >= d.durability) { broke = d.name; armor[i] = default(ZcStack); }
		}
		return broke;
	}

	// Eldeki zırhı giy; üstünde varsa eskisi ele gelir
	public void EquipHeld()
	{
		ZcItem d = HeldItem;
		if (d == null || d.armor <= 0) return;
		ZcStack old = armor[d.piece];
		armor[d.piece] = slots[selected];
		slots[selected] = old;
		dirty = true;
	}

	public bool TakeOff(int piece)
	{
		if (armor[piece].Empty) return false;
		for (int i = 0; i < Size; i++)
			if (slots[i].Empty) { slots[i] = armor[piece]; armor[piece] = default(ZcStack); dirty = true; return true; }
		return false;
	}

	public bool EnchantHeld()
	{
		ZcItem d = HeldItem;
		if (d == null || d.durability <= 0 || slots[selected].ench >= 3) return false;
		slots[selected].ench++; dirty = true;
		return true;
	}

	// Alet kırıldıysa true
	public bool WearHeld(int amount)
	{
		ZcItem def = HeldItem;
		if (def == null || def.durability <= 0) return false;
		dirty = true;
		slots[selected].wear += amount;
		if (slots[selected].wear < def.durability) return false;
		slots[selected] = default(ZcStack);
		return true;
	}

	// Dokunarak taşıma: aynı eşyaysa birleştir, değilse yer değiştir
	public void Move(int from, int to)
	{
		if (from == to) return;
		dirty = true;
		ZcStack a = slots[from], b = slots[to];
		ZcItem def = ZcItems.Get(a.id);
		if (!a.Empty && !b.Empty && a.id == b.id && def != null && def.maxStack > 1)
		{
			int n = System.Math.Min(a.count, def.maxStack - b.count);
			b.count += n; a.count -= n;
			slots[to] = b;
			slots[from] = a.count > 0 ? a : default(ZcStack);
			return;
		}
		slots[from] = b; slots[to] = a;
	}

	static bool StationOk(ZcRecipe r, bool table, bool furnace) { return r.station == 0 || (r.station == 1 ? table : furnace); }

	public bool CanCraft(ZcRecipe r, bool table, bool furnace)
	{
		if (!StationOk(r, table, furnace)) return false;
		for (int i = 0; i < r.need.Length; i += 2)
			if (Count(r.need[i]) < r.need[i + 1]) return false;
		return true;
	}

	// Fırın tariflerinde (station 2) malzemeyi alır, sonucu çağıran taraf süre dolunca verir
	public bool Craft(ZcRecipe r, bool table, bool furnace)
	{
		if (!CanCraft(r, table, furnace)) return false;
		ZcStack[] backup = (ZcStack[])slots.Clone();
		for (int i = 0; i < r.need.Length; i += 2) Remove(r.need[i], r.need[i + 1]);
		if (r.station == 2 || Add(r.result, r.count) == 0) return true;
		System.Array.Copy(backup, slots, Size); // yer yok: malzemeyi geri ver
		return false;
	}
}
