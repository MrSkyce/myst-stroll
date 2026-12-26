"""Read-only: secret fireplace location, tree colliders, stairs, passage lights."""
import sys, re, collections, numpy as np
src = open("tools/export_gltf.py").read(); sys.argv = ["x", sys.argv[1], "/tmp/claude-1000/s/142027477906/scratchpad/p2"]
exec(src[:src.index("class Gltf:")])
name = lambda t: go[pid(tr[t]["m_GameObject"])]["m_Name"]
def path(t):
    c = []
    while t: c.append(name(t)); t = pid(tr[t]["m_Father"])
    return "/".join(reversed(c))
R = collections.defaultdict(list); fp = []; st = []; trees = collections.Counter(); tp = []
for _, r in by["MeshRenderer"]:
    g = pid(r["m_GameObject"]); t = g2t[g]; o = res(lv, g2f[g]) if g in g2f else None
    if not (ACT[t] and r["m_Enabled"]) or o is None or mesh(o)["v"] is None: continue
    m = mesh(o); sub = r["m_SubsetIndices"]; tri = [m["t"][i] for i in (sub or range(len(m["t"]))) if i < len(m["t"]) and len(m["t"][i])]
    if not tri: continue
    v = m["v"][np.unique(np.concatenate(tri))]; v = v if sub else v @ WM[t][:3, :3].T + WM[t][:3, 3]; lo, hi = v.min(0).round(1).tolist(), v.max(0).round(1).tolist()
    R[ROOT[t]].append((lo, hi)); n = go[g]["m_Name"]
    if ROOT[t] == "MystFireplace": fp.append((path(t), lo, hi))
    if re.search(r"stair|step", n, re.I): st.append((ROOT[t], n, lo, hi))
    if re.search(r"tree|redwood|trunk|pine", path(t), re.I) and hi[1] - lo[1] > 3: trees[(ROOT[t], re.sub(r"\d+$", "", n))] += 1; tp.append((path(t)[-60:], WM[t][:3, 3].round(1).tolist(), lo, hi, bool(sub)))
print("INTERIOR GROUPS"); [print("  ", k, len(b), np.min([x[0] for x in b], 0).tolist(), np.max([x[1] for x in b], 0).tolist()) for k, b in sorted(R.items()) if k.startswith("Myst")]
print("FIREPLACE", len(fp)); [print("  ", *x) for x in fp[:45]]
print("STAIRS", len(st)); [print("  ", *x) for x in st[:60]]
print("TREES", trees.most_common(20)); [print("  ", *x) for x in tp[:26]]
cc = collections.Counter(); ex = []
for o in lv.objects.values():
    if o.type.name == "CapsuleCollider":
        d = o.read_typetree(); t = g2t[pid(d["m_GameObject"])]; cc[(ROOT[t], d["m_IsTrigger"], d["m_Enabled"], ACT[t])] += 1
        if len(ex) < 12: ex.append((path(t)[-60:], WM[t][:3, 3].round(1).tolist(), round(d["m_Radius"], 2), round(d["m_Height"], 2), d["m_Direction"], d["m_Center"]))
print("CAPSULES", cc.most_common(12)); [print("  ", *x) for x in ex]
import json
L = json.load(open("MystExplorer/Assets/Island/lights.json"))["lights"]
P = [l for l in L if -30 < l["position"][0] < -14 and -10 < l["position"][2] < 2]; print("LIGHTS near library back", len(P)); [print("  ", l["name"], l["type"], np.round(l["position"], 1).tolist(), "I", round(l["intensity"], 2), "R", round(l["range"], 1)) for l in P[:30]]
