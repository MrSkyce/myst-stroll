"""Read-only: topmost inactive branches, built-in refs, collider flags."""
import sys, os, collections, inspect, UnityPy
from UnityPy.export import Texture2DConverter as T
print("SIG", inspect.signature(T.parse_image_data))
env = UnityPy.load(os.path.join(sys.argv[1], "level0"))
lv = next(f for f in env.files.values() if hasattr(f, "objects"))
go, tr, by = {}, {}, collections.defaultdict(list)
for i, o in lv.objects.items():
    n = o.type.name
    if n in ("GameObject", "Transform", "MeshRenderer", "MeshFilter", "MeshCollider"): by[n].append((i, o.read_typetree()))
go = dict(by["GameObject"]); tr = dict(by["Transform"]); g2t = {t["m_GameObject"]["m_PathID"]: i for i, t in tr.items()}
name = lambda t: go[tr[t]["m_GameObject"]["m_PathID"]]["m_Name"]
def chain(t):
    c = []
    while t: c.append(t); t = tr[t]["m_Father"]["m_PathID"]
    return c
top = collections.Counter(); dis = collections.Counter()
for _, r in by["MeshRenderer"]:
    c = chain(g2t[r["m_GameObject"]["m_PathID"]])
    inact = [t for t in c if not go[tr[t]["m_GameObject"]["m_PathID"]]["m_IsActive"]]
    if inact:
        i = c.index(inact[-1]); top["/".join(name(t) for t in reversed(c[i:]))[-90:]] += 1
    elif not r["m_Enabled"]: dis["/".join(name(t) for t in reversed(c))[-90:]] += 1
print("INACTIVE BRANCHES"); [print(n, p) for p, n in top.most_common(60)]
print("DISABLED"); [print(n, p) for p, n in dis.most_common(25)]
fid = collections.Counter((m["m_Mesh"]["m_FileID"], m["m_Mesh"]["m_PathID"] if m["m_Mesh"]["m_FileID"] in (1, 3) else "") for _, m in by["MeshFilter"])
print("externals", [e.path for e in lv.externals], "mesh file ids", fid.most_common(12))
print("COLLIDER", by["MeshCollider"][0][1]); print("collider state", collections.Counter((c["m_Enabled"], c["m_IsTrigger"]) for _, c in by["MeshCollider"]))
