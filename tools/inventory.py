"""Read-only inventory of a Unity scene file: object counts per type."""
import sys, os, collections, UnityPy
data, names = sys.argv[1], sys.argv[2:]
for n in names:
    env = UnityPy.load(os.path.join(data, n))
    c = collections.Counter(); sample = []
    for f in env.files.values():
        if not hasattr(f, "objects"): continue
        print("==", n, "unity", f.unity_version, "externals", [e.path for e in f.externals][:12])
        for o in f.objects.values():
            c[o.type.name] += 1
            if o.type.name == "GameObject" and len(sample) < 25:
                try: sample.append(o.read().m_Name)
                except Exception as e: sample.append("ERR " + repr(e)[:80])
    print(c.most_common(45)); print("sample:", sample)
