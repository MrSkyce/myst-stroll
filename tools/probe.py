"""Read-only probe: activity, materials, shaders, procedural textures, mesh decoding."""
import sys, os, collections, UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler
data = sys.argv[1]
env = UnityPy.load(*[os.path.join(data, n) for n in ("level0", "sharedassets1.assets", "sharedassets0.assets")])
files = {os.path.basename(k).lower(): v for k, v in env.files.items() if hasattr(v, "objects")}
print(list(files))
lv = files["level0"]
def res(f, p):
    if not p["m_PathID"]: return None
    g = f if p["m_FileID"] == 0 else files.get(os.path.basename(f.externals[p["m_FileID"] - 1].path).lower())
    return g.objects.get(p["m_PathID"]) if g else None
go, tr = {}, {}
for i, o in lv.objects.items():
    if o.type.name == "GameObject": go[i] = o.read_typetree()
    elif o.type.name == "Transform": tr[i] = o.read_typetree()
g2t = {t["m_GameObject"]["m_PathID"]: i for i, t in tr.items()}
k = next(iter(go.values())); print("GO", str(k)[:400])
def active(t):
    while t:
        if not go[tr[t]["m_GameObject"]["m_PathID"]]["m_IsActive"]: return False
        t = tr[t]["m_Father"]["m_PathID"]
    return True
def root(t):
    while tr[t]["m_Father"]["m_PathID"]: t = tr[t]["m_Father"]["m_PathID"]
    return go[tr[t]["m_GameObject"]["m_PathID"]]["m_Name"]
st = collections.Counter(); off = collections.Counter(); mt = collections.Counter(); used = {}; shown = 0; broots = collections.Counter()
for o in lv.objects.values():
    if o.type.name != "MeshRenderer": continue
    r = o.read_typetree(); t = g2t[r["m_GameObject"]["m_PathID"]]
    a, e = active(t), bool(r["m_Enabled"]); st[(a, e)] += 1
    if not (a and e): off[root(t)] += 1
    if r.get("m_SubsetIndices"):
        broots[str(r["m_StaticBatchRoot"])] += 1
        if shown < 2: shown += 1; print("BATCHED", {x: r[x] for x in ("m_SubsetIndices", "m_StaticBatchRoot", "m_Materials")})
    for m in r["m_Materials"]:
        q = res(lv, m); mt[q.type.name if q else "missing:%s" % m["m_FileID"]] += 1
        if q: used[(id(q.assets_file), q.path_id)] = q
print("(active,enabled)", st); print("hidden by root", off.most_common(25)); print("batch roots", broots.most_common(5)); print("material refs", mt)
sh = collections.Counter(); tx = collections.Counter(); pm = 0
for q in used.values():
    m = q.read_typetree(); s = res(q.assets_file, m["m_Shader"])
    try: sn = s.read_typetree().get("m_Script", "") if s else "builtin"; sn = sn.split('"')[1] if '"' in sn else sn[:40]
    except Exception as e: sn = "ERR " + repr(e)[:50]
    sh[sn] += 1
    if pm < 2: pm += 1; print("MAT", str(m)[:900])
    for te in m["m_SavedProperties"]["m_TexEnvs"]:
        n, v = te if isinstance(te, (list, tuple)) else (te["first"], te["second"])
        n = n["name"] if isinstance(n, dict) else n
        x = res(q.assets_file, v["m_Texture"])
        if x: tx[(n, x.type.name)] += 1
print("shaders", sh.most_common(60)); print("tex slots", tx.most_common(30))
for f in files.values():
    n = 0
    for o in f.objects.values():
        if o.type.name == "ProceduralTexture" and n < 2:
            n += 1
            try: d = o.read_typetree(); print("PTEX", {a: (len(b) if isinstance(b, (bytes, list)) else b) for a, b in d.items()})
            except Exception as e: print("PTEX ERR", repr(e)[:200], o.byte_size)
ok = bad = 0
for f in (lv, files["sharedassets1.assets"]):
    n = 0
    for o in f.objects.values():
        if o.type.name != "Mesh": continue
        n += 1
        if n > 60: break
        try:
            m = o.read(); h = MeshHandler(m); h.process(); ok += 1
            if n < 4: print("MESH", m.m_Name, h.m_VertexCount, len(h.m_Vertices or []), "uv", len(h.m_UV0 or []), "nrm", len(h.m_Normals or []), "sub", len(m.m_SubMeshes), [len(x) for x in h.get_triangles()][:4])
        except Exception as e: bad += 1; print("MESH ERR", repr(e)[:200])
print("mesh ok", ok, "bad", bad)
