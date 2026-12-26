"""Which visible objects have surface inside given boxes (Unity coords)?"""
import sys, collections, numpy as np
src = open("tools/check_holes.py").read(); D = sys.argv[1]; exec(src[:src.index('C, co, ci = load("colliders")')]); V, vo, vi = load("island"); rng = np.random.default_rng(1)
n = np.cross(V[:, 1] - V[:, 0], V[:, 2] - V[:, 0]); ar = np.linalg.norm(n, axis=1) / 2
for nme, lo, hi in (("gen stairs top", (12, -7, -12.3), (19, -2.8, -10.3)), ("gen stairs low", (9, -9, -12.3), (12, -5.5, -5)), ("gen corridor", (-1.5, -12, -9), (9, -8, -5)), ("gen control", (-9, -12.5, -14), (-1.5, -9, -7)), ("gen room", (-30, -20, -30), (-10, -9, -8)), ("dock stairs", (-.6, -11, -8), (.8, -5.5, 12)), ("imager room", (-6, -12, -23), (6, -8.5, -11))):
    lo, hi = np.array(lo), np.array(hi); k = np.where((V.min(1) < hi).all(1) & (V.max(1) > lo).all(1))[0]; c = np.minimum(np.ceil(ar[k] * 60), 6000).astype(int); i = np.repeat(k, c)
    r = np.sqrt(rng.random(len(i))); q = rng.random(len(i)); p = V[i, 0] * (1 - r)[:, None] + V[i, 1] * (r * (1 - q))[:, None] + V[i, 2] * (r * q)[:, None]; w = ar[i] / np.repeat(c, c); ins = ((p > lo) & (p < hi)).all(1)
    t = collections.Counter()
    for a, b in zip(i[ins], w[ins]): t[vi[vo[a]]] += b
    print(nme, [(x, round(y, 1)) for x, y in t.most_common(14)])
