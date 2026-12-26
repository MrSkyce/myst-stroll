"""Read-only: doors and secret passages: pivots, bounds, colliders, animation clips; and the generator hut hole."""
import sys, re, collections, numpy as np
src = open("tools/export_gltf.py").read(); sys.argv = ["x", sys.argv[1], "/tmp/claude-1000/s/142027477906/scratchpad/p2"]
exec(src[:src.index("class Gltf:")])
name = lambda t: go[pid(tr[t]["m_GameObject"])]["m_Name"]
def path(t):
    c = []
    while t: c.append(name(t)); t = pid(tr[t]["m_Father"])
    return "/".join(reversed(c))
RD = {pid(r["m_GameObject"]): r for _, r in by["MeshRenderer"]}; col = collections.defaultdict(list)
for k in ("MeshCollider", "BoxCollider"):
    for _, c in by[k]: col[pid(c["m_GameObject"])].append(k[:4] + ("T" if c["m_IsTrigger"] else "") + ("" if c["m_Enabled"] else "-off"))
def bb(g):
    t = g2t[g]; o = res(lv, g2f[g]) if g in g2f else None
    if o is None or mesh(o)["v"] is None: return None
    m = mesh(o); sub = RD.get(g, {}).get("m_SubsetIndices"); tri = [m["t"][i] for i in (sub or range(len(m["t"]))) if i < len(m["t"]) and len(m["t"][i])]
    if not tri: return None
    v = m["v"][np.unique(np.concatenate(tri))]; v = v if sub else v @ WM[t][:3, :3].T + WM[t][:3, 3]; return v.min(0).round(2).tolist(), v.max(0).round(2).tolist(), "batched" if sub else "free"
pat = re.compile(r"door|gate|bcase|bookcase|bookshelf|tana|fp_|danro|elevator|elev|hatch|tobira|kabe|secret|passage_|cavearch|lid", re.I)
print("CANDIDATES")
for t in tr:
    g = pid(tr[t]["m_GameObject"]); n = go[g]["m_Name"]
    if not pat.search(n) or not ACT[t] or ROOT[t] in ("Reflection",): continue
    b = bb(g)
    if b is None and not col[g]: continue
    if re.search(r"geargate|light|flare|rail|nob|knob|decal", n, re.I): continue
    print("  ", path(t)[-62:], "piv", WM[t][:3, 3].round(2).tolist(), b, col[g], "R" if g in RD and RD[g]["m_Enabled"] else "noR", "kids", len(tr[t]["m_Children"]))
clips = {}
an = collections.defaultdict(list)
for o in lv.objects.values():
    if o.type.name != "Animation": continue
    d = o.read_typetree(); g = pid(d["m_GameObject"]); t = g2t[g]
    if not ACT[t]: continue
    for c in d["m_Animations"]:
        q = res(lv, c)
        if q: an[path(t)[-55:]].append(q)
print("ANIMATIONS on doors/passages"); shown = 0
for k, qs in an.items():
    if not re.search(r"door|bcase|book|fire|fp_|danro|passage|elev|gate|wall|tana", k, re.I): continue
    for q in {x.path_id: x for x in qs}.values():
        c = q.read_typetree()
        if not re.search(r"open|close|door|book|fire|elev|up|down|passage|rot|wall", c["m_Name"], re.I): continue
        s = []
        for cv in c.get("m_RotationCurves", [])[:3]: K = cv["curve"]["m_Curve"]; s.append(("rot", cv["path"][-30:], len(K), [round(K[i]["value"][a], 3) for i in (0, -1) for a in "xyzw"], round(K[-1]["time"], 2)))
        for cv in c.get("m_PositionCurves", [])[:3]: K = cv["curve"]["m_Curve"]; s.append(("pos", cv["path"][-30:], len(K), [round(K[i]["value"][a], 2) for i in (0, -1) for a in "xyz"], round(K[-1]["time"], 2)))
        shown += 1
        if shown < 70: print("  ", k, "|", c["m_Name"], s, "compressed" if c.get("m_CompressedRotationCurves") else "")
print("HUT VISUALS")
for g, r in RD.items():
    t = g2t[g]
    if not (ACT[t] and r["m_Enabled"]): continue
    b = bb(g)
    if b and b[0][0] < 21 and b[1][0] > 19 and b[0][2] < -8.5 and b[1][2] > -11 and b[1][1] > -6 and b[0][1] < -2 and b[1][0] - b[0][0] < 40 and ROOT[t] not in ("GrassGrid", "PaintedObjectContainer"): print("  ", path(t)[-55:], b, col[g])
