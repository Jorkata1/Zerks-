using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Zerks.Sim;

namespace Zerks.Game
{
    /// <summary>
    /// The canyon and everything on it: the street grid and the plots (mockup/map.html#lvl10), the dust over the
    /// zones that are still closed, the debris over the research station, the Ark, the drone, the robot, the people.
    /// </summary>
    public sealed class WorldView : MonoBehaviour
    {
        public CameraRig Rig;
        public readonly Dictionary<string, BuildingView> Views = new Dictionary<string, BuildingView>();
        public Transform ArkT;
        public Vector3 DronePad;
        public Drone DroneBot;
        public Rover Robot;
        public EchoBot Echo;
        public Figure Commander;
        /// <summary>The dock with the ship's frame, on the Ark's plot (levels.md, level 12; art/3d/buildings dock-0 … dock-4).</summary>
        public BuildingView DockV;
        /// <summary>Where the drone works when it unfolds the antenna's dish on top of the Ark (levels.md, level 18).</summary>
        BuildingView arkTop;
        GameObject arkModel;
        string arkModelName;
        float dockPrint = -1, antennaLeft;
        public readonly Dictionary<int, Figure> People = new Dictionary<int, Figure>();
        public Light Sun;
        public float NightK;
        /// <summary>For checks with pictures: 0 = always day, 1 = always night, below 0 = the clock of the game.</summary>
        [System.NonSerialized] public float ForceNight = -1;

        /// <summary>Plot the build menu asks for ("Build here"), or null.</summary>
        public string PlacingId;
        /// <summary>Where ECHO is pointing (world), or null.</summary>
        [System.NonSerialized] public Vector3? EchoPoint;

        readonly Dictionary<string, GameObject> plotPick = new Dictionary<string, GameObject>();
        // chapters 3 and 4: the patches of the Green Belt, the street blocks that can be paved, the stones after a storm
        public readonly Dictionary<string, BuildingView> PatchViews = new Dictionary<string, BuildingView>();
        readonly Dictionary<string, Material> patchGlow = new Dictionary<string, Material>();
        readonly Dictionary<string, GameObject> roadOf = new Dictionary<string, GameObject>();
        readonly Dictionary<string, (GameObject sheet, string look)> pavers = new Dictionary<string, (GameObject, string)>();
        readonly Dictionary<string, Material> pavedMats = new Dictionary<string, Material>();
        int pavedSeen = -1;
        readonly List<GameObject> rocks = new List<GameObject>();
        float stormK, blueK = -1;
        int limitsZone = -1;
        readonly Dictionary<string, GameObject> plotGlow = new Dictionary<string, GameObject>();
        readonly List<(int zone, GameObject g)> zoneThings = new List<(int, GameObject)>();
        /// <summary>The canyon, the ground, the ice, the channel, the edge of the closed zone and the dust over it.</summary>
        public Canyon Land;
        readonly List<Material> nightPools = new List<Material>();
        GameObject debris, carbonDeposit, iceDeposit, podGlow, containers;
        Material podMat, carbonSpark;
        float debrisGone = -1;
        float time;
        Colony colony;
        string reprintId;
        float reprintLeft;

        // The street blocks of the map: (d, s) and their zone (0 open, 1 Zone I, 2 Zone II). Zone II, the South Slope, lies
        // at the back, up the canyon, where the approved map has the closed zone with its dust and the sign "ZONE II" (Joro,
        // 14.11.2026; the plots of stage 2): the front is the canyon's low end with the Ice Hollow. Every plot of the map
        // has a building of chapter 2 now (Content.Buildings), so no block stays empty.
        static readonly (int d, int s, int zone)[] EmptyBlocks = { };
        static readonly (int d, int s)[] ArkBlocks = { (0, -2), (-1, -1), (1, -1), (0, 0) };
        const float ArkHalf = 13.8f;
        // The service channel along the streets (three.js metres, game/src/view/layout.ts, level 10): it runs this far
        // inside the edge of the street.
        const float O = 1.35f;
        static readonly float[][] Lines =
        {
            new[] { 8 - O, -24 - O, 8 - O, 40 }, new[] { -24 - O, 8 - O, 40, 8 - O }, new[] { 24 - O, 8 - O, 24 - O, 24 },
            new[] { -24 - O, -24 - O, 8 - O, -24 - O }, new[] { -24 - O, -24 - O, -24 - O, 8 - O },
        };

        public void Build(Colony c)
        {
            colony = c;
            var env = new GameObject("environment").transform;
            env.SetParent(transform, false);

            // Light: the warm day of the mockup.
            Sun = new GameObject("sun").AddComponent<Light>();
            Sun.transform.SetParent(transform, false); // a jump or a new game rebuilds the world: no old suns left
            Sun.type = LightType.Directional;
            Sun.transform.rotation = Quaternion.Euler(52, 150, 0);
            Sun.shadows = LightShadows.Soft;
            Sun.shadowStrength = 0.55f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;

            // The canyon round the colony (Joro, 14.11.2026): relief, layered walls, the Ice Hollow, the stones, the
            // service channel, the stakes and the sign at the edge of the closed zone and the dust over it.
            Land = Canyon.Make(transform, Blocks(), c.S.Zone, Kerbs(), Lines);
            if (Rig != null) Rig.Limits = new Rect(-75, -70, 145, 145);

            // Streets and plots.
            var road = Look.Lit(Look.Road, 0.1f);
            var pad = Look.Lit(Look.Pad, 0.1f);
            var edge = Look.Lit(Look.PadEdge, 0.1f);
            GameObject Block(int d, int s, int zone, bool plot)
            {
                var at = Look.Plot(d, s);
                var g = new GameObject($"block {d},{s}");
                g.transform.SetParent(env, false);
                g.transform.localPosition = at;
                roadOf[$"{d},{s}"] = Look.Prim(PrimitiveType.Cube, g.transform, new Vector3(0, 0.02f, 0), new Vector3(16.2f, 0.04f, 16.2f), road);
                if (plot)
                {
                    Look.Prim(PrimitiveType.Cube, g.transform, new Vector3(0, 0.06f, 0), new Vector3(12.6f, 0.08f, 12.6f), edge);
                    Look.Prim(PrimitiveType.Cube, g.transform, new Vector3(0, 0.1f, 0), new Vector3(12f, 0.1f, 12f), pad);
                }
                zoneThings.Add((zone, g));
                if (zone > c.S.Zone) g.SetActive(false);
                return g;
            }
            foreach (var def in Content.Buildings)
            {
                var g = Block(def.D, def.S, def.Zone, true);
                if (def.Dug) DugPlot(def, g, road, edge, pad);
            }
            foreach (var (d, s, z) in EmptyBlocks) Block(d, s, z, true);
            foreach (var (d, s) in ArkBlocks) Block(d, s, 0, false);
            // The Green Belt (levels.md, level 21): its patches are not buildings, only the street round them and the rock.
            var rockPad = Look.Lit(Look.Rock, 0.05f);
            foreach (var (id, d, s) in Content.PatchPlots)
            {
                // the street round it and bare rock inside, where the patch grows
                var pg = Block(d, s, 3, false);
                Look.Prim(PrimitiveType.Cube, pg.transform, new Vector3(0, 0.06f, 0), new Vector3(12.6f, 0.08f, 12.6f), rockPad);
                var pdef = new BuildingDef { Id = id, Kind = "patch", Name = "Green Belt patch", D = d, S = s, Zone = 3,
                    Models = { [1] = "patch-1", [2] = "patch-2", [3] = "patch-3", [4] = "patch-4" } };
                var pv = BuildingView.Make(pdef, transform);
                var pc = pv.GetComponent<BoxCollider>();
                pc.center = new Vector3(0, 0.5f, 0); pc.size = new Vector3(12, 1, 12);
                PatchViews[id] = pv;
                var gm = Look.Glow(Look.Teal, 0);
                patchGlow[id] = gm;
                Look.Decal(transform, Look.Plot(d, s) + new Vector3(0, 0.25f, 0), 14, gm, "glow " + id);
            }

            // The Ark on its 2x2 plot, with the containers next to it; from level 18 with its dish unfolded.
            var ark = new GameObject("ark");
            ark.transform.SetParent(transform, false);
            ark.transform.localPosition = Look.ArkAt;
            ArkT = ark.transform;
            SetArk(c.S.AntennaFixed ? "ark-18" : "ark");
            var padNode = arkModel.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "drone_pad");
            DronePad = padNode != null ? padNode.position : Look.ArkAt + new Vector3(-6, 15.5f, 6);
            var arkCol = ark.AddComponent<BoxCollider>();
            arkCol.center = new Vector3(0, 14, 0); arkCol.size = new Vector3(18, 30, 18);
            podMat = Look.Glow(Look.Teal, 0);
            podGlow = Look.Decal(ark.transform, new Vector3(0, 0.3f, 0), 34, podMat, "pods");
            Look.Decal(ark.transform, new Vector3(0, 0.2f, 0), 30, Look.Glow(Look.Warm, 0.18f), "plaza");
            containers = new GameObject("containers");
            containers.transform.SetParent(transform, false);
            containers.transform.localPosition = Look.ArkAt + new Vector3(10, 0, -10);
            var cream = Look.Lit(Look.Cream); var orange = Look.Lit(Look.Orange);
            for (int i = 0; i < 3; i++)
            {
                var box = Look.Prim(PrimitiveType.Cube, containers.transform, new Vector3(i * 3.4f, 1.3f, (i % 2) * 2.4f), new Vector3(2.9f, 2.6f, 5.8f), cream);
                box.transform.rotation = Quaternion.Euler(0, 12 * i, 0);
                Look.Prim(PrimitiveType.Cube, box.transform, new Vector3(0, 0.1f, 0), new Vector3(1.02f, 0.12f, 1.02f), orange);
            }

            // The buildings, their plots and a warm pool of light under each for the night.
            foreach (var def in Content.Buildings)
            {
                Views[def.Id] = BuildingView.Make(def, transform);
                var pick = new GameObject("plot " + def.Id);
                pick.transform.SetParent(transform, false);
                pick.transform.localPosition = Look.Plot(def);
                var bc = pick.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, 0.5f, 0); bc.size = new Vector3(12, 1, 12);
                pick.SetActive(false);
                plotPick[def.Id] = pick;
                var gm = Look.Glow(Look.Teal, 0);
                plotGlow[def.Id] = Look.Decal(transform, Look.Plot(def) + new Vector3(0, 0.25f, 0), 15, gm, "glow " + def.Id);
                var nm = Look.Glow(Look.Warm, 0);
                nightPools.Add(nm);
                Look.Decal(Views[def.Id].transform, new Vector3(0, 0.22f, 0), 16, nm, "night pool");
            }

            // The research station is buried under the debris of the landing (levels.md, level 1).
            debris = new GameObject("debris");
            debris.transform.SetParent(transform, false);
            debris.transform.localPosition = Look.Plot(Content.B("research"));
            var dr = new System.Random(3);
            for (int i = 0; i < 14; i++)
            {
                var s = 1.2f + (float)dr.NextDouble() * 2.6f;
                var r = Look.Prim(PrimitiveType.Sphere, debris.transform, new Vector3((float)dr.NextDouble() * 9 - 4.5f, s * 0.3f, (float)dr.NextDouble() * 9 - 4.5f),
                    new Vector3(s * 1.4f, s, s * 1.2f), Look.Lit(dr.NextDouble() < 0.5 ? Look.Rock : Look.Rock2, 0.05f));
                r.transform.rotation = Quaternion.Euler(0, (float)dr.NextDouble() * 360, 0);
            }
            var plate = Look.Prim(PrimitiveType.Cube, debris.transform, new Vector3(1, 1.6f, 0.5f), new Vector3(6, 0.25f, 3.5f), cream);
            plate.transform.rotation = Quaternion.Euler(22, 30, 14);
            Look.Prim(PrimitiveType.Cube, plate.transform, new Vector3(0, 0.6f, 0), new Vector3(1, 0.4f, 0.12f), orange);
            var dc = debris.AddComponent<BoxCollider>();
            dc.center = new Vector3(0, 2, 0); dc.size = new Vector3(12, 4, 12);

            // The carbon deposit and the ice in the shadow of the rocks (concept.md, the first 10 minutes).
            carbonDeposit = new GameObject("carbon deposit");
            carbonDeposit.transform.SetParent(transform, false);
            carbonDeposit.transform.localPosition = Look.Plot(Content.B("drill"));
            Look.Decal(carbonDeposit.transform, new Vector3(0, 0.16f, 0), 10, Look.Glow(Look.Carbon, 0.9f, false, 0.6f));
            carbonSpark = Look.Glow(Look.Teal, 0.3f);
            Look.Decal(carbonDeposit.transform, new Vector3(0, 0.18f, 0), 7, carbonSpark);
            for (int i = 0; i < 6; i++)
                Look.Prim(PrimitiveType.Sphere, carbonDeposit.transform, new Vector3(Mathf.Cos(i) * 3, 0.3f, Mathf.Sin(i * 1.7f) * 3), new Vector3(1.4f, 0.8f, 1.2f), Look.Lit(Look.Carbon, 0.6f));
            iceDeposit = new GameObject("ice");
            iceDeposit.transform.SetParent(transform, false);
            iceDeposit.transform.localPosition = Look.Plot(Content.B("pump"));
            Look.Decal(iceDeposit.transform, new Vector3(0, 0.16f, 0), 10, Look.Glow(Look.Ice, 0.9f, false, 0.7f));
            for (int i = 0; i < 7; i++)
                Look.Prim(PrimitiveType.Cube, iceDeposit.transform, new Vector3(Mathf.Cos(i * 2.1f) * 3.2f, 0.4f, Mathf.Sin(i * 1.3f) * 3.2f), new Vector3(1.2f, 0.8f, 1.0f), Look.Lit(Look.Ice, 0.7f));

            // The dock on the Ark's plot, in front of it on the crane's side: its centre is (2.32, -1.82) Blender units from
            // the Ark's origin at the Ark's 4.15 m a unit (art/3d/buildings/README.md), as on stage 2 (game/src/view/world.ts).
            var origin = arkModel.transform.GetChild(0).position;
            var dockDef = new BuildingDef { Id = "dock", Kind = "dock", Name = "Dock", Models = { [1] = "dock-0", [2] = "dock-1", [3] = "dock-2", [4] = "dock-3", [5] = "dock-4" } };
            DockV = BuildingView.Make(dockDef, transform);
            DockV.transform.position = origin + new Vector3(-2.32f * 4.15f, 0, 1.82f * 4.15f);
            var dcol = DockV.GetComponent<BoxCollider>();
            dcol.center = new Vector3(0, 2, 0); dcol.size = new Vector3(6.5f, 4, 13.5f);
            arkTop = new GameObject("ark top").AddComponent<BuildingView>();
            arkTop.transform.SetParent(transform, false);
            arkTop.transform.position = Look.ArkAt;
            arkTop.Height = 30;

            // Movers.
            DroneBot = Drone.Make(transform, DronePad);
            // The robot drives along the streets to the front corner of the colony, then on its tracks out through the
            // mouth of the canyon to the plain (Joro, 14.11.2026); it keeps to the ground of the canyon.
            var park = RobotPark(c.S.Ark);
            Robot = Rover.Make(transform, park, RobotRoute(park));
            Robot.Ground = Land.GroundY;
            Echo = EchoBot.Make(transform);
            Echo.transform.position = Look.ArkAt + new Vector3(-12, 10, 12);
            Commander = Figure.Make(transform, Zerks.Game.People.Looks.For("Commander", Profession.None), "commander");
            Commander.transform.position = Look.ArkAt + new Vector3(-10, 0, 10);
            if (c.S.Tutorial == Colony.TStep.Landing) StartLanding();
        }

        /// <summary>
        /// Every block of the grid (|d| &lt;= 3, -13 &lt;= s &lt;= 10) with its zone: the plots of the colony and the Ark's (0),
        /// zone I (1), zone II at the back (2), zone III (3): the Green Belt further up the canyon and the plots of chapters 3
        /// and 4 beside the colony; and the blocks that are never plots (-1).
        /// </summary>
        static Block[] Blocks()
        {
            var zones = new Dictionary<(int, int), int>();
            foreach (var def in Content.Buildings) zones[(def.D, def.S)] = def.Zone;
            foreach (var (_, d, s) in Content.PatchPlots) zones[(d, s)] = 3;
            foreach (var (d, s, z) in EmptyBlocks) zones[(d, s)] = z;
            foreach (var (d, s) in ArkBlocks) zones[(d, s)] = 0;
            var list = new List<Block>();
            for (int i = -7; i <= 7; i++)
                for (int j = -7; j <= 7; j++)
                {
                    int d = i - j, s = i + j;
                    // the Green Belt reaches up the canyon to s = -13 (chapters 3 and 4, a proposal of 28.11.2026)
                    if (Mathf.Abs(d) > 3 || s > 10 || s < -13) continue;
                    var z = zones.TryGetValue((d, s), out var known) ? known : Mathf.Abs(d) <= 2 && s < -5 ? 3 : -1;
                    list.Add(new Block { D = d, S = s, Cx = i * Content.Pitch, Cz = j * Content.Pitch, Zone = z });
                }
            return list.ToArray();
        }

        /// <summary>
        /// A dug building's plot (the clay pit): once the pit stands, the road and the pad are laid round its opening
        /// instead of over it, and the ground is cut open there by the pit's own hole mask (HoleMask.shader).
        /// </summary>
        void DugPlot(BuildingDef def, GameObject block, Material road, Material edge, Material pad)
        {
            var tmp = new GameObject("measure");
            var m = Models.Spawn(def.ModelFor(1), def.Kind, tmp.transform, true);
            var hole = m.GetComponentsInChildren<Renderer>().Where(r => r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("hole")).ToList();
            var open = hole.Count > 0 ? hole[0].bounds : new Bounds(Vector3.zero, new Vector3(8, 0, 8));
            foreach (var r in hole) open.Encapsulate(r.bounds);
            Destroy(tmp);
            var whole = new List<GameObject>();
            foreach (Transform t in block.transform) whole.Add(t.gameObject);
            var ring = new GameObject("round the pit");
            ring.transform.SetParent(block.transform, false);
            void Frame(float size, float y, float thick, Material mat)
            {
                float h = size / 2, x0 = Mathf.Max(-h, open.min.x), x1 = Mathf.Min(h, open.max.x), z0 = Mathf.Max(-h, open.min.z), z1 = Mathf.Min(h, open.max.z);
                void Piece(float a0, float a1, float b0, float b1)
                {
                    if (a1 - a0 < 0.01f || b1 - b0 < 0.01f) return;
                    Look.Prim(PrimitiveType.Cube, ring.transform, new Vector3((a0 + a1) / 2, y, (b0 + b1) / 2), new Vector3(a1 - a0, thick, b1 - b0), mat);
                }
                Piece(-h, x0, -h, h); Piece(x1, h, -h, h); Piece(x0, x1, -h, z0); Piece(x0, x1, z1, h);
            }
            Frame(16.2f, 0.02f, 0.04f, road);
            Frame(12.6f, 0.06f, 0.08f, edge);
            Frame(12f, 0.1f, 0.1f, pad);
            ring.SetActive(false);
            dugPlots[def.Id] = (whole, ring);
        }

        readonly Dictionary<string, (List<GameObject> whole, GameObject ring)> dugPlots = new Dictionary<string, (List<GameObject>, GameObject)>();

        /// <summary>The Ark's model: the dish folded, or unfolded after the antenna (art/3d/buildings ark.glb and ark-18.glb).</summary>
        public void SetArk(string model)
        {
            if (arkModelName == model && arkModel != null) return;
            if (arkModel != null) Destroy(arkModel);
            arkModel = Models.Spawn(model, "ark", ArkT);
            arkModelName = model;
            foreach (var t in arkModel.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("parked_drone"))) t.gameObject.SetActive(false);
        }

        /// <summary>
        /// Where the robot waits: the front corner of the Ark's plot; from level 12 the dock is there (nothing small
        /// stands in the dock, game/src/view/world.ts), so it waits on the other side of it, under the Ark's front leg.
        /// </summary>
        static Vector3 RobotPark(int ark) => Look.ArkAt + (ark >= 12 ? new Vector3(2, 0, 12.6f) : new Vector3(-12, 0, 12));

        Vector3[] RobotRoute(Vector3 park)
        {
            var route = new List<Vector3>(Route(park, U3.V(40, 0, 40)));
            route.Insert(0, park);
            for (int i = 1; i < CanyonShape.TRACK.Length; i++) route.Add(U3.At(CanyonShape.TRACK[i][0], CanyonShape.TRACK[i][1], 0));
            return route.ToArray();
        }

        /// <summary>The dock opens on level 12: the drone prints its platform next to the Ark.</summary>
        public void PrintDock() => dockPrint = 0;

        /// <summary>The antenna's "Ready" is tapped: the drone comes for a few seconds and the dish unfolds.</summary>
        public void UnfoldAntenna()
        {
            antennaLeft = 3f;
            SetArk("ark-18");
        }

        /// <summary>The plots that get a box on the service channel: every building and the Ark (three.js metres).</summary>
        static IEnumerable<(string id, float cx, float cz, float half)> Kerbs()
        {
            yield return ("ark", -Look.ArkAt.x, Look.ArkAt.z, ArkHalf);
            foreach (var def in Content.Buildings) yield return (def.Id, def.X, def.Z, 6.3f);
        }

        // ---------------------------------------------------------------- the landing

        float landing = -1;
        public bool Landing => landing >= 0;

        void StartLanding()
        {
            landing = 0;
            ArkT.localPosition = Look.ArkAt + new Vector3(0, 90, 0);
            containers.SetActive(false);
            Commander.gameObject.SetActive(false);
            Echo.gameObject.SetActive(false);
        }

        /// <summary>The Ark lands in a cloud of dust, the Commander walks down the ramp, ECHO flies out of a container.</summary>
        void UpdateLanding(float dt)
        {
            if (landing < 0) return;
            landing += dt;
            var k = Mathf.Clamp01(landing / 4f);
            var ease = 1 - Mathf.Pow(1 - k, 3);
            ArkT.localPosition = Look.ArkAt + new Vector3(0, 90 * (1 - ease), 0);
            podMat.SetFloat("_Alpha", landing < 4.5f ? Mathf.Clamp01(landing - 3.2f) * 0.8f : 0);
            if (landing > 4.2f && !containers.activeSelf) containers.SetActive(true);
            if (landing > 4.6f && !Commander.gameObject.activeSelf)
            {
                Commander.gameObject.SetActive(true);
                Commander.transform.position = Look.ArkAt + new Vector3(-6, 0, 6);
                Commander.GoTo(new[] { Look.ArkAt + new Vector3(-13, 0, 13) });
            }
            if (landing > 6.2f && !Echo.gameObject.activeSelf)
            {
                Echo.gameObject.SetActive(true);
                Echo.transform.position = containers.transform.position + new Vector3(0, 2, 0);
            }
            if (landing > 7.5f) { landing = -1; LandingFinished = true; }
        }

        public bool LandingFinished;

        // ---------------------------------------------------------------- every frame

        public void Sync(Colony c, float dt)
        {
            colony = c;
            time += dt;
            var s = c.S;
            UpdateLanding(dt);
            NightK = ForceNight >= 0 ? ForceNight : Mathf.MoveTowards(NightK, NightTarget(c), dt * 0.5f);
            Lighting();

            foreach (var kv in Views)
            {
                var st = s.Get(kv.Key);
                var open = Content.B(kv.Key).Zone <= s.Zone;
                kv.Value.Sync(c, st, open, NightK);
            }
            // A dug plot: the road and the pad go round the opening once the pit is there.
            foreach (var kv in dugPlots)
            {
                var pit = Views[kv.Key].Visible;
                foreach (var g in kv.Value.whole) if (g.activeSelf == pit) g.SetActive(!pit);
                if (kv.Value.ring.activeSelf != pit) kv.Value.ring.SetActive(pit);
            }
            // The dock: from level 12, printed by the drone, then the frame grows stage by stage (dock-0 … dock-4).
            if (s.Ark < 12) { DockV.Hide(); DockV.GetComponent<BoxCollider>().enabled = false; }
            else
            {
                DockV.GetComponent<BoxCollider>().enabled = true;
                if (dockPrint >= 0)
                {
                    dockPrint += dt / 7f;
                    DockV.ShowPrint("dock-0", Mathf.Min(1, dockPrint));
                    if (dockPrint >= 1) dockPrint = -1;
                }
                else DockV.ShowStanding(DockModel(s), NightK);
            }
            if (s.AntennaFixed && !s.AntennaReady) SetArk("ark-18");
            for (int i = 0; i < nightPools.Count; i++) nightPools[i].SetFloat("_Alpha", 0.28f * NightK);

            // Zones open with their research: the dust settles, the ground under the plots is made flat, the plots show.
            foreach (var (zone, g) in zoneThings)
                if (zone > 0 && zone <= s.Zone && !g.activeSelf) g.SetActive(true);
            Land.SetZone(s.Zone);
            if (s.Zone >= 3 && limitsZone != 3 && Rig != null) { limitsZone = 3; Rig.Limits = new Rect(-75, -105, 185, 185); }
            SyncPatches(c);
            SyncStreets(s);
            SyncRocks(s);
            Land.Sync(dt, NightK);
            // a box on the channel at every building that stands (or is being printed), and always at the Ark
            foreach (var kv in Land.Kerbs)
                if (kv.Key != "ark" && Views.TryGetValue(kv.Key, out var bv) && kv.Value.activeSelf != bv.Visible) kv.Value.SetActive(bv.Visible);

            // Debris over the research station.
            if (s.DebrisCleared && debris.activeSelf)
            {
                if (debrisGone < 0) debrisGone = time;
                var k = Mathf.Clamp01((time - debrisGone) / 0.7f);
                debris.transform.localScale = Vector3.one * (1 - k);
                if (k >= 1) debris.SetActive(false);
            }
            carbonSpark.SetFloat("_Alpha", s.Has("drill") ? 0 : 0.25f + 0.2f * Mathf.Sin(time * 3));
            carbonDeposit.SetActive(!s.Has("drill") || s.Get("drill") == null);
            iceDeposit.SetActive(!s.Has("pump"));

            // The pods glow when someone can wake.
            if (!Landing) podMat.SetFloat("_Alpha", c.WhyNotWake() == "" ? 0.35f + 0.25f * Mathf.Sin(time * 4) : 0);

            // Plots: the one the build menu asked for glows, and can be tapped.
            foreach (var kv in plotGlow)
            {
                var on = PlacingId == kv.Key;
                kv.Value.GetComponent<Renderer>().sharedMaterial.SetFloat("_Alpha", on ? 0.55f + 0.3f * Mathf.Sin(time * 5) : 0);
                plotPick[kv.Key].SetActive(on);
            }

            // The drone: prints the building being built, or re-prints the one that grew; otherwise it rests.
            var printing = c.Printing;
            if (reprintLeft > 0) reprintLeft -= dt;
            if (antennaLeft > 0) antennaLeft -= dt;
            if (reprintLeft > 0 && reprintId != null) DroneBot.Drive(Views[reprintId], 1, true);
            else if (antennaLeft > 0) DroneBot.Drive(arkTop, 1, true);
            else if (dockPrint >= 0) DroneBot.Drive(DockV, dockPrint, false);
            else if (printing != null) DroneBot.Drive(Views[printing.Id], 1 - (float)(printing.BuildLeft / System.Math.Max(0.001, printing.BuildTotal)), false);
            else if (s.Patches.FirstOrDefault(p => p.WorkLeft > 0 && p.WorkTo != 5) is PatchState sow && PatchViews.TryGetValue(sow.Id, out var sv))
                DroneBot.Drive(sv, 1 - (float)(sow.WorkLeft / System.Math.Max(0.001, sow.WorkTotal)), true);
            else DroneBot.Drive(null, 0, false);

            // The robot.
            var park = RobotPark(s.Ark);
            if (Robot.Park != park) { Robot.Park = park; Robot.Route = RobotRoute(park); }
            var rb = s.Robot;
            Robot.Show(rb.Unlocked, rb.Back, rb.Total > 0 ? 1 - (float)(rb.Left / rb.Total) : 0);

            // ECHO floats where it points, otherwise near the middle of the screen.
            if (!Landing && Echo.gameObject.activeSelf)
                Echo.Goal = EchoPoint.HasValue ? EchoPoint.Value + new Vector3(-3, 7, 3) : Rig.Target + new Vector3(-10, 9, 10);

            UpdatePeople(c);
        }

        float NightTarget(Colony c)
        {
            if (!c.DaysStarted) return 0;
            var cycle = (float)c.CycleMinutes; var night = (float)c.NightMinutes;
            var t = (float)c.S.DayClock;
            var dusk = cycle - night;
            var fade = cycle * 0.05f;
            if (t < fade) return 1 - t / fade;                  // dawn
            if (t < dusk - fade) return 0;                      // day
            if (t < dusk) return 1 - (dusk - t) / fade;         // dusk
            return 1;                                           // night
        }

        void Lighting()
        {
            var n = NightK;
            // a dust storm (levels.md, rule 13): the sky turns yellow-brown, the sun is weak, the far end of the canyon fades
            stormK = Mathf.MoveTowards(stormK, colony != null && colony.StormNow ? 1 : 0, Time.deltaTime * 0.35f);
            var dusty = Look.Hex(0xc49a6c);
            // at 40% the sky turns blue (levels.md, rule 9; concept.md, the end of chapter 4): slowly, over a few seconds
            var blue = colony != null && colony.S.Atmo >= 40 ? 1f : 0f;
            blueK = blueK < 0 ? blue : Mathf.MoveTowards(blueK, blue, Time.deltaTime * 0.15f);
            var dayBg = Color.Lerp(Look.DayBg, Look.Hex(0x9cc9ea), blueK);
            Rig.Cam.backgroundColor = Color.Lerp(Color.Lerp(dayBg, Look.NightBg, n), dusty * (1 - 0.6f * n), stormK * 0.8f);
            Sun.color = Color.Lerp(Color.Lerp(Look.DaySun, Look.NightSun, n), dusty, stormK * 0.6f);
            Sun.intensity = Mathf.Lerp(1.6f, 0.18f, n) * (1 - 0.65f * stormK);
            RenderSettings.ambientSkyColor = Color.Lerp(Color.Lerp(Look.DaySky * 0.9f, Look.NightSky * 0.32f, n), dusty * 0.7f * (1 - 0.6f * n), stormK * 0.7f);
            RenderSettings.ambientEquatorColor = Color.Lerp(Look.DayBounce * 0.8f, Look.NightBounce * 0.7f, n);
            RenderSettings.ambientGroundColor = Color.Lerp(Look.DayBounce * 0.5f, Look.NightBounce * 0.4f, n);
            // no fog: the canyon's own shaders do not take it; the screen lays a thin veil of dust instead (Hud)
        }

        /// <summary>How deep in a dust storm the picture is now (0..1), for the veil of dust on the screen.</summary>
        public float StormK => stormK;

        // ---------------------------------------------------------------- chapters 3 and 4

        /// <summary>The dock: the frame stage by stage (dock-0 … dock-4), then the hull (hull-1 … hull-4), then the reactor in it (reactor-1 … reactor-4).</summary>
        static string DockModel(GameState s)
        {
            if (s.Reactor > 0) return $"reactor-{Mathf.Clamp(s.Reactor, 1, 4)}";
            if (s.Hull > 0) return $"hull-{Mathf.Clamp(s.Hull, 1, 4)}";
            return $"dock-{Mathf.Clamp(s.Frame, 0, 4)}";
        }

        /// <summary>The model of a patch: lichen, moss, thin soil and grass, sea buckthorn in strips (art/3d/buildings patch-1 … patch-4).</summary>
        static string PatchModel(int stage) => stage switch { 1 => "patch-1", 2 => "patch-2", 3 => "patch-3", 4 => "patch-3", 5 => "patch-4", _ => null };

        void SyncPatches(Colony c)
        {
            var s = c.S;
            var open = s.Zone >= 3;
            foreach (var kv in PatchViews)
            {
                var p = s.Patch(kv.Key);
                var v = kv.Value;
                v.GetComponent<BoxCollider>().enabled = open;
                var model = p != null ? PatchModel(p.Stage) : null;
                if (!open || p == null) v.Hide();
                else if (p.WorkLeft > 0 && p.WorkTo <= 4) v.ShowPrint(PatchModel(p.WorkTo), 1 - (float)(p.WorkLeft / System.Math.Max(0.001, p.WorkTotal)));
                else if (model != null) v.ShowStanding(model, NightK);
                else v.Hide();
                // a patch glows when it can take its next step (levels.md: "the patches light up")
                var wants = c.NextReq != null && c.NextReq.Patches > 0 && c.PatchesAt(c.NextReq.PatchStage) < c.NextReq.Patches;
                var can = open && p != null && wants && c.WhyNotPatch(p.Id) == "";
                patchGlow[kv.Key].SetFloat("_Alpha", can ? 0.35f + 0.2f * Mathf.Sin(time * 4) : 0);
            }
        }

        /// <summary>
        /// The paved streets (levels.md, level 36): each paved block gets the pavers of the approved look as a sheet of its own,
        /// exactly one block (16 m) and a centimetre over the street. The streets are 16.2 m, so that no seam shows between
        /// them; when the pavers were the street's own material, a paved block and its neighbour overlapped by 0.2 m at the
        /// same height and the two fought at the corners while the camera moved or zoomed (Patso, 28.11.2026, 0.4.0 on the
        /// iPhone). Two paved blocks now meet edge to edge.
        /// Each sheet is drawn for its own place (Patso, 05.12.2026, 0.4.1 on the iPhone: "не се ли разминават тези павета
        /// пак"): the four blocks under the Ark are one square, so their band runs only along the outer edge of the square
        /// and the middle is plain herringbone, where each block used to draw a ring of its own round its middle; and a
        /// crossing gets its circle of brick pavers only when all four blocks round it are paved, where a paved block next
        /// to an unpaved one used to show a quarter of the circle.
        /// </summary>
        void SyncStreets(GameState s)
        {
            if (s.Paved.Count == pavedSeen) return;
            pavedSeen = s.Paved.Count;
            // the blocks that carry pavers, by their cell on the grid of 16 m; the clay pit keeps the frame round its hole,
            // as before (a whole sheet would cover the pit)
            var on = new HashSet<Vector2Int>();
            foreach (var key in s.Paved)
                if (roadOf.TryGetValue(key, out var road) && !Content.Buildings.Any(d => d.Dug && $"{d.D},{d.S}" == key))
                    on.Add(Cell(road.transform.parent.localPosition));
            var arkCells = new HashSet<Vector2Int>(ArkBlocks.Select(b => Cell(Look.Plot(b.d, b.s))));
            foreach (var key in s.Paved)
            {
                if (!roadOf.TryGetValue(key, out var road)) continue;
                var at = road.transform.parent.localPosition;
                var cell = Cell(at);
                if (!on.Contains(cell)) continue;
                // the kerb the band runs along, in metres from the middle of the block: round the plot, or for the
                // blocks of the Ark only on the outer sides of its square (13.8 m from the Ark, 5.8 m from the block)
                float x0 = -PlotKerb, x1 = PlotKerb, z0 = -PlotKerb, z1 = PlotKerb;
                if (arkCells.Contains(cell))
                {
                    const float Far = 100f, k = ArkHalf - Content.Pitch / 2;
                    if (at.x > Look.ArkAt.x) { x0 = -Far; x1 = k; } else { x0 = -k; x1 = Far; }
                    if (at.z > Look.ArkAt.z) { z0 = -Far; z1 = k; } else { z0 = -k; z1 = Far; }
                }
                // a circle at each corner where the four blocks round the crossing are paved; none under the Ark
                int corners = 0;
                for (int c = 0; c < 4; c++)
                {
                    int sx = (c & 1) == 0 ? -1 : 1, sz = (c & 2) == 0 ? -1 : 1;
                    var corner = new Vector3(at.x + sx * Content.Pitch / 2, 0, at.z + sz * Content.Pitch / 2);
                    if ((corner - Look.ArkAt).sqrMagnitude < 1f) continue;
                    if (on.Contains(cell) && on.Contains(cell + new Vector2Int(sx, 0)) && on.Contains(cell + new Vector2Int(0, sz))
                        && on.Contains(cell + new Vector2Int(sx, sz))) corners |= 1 << c;
                }
                var look = $"{x0},{x1},{z0},{z1},{corners}";
                if (pavers.TryGetValue(key, out var had))
                {
                    if (had.look == look) continue;
                    had.sheet.GetComponent<Renderer>().sharedMaterial = PavedMaterial(look, x0, x1, z0, z1, corners);
                    pavers[key] = (had.sheet, look);
                    continue;
                }
                var sheet = Look.Prim(PrimitiveType.Quad, road.transform.parent, new Vector3(0, 0.05f, 0), new Vector3(16f, 16f, 1f), PavedMaterial(look, x0, x1, z0, z1, corners));
                sheet.name = "pavers";
                sheet.transform.localRotation = Quaternion.Euler(90, 0, 0);
                sheet.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pavers[key] = (sheet, look);
            }
        }

        /// <summary>The kerb round a plot (the edge is 12.6 m across).</summary>
        const float PlotKerb = 6.3f;

        static Vector2Int Cell(Vector3 at) => new Vector2Int(Mathf.RoundToInt(at.x / Content.Pitch), Mathf.RoundToInt(at.z / Content.Pitch));

        /// <summary>
        /// One texture for a whole block of 16 m, as on the approved map (mockup/src/map.js, pavedMat; Joro, 27.11.2026: "паветата
        /// да"): herringbone pavers in two warm greys over dark joints, a band of darker pavers along the kerb (x0..x1, z0..z1,
        /// in metres from the middle of the block; u runs along x and v along z), and at the crossings whose bit is set in
        /// <paramref name="corners"/> (1 = +x, 2 = +z) a ring of dark pavers round a circle of brick pavers from our kiln.
        /// The herringbone repeats every 16 m and each paver's tone comes from its place on that repeat, so a paver cut by
        /// the edge of the block has the same tone on both sheets.
        /// </summary>
        Material PavedMaterial(string look, float x0, float x1, float z0, float z1, int corners)
        {
            if (pavedMats.TryGetValue(look, out var have)) return have;
            const int S = 512; const float PX = S / 16f;
            var px = new Color32[S * S];
            var joint = new Color32(0x7f, 0x78, 0x6d, 255);
            for (int i = 0; i < px.Length; i++) px[i] = joint;
            static float Hash(int x, int y, int k)
            {
                unchecked
                {
                    uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)k * 2246822519u;
                    h = (h ^ (h >> 13)) * 1274126177u;
                    return ((h ^ (h >> 16)) & 0xffffff) / 16777216f;
                }
            }
            static Color32 Tone(int r, int g, int b, int v, float h)
            {
                var t = Mathf.RoundToInt((h - 0.5f) * v);
                return new Color32((byte)Mathf.Clamp(r + t, 0, 255), (byte)Mathf.Clamp(g + t, 0, 255), (byte)Mathf.Clamp(b + t, 0, 255), 255);
            }
            Color32 Col(float x, float y, int hx, int hy, int kind)
            {
                float mx = (x - S / 2f) / PX, my = (y - S / 2f) / PX;
                float h = Hash(hx, hy, kind), h2 = Hash(hx, hy, kind + 7);
                int c = (mx > 0 ? 1 : 0) | (my > 0 ? 2 : 0);
                if ((corners & (1 << c)) != 0)
                {
                    var rc = Mathf.Sqrt((Mathf.Abs(mx) - 8) * (Mathf.Abs(mx) - 8) + (Mathf.Abs(my) - 8) * (Mathf.Abs(my) - 8));
                    if (rc < 1.0f) return Tone(178, 96, 70, 16, h);
                    if (rc < 1.55f) return Tone(96, 89, 80, 10, h);
                }
                // how far outside the kerb (negative: inside); the band lies from 0.15 m inside it to 0.45 m outside
                var out_ = Mathf.Max(Mathf.Max(mx - x1, x0 - mx), Mathf.Max(my - z1, z0 - my));
                if (out_ > -0.15f && out_ < 0.45f) return Tone(104, 97, 88, 10, h);
                return h2 < 0.5f ? Tone(205, 197, 183, 10, h) : Tone(184, 176, 162, 10, h);
            }
            const int wd = 8, gap = 1;
            void Fill(int x0_, int y0_, int w, int hgt, Color32 col)
            {
                for (int y = Mathf.Max(0, y0_ + gap); y < Mathf.Min(S, y0_ + hgt - gap); y++)
                    for (int x = Mathf.Max(0, x0_ + gap); x < Mathf.Min(S, x0_ + w - gap); x++) px[y * S + x] = col;
            }
            int Wrap(int v) => ((v % S) + S) % S;
            for (int i = -80; i <= 80; i++)
                for (int j = -40; j <= 40; j++)
                {
                    int bx = (i + 2 * j) * wd, by = (i - 2 * j) * wd;
                    if (bx < -24 || bx > S + 8 || by < -24 || by > S + 8) continue;
                    Fill(bx, by, 2 * wd, wd, Col(bx + wd, by + wd / 2f, Wrap(bx), Wrap(by), 0));
                    Fill(bx, by + wd, wd, 2 * wd, Col(bx + wd / 2f, by + wd * 2, Wrap(bx), Wrap(by), 1));
                }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "pavers " + look, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            var mat = new Material(Look.Lit(Color.white, 0.1f)) { name = "paved " + look };
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            pavedMats[look] = mat;
            return mat;
        }

        /// <summary>The stones a storm threw up lie by the square round the Ark until they are tapped (levels.md, rule 13).</summary>
        void SyncRocks(GameState s)
        {
            if (rocks.Count == 0)
            {
                var rnd = new System.Random(5);
                var spots = new[] { new Vector3(-14, 0, 22), new Vector3(20, 0, 10), new Vector3(-22, 0, -14), new Vector3(10, 0, -26) };
                foreach (var at in spots)
                {
                    var g = new GameObject("rocks");
                    g.transform.SetParent(transform, false);
                    g.transform.localPosition = Look.ArkAt + at;
                    for (int i = 0; i < 4; i++)
                    {
                        var sz = 0.7f + (float)rnd.NextDouble() * 0.8f;
                        var r = Look.Prim(PrimitiveType.Sphere, g.transform, new Vector3((float)rnd.NextDouble() * 2.4f - 1.2f, sz * 0.3f, (float)rnd.NextDouble() * 2.4f - 1.2f),
                            new Vector3(sz * 1.3f, sz * 0.8f, sz), Look.Lit(rnd.NextDouble() < 0.5 ? Look.Rock : Look.Rock2, 0.05f));
                        r.transform.rotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360, 0);
                        Destroy(r.GetComponent<Collider>());
                    }
                    var bc = g.AddComponent<BoxCollider>();
                    bc.center = new Vector3(0, 1, 0); bc.size = new Vector3(5, 2.5f, 5);
                    rocks.Add(g);
                }
            }
            for (int i = 0; i < rocks.Count; i++)
            {
                var on = i < s.Rocks;
                if (rocks[i].activeSelf != on) rocks[i].SetActive(on);
            }
        }

        /// <summary>Where a pile of stones from the storm lies (the first one still there), for the tag over it.</summary>
        public Vector3? RocksAt => rocks.FirstOrDefault(r => r.activeSelf)?.transform.position;

        // ---------------------------------------------------------------- people

        readonly Dictionary<int, string> goingTo = new Dictionary<int, string>();

        void UpdatePeople(Colony c)
        {
            var s = c.S;
            for (int i = 0; i < s.Colonists.Count; i++)
            {
                var col = s.Colonists[i];
                if (!People.TryGetValue(col.Id, out var f))
                {
                    // the look comes from the name and the profession (looks.json, a proposal)
                    f = Figure.Make(transform, Zerks.Game.People.Looks.For(col.Name, col.Profession), col.Name);
                    f.ColonistId = col.Id;
                    f.transform.position = Look.ArkAt + new Vector3(-8, 0, 8); // out of the pod, down the ramp
                    People[col.Id] = f;
                }
                // By day at work, at night at home (levels.md: at night the people go home); from the 21st in the brick home.
                var dest = s.Night && s.Has("home") ? c.HomeOf(col) : col.Work;
                if (string.IsNullOrEmpty(dest) || !s.Has(dest)) dest = "ark";
                if (!goingTo.TryGetValue(col.Id, out var was) || was != dest)
                {
                    goingTo[col.Id] = dest;
                    f.gameObject.SetActive(true);
                    var spot = Spot(dest, i);
                    f.GoTo(Route(f.transform.position, spot));
                }
                // Inside the home at night: out of sight once there.
                var atHome = (dest == "home" || dest == "brickhome") && !f.Walking;
                f.gameObject.SetActive(!atHome);
            }
        }

        /// <summary>Where someone stands at a place: on the street in front of it.</summary>
        Vector3 Spot(string id, int i)
        {
            var c = id == "ark" ? Look.ArkAt + new Vector3(-12, 0, 12) : Look.Plot(Content.B(id));
            return c + new Vector3(((i % 3) - 1) * 1.6f, 0, 7.2f);
        }

        /// <summary>A walk along the streets (the lines between the plots), never through a building.</summary>
        public static IEnumerable<Vector3> Route(Vector3 a, Vector3 b)
        {
            float Street(float v) => Mathf.Round((v - 8) / 16f) * 16f + 8;
            var za = Street(a.z); var xb = Street(b.x); var zb = Street(b.z);
            yield return new Vector3(a.x, 0, za);
            yield return new Vector3(xb, 0, za);
            yield return new Vector3(xb, 0, zb);
            yield return new Vector3(b.x, 0, zb);
            yield return b;
        }

        public void CommanderTo(string buildingId)
        {
            if (Commander == null || !Commander.gameObject.activeSelf) return;
            Commander.GoTo(Route(Commander.transform.position, Spot(buildingId, 4) + new Vector3(2, 0, 0)));
        }

        public void Reprint(string id)
        {
            reprintId = id;
            reprintLeft = 2.6f;
        }

        // ---------------------------------------------------------------- picking

        public enum PickKind { None, Building, Ark, Debris, Robot, Echo, Commander, Colonist, Plot, Dock, Patch, Rocks }

        public (PickKind kind, string id) Pick(Vector2 screen)
        {
            var ray = Rig.Cam.ScreenPointToRay(screen);
            var hits = Physics.RaycastAll(ray, 2000);
            if (hits.Length == 0) return (PickKind.None, null);
            System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
            foreach (var h in hits)
            {
                var t = h.collider.transform;
                if (t.name.StartsWith("plot ")) return (PickKind.Plot, t.name.Substring(5));
                if (t == debris.transform) return (PickKind.Debris, "research");
                if (t == Robot.transform) return (PickKind.Robot, null);
                if (t == Echo.transform) return (PickKind.Echo, null);
                if (t == Commander.transform) return (PickKind.Commander, null);
                var fig = t.GetComponent<Figure>();
                if (fig != null) return (PickKind.Colonist, fig.ColonistId.ToString());
                if (t == ArkT) return (PickKind.Ark, "ark");
                if (t == DockV.transform && colony.S.Ark >= 12) return (PickKind.Dock, "dock");
                if (t.name == "rocks") return (PickKind.Rocks, null);
                var bv = t.GetComponent<BuildingView>();
                if (bv != null && PatchViews.ContainsKey(bv.Id)) return (PickKind.Patch, bv.Id);
                if (bv != null && bv.Visible) return (PickKind.Building, bv.Id);
            }
            return (PickKind.None, null);
        }

        public Vector3 WorldOf(string id) => id == "ark" ? Look.ArkAt + Vector3.up * 30 : id == "dock" ? DockV.Top : Views.TryGetValue(id, out var v) ? v.Top
            : PatchViews.TryGetValue(id, out var pv) ? pv.transform.position + Vector3.up * 4 : Look.ArkAt;
        public Vector3 PlotOf(string id) => PatchViews.TryGetValue(id, out var pv) ? pv.transform.position : Look.Plot(Content.B(id));
    }
}
