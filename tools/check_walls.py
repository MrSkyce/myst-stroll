"""Of the places that stop the player (walls.txt), keep those with nothing visible in front: invisible walls."""
import sys, collections, numpy as np
D, W = sys.argv[1:3]; src = open("tools/check_holes.py").read(); sys.argv[1] = D; exec(src[:src.index('C, co, ci = load("colliders")')]); V, vo, vi = load("island")
c = (V.min(1) + V.max(1)) / 2; h = (V.max(1) - V.min(1)) / 2; out = collections.defaultdict(list); n = 0
for l in open(W):
    x, y, z, dx, dz, who = l.split(); p = np.array([x, y, z], float); d = np.array([float(dx), 0, float(dz)]); n += 1
    k = np.where((np.abs(c - (p + [0, -.3, 0] + d * .45)) < h + [.5, .75, .5]).all(1))[0]; A = V[k]; E1, E2 = A[:, 1] - A[:, 0], A[:, 2] - A[:, 0]; seen = False
    side = np.array([-d[2], 0, d[0]])
    for up in (-.6, -.4, -.2, 0, .3):
        for s in (-.2, 0, .2):
            o = p + [0, up, 0] + side * s; H = np.cross(d, E2); g = (E1 * H).sum(1); ok = np.abs(g) > 1e-12; i = np.where(ok, 1 / np.where(ok, g, 1), 0); q = o - A[:, 0]
            u = i * (q * H).sum(1); Q = np.cross(q, E1); v = i * (Q @ d); t = i * (E2 * Q).sum(1); seen |= bool((ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (t > 0) & (t < .85)).any())
    if not seen: out[who].append(p)
print("blocked", n, "invisible", sum(map(len, out.values())))
for w, P in sorted(out.items(), key=lambda a: -len(a[1]))[:30]: P = np.array(P); print(len(P), w[:90], P.min(0).round(1).tolist(), P.max(0).round(1).tolist())
