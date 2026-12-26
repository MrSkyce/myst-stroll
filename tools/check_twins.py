"""Pairs of visible objects that share the same triangles in the same place (they flicker against each other)."""
import sys, collections, numpy as np
D = sys.argv[1]; src = open("tools/check_holes.py").read(); exec(src[:src.index('C, co, ci = load("colliders")')]); V, vo, vi = load("island")
n = np.cross(V[:, 1]-V[:, 0], V[:, 2]-V[:, 0]); L = np.linalg.norm(n, axis=1); ok = L > 1e-6; V, vo, n, L = V[ok], vo[ok], n[ok]/L[ok][:, None], L[ok]/2
q = np.concatenate([np.round(V.mean(1)/.004), np.round(n*4), np.round(L[:, None]**.5/.01)], 1).astype(np.int64)
o = np.lexsort(q.T); s = q[o]; same = (s[1:] == s[:-1]).all(1); C = collections.Counter(); W = collections.defaultdict(float)
for i in np.where(same)[0]:
    a, b = vo[o[i]], vo[o[i+1]]
    if a != b: k = tuple(sorted((a, b))); C[k] += 1; W[k] += L[o[i]]
G = collections.defaultdict(lambda: [0, 0.])
for (a, b), w in W.items():
    if w > .02: g = tuple(sorted(("/".join(vi[a]), "/".join(vi[b])))); G[g][0] += 1; G[g][1] += w
for g, (c, w) in sorted(G.items(), key=lambda x: -x[1][1])[:60]: print("%7.2f m2 x%d" % (w, c), *g)
