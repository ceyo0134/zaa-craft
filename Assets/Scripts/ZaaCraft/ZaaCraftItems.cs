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
	public int maxStack = 64;
}

public struct ZcStack
{
	public int id, count, wear;
	public bool Empty { get { return id == 0 || count <= 0; } }
	public ZcStack(int id, int count) { this.id = id; this.count = count; wear = 0; }
}

public class ZcRecipe
{
	public int result, count;
	public bool table;          // çalışma masası ister mi
	public int[] need;          // id, adet, id, adet...
	public ZcRecipe(int result, int count, bool table, params int[] need)
	{
		this.result = result; this.count = count; this.table = table; this.need = need;
	}
}

public static class ZcItems
{
	// Bloklar (1-19)
	public const int Cobble = 1, Planks = 2, Log = 3, Table = 4, Tnt = 5, Chest = 6, IronBlock = 7, DiamondBlock = 8, Dirt = 9;
	// Malzemeler
	public const int Stick = 20, Iron = 21, Diamond = 22, Gunpowder = 23, Apple = 24, Bread = 25;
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

		Recipes.Add(new ZcRecipe(Planks, 4, false, Log, 1));
		Recipes.Add(new ZcRecipe(Stick, 4, false, Planks, 2));
		Recipes.Add(new ZcRecipe(Table, 1, false, Planks, 4));
		for (int t = 0; t < 4; t++)
		{
			Recipes.Add(new ZcRecipe(Pick(t), 1, true, TierMaterial[t], 3, Stick, 2));
			Recipes.Add(new ZcRecipe(Axe(t), 1, true, TierMaterial[t], 3, Stick, 2));
			Recipes.Add(new ZcRecipe(Sword(t), 1, true, TierMaterial[t], 2, Stick, 1));
		}
		Recipes.Add(new ZcRecipe(Tnt, 1, true, Gunpowder, 3, Cobble, 2));
		Recipes.Add(new ZcRecipe(IronBlock, 1, true, Iron, 9));
		Recipes.Add(new ZcRecipe(Iron, 9, false, IronBlock, 1));
		Recipes.Add(new ZcRecipe(DiamondBlock, 1, true, Diamond, 9));
		Recipes.Add(new ZcRecipe(Diamond, 9, false, DiamondBlock, 1));
	}

	public static int Pick(int tier) { return ToolBase + tier * 3; }
	public static int Axe(int tier) { return ToolBase + tier * 3 + 1; }
	public static int Sword(int tier) { return ToolBase + tier * 3 + 2; }

	public static ZcItem Get(int id)
	{
		ZcItem i;
		return All.TryGetValue(id, out i) ? i : null;
	}

	// Kırma süresi (saniye). Doğru alet: zorluk*1.5/hız, elle: zorluk*3
	public static float BreakTime(float hardness, ZcTool best, ZcItem held)
	{
		if (best != ZcTool.None && held != null && held.tool == best) return hardness * 1.5f / held.speed;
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

	public bool CanCraft(ZcRecipe r, bool nearTable)
	{
		if (r.table && !nearTable) return false;
		for (int i = 0; i < r.need.Length; i += 2)
			if (Count(r.need[i]) < r.need[i + 1]) return false;
		return true;
	}

	public bool Craft(ZcRecipe r, bool nearTable)
	{
		if (!CanCraft(r, nearTable)) return false;
		ZcStack[] backup = (ZcStack[])slots.Clone();
		for (int i = 0; i < r.need.Length; i += 2) Remove(r.need[i], r.need[i + 1]);
		if (Add(r.result, r.count) == 0) return true;
		System.Array.Copy(backup, slots, Size); // yer yok: malzemeyi geri ver
		return false;
	}
}
