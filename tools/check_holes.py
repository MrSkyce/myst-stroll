"""Sample visible, upward-facing surfaces and list those with no collider close below: places where the player would fall."""
import json, sys, re, collections, numpy as np
D = sys.argv[1]; rng = np.random.default_rng(0)
def load(n):
    J = json.load(open(f"{D}/{n}.gltf")); B = np.fromfile(f"{D}/{n}.bin", np.uint8); par = {c: x["name"] for x in J["nodes"] for c in x.get("children", [])}; P, O, I = [], [], []
    def acc(i, t, c): a = J["accessors"][i]; return np.frombuffer(B, t, a["count"] * c, J["bufferViews"][a["bufferView"]]["byteOffset"]).reshape(-1, c)
    for i, x in enumerate(J["nodes"]):
        if "mesh" not in x: continue
        X, Y, Z, W = x.get("rotation", [0, 0, 0, 1]); R = np.array([[1-2*(Y*Y+Z*Z), 2*(X*Y-Z*W), 2*(X*Z+Y*W)], [2*(X*Y+Z*W), 1-2*(X*X+Z*Z), 2*(Y*Z-X*W)], [2*(X*Z-Y*W), 2*(Y*Z+X*W), 1-2*(X*X+Y*Y)]])
        for p in J["meshes"][x["mesh"]]["primitives"]:
            v = (acc(p["attributes"]["POSITION"], np.float32, 3) * x.get("scale", [1] * 3)) @ R.T + x.get("translation", [0] * 3)
            T = v[acc(p["indices"], np.uint32, 1).reshape(-1, 3)]; P.append(T); O.append(np.full(len(T), len(I))); I.append((par.get(i), x["name"]))
    return np.concatenate(P) * [-1, 1, 1], np.concatenate(O), I
C, co, ci = load("colliders"); V, vo, vi = load("island")
n = np.cross(V[:, 1] - V[:, 0], V[:, 2] - V[:, 0]); ar = np.linalg.norm(n, axis=1) / 2; up = np.abs(n[:, 1]) / np.maximum(2 * ar, 1e-9)
skip = re.compile(r"grass|fern|tree|leaf|ivy|flower|bush|rock|light|lamp|butterfly|seagull|book|depthskirt|roof|flare|plant|hosta|reed|rope|limb", re.I)
okobj = np.array([a not in ("GrassGrid", "PaintedObjectContainer", "ShoreRocks", "OrigTrees") and not skip.search(b) for a, b in vi])
k = np.where((up > .75) & (ar > .02) & okobj[vo] & (np.abs(V[:, 0, 0]) < 60) & (V[:, :, 1].mean(1) > -26))[0]
cnt = np.minimum(np.ceil(ar[k] * 3), 400).astype(int); idx = np.repeat(k, cnt); r = np.sqrt(rng.random(len(idx))); q = rng.random(len(idx))
S = V[idx, 0] * (1 - r)[:, None] + V[idx, 1] * (r * (1 - q))[:, None] + V[idx, 2] * (r * q)[:, None]; w = ar[idx] / np.repeat(cnt, cnt)
bins = collections.defaultdict(list); lo, hi = np.floor(C[:, :, [0, 2]].min(1) / 2).astype(int), np.floor(C[:, :, [0, 2]].max(1) / 2).astype(int)
for i in range(len(C)):
    for x in range(max(lo[i, 0], -40), min(hi[i, 0], 40) + 1):
        for z in range(max(lo[i, 1], -40), min(hi[i, 1], 40) + 1): bins[x, z].append(i)
key = np.floor(S[:, [0, 2]] / 2).astype(int); cov = np.zeros(len(S), bool); order = collections.defaultdict(list)
for i, x in enumerate(map(tuple, key)): order[x].append(i)
for b, pts in order.items():
    if b not in bins: continue
    T = C[bins[b]]; A, e, f = T[:, 0], T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]; d = e[:, 0] * f[:, 2] - e[:, 2] * f[:, 0]; g = np.abs(d) > 1e-9; A, e, f, d = A[g], e[g], f[g], d[g]
    for c in np.array_split(np.array(pts), len(pts) // 200 + 1):
        p = S[c][:, None] - A[None]; u = (p[..., 0] * f[:, 2] - p[..., 2] * f[:, 0]) / d; v = (e[:, 0] * p[..., 2] - e[:, 2] * p[..., 0]) / d
        h = u * e[:, 1] + v * f[:, 1] - p[..., 1]; cov[c] = ((u >= -.001) & (v >= -.001) & (u + v <= 1.001) & (h > -.6) & (h < .4)).any(1)
bad = collections.defaultdict(lambda: [0., []]); print("sampled %.0f m2, covered %.1f%%" % (w.sum(), 100 * w[cov].sum() / w.sum()))
for i in np.where(~cov)[0]: b = bad[vi[vo[idx[i]]]]; b[0] += w[i]; b[1].append(S[i])
for nme, (a, pts) in sorted(bad.items(), key=lambda x: -x[1][0])[:int(sys.argv[2])]: pts = np.array(pts); print("%7.1f m2" % a, nme, pts.min(0).round(1).tolist(), pts.max(0).round(1).tolist())
