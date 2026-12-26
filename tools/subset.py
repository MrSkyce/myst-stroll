"""Write a small glTF next to the full one with only the objects near a point, for quick checks. args: dir out x y z radius (Unity coords)"""
import json, sys, numpy as np
D, out = sys.argv[1:3]; c = np.array(list(map(float, sys.argv[3:6]))) * [-1, 1, 1]; rad = float(sys.argv[6]); J = json.load(open(D + "/island.gltf")); keep = []
for n in J["nodes"]:
    if "mesh" not in n: continue
    a = J["accessors"][J["meshes"][n["mesh"]]["primitives"][0]["attributes"]["POSITION"]]; s = np.array(n.get("scale", [1] * 3)); t = np.array(n.get("translation", [0] * 3))
    lo, hi = np.array(a["min"]) * s + t, np.array(a["max"]) * s + t; lo, hi = np.minimum(lo, hi), np.maximum(lo, hi)
    if np.linalg.norm(np.clip(c, lo, hi) - c) < rad: keep.append(n)
used = sorted({n["mesh"] for n in keep}); mp = {m: i for i, m in enumerate(used)}; J["meshes"] = [J["meshes"][m] for m in used]
for n in keep: n["mesh"] = mp[n["mesh"]]
J["nodes"] = keep; J["scenes"][0]["nodes"] = list(range(len(keep)))
J["buffers"][0]["uri"] = "file://" + D + "/island.bin" if False else "island.bin"
json.dump(J, open(out, "w")); print("subset", len(keep))
