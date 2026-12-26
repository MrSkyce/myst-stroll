"""Objects under pixels of a 960x540 Unity view. args: dir ex ey ez tx ty tz fov px,py ..."""
import sys, numpy as np
src = open("tools/check_holes.py").read(); a = sys.argv; D = a[1]; exec(src[:src.index('C, co, ci = load("colliders")')]); V, vo, vi = load("island")
e = np.array(a[2:5], float); f = np.array(a[5:8], float) - e; f /= np.linalg.norm(f); r = np.cross([0, 1, 0], f); r /= np.linalg.norm(r); u = np.cross(f, r); k = np.tan(np.radians(float(a[8])) / 2)
E1, E2 = V[:, 1] - V[:, 0], V[:, 2] - V[:, 0]
for q in a[9:]:
    x, y = map(float, q.split(",")); d = f + r * k * (x - 480) / 270 - u * k * (y - 270) / 270; h = np.cross(d, E2); g = (E1 * h).sum(1); ok = np.abs(g) > 1e-12; i = np.where(ok, 1 / np.where(ok, g, 1), 0); s = e - V[:, 0]; U = i * (s * h).sum(1); Q = np.cross(s, E1); W = i * (Q @ d); t = i * (E2 * Q).sum(1)
    hit = np.where(ok & (U >= 0) & (W >= 0) & (U + W <= 1) & (t > .05))[0]; out = []
    for j in hit[np.argsort(t[hit])]:
        if vo[j] not in [o[0] for o in out]: out.append((vo[j], round(float(t[j]), 2)))
    print(q, [(vi[o], t) for o, t in out[:7]])
