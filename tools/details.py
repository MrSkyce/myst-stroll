"""Read-only: script usage, lightmaps and shader names for the island scene."""
import sys, os, collections, UnityPy
data = sys.argv[1]
env = UnityPy.load(os.path.join(data, "level0"))
mats = 0
for f in env.files.values():
    if not hasattr(f, "objects"): continue
    lm = collections.Counter(); batched = 0; roots = []; err = 0
    for o in f.objects.values():
        t = o.type.name
        try:
            if t == "MeshRenderer":
                r = o.read_typetree(); lm[r.get("m_LightmapIndex")] += 1
                batched += bool(r.get("m_SubsetIndices"))
            elif t == "Transform":
                r = o.read_typetree()
                if r["m_Father"]["m_PathID"] == 0:
                    roots.append((f.objects[r["m_GameObject"]["m_PathID"]].read_typetree()["m_Name"], len(r["m_Children"])))
            elif t in ("LightmapSettings", "RenderSettings"):
                print(t, str(o.read_typetree())[:900])
        except Exception as e:
            err += 1
            if err < 4: print("ERR", t, repr(e)[:150])
    print("lightmap index", lm.most_common(12), "static-batched renderers", batched, "errors", err)
    print("roots", len(roots), sorted(roots, key=lambda x: -x[1])[:60])
