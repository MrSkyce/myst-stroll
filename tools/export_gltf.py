"""Convert a scene of the locally installed game to glTF (visuals + colliders). Never writes to the game folder.
usage: export_gltf.py <realMyst_Data> <outdir>"""
import sys, os, json, re, collections, time
from concurrent.futures import ThreadPoolExecutor
import numpy as np, UnityPy
from PIL import Image
from UnityPy.helpers.MeshHelper import MeshHandler
from UnityPy.export import Texture2DConverter as TC

DATA, OUT = sys.argv[1], sys.argv[2]
os.makedirs(os.path.join(OUT, "textures"), exist_ok=True)
T0 = time.time(); log = lambda *a: print("[%5.1fs]" % (time.time() - T0), *a, flush=True)
env = UnityPy.load(*[os.path.join(DATA, n) for n in ("level0", "sharedassets1.assets", "sharedassets0.assets")])
files = {os.path.basename(k).lower(): v for k, v in env.files.items() if hasattr(v, "objects")}
lv = files["level0"]; warn = collections.Counter()
pid = lambda p: p["m_PathID"]
def res(f, p):
    if not p["m_PathID"]: return None
    g = f if p["m_FileID"] == 0 else files.get(os.path.basename(f.externals[p["m_FileID"] - 1].path).lower())
    return g.objects.get(p["m_PathID"]) if g else None
key = lambda o: (id(o.assets_file), o.path_id)

by = collections.defaultdict(list)
for i, o in lv.objects.items():
    if o.type.name in ("GameObject", "Transform", "MeshRenderer", "MeshFilter", "MeshCollider", "BoxCollider", "CapsuleCollider"): by[o.type.name].append((i, o.read_typetree()))
go, tr = dict(by["GameObject"]), dict(by["Transform"])
g2t = {pid(t["m_GameObject"]): i for i, t in tr.items()}
g2f = {pid(m["m_GameObject"]): m["m_Mesh"] for _, m in by["MeshFilter"]}
log("scene read", len(go))

WM, ACT, ROOT = {}, {}, {}
def world(t):
    if t in WM: return WM[t]
    d = tr[t]; q, p, s = d["m_LocalRotation"], d["m_LocalPosition"], d["m_LocalScale"]
    x, y, z, w = q["x"], q["y"], q["z"], q["w"]
    M = np.eye(4)
    M[:3, :3] = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]]) * [s["x"], s["y"], s["z"]]
    M[:3, 3] = p["x"], p["y"], p["z"]
    g = go[pid(d["m_GameObject"])]; f = pid(d["m_Father"])
    if f: W = world(f); M = W @ M; ACT[t] = ACT[f] and bool(g["m_IsActive"]); ROOT[t] = ROOT[f]
    else: ACT[t] = bool(g["m_IsActive"]); ROOT[t] = g["m_Name"]
    WM[t] = M; return M
sys.setrecursionlimit(5000)
for t in tr: world(t)

# ---- doors: start and end pose from the game's own opening clips
DOORS = {"planetdoor": "planetarium", "maindoor": "library", "sdoor": "library-secret", "bcase01": "library-secret", "bcase02": "library-secret", "bcase03": "library-secret", "door01": "generator",
         "spacedoor": "rocket", "ship_door": "ship", "clockdoor": "clocktower", "wooddoor": "cabin", "imagerindoor": "dock-room", "safedoor": "safe",
         # Not doors, but moved the same way: the tower's elevator and its door, the sunken ship and its model in the pool, the gears that make a bridge to the clock tower.
         "my_tower_elevator": "elevator", "ship_sentai": "ship-lift", "poolshipsentai": "ship-lift", **{"my_tower_elevdoor0%d" % i: "elevator-door" for i in range(1, 9)}, **{"clockgearstep0%d" % i: "clock-bridge" for i in range(1, 8)}}
SLOW = {"elevator", "ship-lift", "clock-bridge"}  # keep the game's own pace
GEARS = {}  # the bridge's gears: how far their parents rise, which is in one clip for all
DOOR, door_list = {}, []
def rotq(q): x, y, z, w = np.array([q[k] for k in "xyzw"]) / max(1e-9, np.linalg.norm([q[k] for k in "xyzw"])); return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
def quat(R):
    K = np.array([[R[0,0]-R[1,1]-R[2,2],0,0,0],[R[0,1]+R[1,0],R[1,1]-R[0,0]-R[2,2],0,0],[R[0,2]+R[2,0],R[1,2]+R[2,1],R[2,2]-R[0,0]-R[1,1],0],[R[2,1]-R[1,2],R[0,2]-R[2,0],R[1,0]-R[0,1],R[0,0]+R[1,1]+R[2,2]]]); return np.linalg.eigh(K)[1][:, -1]
for o in lv.objects.values():
    if o.type.name != "Animation" or go[pid((d := o.read_typetree())["m_GameObject"])]["m_Name"] != "clockgearanimparent": continue
    for v in res(lv, d["m_Animations"][0]).read_typetree()["m_PositionCurves"]:
        k = v["curve"]["m_Curve"]
        if k: GEARS[v["path"].split("/")[-1][-1]] = max(x["value"]["y"] for x in k) - k[0]["value"]["y"]
for o in lv.objects.values():
    if o.type.name != "Animation": continue
    d = o.read_typetree(); t = g2t[pid(d["m_GameObject"])]; n = go[pid(d["m_GameObject"])]["m_Name"]
    if n not in DOORS or not ACT[t] or not ROOT[t].startswith("Myst"): continue
    best = None; L0 = tr[t]; par = WM[pid(L0["m_Father"])] if pid(L0["m_Father"]) else np.eye(4)
    for c in d["m_Animations"]:
        q = res(lv, c)
        if q is None: continue
        c = q.read_typetree(); key_ = lambda kind: next((v["curve"]["m_Curve"] for v in c[kind] if v["path"] == "" and v["curve"]["m_Curve"]), None)
        rc, pc = key_("m_RotationCurves"), key_("m_PositionCurves")
        rest = (rotq(L0["m_LocalRotation"]), np.array([L0["m_LocalPosition"][k] for k in "xyz"]))
        for i in (0, -1):
            R1 = rotq(rc[i]["value"]) if rc else rest[0]; p1 = np.array([pc[i]["value"][k] for k in "xyz"]) if pc else rest[1]
            A = par[:3, :3]; D = A @ R1 @ rest[0].T @ np.linalg.inv(A); U_, _, Vt = np.linalg.svd(D); D = U_ @ Vt; w1 = A @ p1 + par[:3, 3]
            amount = np.degrees(np.arccos(np.clip((np.trace(D) - 1) / 2, -1, 1))) / 90 + np.linalg.norm(w1 - WM[t][:3, 3])
            if best is None or amount > best[0]: best = (amount, D, w1, max(k[-1]["time"] for k in (rc, pc) if k), c["m_Name"])
    if best is None or best[0] < .02: warn["door without motion: " + n] += 1; continue
    if DOORS[n] == "clock-bridge": best[2][1] += GEARS[n[-1]]
    i = len(door_list); DOOR[t] = i
    door_list.append(dict(prefix="Door%d:" % i, group=DOORS[n], pivot=WM[t][:3, 3].tolist(), endPivot=best[2].tolist(), endRotation=quat(best[1]).tolist(), seconds=float(np.clip(best[3], .5, 12 if DOORS[n] in SLOW else 3))))
    print("DOOR", i, n, best[4], "amount %.2f" % best[0], WM[t][:3, 3].round(2).tolist(), "->", best[2].round(2).tolist())
def door(t):
    while t:
        if t in DOOR: return DOOR[t]
        t = pid(tr[t]["m_Father"])
def under(t, name):
    while t:
        if go[pid(tr[t]["m_GameObject"])]["m_Name"] == name: return True
        t = pid(tr[t]["m_Father"])
    return False
# The top of the tower turns around the elevator's column, which stays: its posts, plinth, cap and steps, some of them in one mesh with the room.
COLUMN = ("step", "step-upper", "step-upper-1", "my_tower_elev_cover"); SPLIT = ("my_tower_borderobj02", "my_tower_rote_upper", "UpperRoomBlocker"); AXIS = np.array([-36.96, -4.23])
def turns(t): return under(t, "my_tower_towerrotation") and door(t) is None and go[pid(tr[t]["m_GameObject"])]["m_Name"] not in COLUMN
def column(name, m, tris, M=None):
    """Which triangles of a mesh of the room belong to the column: its pieces close to the axis."""
    p = np.asarray(m["v"], float); p = p if M is None else p @ M[:3, :3].T + M[:3, 3]
    q = p[np.asarray(tris)]; far = np.hypot(q[..., 0] - AXIS[0], q[..., 2] - AXIS[1]).max(1)
    if name == "UpperRoomBlocker": return (far < 3.65) | (q[..., 1].max(1) < 18.2)  # one piece: column, plinth and the flat floor, which must have no gap at any angle
    ids = np.unique((q.reshape(-1, 3) / .004).round().astype(int), axis=0, return_inverse=True)[1].reshape(-1, 3); up = list(range(ids.max() + 1))
    def top(a):
        while up[a] != a: up[a] = up[up[a]]; a = up[a]
        return a
    for a, b, c in ids: up[top(a)] = top(b); up[top(b)] = top(c)
    piece = np.array([top(a) for a in ids[:, 0]]); reach = {u: far[piece == u].max() for u in set(piece.tolist())}
    return np.array([reach[u] < 3.25 for u in piece.tolist()])
def label(t, n, fixed=False): d = door(t); return "Door%d:%s" % (d, n) if d is not None else "Turning:" + n if turns(t) and not fixed else n
for t, i in DOOR.items(): c = door(pid(tr[t]["m_Father"])); door_list[i]["carrier"] = -1 if c is None else c  # the elevator's door moves with it
json.dump(dict(doors=door_list), open(os.path.join(OUT, "doors.json"), "w"))

MC = {}
def mesh(o):
    k = key(o)
    if k not in MC:
        m = o.read(); h = MeshHandler(m); h.process(); n = h.m_VertexCount
        a = lambda v, c: np.asarray(v, np.float32).reshape(n, -1)[:, :c] if v is not None and len(v) else None
        MC[k] = dict(name=m.m_Name, v=a(h.m_Vertices, 3), n=a(h.m_Normals, 3), uv=a(h.m_UV0, 2), c=a(h.m_Colors, 4),
                     t=[np.asarray(x, np.int64).reshape(-1, 3) for x in h.get_triangles()])
    return MC[k]

# Passages dug through scenery: the part of these objects inside the boxes (world, min + max) is removed.
_stairs = [(x, -4.45 - (17.33 - x) * .743, -12.35, x + .5, -2.0 - (17.33 - x) * .743, -10.4) for x in np.arange(9.5, 17.5, .5)]
_cabin = [(17.6, -4.7, 6.5, 18.9, -2.4, 7.4)]
CUTS = {"collidefaces": _cabin, "InsideCollisionObject": _cabin, "cliffBlock": _stairs, "librarybody": [(-20.4, -.42, -6.75, -15.2, 1.9, -5.05)], "LibraryBodyWork-BackWall": [(-20.4, -.42, -6.75, -15.2, 1.9, -5.05)],
        "towerlotat": [(-26.7, 12.65, -3.88, -25.5, 14.35, -3.68), (-29.9, 12.65, -4.44, -28.7, 14.35, -3.70)]}  # its two windows; the narrow one three times wider than inside, or it could not be seen from the island
def cut(m, tris, boxes, M=None):
    """Clip triangles against each box, keeping what lies outside. Returns a new mesh dict and its triangles."""
    cols = [k for k in ("v", "n", "uv", "c") if m.get(k) is not None]; w = np.cumsum([0] + [m[k].shape[1] for k in cols])
    a = np.concatenate([m[k].astype(np.float64) for k in cols], 1); W = a[:, :3] if M is None else a[:, :3] @ M[:3, :3].T + M[:3, 3]
    a = np.concatenate([a, W], 1); T = a[tris]
    for b in boxes:
        lo, hi = np.array(b[:3]), np.array(b[3:]); q = T[:, :, -3:]; hit = (q.min(1) < hi).all(1) & (q.max(1) > lo).all(1); out = []
        for poly in T[hit]:
            for ax in range(3):
                for sg, lim in ((1, hi[ax]), (-1, -lo[ax])):
                    if len(poly) < 3: break
                    d = sg * poly[:, ax - 3] - lim; o, i = [], []
                    for j in range(len(poly)):
                        k = (j + 1) % len(poly); (o if d[j] > 0 else i).append(poly[j])
                        if (d[j] > 0) != (d[k] > 0): x = poly[j] + (poly[k] - poly[j]) * d[j] / (d[j] - d[k]); o.append(x); i.append(x)
                    out += [[o[0], o[j], o[j + 1]] for j in range(1, len(o) - 1)]; poly = np.array(i)
        T = np.concatenate([T[~hit], np.array(out).reshape(-1, 3, a.shape[1])])
    f = T.reshape(-1, a.shape[1]).astype(np.float32); r = {k: f[:, w[i]:w[i + 1]] for i, k in enumerate(cols)}
    return dict(dict(n=None, uv=None, c=None), **r), np.arange(len(f)).reshape(-1, 3)

class Gltf:
    def __init__(s, name):
        s.name = name; s.f = open(os.path.join(OUT, name + ".bin"), "wb"); s.off = 0
        s.j = dict(asset=dict(version="2.0", generator="local export"), scene=0, scenes=[dict(nodes=[])], nodes=[], meshes=[], accessors=[], bufferViews=[]); s.groups = {}
    def acc(s, a, typ, target):
        a = np.ascontiguousarray(a); b = a.tobytes(); s.f.write(b); pad = -len(b) % 4; s.f.write(b"\0" * pad)
        s.j["bufferViews"].append(dict(buffer=0, byteOffset=s.off, byteLength=len(b), target=target)); s.off += len(b) + pad
        d = dict(bufferView=len(s.j["bufferViews"]) - 1, componentType={"f": 5126, "u": 5125}[a.dtype.kind], count=len(a), type=typ)
        if typ == "VEC3": d.update(min=a.min(0).tolist(), max=a.max(0).tolist())
        s.j["accessors"].append(d); return len(s.j["accessors"]) - 1
    def prim(s, m, tris, mat=None, color=False, xf=None):
        idx, inv = np.unique(tris, return_inverse=True); inv = inv.reshape(-1, 3)
        v = m["v"][idx].astype(np.float64); n = m["n"][idx].astype(np.float64) if m["n"] is not None and mat is not None else None
        flip = True
        if xf is not None:
            v = v @ xf[:3, :3].T + xf[:3, 3]
            if n is not None: n = n @ np.linalg.pinv(xf[:3, :3])
            if np.linalg.det(xf[:3, :3]) < 0: flip = False
        v = v * [-1, 1, 1]
        if not np.isfinite(v).all(): warn["non-finite mesh"] += 1; return None
        at = dict(POSITION=s.acc(v.astype(np.float32), "VEC3", 34962))
        if n is not None:
            n = n * [-1, 1, 1]; L = np.linalg.norm(n, axis=1, keepdims=True); n = np.where(L > 1e-8, n / np.maximum(L, 1e-8), [0, 1, 0])
            at["NORMAL"] = s.acc(n.astype(np.float32), "VEC3", 34962)
        if mat is not None and m["uv"] is not None:
            uv = m["uv"][idx].copy(); uv[:, 1] = 1 - uv[:, 1]; at["TEXCOORD_0"] = s.acc(uv, "VEC2", 34962)
        if color and m["c"] is not None:
            c = m["c"][idx]; c = np.clip(c / 255 if c.max() > 1.5 else c, 0, 1).astype(np.float32)
            if c.shape[1] == 4: c[:, :3] = c[:, :3] ** (1 if color == "raw" else 2.2); at["COLOR_0"] = s.acc(c, "VEC4", 34962)
        if flip: inv = inv[:, ::-1]
        p = dict(attributes=at, indices=s.acc(inv.astype(np.uint32).reshape(-1), "SCALAR", 34963))
        if mat is not None: p["material"] = mat
        return p
    def node(s, group, name, mi, trs=None):
        if group not in s.groups:
            s.groups[group] = len(s.j["nodes"]); s.j["nodes"].append(dict(name=group, children=[])); s.j["scenes"][0]["nodes"].append(s.groups[group])
        d = dict(name=name, mesh=mi)
        if trs: d.update(translation=trs[0], rotation=trs[1], scale=trs[2])
        s.j["nodes"].append(d); s.j["nodes"][s.groups[group]]["children"].append(len(s.j["nodes"]) - 1)
    def save(s):
        s.f.close(); s.j["buffers"] = [dict(uri=s.name + ".bin", byteLength=s.off)]
        with open(os.path.join(OUT, s.name + ".gltf"), "w") as f: json.dump({k: v for k, v in s.j.items() if v != []}, f)
        log(s.name, "nodes", len(s.j["nodes"]), "meshes", len(s.j["meshes"]), "MB", s.off >> 20)

def trs(M):
    """Decompose to glTF-space TRS, or None when the matrix is sheared or degenerate."""
    A = M[:3, :3]; s = np.linalg.norm(A, axis=0)
    if s.min() < 1e-6: return None
    R = A / s
    if np.linalg.det(R) < 0: s[0] *= -1; R = A / s
    if np.abs(R.T @ R - np.eye(3)).max() > 1e-3: return None
    F = np.diag([-1., 1, 1]); R = F @ R @ F
    K = np.array([[R[0,0]-R[1,1]-R[2,2],0,0,0],[R[0,1]+R[1,0],R[1,1]-R[0,0]-R[2,2],0,0],[R[0,2]+R[2,0],R[1,2]+R[2,1],R[2,2]-R[0,0]-R[1,1],0],[R[2,1]-R[1,2],R[0,2]-R[2,0],R[1,0]-R[0,1],R[0,0]+R[1,1]+R[2,2]]])
    q = np.linalg.eigh(K)[1][:, -1]
    return [-M[0, 3], M[1, 3], M[2, 3]], (q / np.linalg.norm(q)).tolist(), s.tolist()

# ---- materials and textures
V = Gltf("island"); J = V.j; J.update(materials=[], textures=[], images=[], samplers=[dict(wrapS=10497, wrapT=10497), dict(wrapS=33071, wrapT=33071)])
J["extensionsUsed"] = ["KHR_texture_transform"]
pool = ThreadPoolExecutor(8); jobs = []; TX, MT, report = {}, {}, []
def decode(raw, w, h, fmt, ver, plat, path, normal):
    im = TC.parse_image_data(raw, w, h, fmt, ver, plat)
    if normal:
        a = np.asarray(im.convert("RGBA")).astype(np.float32) / 127.5 - 1
        x, y = (a[..., 3], a[..., 1]) if a[..., 3].std() > 1e-4 else (a[..., 0], a[..., 1])
        z = np.sqrt(np.clip(1 - x * x - y * y, 0, 1)); im = Image.fromarray(((np.stack([x, y, z], -1) + 1) * 127.5).round().clip(0, 255).astype(np.uint8))
    elif im.mode == "RGBA" and im.getextrema()[3][0] == 255: im = im.convert("RGB")
    im.save(path, compress_level=1)
def tex(o, normal=False):
    if o is None or o.type.name not in ("Texture2D", "ProceduralTexture"): return None
    k = key(o) + (normal,)
    if k in TX: return TX[k]
    try:
        if o.type.name == "Texture2D":
            d = o.read(); raw = bytes(d.get_image_data()); w, h, fmt, name, st = d.m_Width, d.m_Height, d.m_TextureFormat, d.m_Name, d.m_TextureSettings; wrap = getattr(st, "m_WrapMode", 0)
        else:
            d = o.read_typetree(); b = d["m_BakedParameters"]; raw = bytes(d["m_BakedData"]); w, h, fmt, name, wrap = b["width"], b["height"], b["textureFormat"], d["m_Name"], d["m_TextureSettings"]["m_WrapMode"]
        if not raw or not w: raise ValueError("no pixels")
        fn = "%s_%s%d%s.png" % (re.sub(r"[^\w-]", "_", name), "p" if o.type.name[0] == "P" else "t", o.path_id, "_n" if normal else "")
        if len([1 for q in TX.values() if q is not None and J["images"][J["textures"][q]["source"]]["uri"] == "textures/" + fn]): fn = "b_" + fn
        jobs.append((fn, pool.submit(decode, raw, w, h, fmt, o.assets_file.version, o.assets_file.target_platform, os.path.join(OUT, "textures", fn), normal)))
        J["images"].append(dict(uri="textures/" + fn)); J["textures"].append(dict(source=len(J["images"]) - 1, sampler=1 if wrap == 1 else 0)); TX[k] = len(J["textures"]) - 1
    except Exception as e: warn["texture: " + repr(e)[:70]] += 1; TX[k] = None
    return TX[k]
def shader(m, f):
    s = res(f, m["m_Shader"])
    if s is None: return "builtin:%d" % m["m_Shader"]["m_PathID"]
    x = re.search(r'Shader\s+"([^"]+)"', s.read_typetree().get("m_Script", "")); return x.group(1) if x else "?"
def terrain(m, o, te, fl):
    """Export the painted-terrain layers under fixed names, plus their settings, for the Unity terrain material."""
    for slot, fn in [("_Splat%d" % i, "terrain_%d.png" % i) for i in range(1, 5)] + [("_Splat%dbump" % i, "terrain_%d_n.png" % i) for i in range(1, 5)] + [("_BlendMap", "terrain_heights_lin.png")]:
        q = res(o.assets_file, te[slot]["m_Texture"]); d = q.read()
        jobs.append((fn, pool.submit(decode, bytes(d.get_image_data()), d.m_Width, d.m_Height, d.m_TextureFormat, q.assets_file.version, q.assets_file.target_platform, os.path.join(OUT, "textures", fn), fn.endswith("_n.png"))))
    json.dump(dict(material=m["m_Name"], tiling=[te["_Splat%d" % i]["m_Scale"]["x"] for i in range(1, 5)], heightWeight=fl["_HeightmapPower"], paintWeight=fl["_VertexPower"], sharpness=fl["_BlendPower"]), open(os.path.join(OUT, "terrain.json"), "w"))
def material(p):
    o = res(lv, p)
    if o is None: return None
    k = key(o)
    if k in MT: return MT[k]
    m = o.read_typetree(); sh = shader(m, o.assets_file); sp = m["m_SavedProperties"]
    nm = lambda n: n["name"] if isinstance(n, dict) else n
    te = {nm(a): b for a, b in sp["m_TexEnvs"]}; co = {nm(a): b for a, b in sp["m_Colors"]}; fl = {nm(a): b for a, b in sp["m_Floats"]}
    def info(slots, normal=False):
        for s in slots:
            if s in te:
                i = tex(res(o.assets_file, te[s]["m_Texture"]), normal)
                if i is not None:
                    a, b = te[s]["m_Scale"], te[s]["m_Offset"]; d = dict(index=i)
                    if (a["x"], a["y"], b["x"], b["y"]) != (1, 1, 0, 0): d["extensions"] = dict(KHR_texture_transform=dict(scale=[a["x"], a["y"]], offset=[b["x"], 1 - a["y"] - b["y"]]))
                    return d
    c = co.get("_Color", co.get("_TintColor", dict(r=1, g=1, b=1, a=1))); lo = sh.lower(); bid = int(sh.split(":")[1]) if sh.startswith("builtin:") else 0
    pbr = dict(baseColorFactor=[max(0., min(1., c[x])) ** 2.2 for x in "rgb"] + [max(0., min(1., c["a"]))], metallicFactor=0.0, roughnessFactor=0.85)
    d = dict(name=m["m_Name"], pbrMetallicRoughness=pbr); b = info(["_MainTex", "_Tex1", "_Splat1", "_DecalTex"])
    if b: pbr["baseColorTexture"] = b
    n = info(["_BumpMap", "_NormalMap", "_Splat1bump"], True)
    if n: d["normalTexture"] = n
    if any(x in lo for x in ("cutout", "vegetation", "grass2", "leaves", "alphadoublesided")) or 51 <= bid <= 54: d.update(alphaMode="MASK", alphaCutoff=float(max(.05, min(.95, fl.get("_Cutoff", .5)))), doubleSided=True)
    elif any(x in lo for x in ("transparent", "alpha", "add", "glass", "particle", "ripple", "water")) or 30 <= bid <= 36 or 200 <= bid <= 212: d["alphaMode"] = "BLEND"
    else: pbr["baseColorFactor"][3] = 1.0
    if "double" in lo: d["doubleSided"] = True
    # The game's foliage shaders brighten their very dark tints; approximate that with a floor.
    if "vegetation" in lo or "myst-grass" in lo: pbr["baseColorFactor"][:3] = [max(.45, x) for x in pbr["baseColorFactor"][:3]]
    if "self-illumin" in lo:
        e = info(["_Illum", "_MainTex"]); d["emissiveFactor"] = [.6] * 3
        if e: d["emissiveTexture"] = e
    if m["m_Name"] == "ElevatorRoom-LightBeam" and b:  # beams of the lamps in the tower's floor: they glow, whatever lights them
        d["emissiveFactor"] = [.75, .58, .36]; d["emissiveTexture"] = b
    if m["m_Name"].lower().endswith("hologram") and b:  # the model over the basin: solid, or its faces show in a random order; it glows a little
        d.pop("alphaMode", None); pbr["baseColorFactor"][3] = 1.0; d["emissiveFactor"] = [.18, .22, .34]; d["emissiveTexture"] = b
    J["materials"].append(d); report.append(dict(material=m["m_Name"], shader=sh, slots=sorted(te), alpha=d.get("alphaMode", "OPAQUE"), base=bool(b)))
    MT[k] = (len(J["materials"]) - 1, "raw" if "vertex blend" in lo else "vertex color" in lo or "vertexcolor" in lo)
    if "vertex blend" in lo: terrain(m, o, te, fl)
    return MT[k]
J["materials"].append(dict(name="_fallback", pbrMetallicRoughness=dict(baseColorFactor=[.5, .5, .5, 1], metallicFactor=0.0, roughnessFactor=1.0)))

# ---- visible geometry
# Engine-only helpers: light blockers, passing ripples and swirls, reflection duplicates, LOD stand-ins, sky/water effects that need the game's own shaders.
DROP_ROOT = {"EndGame", "Reflection", "Sky Dome", "MechFogRing", "ImagerAreaLightBlocker", "SunshaftBoard", "Water4Example (Advanced)"}
DROP_NAME = re.compile(r"blocker|imposter|fakeflare|LightGlare|^sea$|^seaHoleFiller$|^ConsolidatedSky$|^createmfwave$|^GearRipple|^wave_?b?\d+$|^ShipBurble$|^ShipBowRipples$|^drmcover_0[145]$|^fireplugwindow(large)?$", re.I)
DROP_MAT = re.compile(r"^BlackEmptyBlocker$|vollight|libwalllengthhiright$|^BlueHologram|frash_boad$|atrus_avi_test|^MystImagerRm-noise_light$|^MystImagerRm-Material #(635|257|347)$|^MystIslandExterior-WaterRipplesDouble(OLD)?$", re.I)  # and the round room basin: its other states, all stacked in one place
TWINS = re.compile(r"^(BigTreeFakeShadow|domeBlackUpdated|spacepoint02open|my_rocket_sphere_outside02|my_tower_controlpanel0[23]|moniter_on02)$")  # other states of an object already there
def helper(t, name, r):
    if name == "EmptyBlocker-LibDoorFrame": return False  # closes a crack beside the library's door
    if TWINS.search(name): return True
    if under(t, "my_tower_hint"): return True  # blank wall behind the tower's windows, where the game showed pictures and clues
    if under(t, "rimepillarmaster"): return True  # end-game pedestal, parked through the library porch
    if ROOT[t] in DROP_ROOT or DROP_NAME.search(name): return True
    ms = [res(lv, p) for p in r["m_Materials"]]
    return any(o is not None and DROP_MAT.search(o.read_typetree()["m_Name"]) for o in ms)
shared = {}; tri = 0; skipped = collections.Counter()
for _, r in by["MeshRenderer"]:
    g = pid(r["m_GameObject"]); t = g2t[g]
    if not (ACT[t] and r["m_Enabled"]): skipped["hidden"] += 1; continue
    if helper(t, go[g]["m_Name"], r): skipped["engine helper"] += 1; continue
    ref = g2f.get(g); o = res(lv, ref) if ref else None
    if o is None: skipped["builtin or missing mesh"] += 1; continue
    try: m = mesh(o)
    except Exception as e: warn["mesh: " + repr(e)[:70]] += 1; continue
    sub = r["m_SubsetIndices"]; batched = bool(sub); subs = list(sub) if batched else list(range(len(m["t"])))
    mats = [material(p) for p in r["m_Materials"]]
    if not mats or all(x is None for x in mats): skipped["no material"] += 1; continue
    place = ([0, 0, 0], [0, 0, 0, 1], [1, 1, 1]) if batched else trs(WM[t]); xf = WM[t] if place is None else None
    for fixed in (False, True) if go[g]["m_Name"] in SPLIT else (None,):
        k = (key(o), tuple(subs), tuple(x[0] if x else 0 for x in mats), fixed) if xf is None and go[g]["m_Name"] not in CUTS else None
        if k is None or k not in shared:
            ps = []
            for i, si in enumerate(subs):
                mt = mats[min(i, len(mats) - 1)]
                if si >= len(m["t"]) or not len(m["t"][si]) or mt is None: continue
                mm, tt = (m, m["t"][si]) if go[g]["m_Name"] not in CUTS else cut(m, m["t"][si], CUTS[go[g]["m_Name"]], None if batched else WM[t])
                if fixed is not None and len(tt): tt = np.asarray(tt)[column(go[g]["m_Name"], mm, tt, None if batched else WM[t]) == fixed]
                if not len(tt): continue
                p = V.prim(mm, tt, mt[0], mt[1], xf)
                if p: ps.append(p)
            if not ps: skipped["empty"] += 1; continue
            J["meshes"].append(dict(name=go[g]["m_Name"], primitives=ps)); mi = len(J["meshes"]) - 1
            if k: shared[k] = mi
        else: mi = shared[k]
        tri += sum(J["accessors"][p["indices"]]["count"] // 3 for p in J["meshes"][mi]["primitives"])
        V.node(ROOT[t], label(t, go[g]["m_Name"], fixed), mi, None if batched else place)
V.save(); log("triangles", tri, "skipped", dict(skipped))

# ---- colliders (invisible, baked to world space)
C = Gltf("colliders")
NOT_SOLID = re.compile(r"^me_el01_beam|^LowerLights|^LightBeams-|vollight|^candlefire"  # light: the player walks through it
                       r"|^drmcover_0[145]$|^fireplugwindow|^InsideClocktowerCollider$|^BurmCollision$", re.I)  # kept the player at the door of the clock tower, and off the wooded slope
for _, c in by["MeshCollider"]:
    g = pid(c["m_GameObject"]); t = g2t[g]; o = res(lv, c["m_Mesh"])
    # Colliders disabled at start are switched on per area by the game: keep them, except door and light blockers.
    if not ACT[t] or c["m_IsTrigger"] or o is None or mesh(o)["v"] is None: continue
    if re.search("blocker" if door(t) is not None else "blocker|door", go[g]["m_Name"], re.I) and (door(t) is not None or not c["m_Enabled"]): continue
    if NOT_SOLID.search(go[g]["m_Name"]): continue
    if under(t, "my_tower_hint") or under(t, "rimepillarmaster") or go[g]["m_Name"].startswith("secretwall"): continue  # lid over the generator stairs, off at start
    m = mesh(o); ts = [x for x in m["t"] if len(x)]
    if not ts: continue
    tt = np.concatenate(ts)
    if go[g]["m_Name"] in CUTS: m, tt = cut(m, tt, CUTS[go[g]["m_Name"]], WM[t])
    side = column(go[g]["m_Name"], m, tt, WM[t]) if go[g]["m_Name"] in SPLIT else None
    for fixed in (None,) if side is None else (False, True):
        p = C.prim(m, tt if side is None else np.asarray(tt)[side == fixed], xf=WM[t])
        if p: C.j["meshes"].append(dict(name=go[g]["m_Name"], primitives=[p])); C.node(ROOT[t], label(t, go[g]["m_Name"], fixed), len(C.j["meshes"]) - 1)
CUBE = np.array([[x, y, z] for x in (-.5, .5) for y in (-.5, .5) for z in (-.5, .5)])
FACES = np.array([[0,1,3],[0,3,2],[4,6,7],[4,7,5],[0,4,5],[0,5,1],[2,3,7],[2,7,6],[0,2,6],[0,6,4],[1,5,7],[1,7,3]])
FACES = np.array([f if np.dot(np.cross(CUBE[f[1]] - CUBE[f[0]], CUBE[f[2]] - CUBE[f[0]]), CUBE[f].mean(0)) > 0 else f[::-1] for f in FACES])
boxes = 0
for _, c in by["BoxCollider"]:
    g = pid(c["m_GameObject"]); t = g2t[g]; nme = go[g]["m_Name"]
    if under(t, "my_tower_hint") or under(t, "rimepillarmaster"): continue
    if not (ACT[t] and c["m_Enabled"]) or c["m_IsTrigger"] or re.search("blocker" if door(t) is not None else "blocker|door", nme, re.I): continue
    v = CUBE * [abs(c["m_Size"][k]) for k in "xyz"] + [c["m_Center"][k] for k in "xyz"]
    p = C.prim(dict(v=v.astype(np.float32), n=None, uv=None, c=None), FACES, xf=WM[t])
    if p: C.j["meshes"].append(dict(name=nme, primitives=[p])); C.node(ROOT[t], label(t, nme), len(C.j["meshes"]) - 1); boxes += 1
# Tree trunks: capsules, exported as 10-sided prisms.
ang = np.arange(10) * 2 * np.pi / 10; trunks = 0
for _, c in by["CapsuleCollider"]:
    g = pid(c["m_GameObject"]); t = g2t[g]
    if not (ACT[t] and c["m_Enabled"]) or c["m_IsTrigger"] or ROOT[t] not in ("PaintedObjectContainer", "Tree SmallPine Prefab"): continue
    h = max(c["m_Height"], 2 * c["m_Radius"]) / 2; ring = np.stack([np.cos(ang) * c["m_Radius"], np.zeros(10), np.sin(ang) * c["m_Radius"]], 1)
    v = np.concatenate([ring - [0, h, 0], ring + [0, h, 0], [[0, -h, 0], [0, h, 0]]]); f = []
    for i in range(10): j = (i + 1) % 10; f += [[i, j, i + 10], [j, j + 10, i + 10], [i, j, 20], [i + 10, j + 10, 21]]
    f = np.array([q if np.dot(np.cross(v[q[1]] - v[q[0]], v[q[2]] - v[q[0]]), v[q].mean(0)) > 0 else q[::-1] for q in np.array(f)])
    v = np.roll(v, {0: -1, 1: 0, 2: 1}[c["m_Direction"]], axis=1) + [c["m_Center"][k] for k in "xyz"]  # cyclic, keeps the winding
    p = C.prim(dict(v=v.astype(np.float32), n=None, uv=None, c=None), f, xf=WM[t])
    if p: C.j["meshes"].append(dict(name="Trunk", primitives=[p])); C.node(ROOT[t], "Trunk", len(C.j["meshes"]) - 1); trunks += 1
log("trunks", trunks)
# Floors that have no collider of their own in the start state: use the visible geometry.
FLOORS = re.compile(r"^(floor0\d|geneplate|geneLow|hexbase|bed$|GenTunn|hut_stair|tunnel_stairs|imagerstair|clocktower$|woodhutmount|portkui0[23]$)", re.I); extra = 0
for _, r in by["MeshRenderer"]:
    g = pid(r["m_GameObject"]); t = g2t[g]; nme = go[g]["m_Name"]
    if not (ACT[t] and r["m_Enabled"] and FLOORS.search(nme) and g in g2f) or ROOT[t] not in ("MystImagerRm", "MystGeneratorRm", "MystGenPassageway", "MystClocktower", "MystIslandExterior"): continue
    o = res(lv, g2f[g])
    if o is None or mesh(o)["v"] is None: continue
    m = mesh(o); sub = r["m_SubsetIndices"]; ts = [m["t"][i] for i in (sub or range(len(m["t"]))) if i < len(m["t"]) and len(m["t"][i])]
    p = C.prim(m, np.concatenate(ts), xf=None if sub else WM[t]) if ts else None
    if p: C.j["meshes"].append(dict(name=nme + "_visual", primitives=[p])); C.node(ROOT[t], nme + "_visual", len(C.j["meshes"]) - 1); extra += 1
log("box colliders", boxes, "floors from visuals", extra); C.save()

bad = []
for fn, j in jobs:
    try: j.result()
    except Exception as e: bad.append((fn, repr(e)[:120]))
# Bring all tree foliage to a similar brightness: the game's leaf shader did this with translucency.
leaf = {J["images"][J["textures"][m["pbrMetallicRoughness"]["baseColorTexture"]["index"]]["source"]]["uri"] for m, r in zip(J["materials"][1:], report) if "Creator Leaves" in r["shader"] and r["base"]}
for uri in sorted(leaf):
    f = os.path.join(OUT, uri); a = np.asarray(Image.open(f).convert("RGBA")).astype(np.float32); k = a[..., 3] > 128
    if not k.any(): continue
    mean = a[..., :3][k].mean(0)
    if mean[0] > mean[1]: continue  # mostly bark: this atlas is shared with the trunks
    a[..., :3] = np.clip(a[..., :3] * np.clip(72 / mean.max(), .5, 2.2) * [1.0, .97, .85], 0, 255)
    # The leaves are in the right half; next to light bark they can still be almost black.
    half = np.arange(a.shape[1]) >= a.shape[1] // 2; dark = a[..., :3][k & half].mean(0).max() if (k & half).any() else 99
    if dark < 35: a[:, half, :3] = np.clip(a[:, half, :3] * 62 / dark + [0, 0, 8], 0, 255); log("leaf", uri, "leaves alone", round(float(dark)))
    Image.fromarray(a.astype(np.uint8)).save(f, compress_level=1); log("leaf", uri, "mean", mean.round().tolist())
# Letters of the planetarium's display, which nothing in the scene refers to.
DATE = {"number%d" % i for i in range(10)} | set("jan feb mar apr may jun jul aug sep oct nov dec am pm".split()); dates = 0
for o in files["sharedassets1.assets"].objects.values():
    if o.type.name == "Texture2D" and (n := o.read().m_Name.lower()) in DATE: o.read().image.convert("RGB").save(os.path.join(OUT, "textures", "date_%s.png" % n)); dates += 1
log("date pictures", dates, "of", len(DATE))
json.dump(report, open(os.path.join(OUT, "materials_report.json"), "w"), indent=1)
log("materials", len(J["materials"]), "textures", len(jobs), "failed", len(bad), bad[:8]); log("warnings", dict(warn))
print("builtin shader ids", collections.Counter(x["shader"] for x in report if x["shader"].startswith("builtin")).most_common(20))
print("no base texture", collections.Counter(x["shader"] for x in report if not x["base"]).most_common(12))
L = []
for o in lv.objects.values():
    n = o.type.name
    if n not in ("Light", "CharacterController"): continue
    d = o.read_typetree(); t = g2t[pid(d["m_GameObject"])]; M = WM[t]
    if n == "CharacterController": print("PLAYER", {k: v for k, v in d.items() if k != "m_GameObject"}, M[:3, 3].round(2).tolist()); continue
    if not (ACT[t] and d["m_Enabled"]) or d["m_Type"] not in (0, 2) or under(t, "my_tower_hint"): continue
    c = d["m_Color"]; v = lambda a: [round(float(x), 4) for x in a]
    L.append(dict(group=ROOT[t], turns=turns(t), door=-1 if door(t) is None else door(t), name=go[pid(d["m_GameObject"])]["m_Name"], type=d["m_Type"], position=v(M[:3, 3]), forward=v(M[:3, 2]), color=[c["r"], c["g"], c["b"]], intensity=d["m_Intensity"], range=d["m_Range"], spotAngle=d["m_SpotAngle"]))
# Lamps shut inside solid scenery (the pier's pillar, the big tree's trunk): their light only shows through the walls. See LeakCheck.cs.
# The lamps of the boiler under the tree leak a little too, but they light the boiler itself: kept.
SHUT = [("lightobj10", (-13.7, -2.5, -14.6)), ("Point light", (10.0, -1.1, 14.2))]
def shut(l): return any(l["name"].replace("(Clone)", "") == n and max(abs(a - b) for a, b in zip(l["position"], q)) < .3 for n, q in SHUT)
L = [l for l in L if l["name"].replace("(Clone)", "") not in ("MarkerParent blue", "imager_frash_light")]  # lamps of the dropped states of the basin
gone = [l["name"] for l in L if shut(l)]; L = [l for l in L if not shut(l)]; log("shut lamps removed", len(gone), gone)
def twins(a, b):  # in the same spot to the decimetre, or the same lamp a little further
    same = max(abs(x - y) for x, y in zip(a["color"] + [a["intensity"]], b["color"] + [b["intensity"]])) < .02 and (a["type"] == 2 or np.linalg.norm(np.subtract(a["forward"], b["forward"])) < .1)
    key = lambda l: tuple(round(x, 1) for x in l["position"] + l["forward"])
    return a["type"] == b["type"] and (key(a) == key(b) or same and np.linalg.norm(np.subtract(a["position"], b["position"])) < .15)
kept = []; n0 = len(L)
for l in sorted(L, key=lambda l: "(Clone)" in l["name"]):
    if not any(twins(l, k) for k in kept): kept.append(l)
L = kept; log("twin lights removed", n0 - len(L))
json.dump(dict(lights=L), open(os.path.join(OUT, "lights.json"), "w")); log("lights", len(L))
