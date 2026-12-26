"""Is there walkable collision under the spawn point and around it?"""
import json, sys, numpy as np
D = sys.argv[1]; J = json.load(open(D + "/colliders.gltf")); B = np.fromfile(D + "/colliders.bin", np.uint8); P = []; N = []
for m in J["meshes"]:
    p = m["primitives"][0]; g = lambda i, t: np.frombuffer(B, t, J["accessors"][i]["count"] * (3 if t == np.float32 else 1), J["bufferViews"][J["accessors"][i]["bufferView"]]["byteOffset"])
    T = g(p["attributes"]["POSITION"], np.float32).reshape(-1, 3)[g(p["indices"], np.uint32).reshape(-1, 3)]; P.append(T); N += [m["name"]] * len(T)
P = np.concatenate(P).astype(float) * [-1, 1, 1]; a, b, c = P[:, 0], P[:, 1], P[:, 2]
def down(x, y, z):
    q = np.array([x, z]); A, B_, C = a[:, [0, 2]], b[:, [0, 2]], c[:, [0, 2]]; cr = lambda u, v: u[:, 0] * v[:, 1] - u[:, 1] * v[:, 0]
    d = cr(B_ - A, C - A); ok = abs(d) > 1e-12; d = np.where(ok, d, 1); u = cr(q - A, C - A) / d; v = cr(B_ - A, q - A) / d
    h = a[:, 1] + u * (b[:, 1] - a[:, 1]) + v * (c[:, 1] - a[:, 1]); i = np.where(ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (h < y))[0]
    if not len(i): return None
    k = i[np.argmax(h[i])]; return round(float(h[k]), 2), N[k]
print("under spawn", down(.13, -5.3, 17.32))
for dx, dz in ((1, 0), (-1, 0), (0, 1), (0, -1), (3, -3)): print((dx, dz), down(.13 + dx, -4.5, 17.32 + dz))
