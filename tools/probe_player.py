"""Original player's size, camera and scale, from the game's own scenes (read-only)."""
import sys, UnityPy, os
D = sys.argv[1]
env = UnityPy.load(os.path.join(D, "level0"))
O = {o.path_id: o for o in env.objects}
go = {}
def tree(o): return o.read_typetree()
def name(p):
    if p not in go: go[p] = tree(O[p])
    return go[p]["m_Name"]
tr = {}
for o in env.objects:
    if o.type.name == "Transform":
        t = tree(o); tr[t["m_GameObject"]["m_PathID"]] = (o.path_id, t)
byid = {a: (g, t) for g, (a, t) in tr.items()}
def chain(g):
    s = []; t = tr[g][1]
    while True:
        s.append((name(t["m_GameObject"]["m_PathID"]), {k: round(v, 3) for k, v in t["m_LocalPosition"].items()}, round(t["m_LocalScale"]["y"], 3)))
        f = t["m_Father"]["m_PathID"]
        if not f: return s
        t = byid[f][1]
for o in env.objects:
    if o.type.name in ("CharacterController", "Camera"):
        t = tree(o); g = t["m_GameObject"]["m_PathID"]
        print(o.type.name, {k: v for k, v in t.items() if k in ("m_Height", "m_Radius", "m_StepOffset", "m_SlopeLimit", "m_SkinWidth", "m_Center", "m_Enabled", "field of view", "near clip plane")}); print("   ", chain(g))
