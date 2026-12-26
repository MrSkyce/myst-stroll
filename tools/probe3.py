"""Read-only: visible objects around the big tower, and how the terrain shader blends its textures."""
import sys, re, collections, numpy as np
src = open("tools/export_gltf.py").read(); sys.argv = ["x", sys.argv[1], "/tmp/claude-1000/s/142027477906/scratchpad/p2"]
exec(src[:src.index("class Gltf:")])
name = lambda t: go[pid(tr[t]["m_GameObject"])]["m_Name"]
def path(t):
    c = []
    while t: c.append(name(t)); t = pid(tr[t]["m_Father"])
    return "/".join(reversed(c))
G = collections.defaultdict(list); terr = {}
for _, r in by["MeshRenderer"]:
    g = pid(r["m_GameObject"]); t = g2t[g]; o = res(lv, g2f[g]) if g in g2f else None
    if not (ACT[t] and r["m_Enabled"]) or o is None or mesh(o)["v"] is None: continue
    m = mesh(o); sub = r["m_SubsetIndices"]; tri = [m["t"][i] for i in (sub or range(len(m["t"]))) if i < len(m["t"]) and len(m["t"][i])]
    if not tri: continue
    ix = np.unique(np.concatenate(tri)); v = m["v"][ix]; v = v if sub else v @ WM[t][:3, :3].T + WM[t][:3, 3]; lo, hi = v.min(0), v.max(0)
    if hi[0] < -20 and lo[0] > -65 and hi[1] > -8 and lo[2] > -30 and hi[2] < 30: G["/".join(path(t).split("/")[:2])].append((lo, hi))
    for p in r["m_Materials"]:
        q = res(lv, p)
        if q is None: continue
        d = q.read_typetree(); s = res(q.assets_file, d["m_Shader"])
        if s is None: continue
        sc = s.read_typetree().get("m_Script", "")
        if "Vertex Blend" in sc[:200]: terr.setdefault((q.path_id, d["m_Name"]), [d, q, sc, []])[3].append((path(t), m["c"][ix].astype(float) if m["c"] is not None else None))
print("WEST SIDE OBJECTS"); 
for k, v in sorted(G.items(), key=lambda x: -max(b[1][1] - b[0][1] for b in x[1]))[:40]: print(" ", len(v), k, np.min([b[0] for b in v], 0).round(1).tolist(), np.max([b[1] for b in v], 0).round(1).tolist())
for (i, n), (d, q, sc, us) in terr.items():
    print("TERRAIN", n, [u[0] for u in us][:8]); sp = d["m_SavedProperties"]
    for a, b in sp["m_TexEnvs"]:
        x = res(q.assets_file, b["m_Texture"]); print("   ", a["name"], x.read().m_Name if x else None, b["m_Scale"], b["m_Offset"])
    print("   ", [(a["name"], round(b, 3)) for a, b in sp["m_Floats"]], [(a["name"], b) for a, b in sp["m_Colors"]])
    for u, c in us[:6]:
        if c is not None: print("    vcol", u[-40:], "mean", c.mean(0).round(2).tolist(), "max", c.max(0).round(2).tolist())
sc = next(iter(terr.values()))[2]; i = sc.find("Properties"); print("SHADER", len(sc)); print(sc[i:i + 1500]); j = sc.find("_Splat1", i + 1500)
fp = [x.start() for x in re.finditer(r"!!ARBfp|ps_3_0|ps_2_0|ps_4_0|#ifdef FRAGMENT", sc)]; print("programs", len(fp)); print(sc[fp[0]:fp[0] + 3200] if fp else sc[j:j + 1500])
