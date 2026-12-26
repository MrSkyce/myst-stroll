"""Read-only: state of colliders left out of the export, and what makes up the tower."""
import sys, os, collections, re, numpy as np
src = open("tools/export_gltf.py").read(); sys.argv = ["x", sys.argv[1], "/tmp/claude-1000/s/142027477906/scratchpad/p2"]
exec(src[:src.index("class Gltf:")])
name = lambda t: go[pid(tr[t]["m_GameObject"])]["m_Name"]
def path(t):
    c = []
    while t: c.append(name(t)); t = pid(tr[t]["m_Father"])
    return "/".join(reversed(c))
def bounds(o, M):
    v = mesh(o)["v"] @ M[:3, :3].T + M[:3, 3]; return v.min(0).round(1).tolist(), v.max(0).round(1).tolist()
st = collections.Counter(); near = []; dis = collections.Counter()
for _, c in by["MeshCollider"]:
    t = g2t[pid(c["m_GameObject"])]; o = res(lv, c["m_Mesh"]); k = ("trigger" if c["m_IsTrigger"] else "solid", "enabled" if c["m_Enabled"] else "disabled", "active" if ACT[t] else "inactive"); st[k] += 1
    if k == ("solid", "enabled", "active") or o is None or mesh(o)["v"] is None: continue
    if k[0] == "solid": dis[ROOT[t]] += 1
    lo, hi = bounds(o, WM[t])
    if k[0] == "solid" and lo[0] < 14 and hi[0] > -14 and lo[2] < 17 and hi[2] > 0 and hi[1] > -7 and lo[1] < 3 and min(hi[0]-lo[0], hi[2]-lo[2]) > .8: near.append((k[1:], path(t)[-70:], lo, hi))
print("MESH COLLIDERS", st); print("left out by root", dis.most_common(20)); print("LEFT OUT NEAR DOCK STAIRS", len(near)); [print(" ", x) for x in near[:45]]
bx = collections.Counter(); bl = []
for o in lv.objects.values():
    if o.type.name != "BoxCollider": continue
    d = o.read_typetree(); t = g2t[pid(d["m_GameObject"])]; bx[(d["m_IsTrigger"], d["m_Enabled"], ACT[t])] += 1
    if not d["m_IsTrigger"]: bl.append((d["m_Enabled"], ACT[t], path(t)[-60:], WM[t][:3, 3].round(1).tolist(), [round(x, 1) for x in d["m_Size"].values()]))
print("BOX (trigger, enabled, active)", bx); [print(" ", x) for x in bl[:40]]
tw = collections.defaultdict(list)
for _, r in by["MeshRenderer"]:
    g = pid(r["m_GameObject"]); t = g2t[g]; o = res(lv, g2f[g]) if g in g2f else None
    if not (ACT[t] and r["m_Enabled"]) or o is None or mesh(o)["v"] is None: continue
    m = mesh(o); sub = r["m_SubsetIndices"]
    tri = [m["t"][i] for i in (sub or range(len(m["t"]))) if i < len(m["t"])]
    if not tri or not sum(map(len, tri)): continue
    v = m["v"][np.unique(np.concatenate(tri))]; v = v if sub else v @ WM[t][:3, :3].T + WM[t][:3, 3]
    lo, hi = v.min(0), v.max(0)
    if hi[1] > 16 and (hi - lo).max() < 300: tw["/".join(path(t).split("/")[:3])].append((lo.round(1).tolist(), hi.round(1).tolist()))
print("TALL OBJECTS (y > 16)")
for k, v in sorted(tw.items(), key=lambda x: -max(b[1][1] for b in x[1]))[:45]: print(" ", len(v), k, np.min([b[0] for b in v], 0).tolist(), np.max([b[1] for b in v], 0).tolist())
