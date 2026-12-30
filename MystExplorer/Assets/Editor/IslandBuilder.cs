using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// Menu "Island > Build Scene": assembles the explorable scene from the exported files.
public static class IslandBuilder
{
    const string Dir = "Assets/Island/", ScenePath = "Assets/Scenes/Island.unity";
    const float SeaLevel = -8.1f;

    [Serializable] class LightList { public LightInfo[] lights; }
    [Serializable] class LightInfo { public string name, group; public int type, door; public bool turns; public float[] position, forward, color; public float intensity, range, spotAngle; }

    [MenuItem("Island/Build Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var visuals = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "island.gltf");
        var collision = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "colliders.gltf");
        if (visuals == null || collision == null)
        {
            Debug.LogError("Island: glTF files are not imported. Check that the glTFast package is installed, then right-click Assets/Island > Reimport.");
            return;
        }
        PlayerSettings.colorSpace = ColorSpace.Linear;
        Directory.CreateDirectory("Assets/Foliage"); // materials with textures of the game
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var island = (GameObject)PrefabUtility.InstantiatePrefab(visuals);
        foreach (var t in island.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);

        var solid = (GameObject)PrefabUtility.InstantiatePrefab(collision);
        foreach (var filter in solid.GetComponentsInChildren<MeshFilter>(true))
        {
            filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            var r = filter.GetComponent<MeshRenderer>();
            if (r != null) r.enabled = false;
        }

        // The rotating-tower interior sits beside the mountain and is reached through the library passage.
        var tower = island.GetComponentsInChildren<Transform>(true).First(t => t.name == "MystTower").gameObject.AddComponent<VisibleInside>();
        tower.areas = new[] { Area(-46, -1, -13, -28.5f, 33, 4), Area(-29, -.7f, -7.2f, -20, 2.5f, -2.2f) };
        tower.Refresh(Vector3.zero);
        // The secret fireplace room sticks out of the library wall: show it only from the library, and from the passage and the foot of the tower that look into it.
        var fireplace = island.GetComponentsInChildren<Transform>(true).First(t => t.name == "MystFireplace").gameObject.AddComponent<VisibleInside>();
        fireplace.areas = new[] { Area(-17.5f, -1.5f, -9.4f, -7.6f, 4, -2.1f), Area(-29, -1.5f, -9.4f, -17.5f, 4, -1.8f), Area(-46, -1, -13, -28.5f, 4, 4) };
        fireplace.also = island.GetComponentsInChildren<Transform>(true).Where(t => t.name == "danro" || t.name == "danrocover").Select(t => t.gameObject).ToArray();
        fireplace.Refresh(Vector3.zero);
        // The secret passage shows between the library and the rocks: show it only from the library, the passage and the tower.
        var passage = island.GetComponentsInChildren<Transform>(true).First(t => t.name == "MystLibraryPassage").gameObject.AddComponent<VisibleInside>();
        // From outside, both library doors in a row look into it too, from an area that widens with the distance.
        var inLine = new[] { Area(-8.6f, -8, -6.7f, -4, 10, -2.6f), Area(-4, -8, -7.7f, 4, 10, 0), Area(4, -8, -8.8f, 12, 10, 2.6f), Area(12, -8, -10, 22, 10, 5.2f) };
        passage.areas = new[] { Area(-29, -1.5f, -9.4f, -4, 4, -1.8f), Area(-46, -1, -13, -28.5f, 17, 4) }.Concat(inLine).ToArray();
        passage.Refresh(Vector3.zero);
        // The mountain fills it, and is hidden as a whole only from indoors: hide just the rocks in the way from outside, where the library
        // stands in front of the gap. Indoors too: the areas must overlap, or the rocks flash by on the threshold.
        var seenFrom = inLine.Append(Area(-30, -1.5f, -9.4f, -8, 4, -1.8f)).ToArray();
        Transform Part(string name) => island.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
        SetApart(Part("MystMountainPrefab"), Area(-23.4f, -.6f, -7, -16.2f, 2.4f, -3.6f), seenFrom).also = island.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("baseFULLIsland-HallwayHole")).Select(t => t.gameObject).ToArray();
        // The library's outer wall comes through the ceiling.
        SetApart(Part("librarybody"), Area(-18.3f, 1.6f, -6.9f, -16.6f, 2.4f, -5.1f), seenFrom);
        var doors = AddDoors(island, solid);
        LineRocketDoor(doors.First(d => d.group == "rocket"), island);
        var elevator = doors.First(d => d.group == "elevator");
        var turning = AddElevator(elevator);
        AddGeneratorHall(island);
        AddClock(doors.First(d => d.group == "clock-bridge"), solid);
        foreach (var d in doors.Where(d => d.group == "clock-bridge")) d.shed = d.parts.Where(p => p.name.EndsWith("-mud")).Select(p => p.GetComponent<MeshRenderer>()).Where(r => r != null && r.enabled).ToArray();
        AddShip(doors.Where(d => d.group == "ship-lift").ToArray(), solid);
        var sea = AddSea();
        // The generator tunnel and the stairs below the dock occupy the same place.
        GameObject[] Named(params string[] names) => island.GetComponentsInChildren<Transform>(true).Concat(solid.GetComponentsInChildren<Transform>(true)).Where(t => names.Any(n => t.name == n || t.name.StartsWith(n + "_"))).Select(t => t.gameObject).ToArray();
        GameObject[] AllBut(params string[] names) => new[] { island, solid }.SelectMany(r => Groups(r.transform)).Where(t => !names.Contains(t.name)).Select(t => t.gameObject).Append(sea).ToArray();
        var caves = new GameObject("UndergroundZones").AddComponent<UndergroundZones>();
        var room = island.GetComponentsInChildren<Transform>(true).First(t => t.name == "MystImagerRm");
        caves.hideOutside = Named("InteriorCollision4Door", "tunnel_stair_partition", "MystGeneratorRm", "MystGenControlRm")
            .Concat(room.GetComponentsInChildren<Renderer>(true).Where(r => r.bounds.max.z < -9.4f).Select(r => r.gameObject)).ToArray();
        caves.zones = new[]
        {
            // Generator hut and its stairs, then everything below, where only the caves themselves are shown.
            new UndergroundZones.Zone { entrance = Area(16.5f, -5.5f, -11.3f, 19.9f, -2.4f, -9.4f), extent = new[] { Area(16.5f, -5.6f, -11.4f, 20.1f, -2.3f, -9.2f), Area(10.9f, -10, -12.6f, 17, -3.5f, -9) }, hideInside = Named("MystImagerRm", "collidefaces", "CliffrockPrefab", "MystGeneratorRm", "MystGenControlRm") },
            new UndergroundZones.Zone { from = 0, sunless = true, closed = true, entrance = Area(-2, -14, -13.5f, 11.2f, -7.2f, -4), extent = new[] { Area(-2, -14, -13.5f, 11.2f, -7.2f, -4), Area(-90, -25, -38, 11.2f, -8, 9) }, hideInside = AllBut("MystGenPassageway", "MystGenControlRm", "MystGeneratorRm"), keep = Named("powerplantbody", "powerbase") },
            // Stairs below the dock, then the round room.
            new UndergroundZones.Zone { entrance = Area(-1.6f, -8.4f, -13, 1.9f, -4.2f, 17.2f), extent = new[] { Area(-1.7f, -8.4f, -13, 2, -4.2f, 17.4f) }, hideInside = Named("MystGenPassageway", "MystGenControlRm", "MystGeneratorRm") },
            new UndergroundZones.Zone { from = 2, sunless = true, closed = true, entrance = Area(-1.1f, -14.5f, -13, 1.4f, -8.2f, 0), extent = new[] { Area(-1.1f, -14.5f, -13, 1.4f, -8.1f, 0), Area(-10.5f, -14.5f, -28, 10.5f, -7.5f, -8.5f) }, hideInside = AllBut("MystImagerRm") },
            // Library and its passage, then tower: the mountain runs straight through them.
            new UndergroundZones.Zone { seesOutside = true, entrance = Area(-29, -1.2f, -9.4f, -8.6f, 2.8f, -2), extent = new[] { Area(-29, -1.2f, -9.4f, -8.6f, 2.8f, -2) }, hideInside = Named("MystMountainPrefab", "baseFULLIsland-HallwayHole") },
            new UndergroundZones.Zone { sunless = true, entrance = Area(-46, -1, -13, -28.9f, 21.5f, 4), extent = new[] { Area(-46, -1, -13, -28.9f, 21.5f, 4) }, hideInside = Named("MystMountainPrefab", "librarybody", "LibraryBodyWork-BackWall", "baseFULLIsland-HallwayHole", "base") },
            // The top of the tower, whose window overlooks the island.
            new UndergroundZones.Zone { from = 5, seesOutside = true, entrance = Area(-46, 21.5f, -13, -28.9f, 33, 4), extent = new[] { Area(-46, 21, -13, -28.9f, 33, 4) }, hideInside = new GameObject[0] },
        };
        AddCandles(island);
        PaintTerrain(island);
        CutFoliage(island);
        caves.sun = AddLights(doors, turning);
        AddTurningTower(turning, island, solid);
        SeparateRooms(island, caves.sun, doors);
        // Without the sun, the lamps set in the tower's floor light the room.
        foreach (var l in GameObject.Find("Lights").GetComponentsInChildren<Light>(true))
            if (l.name.StartsWith("Elevator Base Lights")) { l.intensity = 2.2f; l.range = 5; l.color = new Color(1, .8f, .55f); }
        // The log cabin: its outside walls (woodhut*) are paper-thin and apart from the inside ones.
        KeepLampsInside(island, Area(12.5f, -5, 4.5f, 18.7f, 0, 9.9f), new[] { "woodhut", "Ivy", "Fern", "Hosta", "Grass", "Tree", "Bush", "base", "cliff" });
        AddPlayer();

        var haze = new Color(.70f, .60f, .53f);
        var sky = Asset("Assets/Sky.mat", "Explorer/Hazy Sky");
        sky.SetColor("_Horizon", haze);
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.74f, .69f, .66f);
        RenderSettings.ambientEquatorColor = new Color(.62f, .55f, .50f);
        RenderSettings.ambientGroundColor = new Color(.40f, .34f, .30f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = haze;
        RenderSettings.fogDensity = .0065f;

        var time = caves.sun.gameObject.AddComponent<TimeOfDay>();
        time.sun = caves.sun; time.caves = caves; time.sea = sea.GetComponent<Renderer>();
        Transform Hand(string name) => island.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
        time.hourHand = Hand("ClockHand-Hour"); time.minuteHand = Hand("ClockHand-Minute"); time.clockFront = time.hourHand.forward.x < 0 ? time.hourHand.forward : -time.hourHand.forward; // towards the shore, square to the face
        foreach (var h in new[] { time.hourHand, time.minuteHand }) GameObjectUtility.SetStaticEditorFlags(h.gameObject, 0);

        AddDate(island, time);
        AddPanel(AddChair(island), island, solid);
        AddPlanetarium(island, time);

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Debug.Log("Island: scene ready. Press Play.");
    }

    /// Splits what reaches into an area from the rest of a group, and hides it while the viewer is in one of the others.
    static VisibleInside SetApart(Transform group, Bounds inside, Bounds[] hiddenFrom)
    {
        var parts = new GameObject(group.name + " in the passage").transform;
        int count = 0;
        foreach (var filter in group.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = filter.sharedMesh;
            var points = mesh.vertices.Select(filter.transform.TransformPoint).ToArray();
            Mesh rest = UnityEngine.Object.Instantiate(mesh), part = UnityEngine.Object.Instantiate(mesh);
            int before = count;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var faces = mesh.GetTriangles(s);
                var groups = Enumerable.Range(0, faces.Length / 3).ToLookup(f =>
                {
                    var b = new Bounds(points[faces[f * 3]], Vector3.zero);
                    b.Encapsulate(points[faces[f * 3 + 1]]); b.Encapsulate(points[faces[f * 3 + 2]]);
                    return b.Intersects(inside);
                }, f => new[] { faces[f * 3], faces[f * 3 + 1], faces[f * 3 + 2] });
                count += groups[true].Count();
                part.SetTriangles(groups[true].SelectMany(f => f).ToArray(), s);
                rest.SetTriangles(groups[false].SelectMany(f => f).ToArray(), s);
            }
            if (count == before) continue;
            rest.name = mesh.name; part.name = mesh.name + " in the passage";
            filter.sharedMesh = rest;
            var piece = new GameObject(filter.name + " in the passage", typeof(MeshFilter), typeof(MeshRenderer));
            piece.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
            piece.transform.localScale = filter.transform.lossyScale;
            piece.GetComponent<MeshFilter>().sharedMesh = part;
            EditorUtility.CopySerialized(filter.GetComponent<MeshRenderer>(), piece.GetComponent<MeshRenderer>());
            piece.layer = filter.gameObject.layer;
            piece.transform.SetParent(parts);
        }
        parts.SetParent(group); // hidden along with it
        var hidden = parts.gameObject.AddComponent<VisibleInside>();
        hidden.hide = true;
        hidden.areas = hiddenFrom;
        Debug.Log($"Island: {count} pieces of {parts.name}");
        return hidden;
    }

    [Serializable] class DoorList { public DoorInfo[] doors; }
    [Serializable] class DoorInfo { public string prefix, group; public float[] pivot, endPivot, endRotation; public float seconds; public int carrier; }

    static Door[] AddDoors(GameObject island, GameObject solid)
    {
        var parent = new GameObject("Doors").transform;
        var all = island.GetComponentsInChildren<Transform>(true).Concat(solid.GetComponentsInChildren<Transform>(true)).Where(t => t.name.StartsWith("Door")).ToArray();
        var infos = JsonUtility.FromJson<DoorList>(File.ReadAllText(Dir + "doors.json")).doors;
        var doors = new Door[infos.Length];
        for (int k = 0; k < infos.Length; k++)
        {
            var i = infos[k];
            var d = new GameObject(i.prefix + i.group).AddComponent<Door>();
            d.transform.SetParent(parent);
            d.transform.position = V(i.pivot);
            d.group = i.group;
            d.pivot = V(i.pivot);
            d.endPivot = V(i.endPivot);
            d.endRotation = new Quaternion(i.endRotation[0], i.endRotation[1], i.endRotation[2], i.endRotation[3]);
            d.seconds = i.seconds;
            d.remote = Machines.Contains(i.group);
            doors[k] = d;
            if (i.group == "library-secret") d.keepOpen = new[] { Area(-29, -1, -9.4f, -14.9f, 4, -2), Area(-46, -1, -13, -28.5f, 33, 4) }; // the passage and the tower, not the path that runs along the library
            d.opened = i.group == "library";
            d.parts = all.Where(t => t.name.StartsWith(i.prefix)).ToArray();
            foreach (var p in d.parts) GameObjectUtility.SetStaticEditorFlags(p.gameObject, 0);
            // Only what shows: the solid ones have their origin at the middle of the island, and widening would shift them.
            var slabs = d.parts.Where(p => p.TryGetComponent<Renderer>(out var r) && r.enabled && p.GetComponent<Collider>() == null && !p.name.EndsWith("Emblem"));
            if (i.group == "library") foreach (var p in slabs) Widen(p, Vector3.forward, 1.06f);
            if (i.group == "planetarium") foreach (var p in slabs) { Widen(p, p.right, 1.035f); p.position += p.right * (Vector3.Dot(p.right, p.GetComponent<Renderer>().bounds.center - p.position) > 0 ? -.015f : .015f); } // it hangs by one side
            Debug.Log($"Island: door {i.prefix}{i.group} parts {d.parts.Length} solid {d.parts.Count(p => p.GetComponent<Collider>() != null)}");
        }
        for (int k = 0; k < doors.Length; k++) doors[k].carried = doors.Where((d, n) => infos[n].carrier == k).ToArray();
        return doors;
    }

    /// Some doors stop 1 or 2 cm short of their frame, and what is behind shows there: makes them reach into it.
    static void Widen(Transform door, Vector3 way, float by)
    {
        var across = door.InverseTransformDirection(way);
        door.localScale = Vector3.Scale(door.localScale, Vector3.one + (by - 1) * new Vector3(Mathf.Abs(across.x), Mathf.Abs(across.y), Mathf.Abs(across.z)));
    }

    /// The rocket's door is a single sheet that shows only from outside: lines it with the inner wall, whose plates run on across it.
    static void LineRocketDoor(Door door, GameObject island)
    {
        var sheet = door.parts.First(p => p.GetComponent<MeshRenderer>() != null);
        var wall = island.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r => r.sharedMaterials).First(m => m != null && m.name.StartsWith("RocketWall"));
        var outside = sheet.GetComponent<MeshFilter>().sharedMesh;
        // How the wall's picture is laid out around the doorway, by place in the scene with the door shut.
        Vector4 across = new Vector4(.0083f, .2917f, .0075f, 2.5937f), along = new Vector4(-.0362f, -.0073f, .2626f, 6.2246f);
        var mesh = new Mesh { name = "Rocket door lining" };
        // The door hangs 2 cm too high, and daylight shows below it: the lining's lower edge goes on along the curve, into the frame.
        float bottom = outside.vertices.Min(v => sheet.TransformPoint(v).y);
        var points = outside.vertices.Select(v => sheet.TransformPoint(v)).Select(at => at.y < bottom + .1f ? at + new Vector3(-.035f, -.05f, 0) : at).ToArray();
        mesh.SetVertices(points.Select(at => sheet.InverseTransformPoint(at)).ToArray());
        mesh.SetNormals(outside.normals.Select(n => -n).ToArray());
        mesh.SetUVs(0, points.Select(at =>
        {
            var place = new Vector4(at.x, at.y, at.z, 1);
            return new Vector2(Vector4.Dot(across, place), 1 - Vector4.Dot(along, place)); // the extracted files count from the top
        }).ToArray());
        mesh.SetTriangles(outside.triangles.Reverse().ToArray(), 0);
        mesh.RecalculateTangents();
        var lining = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
        lining.layer = sheet.gameObject.layer;
        lining.GetComponent<MeshFilter>().sharedMesh = mesh;
        lining.GetComponent<MeshRenderer>().sharedMaterial = wall;
        lining.transform.SetParent(sheet, false); // moves along
    }

    /// Moved like doors, but worked from elsewhere.
    static readonly string[] Machines = { "elevator", "ship-lift", "clock-bridge" };

    /// The elevator of the tower, and the two ladders above.
    /// Returns what turns with the top of the tower.
    static System.Collections.Generic.List<Transform> AddElevator(Door cabin)
    {
        var e = cabin.gameObject.AddComponent<Elevator>();
        e.cabin = cabin;
        e.doors = "elevator-door";
        e.button = cabin.parts.First(p => p.name.EndsWith("my_tower_bottun01"));
        // The mesh may have its origin elsewhere: the button is where it shows.
        var spot = new GameObject("Button").transform;
        spot.SetParent(e.transform);
        spot.position = e.button.GetComponent<Renderer>().bounds.center;
        e.button = spot;
        cabin.parts = cabin.parts.Append(spot).ToArray();
        var call = new Vector3(-34.9f, 1.2f, -4.1f);
        e.calls = new[] { call, call + cabin.endPivot - cabin.pivot }.Select(at =>
        {
            var t = new GameObject("Call").transform;
            t.SetParent(e.transform);
            t.position = at;
            return t;
        }).ToArray();
        // One could fall into the shaft from the step of a floor the cabin has left.
        Collider Barrier(Transform floor)
        {
            var b = new GameObject("Shaft barrier").AddComponent<BoxCollider>();
            b.transform.SetParent(e.transform);
            b.transform.position = new Vector3(-35.78f, floor.position.y, -4.2f);
            b.size = new Vector3(.04f, 3, 1.8f);
            return b;
        }
        cabin.away = new[] { Barrier(e.calls[0]) };
        cabin.away[0].enabled = false; // the cabin starts below
        cabin.barriers = new[] { Barrier(e.calls[1]) };
        var book = AddLadder("Ladder to the book", new Vector3(-33, 19.2f, -3.85f), new Vector3(-33, 24.2f, -3.85f), new Vector3(-31.2f, 24.2f, -3.7f));
        var key = AddLadder("Ladder to the key", new Vector3(-40.9f, 19.2f, -4.55f), new Vector3(-40.9f, 24.2f, -4.55f), new Vector3(-42.8f, 24.2f, -4.7f));
        return new System.Collections.Generic.List<Transform> { book, key };
    }

    /// The map in the library turns the top of the tower towards a landmark of the island.
    static void AddTurningTower(System.Collections.Generic.List<Transform> turning, GameObject island, GameObject solid)
    {
        turning.AddRange(new[] { island, solid }.SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.name.StartsWith("Turning:")));
        var tower = new GameObject("Map turning the tower").AddComponent<TurningTower>();
        tower.transform.position = new Vector3(-9, .5f, -7.6f);
        tower.parts = turning.ToArray();
        tower.centre = new Vector3(-36.96f, 0, -4.23f);
        tower.outside = island.GetComponentsInChildren<Transform>(true).First(t => t.name == "towerlotat");
        foreach (var t in turning.Append(tower.outside)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        // The room's beams and ceiling only meet the column at the angle they were made for.
        var beams = island.GetComponentsInChildren<MeshRenderer>(true).First(r => r.name == "Turning:my_tower_borderobj02");
        AddRing("Collar of the column", beams.transform.parent, tower.centre, 1.5f, 2.35f, 25.84f, 26.26f, beams.sharedMaterial);
        AddRing("Dark above the ceiling", beams.transform.parent, tower.centre, 1.2f, 3.1f, 28.33f, 28.36f, Plain("Assets/TowerInside.mat", new Color(.045f, .035f, .03f)));
        // The dark inside, seen through the windows: the walls only show from outside.
        var dark = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        dark.name = "Tower inside";
        UnityEngine.Object.DestroyImmediate(dark.GetComponent<Collider>());
        dark.transform.position = new Vector3(tower.outside.position.x, 13.54f, tower.outside.position.z);
        dark.transform.localScale = new Vector3(3.2f, 1.04f, 3.2f); // up to the roof
        dark.transform.SetParent(tower.outside, true);
        var shade = dark.GetComponent<MeshRenderer>();
        shade.sharedMaterial = Plain("Assets/TowerInside.mat", new Color(.045f, .035f, .03f));
        shade.shadowCastingMode = ShadowCastingMode.Off;
        const float start = 84.75f; // where the narrow window looks at first, clockwise from north
        Transform Library(string name) => island.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
        Vector3 Middle(string name) => Library(name).GetComponent<Renderer>().bounds.center;
        var map = Library("my_library_map").GetComponent<Renderer>().bounds;
        tower.mapEast = new Vector3(map.size.x, 0, map.size.z).normalized;
        tower.mapFront = new Vector3(-tower.mapEast.z, 0, tower.mapEast.x);
        var spot = Middle("my_library_map_circle");
        tower.mapCentre = spot + tower.mapFront * .012f;
        const float margin = .02f;
        float west = Vector3.Dot(map.min - spot, tower.mapEast), east = Vector3.Dot(map.max - spot, tower.mapEast);
        tower.mapArea = Rect.MinMaxRect(west + margin, map.min.y - spot.y + margin, east - margin, map.max.y - spot.y - margin);
        // The map has a faint line for each landmark: the red one comes over it.
        float Drawn(string name)
        {
            var d = Middle(name) - spot;
            return Mathf.Atan2(Vector3.Dot(d, tower.mapEast), -d.y) * Mathf.Rad2Deg;
        }
        float Turn(Vector3 eye, Vector3 at) => Mathf.DeltaAngle(start, Mathf.Atan2(at.x - eye.x, at.z - eye.z) * Mathf.Rad2Deg);
        TurningTower.Aim Aim(string name, float x, float z, string drawn) => new TurningTower.Aim { landmark = name, inside = Turn(tower.centre, new Vector3(x, 0, z)), outside = Turn(tower.outside.position, new Vector3(x, 0, z)), onMap = Drawn(drawn) };
        tower.aims = new[]
        {
            Aim("the ship", -4.6f, 23.5f, "my_library_maphandle02"), Aim("the log cabin", 15.6f, 7.2f, "my_library_maphandle03"),
            Aim("the rocket", -27.7f, -27.5f, "my_library_maphandle04"), Aim("the great gears", -29.5f, 17, "my_library_maphandle01"),
        };
        tower.now = new TurningTower.Aim { onMap = start };
        var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
        line.name = "Tower direction";
        UnityEngine.Object.DestroyImmediate(line.GetComponent<Collider>());
        var paint = line.GetComponent<MeshRenderer>();
        paint.sharedMaterial = Plain("Assets/MapLine.mat", new Color(.85f, .05f, .03f));
        paint.shadowCastingMode = ShadowCastingMode.Off;
        tower.line = line.transform;
        tower.DrawLine(start);
        line.transform.SetParent(Library("my_library_map").parent, true);
        Debug.Log($"Island: {turning.Count} parts turn with the tower: " + string.Join(", ", tower.aims.Select(a => $"{a.landmark} {a.inside:F0}/{a.outside:F0}/{a.onMap:F0}")));
    }

    /// A flat ring around a vertical axis.
    static void AddRing(string name, Transform parent, Vector3 centre, float inner, float outer, float low, float high, Material material)
    {
        const int sides = 48;
        var points = new System.Collections.Generic.List<Vector3>();
        var uv = new System.Collections.Generic.List<Vector2>();
        var faces = new System.Collections.Generic.List<int>();
        var outline = new[] { (inner, low), (outer, low), (outer, high), (inner, high) }; // each side has its own points, for sharp edges
        for (int s = 0; s < 4; s++)
        {
            var (a, b) = (outline[s], outline[(s + 1) % 4]);
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * 2 * Mathf.PI / sides;
                foreach (var (r, y) in new[] { a, b })
                {
                    points.Add(new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r));
                    uv.Add(new Vector2(angle * outer, r + y));
                }
                if (i == sides) continue;
                int k = points.Count - 2;
                faces.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 });
            }
        }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(points);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(faces, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        var ring = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        ring.GetComponent<MeshFilter>().sharedMesh = mesh;
        ring.GetComponent<MeshRenderer>().sharedMaterial = material;
        ring.transform.position = new Vector3(centre.x, 0, centre.z);
        ring.transform.SetParent(parent, true);
    }

    /// The chandelier of the library: a flame and a halo on each candle, in place of the game's fixed pictures.
    static void AddCandles(GameObject island)
    {
        var parts = island.GetComponentsInChildren<MeshRenderer>(true);
        var flames = parts.Where(r => r.name.StartsWith("CandleFlame")).ToArray();
        var halos = parts.Where(r => r.name.StartsWith("candlefire")).ToArray();
        var candles = new GameObject("Candles").AddComponent<FacesPlayer>();
        candles.transform.SetParent(flames[0].transform.parent, true);
        Material Glow(string path, Renderer like, Color color)
        {
            var m = Asset(path, "Explorer/Glow");
            m.mainTexture = like.sharedMaterial.GetTexture("baseColorTexture");
            m.color = color;
            EditorUtility.SetDirty(m);
            return m;
        }
        var flame = Glow("Assets/Foliage/CandleFlame.mat", flames[0], new Color(1, .93f, .8f));
        var halo = Glow("Assets/Foliage/CandleHalo.mat", halos[0], new Color(1, .8f, .55f, .6f));
        Transform Picture(string name, Material m, Vector3 at, float width, float height)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.position = at;
            q.transform.localScale = new Vector3(width, height, 1);
            q.transform.SetParent(candles.transform, true);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return q.transform;
        }
        candles.upright = flames.Select(f => Picture("Flame", flame, f.bounds.center, .066f, .034f)).ToArray();
        candles.full = flames.Select(f => Picture("Halo", halo, f.bounds.center, .28f, .28f)).ToArray();
        foreach (var r in flames.Concat(halos)) r.enabled = false;
        candles.Face(new Vector3(-9, .5f, -5.4f));
    }

    /// The planetarium's chair, leaning back under the display.
    static Seat AddChair(GameObject island)
    {
        var s = new GameObject("Planetarium chair").AddComponent<Seat>();
        s.shape = island.GetComponentsInChildren<MeshRenderer>(true).First(r => r.name == "chair" && r.transform.parent.name == "MystPlanetarium").bounds;
        s.transform.position = s.shape.center;
        s.over = new Vector3(-12.05f, 1.2f, 6.75f);
        s.eyes = new Vector3(-12.05f, 1, 7.56f);
        s.heading = 180;
        s.pitch = -72;
        return s;
    }

    /// The panel over the chair, which hides the best of the sky: hinged where its joint meets the arm, it tips up and over until it is seen edge on from the chair.
    static void AddPanel(Seat seat, GameObject island, GameObject solid)
    {
        bool Belongs(Transform t) => t.parent != null && t.parent.name == "MystPlanetarium" && !t.name.StartsWith("panel_base") && !t.name.StartsWith("light_off")
            && (t.name.StartsWith("panel") || t.name.StartsWith("mozi_") || t.name.StartsWith("apanel") || t.name == "moniter_off" || t.name.Contains("_slider") || t.name.EndsWith("_sw"));
        var p = new GameObject("Planetarium panel").AddComponent<ChairPanel>();
        p.seat = seat;
        p.group = "planetarium-panel";
        p.pivot = p.endPivot = p.transform.position = new Vector3(-12.64f, 1.475f, 7.615f);
        p.endRotation = Quaternion.Euler(0, 0, 132);
        p.seconds = 2;
        p.face = new Bounds(new Vector3(-12.05f, 1.37f, 7.615f), new Vector3(.8f, .2f, .58f));
        p.parts = new[] { island, solid }.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Where(Belongs)
            .Concat(GameObject.Find("Lights").GetComponentsInChildren<Light>(true).Where(l => l.name == "panellight real" && Mathf.Abs(l.transform.position.y - 1.3f) < .05f && Vector3.Distance(l.transform.position, p.face.center) < 1).Select(l => l.transform)).ToArray();
        foreach (var t in p.parts) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        Debug.Log($"Island: planetarium panel, {p.parts.Length} parts, solid {p.parts.Count(t => t.GetComponent<Collider>() != null)}, lamps {p.parts.Count(t => t.GetComponent<Light>() != null)}");
    }

    /// The switch by the planetarium's door, with what it puts out, and the stars.
    static void AddPlanetarium(GameObject island, TimeOfDay time)
    {
        const int room = 1 << 13; // see SeparateRooms
        var parts = island.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.transform.parent.name == "MystPlanetarium" && r.enabled).ToArray();
        var p = new GameObject("Planetarium").AddComponent<Planetarium>();
        p.time = time;
        p.transform.position = parts.First(r => r.name == "light_off_sw").bounds.center;
        p.dome = parts.First(r => r.name == "dome");
        p.middle = new Vector3(p.dome.bounds.center.x, 1.3f, p.dome.bounds.center.z);
        p.lights = UnityEngine.Object.FindFirstObjectByType<NearestLights>();
        p.date = UnityEngine.Object.FindFirstObjectByType<DateDisplay>();
        p.lamps = p.lights.GetComponentsInChildren<Light>(true).Where(l => (l.cullingMask & room) != 0 && l.name != "offlightbuttonlight"
            && new Vector2(l.transform.position.x - p.middle.x, l.transform.position.z - p.middle.z).magnitude < p.radius && Mathf.Abs(l.transform.position.y - p.middle.y) < 3).ToArray();
        var glows = parts.Where(r => r.name.StartsWith("panelfouthlight") || r.name.StartsWith("7pole_light_lens"))
            .SelectMany(r => Enumerable.Range(0, r.sharedMaterials.Length).Where(i => r.sharedMaterials[i].HasProperty("emissiveFactor") && r.sharedMaterials[i].GetColor("emissiveFactor").maxColorComponent > 0).Select(i => (r, i))).ToArray();
        p.glows = glows.Select(g => (Renderer)g.r).ToArray();
        p.glowParts = glows.Select(g => g.i).ToArray();
        p.beams = parts.Where(r => r.name.StartsWith("7light")).ToArray();
        foreach (var r in p.glows.Concat(p.beams).Append(p.dome)) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
        p.stars = AddStars(p.dome, p.middle);
        Debug.Log($"Island: planetarium, {p.lamps.Length} lamps, {p.glows.Length} glows, {p.beams.Length} beams");
    }

    /// Scattered evenly over the dome, just inside it, and turned to the middle of the room. About as many as the game shows at a time.
    static MeshRenderer AddStars(MeshRenderer dome, Vector3 middle)
    {
        const int count = 1400;
        var shape = dome.GetComponent<MeshFilter>().sharedMesh;
        var spots = shape.vertices.Select(v => dome.transform.TransformPoint(v)).ToArray();
        var faces = shape.triangles;
        var areas = new float[faces.Length / 3];
        for (int i = 0; i < areas.Length; i++)
            areas[i] = (i > 0 ? areas[i - 1] : 0) + Vector3.Cross(spots[faces[i * 3 + 1]] - spots[faces[i * 3]], spots[faces[i * 3 + 2]] - spots[faces[i * 3]]).magnitude;
        var random = new System.Random(1993); // the same sky each time
        float R() => (float)random.NextDouble();
        var points = new System.Collections.Generic.List<Vector3>();
        var corners = new System.Collections.Generic.List<Vector2>();
        var paces = new System.Collections.Generic.List<Vector2>();
        var colors = new System.Collections.Generic.List<Color>();
        var quads = new System.Collections.Generic.List<int>();
        for (int n = 0; n < count; n++)
        {
            float pick = R() * areas[^1];
            int f = Array.FindIndex(areas, a => a >= pick) * 3;
            float u = R(), v = R();
            if (u + v > 1) (u, v) = (1 - u, 1 - v);
            var at = spots[faces[f]] + u * (spots[faces[f + 1]] - spots[faces[f]]) + v * (spots[faces[f + 2]] - spots[faces[f]]);
            var turned = Quaternion.LookRotation(middle - at);
            at += turned * Vector3.forward * .05f;
            float rare = Mathf.Pow(R(), 5), half = Mathf.Lerp(.009f, .034f, rare);
            var color = Color.Lerp(new Color(.72f, .82f, 1), new Color(1, .88f, .74f), R()) * Mathf.Lerp(.45f, 1.3f, Mathf.Max(rare, R() * .6f));
            var pace = new Vector2(R(), Mathf.Lerp(20, 50, R()));
            foreach (int c in new[] { 0, 1, 2, 2, 1, 3 }) quads.Add(points.Count + c);
            foreach (var corner in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
            {
                points.Add(at + turned * (Vector3)(corner * half));
                corners.Add(corner); paces.Add(pace); colors.Add(color);
            }
        }
        var mesh = new Mesh { name = "Stars" };
        mesh.SetVertices(points); mesh.SetUVs(0, corners); mesh.SetUVs(1, paces); mesh.SetColors(colors);
        mesh.SetTriangles(quads, 0);
        var stars = new GameObject("Stars", typeof(MeshFilter), typeof(MeshRenderer)).GetComponent<MeshRenderer>();
        stars.GetComponent<MeshFilter>().sharedMesh = mesh;
        stars.sharedMaterial = Asset("Assets/Stars.mat", "Explorer/Stars");
        stars.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        stars.enabled = false;
        stars.transform.SetParent(dome.transform.parent, true);
        return stars;
    }

    static void AddDate(GameObject island, TimeOfDay time)
    {
        var parts = island.GetComponentsInChildren<MeshRenderer>(true);
        Renderer Part(string name) => parts.First(r => r.name == "mozi_" + name);
        Renderer[] Parts(params string[] names) => names.Select(Part).ToArray();
        Texture2D Picture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}textures/date_{name}.png");
        var d = new GameObject("Planetarium date").AddComponent<DateDisplay>();
        d.time = time;
        d.month = Part("kisetsu"); d.half = Part("am_pm");
        d.day = Parts("day", "day2"); d.year = Parts("year01", "year02", "year03", "year04");
        d.hour = Parts("hour01", "hour02"); d.minute = Parts("minute01", "minute02");
        d.marks = Parts("piriod", "piriod02");
        d.months = "jan feb mar apr may jun jul aug sep oct nov dec".Split(' ').Select(Picture).ToArray();
        d.digits = Enumerable.Range(0, 10).Select(i => Picture("number" + i)).ToArray();
        d.halves = new[] { Picture("am"), Picture("pm") };
        foreach (var r in d.day.Concat(d.year).Concat(d.hour).Concat(d.minute).Append(d.month).Append(d.half)) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
    }

    /// The sunken ship: raised from the dock, or from its model in the garden's pool.
    static void AddShip(Door[] ship, GameObject solid)
    {
        foreach (var c in Solids(solid, "ShipBowRipples", "ShipBurble")) UnityEngine.Object.DestroyImmediate(c); // one could walk on them
        ship[0].barriers = Solids(solid, "colli_to_ship");
        ship[0].footing = Solids(solid, "collishipbridge");
        foreach (var c in ship[0].footing) c.enabled = false;
        foreach (var at in new[] { new Vector3(-6.6f, -4.4f, 19.2f), new Vector3(5, -.3f, -3.8f) }) AddHandle("ship-lift", at, "raise the ship", "sink the ship");
    }

    /// The generator hall is only seen through the control room's window: close its open end with rock around that window, and glaze it.
    static void AddGeneratorHall(GameObject island)
    {
        var parts = island.GetComponentsInChildren<Renderer>(true);
        var hall = parts.First(p => p.name == "tunnel01").transform.parent;
        Vector3 a = new Vector3(-3.10f, 0, -9.96f), b = new Vector3(-3.68f, 0, -7.91f), along = (b - a).normalized, outward = Vector3.Cross(along, Vector3.up).normalized;
        if (outward.x > 0) outward = -outward;
        float width = Vector3.Distance(a, b), sill = -12.25f, lintel = -11.21f, ground = -24.19f;

        // A grid of rock, finer than its bumps, with lines along the window's edges.
        float[] Lines(float from, float to, params float[] fixedOnes) => Enumerable.Range(0, (int)((to - from) / .7f) + 1).Select(i => from + i * .7f).Where(v => fixedOnes.All(f => Mathf.Abs(f - v) > .3f)).Concat(fixedOnes).OrderBy(v => v).ToArray();
        float[] us = Lines(-20, 22, 0, width), vs = Lines(ground - .5f, -4, sill, lintel);
        var points = new System.Collections.Generic.List<Vector3>();
        var uv = new System.Collections.Generic.List<Vector2>();
        foreach (var v in vs)
            foreach (var u in us)
            {
                // Flat around the window.
                float aside = Mathf.Max(Mathf.Abs(u - width / 2) - width / 2, 0), above = Mathf.Max(v - lintel, 0);
                float bump = Mathf.PerlinNoise(u * .35f + 40, v * .35f + 40) * 1.6f * Mathf.Clamp01(Mathf.Max(aside, above) / 2);
                points.Add(a + along * u + Vector3.up * v + outward * (.06f + bump));
                uv.Add(new Vector2(u, v) / 17);
            }
        var faces = new System.Collections.Generic.List<int>();
        for (int j = 0; j + 1 < vs.Length; j++)
            for (int i = 0; i + 1 < us.Length; i++)
            {
                if (us[i] > -.01f && us[i + 1] < width + .01f && vs[j] > sill - .01f && vs[j + 1] < lintel + .01f) continue;
                int k = j * us.Length + i, l = k + us.Length;
                faces.AddRange(new[] { k, k + 1, l, l, k + 1, l + 1 });
            }
        if (Vector3.Dot(Vector3.Cross(points[faces[1]] - points[faces[0]], points[faces[2]] - points[faces[0]]), outward) < 0) faces.Reverse();
        var mesh = new Mesh { name = "Generator hall end" };
        mesh.SetVertices(points);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(faces, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        var wall = new GameObject("Generator hall end", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
        wall.GetComponent<MeshFilter>().sharedMesh = wall.GetComponent<MeshCollider>().sharedMesh = mesh;
        wall.GetComponent<MeshRenderer>().sharedMaterial = parts.First(p => p.name == "tunnel01").sharedMaterial;
        wall.transform.SetParent(hall, true);

        // The opening's edges, from the rock back to the window's frame: one saw between the two.
        var rim = new System.Collections.Generic.List<Vector3>();
        var rimFaces = new System.Collections.Generic.List<int>();
        Vector3 At(float u, float v, float depth) => a + along * u + Vector3.up * v + outward * depth;
        const float over = .03f; // how far it covers the frame, whose edges are uneven
        var corners = new[] { (0f, sill), (width, sill), (width, lintel), (0f, lintel) };
        var inner = new[] { (over, sill + over), (width - over, sill + over), (width - over, lintel - over), (over, lintel - over) };
        for (int i = 0; i < 4; i++)
        {
            int j = (i + 1) % 4;
            void Quad(Vector3 p, Vector3 q, Vector3 r, Vector3 s)
            {
                int k = rim.Count;
                rim.AddRange(new[] { p, q, r, s, p, q, r, s }); // both sides
                rimFaces.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3, k + 4, k + 6, k + 5, k + 4, k + 7, k + 6 });
            }
            Quad(At(corners[i].Item1, corners[i].Item2, .06f), At(corners[j].Item1, corners[j].Item2, .06f), At(inner[j].Item1, inner[j].Item2, .06f), At(inner[i].Item1, inner[i].Item2, .06f));
            Quad(At(inner[i].Item1, inner[i].Item2, .06f), At(inner[j].Item1, inner[j].Item2, .06f), At(inner[j].Item1, inner[j].Item2, -.04f), At(inner[i].Item1, inner[i].Item2, -.04f));
        }
        var edge = new Mesh { name = "Generator window edge" };
        edge.SetVertices(rim);
        edge.SetTriangles(rimFaces, 0);
        edge.RecalculateNormals();
        var border = new GameObject("Generator window edge", typeof(MeshFilter), typeof(MeshRenderer));
        border.GetComponent<MeshFilter>().sharedMesh = edge;
        border.GetComponent<MeshRenderer>().sharedMaterial = parts.First(p => p.name == "over_pype01").sharedMaterial;
        border.transform.SetParent(hall, true);

        // The game's own pane is all but invisible.
        var pane = parts.First(p => p.name == "glass" && p.sharedMaterial.name == "MystGenControlRm-glass");
        pane.sharedMaterial = Asset("Assets/Glass.mat", "Explorer/Glass");
        pane.gameObject.AddComponent<MeshCollider>().sharedMesh = pane.GetComponent<MeshFilter>().sharedMesh;
    }

    /// The clock tower: its bridge of gears rises out of the water, at the red button on the shore.
    static void AddClock(Door bridge, GameObject solid)
    {
        bridge.footing = Solids(solid, "collidefacesGearBridge");
        foreach (var c in bridge.footing) c.enabled = false;
        bridge.barriers = Solids(solid, "colli_to_clocktower");
        // The game moved the player in and out by itself.
        foreach (var c in Solids(solid, "EmptyBlocker-clock_to_myst", "EmptyBlocker-toClock", "clockdoorBlocker")) UnityEngine.Object.DestroyImmediate(c);
        AddHandle("clock-bridge", new Vector3(33.43f, -6.3f, 3.98f), "raise the bridge", "lower the bridge");
    }

    static Collider[] Solids(GameObject solid, params string[] names)
    {
        var found = solid.GetComponentsInChildren<Collider>(true).Where(c => names.Contains(c.name)).ToArray();
        Debug.Log($"Island: solids {string.Join(" ", names)} {found.Length}");
        return found;
    }

    static void AddHandle(string group, Vector3 at, string on, string off)
    {
        var h = new GameObject("Handle " + group).AddComponent<Handle>();
        h.transform.position = at;
        h.group = group; h.on = on; h.off = off;
    }

    static Transform AddLadder(string name, params Vector3[] path)
    {
        var l = new GameObject(name).AddComponent<Ladder>();
        l.transform.position = path[0];
        l.path = path.Select(p => p - path[0]).ToArray();
        return l.transform;
    }

    [Serializable] class TerrainInfo { public string material; public float[] tiling; public float heightWeight, paintWeight, sharpness; }

    static void PaintTerrain(GameObject island)
    {
        var info = JsonUtility.FromJson<TerrainInfo>(File.ReadAllText(Dir + "terrain.json"));
        const string path = "Assets/Terrain.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Explorer/Terrain Blend")), path);
        for (int i = 1; i <= 4; i++)
        {
            m.SetTexture("_Layer" + i, AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}textures/terrain_{i}.png"));
            m.SetTexture("_Normal" + i, AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}textures/terrain_{i}_n.png"));
        }
        m.SetTexture("_Heights", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "textures/terrain_heights_lin.png"));
        m.SetVector("_Tiling", new Vector4(info.tiling[0], info.tiling[1], info.tiling[2], info.tiling[3]));
        m.SetFloat("_HeightWeight", info.heightWeight);
        m.SetFloat("_PaintWeight", info.paintWeight);
        m.SetFloat("_Sharpness", info.sharpness);
        int count = 0;
        foreach (var r in island.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mats = r.sharedMaterials;
            if (!mats.Any(x => x != null && x.name == info.material)) continue;
            r.sharedMaterials = mats.Select(x => x != null && x.name == info.material ? m : x).ToArray();
            count++;
        }
        Debug.Log($"Island: terrain material on {count} objects.");
    }

    /// Leaves get a material whose shadow follows their outline; glows and glass cast none.
    static void CutFoliage(GameObject island)
    {
        var made = new System.Collections.Generic.Dictionary<Material, Material>();
        int leaves = 0, clear = 0;
        foreach (var r in island.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mats = r.sharedMaterials;
            if (mats.All(m => m != null && m.renderQueue >= 2900)) { r.shadowCastingMode = ShadowCastingMode.Off; clear++; }
            if (!mats.Any(m => m != null && m.IsKeywordEnabled("_ALPHATEST_ON"))) continue;
            r.sharedMaterials = mats.Select(m => m != null && m.IsKeywordEnabled("_ALPHATEST_ON") ? Leaf(m) : m).ToArray();
            leaves++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Island: {made.Count} foliage materials on {leaves} objects, {clear} transparent objects without shadow.");

        Material Leaf(Material m)
        {
            if (made.TryGetValue(m, out var leaf)) return leaf;
            var name = string.Concat(m.name.Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '_'));
            if (made.Values.Any(x => x.name == name)) name += "_" + made.Count;
            leaf = Asset($"Assets/Foliage/{name}.mat", "Explorer/Foliage");
            leaf.SetTexture("_MainTex", m.GetTexture("baseColorTexture"));
            leaf.SetTextureScale("_MainTex", m.GetTextureScale("baseColorTexture"));
            leaf.SetTextureOffset("_MainTex", m.GetTextureOffset("baseColorTexture"));
            leaf.SetTexture("_BumpMap", m.GetTexture("normalTexture"));
            leaf.SetColor("_Color", m.GetColor("baseColorFactor"));
            leaf.SetFloat("_Cutoff", m.GetFloat("alphaCutoff"));
            leaf.SetFloat("_Glossiness", 1 - m.GetFloat("roughnessFactor"));
            EditorUtility.SetDirty(leaf);
            return made[m] = leaf;
        }
    }

    /// The scene's object groups: the last level above the individual objects.
    static System.Collections.Generic.IEnumerable<Transform> Groups(Transform root) => root.GetComponentsInChildren<Transform>(true).Where(t => t.childCount > 0 && t.GetComponent<MeshFilter>() == null && Enumerable.Range(0, t.childCount).Any(i => t.GetChild(i).GetComponent<MeshFilter>() != null));

    static Bounds Area(float x0, float y0, float z0, float x1, float y1, float z1)
    {
        var b = new Bounds();
        b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
        return b;
    }

    /// Lamps ignore walls: those of this room light only what is in it, not the outside of its walls nor the garden.
    static void KeepLampsInside(GameObject island, Bounds room, string[] outside)
    {
        const int layer = 8;
        int things = 0, lamps = 0;
        foreach (var r in island.GetComponentsInChildren<MeshRenderer>(true))
            if (room.Contains(r.bounds.center) && r.bounds.size.magnitude < 12 && !outside.Any(n => r.name.StartsWith(n, System.StringComparison.OrdinalIgnoreCase))) { r.gameObject.layer = layer; things++; }
        foreach (var l in GameObject.Find("Lights").GetComponentsInChildren<Light>(true))
            if (room.Contains(l.transform.position)) { l.cullingMask = 1 << layer; lamps++; }
        Debug.Log($"Island: {lamps} lamps kept inside a room, lighting {things} objects.");
    }

    /// Lamps and the sun ignore walls. Each closed room gets a layer, and each lamp lights only the layers of the rooms it belongs to.
    static void SeparateRooms(GameObject island, Light sun, Door[] doors)
    {
        const int cabin = 1 << 8, tower = 1 << 9, round = 1 << 10, generator = 1 << 11, library = 1 << 12, planetarium = 1 << 13, ship = 1 << 14, clock = 1 << 15, frontDoor = 1 << 16, all = ~0;
        var rooms = new (string group, int layer)[] { ("MystTower", 9), ("MystLibraryPassage", 9), ("MystImagerRm", 10), ("MystGenControlRm", 11), ("MystGeneratorRm", 11), ("MystGenPassageway", 11), ("MystLibrary", 12), ("MystFireplace", 12), ("MystPlanetarium", 13), ("MystShipCabin", 14), ("MystClocktower", 15) };
        var openings = new System.Collections.Generic.HashSet<Transform>(doors.Where(d => !d.remote && d.group != "elevator-door").SelectMany(d => d.parts));
        foreach (var (group, layer) in rooms)
            foreach (var r in island.GetComponentsInChildren<Transform>(true).First(t => t.name == group).GetComponentsInChildren<Renderer>(true))
            {
                if (openings.Contains(r.transform)) continue; // seen from both sides
                var c = r.bounds.center;
                if (layer == 10 && (c.y > -6.5f || c.z > 6)) continue; // the entrance on the dock
                r.gameObject.layer = layer;
            }
        // Front doors get the sun and the lamps indoors; the library's bookcase is all indoors.
        foreach (var d in doors.Where(d => d.group is "library" or "library-secret" or "planetarium"))
            foreach (var p in d.parts) p.gameObject.layer = d.group == "library-secret" ? 12 : 16;
        sun.cullingMask = ~(cabin | tower | round | generator | library | planetarium | ship | clock);
        foreach (var (lamp, group) in lampGroups)
            lamp.cullingMask = group switch
            {
                "MystTower" or "MystLibraryPassage" => tower | library,
                "MystLibrary" when lamp.name.StartsWith("outdoor") => all & ~(round | generator), // under the porch
                "MystLibrary" or "MystFireplace" => library | frontDoor | tower, // not the marble outside
                "MystPlanetarium" => planetarium | frontDoor,
                "MystImagerRm" => lamp.transform.position.y < -6 ? round : all & ~(tower | generator),
                "MystGenControlRm" or "MystGeneratorRm" => generator,
                "MystGenPassageway" => all & ~(tower | round),
                "MystShipCabin" => ship,
                "MystClocktower" => clock,
                _ => all & ~(tower | round | generator | ship | clock),
            };
    }

    static readonly System.Collections.Generic.List<(Light, string)> lampGroups = new System.Collections.Generic.List<(Light, string)>();

    static Light AddLights(Door[] doors, System.Collections.Generic.List<Transform> turning)
    {
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.33f;
        sun.color = new Color(1, .83f, .62f);
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(30, 215, 0);
        RenderSettings.sun = sun;

        lampGroups.Clear();
        var parent = new GameObject("Lights").AddComponent<NearestLights>().transform;
        foreach (var i in JsonUtility.FromJson<LightList>(File.ReadAllText(Dir + "lights.json")).lights)
        {
            var l = new GameObject(i.name).AddComponent<Light>();
            l.transform.SetParent(parent);
            l.transform.position = V(i.position);
            var f = V(i.forward);
            if (f.sqrMagnitude > 1e-6f) l.transform.rotation = Quaternion.LookRotation(f);
            l.type = i.type == 0 ? LightType.Spot : LightType.Point;
            l.color = new Color(i.color[0], i.color[1], i.color[2]);
            l.intensity = i.intensity > 2 ? 2 + (i.intensity - 2) * .1f : i.intensity; // up to 8 in the game, which would burn out here: Unity raises it to the power 2.2
            l.range = i.range;
            if (i.type == 0) l.spotAngle = i.spotAngle;
            lampGroups.Add((l, i.group));
            if (i.door >= 0) doors[i.door].parts = doors[i.door].parts.Append(l.transform).ToArray();
            else if (i.turns) turning.Add(l.transform);
        }
        return sun;
    }

    static GameObject AddSea()
    {
        var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
        sea.name = "Sea";
        sea.transform.position = new Vector3(0, SeaLevel, 0);
        sea.transform.localScale = new Vector3(200, 1, 200);
        UnityEngine.Object.DestroyImmediate(sea.GetComponent<Collider>());
        var r = sea.GetComponent<MeshRenderer>();
        r.sharedMaterial = Asset("Assets/Water.mat", "Explorer/Water");
        r.shadowCastingMode = ShadowCastingMode.Off;
        return sea;
    }

    static Material Asset(string path, string shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find(shader)), path);
        return m;
    }

    /// One colour, whatever the light.
    static Material Plain(string path, Color color)
    {
        var m = Asset(path, "Unlit/Color");
        m.color = color;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void AddPlayer()
    {
        // Original start position, raised slightly so the capsule starts above the dock collider (y = -6.23). The low capsule is the game's own.
        var player = new GameObject("Player") { tag = "Player" };
        player.transform.position = new Vector3(.13f, -5.1f, 17.32f);
        var c = player.AddComponent<CharacterController>();
        c.height = 1.02f; c.radius = .3f; c.center = new Vector3(0, -.47f, 0);
        c.stepOffset = .4f; c.slopeLimit = 60; c.skinWidth = .03f;
        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.gameObject.AddComponent<AudioListener>();
        cam.transform.SetParent(player.transform, false);
        cam.transform.localPosition = new Vector3(0, .76f, 0); // eyes 1.74 m above the ground, as in the game
        cam.nearClipPlane = .05f; cam.farClipPlane = 1500; cam.fieldOfView = 65;
        player.AddComponent<ExplorerController>().view = cam.transform;
    }

    static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);
}

/// Import settings for the exported textures.
class IslandTextures : AssetPostprocessor
{
    public override uint GetVersion() => 2; // raise it to import the textures again

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Island/textures/")) return;
        var t = (TextureImporter)assetImporter;
        // Not as TextureImporterType.NormalMap: Unity then moves the channels around, and glTFast's shader, which reads them as they are,
        // leans every surface to one side.
        bool normal = assetPath.EndsWith("_n.png");
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = !normal && !assetPath.EndsWith("_lin.png");
        if (normal) t.textureCompression = TextureImporterCompression.CompressedHQ;
        t.maxTextureSize = 2048;
    }
}
