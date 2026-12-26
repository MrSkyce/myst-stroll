"""Raycast the exported glTF: which objects are under given pixels of the check renders? Also lists likely helper objects."""
import json, sys, os, re, collections, numpy as np
D = sys.argv[1]; J = json.load(open(D + "/island.gltf")); B = np.memmap(D + "/island.bin", np.uint8, "r")
rep = {}
for r in json.load(open(D + "/materials_report.json")): rep.setdefault(r["material"], r["shader"])
def acc(i):
    a = J["accessors"][i]; v = J["bufferViews"][a["bufferView"]]; c = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
    x = np.frombuffer(B, np.float32 if a["componentType"] == 5126 else np.uint32, a["count"] * c, v["byteOffset"]); return x.reshape(-1, c) if c > 1 else x
par = {c: n["name"] for n in J["nodes"] for c in n.get("children", [])}
P, own, info = [], [], []
for i, n in enumerate(J["nodes"]):
    if "mesh" not in n: continue
    x, y, z, w = n.get("rotation", [0, 0, 0, 1]); s = np.array(n.get("scale", [1, 1, 1])); t = np.array(n.get("translation", [0, 0, 0]))
    R = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
    for p in J["meshes"][n["mesh"]]["primitives"]:
        v = (acc(p["attributes"]["POSITION"]) * s) @ R.T + t; T = v[acc(p["indices"]).reshape(-1, 3)]
        m = J["materials"][p["material"]]; P.append(T); own.append(np.full(len(T), len(info)))
        info.append((par.get(i), n["name"], m["name"], rep.get(m["name"]), "tex" if "baseColorTexture" in m["pbrMetallicRoughness"] else "NOTEX", m.get("alphaMode", "OPAQUE"), v.min(0).round(1).tolist(), v.max(0).round(1).tolist()))
P = np.concatenate(P); own = np.concatenate(own); e1, e2 = P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]
def ray(o, d, k=6):
    h = np.cross(d, e2); a = (e1 * h).sum(1); ok = np.abs(a) > 1e-12; f = np.where(ok, 1 / np.where(ok, a, 1), 0); s = o - P[:, 0]; u = f * (s * h).sum(1)
    q = np.cross(s, e1); v = f * (q @ d); t = f * (e2 * q).sum(1); hit = np.where(ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (t > .1))[0]
    out = []
    for i in hit[np.argsort(t[hit])]:
        if own[i] not in [x[1] for x in out]: out.append((round(float(t[i]), 1), own[i]))
        if len(out) == k: break
    return out
cams = dict(a=((75, 50, 75), (0, 0, 0)), b=((-75, 50, -75), (0, 0, 0)), s=((.13, -4.6, 17.3), (-10.7, -2, -6.2)))
for c, px, py in (("b", 690, 420), ("b", 760, 430), ("a", 513, 60), ("a", 230, 250), ("a", 610, 370), ("a", 725, 480), ("s", 480, 400), ("s", 480, 120), ("s", 450, 200)):
    a, b = [np.array(q, float) * [-1, 1, 1] for q in cams[c]]; f = b - a; f /= np.linalg.norm(f); r = np.cross(f, [0, 1, 0]); r /= np.linalg.norm(r); u = np.cross(r, f); k = 18 / 50
    d = f + r * k * (px - 480) / 480 - u * k * (py - 270) / 480; print("--", c, px, py)
    for t, i in ray(a, d / np.linalg.norm(d)): print("  ", t, info[i])
print("== helper-like names"); seen = collections.Counter()
for q in info:
    if re.search(r"hider|imposter|occlu|blocker|mask|collision|collider|stencil|proxy|fake|shadow|catcher|trigger|vollight|sunshaft|fogring|depth", " ".join(map(str, q[1:4])), re.I): seen[q[:4]] += 1
for q, n in seen.most_common(90): print(n, q)
