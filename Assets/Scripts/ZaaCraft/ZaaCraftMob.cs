using UnityEngine;
using UnityEngine.AI;

// ZAACRAFT - küplerden yapılmış canavarlar: Zombi (yakından vurur), İskelet (ok atar), Patlak (yaklaşıp patlar)
public class ZaaCraftMob : MonoBehaviour
{
	public enum Kind { Zombi, Iskelet, Patlak }
	public enum Act { None, Hit, Shoot, Explode }

	public Kind kind;
	NavMeshAgent agent;
	MeshRenderer[] parts;
	Transform armL, armR, legL, legR;
	MaterialPropertyBlock block;
	float attackCd = 1f, repath, fuse = -1f, walk;

	public string Label { get { return kind == Kind.Zombi ? "Zombi" : kind == Kind.Iskelet ? "İskelet" : "Patlak"; } }
	public float MaxHp { get { return 20f; } }
	public int PieceId { get { return kind == Kind.Zombi ? ZcArt.ZSkin : kind == Kind.Iskelet ? ZcArt.Bone : ZcItems.Tnt; } }
	public Bounds Box { get { return new Bounds(transform.position + Vector3.up * 2.2f, new Vector3(2.4f, 4.6f, 2.4f)); } }

	public static ZaaCraftMob Create(Kind kind, Vector3 pos, Material mat, int agentType)
	{
		var go = new GameObject("ZcMob");
		go.transform.position = pos;
		var m = go.AddComponent<ZaaCraftMob>();
		m.kind = kind;
		m.block = new MaterialPropertyBlock();
		if (kind == Kind.Patlak)
		{
			m.Part(mat, ZcArt.PatlakBody, new Vector3(0f, 2.3f, 0f), new Vector3(2f, 2.4f, 2f), 0f);
			m.legL = m.Part(mat, ZcItems.Cobble, new Vector3(-0.5f, 1.1f, 0f), new Vector3(0.6f, 1.1f, 0.6f), 1f);
			m.legR = m.Part(mat, ZcItems.Cobble, new Vector3(0.5f, 1.1f, 0f), new Vector3(0.6f, 1.1f, 0.6f), 1f);
		}
		else
		{
			bool z = kind == Kind.Zombi;
			int skin = z ? ZcArt.ZSkin : ZcArt.Bone, body = z ? ZcArt.ZCloth : ZcArt.Bone;
			float w = z ? 0.6f : 0.35f;
			m.Part(mat, z ? ZcArt.ZHead : ZcArt.BoneHead, new Vector3(0f, 3.95f, 0f), Vector3.one * 1.15f, 0f);
			m.Part(mat, body, new Vector3(0f, 2.55f, 0f), new Vector3(1.2f, 1.7f, z ? 0.6f : 0.4f), 0f);
			m.armL = m.Part(mat, skin, new Vector3(-0.9f, 3.25f, 0f), new Vector3(w, 1.7f, w), 1f);
			m.armR = m.Part(mat, skin, new Vector3(0.9f, 3.25f, 0f), new Vector3(w, 1.7f, w), 1f);
			m.legL = m.Part(mat, body, new Vector3(-0.32f, 1.7f, 0f), new Vector3(w, 1.7f, w), 1f);
			m.legR = m.Part(mat, body, new Vector3(0.32f, 1.7f, 0f), new Vector3(w, 1.7f, w), 1f);
		}
		m.parts = go.GetComponentsInChildren<MeshRenderer>();
		m.agent = go.AddComponent<NavMeshAgent>();
		m.agent.agentTypeID = agentType;
		m.agent.radius = 0.8f; m.agent.height = 4f; m.agent.baseOffset = 0f;
		m.agent.acceleration = 60f; m.agent.angularSpeed = 500f;
		m.agent.Warp(pos);
		return m;
	}

	// hang = 1: parça üst ucundan sallanır (kol, bacak)
	Transform Part(Material mat, int mesh, Vector3 pos, Vector3 size, float hang)
	{
		var pivot = new GameObject("Part").transform;
		pivot.SetParent(transform, false);
		pivot.localPosition = pos;
		var g = new GameObject("Mesh");
		g.transform.SetParent(pivot, false);
		g.transform.localPosition = Vector3.down * size.y * 0.5f * hang;
		g.transform.localScale = size;
		g.AddComponent<MeshFilter>().sharedMesh = ZcArt.BlockMesh(mesh);
		var r = g.AddComponent<MeshRenderer>();
		r.sharedMaterial = mat;
		r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		return pivot;
	}

	public void Tint(Color c)
	{
		block.SetColor("_Color", c);
		foreach (MeshRenderer r in parts) if (r != null) r.SetPropertyBlock(block);
	}

	public Act Step(float dt, Vector3 player, float walkSpeed)
	{
		attackCd -= dt; repath -= dt;
		Vector3 eye = transform.position + Vector3.up * 3.4f;
		Vector3 d = player - transform.position;
		float above = d.y; d.y = 0f;
		float dist = d.magnitude;
		bool sees = dist < 45f && !Physics.Linecast(eye, player, 1, QueryTriggerInteraction.Ignore);
		bool stop = kind == Kind.Iskelet && sees && dist < 28f;

		if (agent.isOnNavMesh)
		{
			agent.speed = walkSpeed * (kind == Kind.Patlak ? 0.85f : 0.7f);
			agent.isStopped = stop || fuse >= 0f;
			if (repath <= 0f) { repath = 0.4f; if (dist < 90f) agent.SetDestination(player); }
		}
		if (stop && dist > 0.1f) transform.rotation = Quaternion.LookRotation(d);

		walk += agent.velocity.magnitude * dt * 0.9f;
		float swing = Mathf.Sin(walk) * 35f * Mathf.Clamp01(agent.velocity.magnitude / 3f);
		legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
		legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
		if (armL != null)
		{
			float raise = kind == Kind.Zombi || stop ? -85f : 0f;
			armL.localRotation = Quaternion.Euler(raise - swing * 0.4f, 0f, 0f);
			armR.localRotation = Quaternion.Euler(raise + swing * 0.4f, 0f, 0f);
		}

		switch (kind)
		{
			case Kind.Zombi:
				if (dist < 3.2f && above < 8f && sees && attackCd <= 0f) { attackCd = 1.3f; return Act.Hit; }
				break;
			case Kind.Iskelet:
				if (stop && attackCd <= 0f) { attackCd = 2.2f; return Act.Shoot; }
				break;
			default:
				if (fuse < 0f) { if (dist < 5f && sees) fuse = 1.5f; break; }
				if (dist > 10f) { fuse = -1f; transform.localScale = Vector3.one; Tint(Color.white); break; } // kaçarsan vazgeçer
				fuse -= dt;
				transform.localScale = Vector3.one * (1f + (1.5f - fuse) * 0.12f);
				Tint(Mathf.Repeat(fuse * 6f, 1f) > 0.5f ? new Color(1f, 0.9f, 0.4f) : Color.white);
				if (fuse <= 0f) return Act.Explode;
				break;
		}
		return Act.None;
	}
}
