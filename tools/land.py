import sys, numpy as np
D = sys.argv[1]; src = open("tools/check_holes.py").read(); exec(src[:src.index('C, co, ci = load("colliders")')]); V, vo, vi = load("island")
ok = np.isin(vo, [i for i, n in enumerate(vi) if n[1] in ("base", "cliffBlock") or n[1].startswith("baseFULL")]) if not isinstance(vi, dict) else np.isin(vo, [i for i, n in vi.items() if n[1] == "base"])
A = V[ok]; P = A[:, :, [0, 2]]
for z in np.arange(-17, -11, .5):
    r = []
    for x in range(-4, 17, 2):
        q = np.array([x, z]); a, b, c = P[:, 0], P[:, 1], P[:, 2]; d = (b[:, 1]-c[:, 1])*(a[:, 0]-c[:, 0])+(c[:, 0]-b[:, 0])*(a[:, 1]-c[:, 1]); d = np.where(abs(d) < 1e-9, 1e-9, d)
        u = ((b[:, 1]-c[:, 1])*(q[0]-c[:, 0])+(c[:, 0]-b[:, 0])*(q[1]-c[:, 1]))/d; v = ((c[:, 1]-a[:, 1])*(q[0]-c[:, 0])+(a[:, 0]-c[:, 0])*(q[1]-c[:, 1]))/d; k = (u >= 0) & (v >= 0) & (u+v <= 1)
        r.append("%6.1f" % (u*A[:, 0, 1]+v*A[:, 1, 1]+(1-u-v)*A[:, 2, 1])[k].max() if k.any() else "   -- ")
    print("z %.1f" % z, *r)
