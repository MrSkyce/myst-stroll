"""List opaque materials whose base texture has real transparency, plus foliage colour factors."""
import json, sys, collections, numpy as np
from concurrent.futures import ThreadPoolExecutor
from PIL import Image
D = sys.argv[1]; J = json.load(open(D + "/island.gltf")); R = json.load(open(D + "/materials_report.json"))
def st(i):
    im = Image.open(D + "/" + J["images"][i]["uri"])
    if im.mode != "RGBA": return i, None
    a = np.asarray(im.resize((128, 128))); return i, (round(float((a[..., 3] < 100).mean()), 2), round(float((a[..., 3] > 200).mean()), 2), a[..., :3][a[..., 3] > 128].mean(0).round().tolist() if (a[..., 3] > 128).any() else None)
S = dict(ThreadPoolExecutor(8).map(st, range(len(J["images"])))); G = collections.defaultdict(list)
for r, m in zip(R, J["materials"][1:]):
    b = m["pbrMetallicRoughness"].get("baseColorTexture"); s = S[J["textures"][b["index"]]["source"]] if b else None
    fol = any(x in (r["material"] + r["shader"]).lower() for x in ("grass", "fern", "leaf", "leaves", "veget", "plant", "ivy"))
    if (s and r["alpha"] == "OPAQUE" and s[0] > .1 and s[1] > .05) or fol: G[(r["shader"], r["alpha"])].append((r["material"], s, [round(x, 2) for x in m["pbrMetallicRoughness"]["baseColorFactor"]], [x for x in r["slots"]][:6]))
for k, v in G.items(): print(k, len(v)); [print("    ", x) for x in v[:5]]
