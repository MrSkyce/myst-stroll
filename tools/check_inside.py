"""Which visible objects have surface inside given boxes (Unity coords)?"""
import sys, collections, numpy as np
src = open("tools/check_holes.py").read(); D = sys.argv[1]; exec(src[:src.index('C, co, ci = load("colliders")')]); V, vo, vi = load("island"); rng = np.random.default_rng(1)
n = np.cross(V[:, 1] - V[:, 0], V[:, 2] - V[:, 0]); ar = np.linalg.norm(n, axis=1) / 2
for nme, lo, hi in (("passage A", (-20.3, -.3, -6.7), (-17, 2, -5.3)), ("passage B", (-23.8, -.3, -5.6), (-21.6, 2, -4.2)), ("passage C", (-28.4, -.3, -4.1), (-25, 2, -2.8)), ("tower base", (-35.2, -.3, -8), (-29.5, 5, 0))):
    lo, hi = np.array(lo), np.array(hi); k = np.where((V.min(1) < hi).all(1) & (V.max(1) > lo).all(1))[0]; c = np.minimum(np.ceil(ar[k] * 60), 6000).astype(int); i = np.repeat(k, c)
    r = np.sqrt(rng.random(len(i))); q = rng.random(len(i)); p = V[i, 0] * (1 - r)[:, None] + V[i, 1] * (r * (1 - q))[:, None] + V[i, 2] * (r * q)[:, None]; w = ar[i] / np.repeat(c, c); ins = ((p > lo) & (p < hi)).all(1)
    t = collections.Counter()
    for a, b in zip(i[ins], w[ins]): t[vi[vo[a]]] += b
    print(nme, [(x, round(y, 1)) for x, y in t.most_common(14)])
