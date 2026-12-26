using System.Collections.Generic;
using UnityEngine;
using RoyalSheru.Core;
using RoyalSheru.Utils;

namespace RoyalSheru.World
{
    /// <summary>Procedural, collidable open-world island. Every district is connected by the road network.</summary>
    public class WorldBuilder : MonoBehaviour
    {
        public Transform Root { get; private set; }
        public List<WorldLocation> Locations = new List<WorldLocation>();
        public List<Vector3> RoadNodes = new List<Vector3>();
        public List<GameObject> StreamingObjects = new List<GameObject>();
        public Vector3 PlayerSpawn => new Vector3(0f, 2.2f, 18f);
        public Vector3 PalaceSpawn => new Vector3(-105f, 2f, 48f);
        public Vector3 GarageSpawn => new Vector3(-45f, 2f, -58f);
        public Vector3 AirportSpawn => new Vector3(75f, 2f, -110f);

        private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private Material grass, road, marking, sand, rock, water, wall, gold, glass, dark, foliage;
        private bool built;

        public void Build()
        {
            if (built) return;
            built = true;
            Root = UnityObjectFactory.Empty("Royal Sheru open world", Vector3.zero, transform).transform;
            CreateMaterials();
            CreateTerrain();
            CreateRoadNetwork();
            CreateCity();
            CreatePalace();
            CreateLandmarks();
            CreateNature();
            CreateLocationMarkers();
            Debug.Log("Royal Sheru world built: " + Locations.Count + " districts, " + RoadNodes.Count + " road nodes.");
        }

        private void CreateMaterials()
        {
            grass = Mat("Grass", new Color(0.20f, 0.38f, 0.16f), 0f, 0.85f);
            road = Mat("Asphalt", new Color(0.075f, 0.085f, 0.10f), 0.05f, 0.72f);
            marking = Mat("Road markings", new Color(0.95f, 0.88f, 0.55f), 0.05f, 0.5f);
            sand = Mat("Desert sand", new Color(0.76f, 0.57f, 0.30f), 0f, 0.9f);
            rock = Mat("Mountain rock", new Color(0.32f, 0.30f, 0.29f), 0f, 0.9f);
            water = Mat("Ocean water", new Color(0.04f, 0.28f, 0.48f), 0.35f, 0.12f);
            wall = Mat("Palace marble", new Color(0.83f, 0.78f, 0.65f), 0.1f, 0.35f);
            gold = Mat("Palace gold", new Color(1f, 0.68f, 0.12f), 0.85f, 0.22f);
            glass = Mat("City glass", new Color(0.10f, 0.25f, 0.36f), 0.65f, 0.15f);
            dark = Mat("Dark trim", new Color(0.035f, 0.04f, 0.055f), 0.2f, 0.5f);
            foliage = Mat("Tree leaves", new Color(0.10f, 0.34f, 0.12f), 0f, 0.8f);
        }

        private Material Mat(string name, Color color, float metallic, float smoothness)
        {
            if (!materials.ContainsKey(name)) materials[name] = UnityObjectFactory.CreateMaterial(name, color, metallic, smoothness);
            return materials[name];
        }

        public float HeightAt(float x, float z)
        {
            float edge = Mathf.Clamp((Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - 165f) / 75f, 0f, 1f);
            float hills = (Mathf.Sin(x * 0.045f) + Mathf.Cos(z * 0.037f) + Mathf.Sin((x + z) * 0.021f)) * 5f * edge * edge;
            if (x > 125f && z < -105f) hills -= 1.8f * Mathf.Clamp01((x - 125f) / 70f);
            return hills;
        }

        private void CreateTerrain()
        {
            const int segments = 48;
            const float half = GameConstants.WorldSize * 0.5f;
            int row = segments + 1;
            Vector3[] vertices = new Vector3[row * row];
            Vector2[] uv = new Vector2[row * row];
            List<int> triangles = new List<int>(segments * segments * 6);
            for (int z = 0; z < row; z++)
            {
                for (int x = 0; x < row; x++)
                {
                    float worldX = -half + (float)x / segments * GameConstants.WorldSize;
                    float worldZ = -half + (float)z / segments * GameConstants.WorldSize;
                    int index = z * row + x;
                    vertices[index] = new Vector3(worldX, HeightAt(worldX, worldZ), worldZ);
                    uv[index] = new Vector2((float)x / segments, (float)z / segments);
                }
            }
            for (int z = 0; z < segments; z++)
            {
                for (int x = 0; x < segments; x++)
                {
                    int a = z * row + x;
                    int b = a + 1;
                    int c = a + row;
                    int d = c + 1;
                    triangles.Add(a); triangles.Add(c); triangles.Add(b);
                    triangles.Add(b); triangles.Add(c); triangles.Add(d);
                }
            }
            Mesh mesh = new Mesh { name = "Royal island heightfield" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject terrain = UnityObjectFactory.Empty("Real 3D island terrain", Vector3.zero, Root);
            terrain.isStatic = true;
            MeshFilter filter = terrain.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = terrain.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = grass;
            MeshCollider collider = terrain.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            // Regional ground overlays make the biome changes readable from the air and on the minimap.
            UnityObjectFactory.Cube("Desert", new Vector3(-150f, 0.03f, 135f), new Vector3(90f, 0.08f, 70f), sand, Root);
            UnityObjectFactory.Cube("Beach sand", new Vector3(155f, -0.55f, -135f), new Vector3(75f, 0.15f, 75f), sand, Root);
            UnityObjectFactory.Cube("Ocean", new Vector3(205f, -1.1f, -170f), new Vector3(100f, 0.35f, 170f), water, Root);
            UnityObjectFactory.Cube("Royal park lawn", new Vector3(-40f, 0.06f, 125f), new Vector3(58f, 0.10f, 48f), grass, Root);
        }

        private void CreateRoadNetwork()
        {
            CreateRoad(new Vector3(-215f, 0f, 0f), new Vector3(215f, 0f, 0f), 14f);
            CreateRoad(new Vector3(0f, 0f, -215f), new Vector3(0f, 0f, 215f), 14f);
            CreateRoad(new Vector3(0f, 0f, 45f), new Vector3(-105f, 0f, 45f), 11f);
            CreateRoad(new Vector3(-105f, 0f, 0f), new Vector3(-105f, 0f, 45f), 11f);
            CreateRoad(new Vector3(0f, 0f, -75f), new Vector3(105f, 0f, -75f), 12f);
            CreateRoad(new Vector3(0f, 0f, 35f), new Vector3(120f, 0f, 35f), 10f);
            CreateRoad(new Vector3(0f, 0f, -40f), new Vector3(45f, 0f, -40f), 10f);
            CreateRoad(new Vector3(0f, 0f, -40f), new Vector3(-45f, 0f, -40f), 10f);
            CreateRoad(new Vector3(-45f, 0f, -40f), new Vector3(-45f, 0f, -75f), 10f);
            CreateRoad(new Vector3(0f, 0f, 75f), new Vector3(75f, 0f, 75f), 10f);
            CreateRoad(new Vector3(75f, 0f, 75f), new Vector3(145f, 0f, 105f), 9f);
            CreateRoad(new Vector3(0f, 0f, 125f), new Vector3(-40f, 0f, 125f), 9f);
            CreateRoad(new Vector3(0f, 0f, -125f), new Vector3(-80f, 0f, -125f), 9f);
            CreateRoad(new Vector3(105f, 0f, -75f), new Vector3(105f, 0f, -150f), 18f);
            CreateRoad(new Vector3(120f, 0f, -170f), new Vector3(190f, 0f, -170f), 12f);
            // A few connected residential streets, not isolated decorative roads.
            CreateRoad(new Vector3(-80f, 0f, -125f), new Vector3(-80f, 0f, -75f), 8f);
            CreateRoad(new Vector3(-80f, 0f, -75f), new Vector3(-45f, 0f, -75f), 8f);
            CreateRoad(new Vector3(75f, 0f, 75f), new Vector3(75f, 0f, 35f), 8f);
        }

        private void CreateRoad(Vector3 start, Vector3 end, float width)
        {
            Vector3 direction = end - start;
            direction.y = 0f;
            float length = direction.magnitude;
            if (length < 0.1f) return;
            direction.Normalize();
            Quaternion rotation = Quaternion.LookRotation(direction);
            Vector3 center = (start + end) * 0.5f + Vector3.up * 0.10f;
            GameObject roadObject = UnityObjectFactory.Cube("Connected road", center, new Vector3(width, 0.16f, length), road, Root, true);
            roadObject.transform.rotation = rotation;
            int strips = Mathf.Max(1, Mathf.FloorToInt(length / 9f));
            for (int i = 0; i < strips; i++)
            {
                Vector3 position = start + direction * ((i + 0.5f) * length / strips) + Vector3.up * 0.20f;
                GameObject strip = UnityObjectFactory.Cube("Lane marking", position, new Vector3(0.18f, 0.025f, 3.2f), marking, Root);
                strip.transform.rotation = rotation;
            }
            RoadNodes.Add(start + Vector3.up * 0.4f);
            RoadNodes.Add(end + Vector3.up * 0.4f);
        }

        private void CreateCity()
        {
            CreateBuilding("Downtown tower", new Vector3(-22f, 0f, -18f), new Vector3(18f, 42f, 18f), new Color(0.18f, 0.25f, 0.34f));
            CreateBuilding("Royal bank", new Vector3(23f, 0f, 18f), new Vector3(20f, 28f, 18f), new Color(0.42f, 0.38f, 0.30f));
            CreateBuilding("City apartments A", new Vector3(-25f, 0f, 20f), new Vector3(17f, 24f, 16f), new Color(0.46f, 0.28f, 0.22f));
            CreateBuilding("City apartments B", new Vector3(25f, 0f, -20f), new Vector3(17f, 31f, 16f), new Color(0.25f, 0.35f, 0.40f));
            CreateBuilding("Downtown tower two", new Vector3(-25f, 0f, -48f), new Vector3(20f, 36f, 18f), new Color(0.20f, 0.30f, 0.38f));
            CreateBuilding("City office", new Vector3(25f, 0f, 50f), new Vector3(18f, 26f, 18f), new Color(0.36f, 0.32f, 0.28f));
            CreateBuilding("Residential block", new Vector3(-80f, 0f, -105f), new Vector3(22f, 18f, 18f), new Color(0.48f, 0.32f, 0.25f));
            CreateBuilding("Residential block two", new Vector3(-105f, 0f, -105f), new Vector3(20f, 22f, 18f), new Color(0.36f, 0.40f, 0.42f));
            RegisterLocation("Downtown", "City", new Vector3(0f, 0f, 12f), 25f);
            RegisterLocation("Police Station", "Police", new Vector3(45f, 0f, 20f), 10f);
            RegisterLocation("General Hospital", "Hospital", new Vector3(-45f, 0f, 20f), 10f);
            RegisterLocation("Shopping Mall", "Shopping", new Vector3(45f, 0f, -57f), 12f);
            RegisterLocation("Car Showroom", "Garage", new Vector3(-45f, 0f, -57f), 10f);
            RegisterLocation("Vehicle Garage", "Garage", new Vector3(-45f, 0f, -88f), 10f);
        }

        private void CreateBuilding(string name, Vector3 position, Vector3 size, Color color)
        {
            GameObject root = UnityObjectFactory.Empty(name, position, Root);
            root.isStatic = true;
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, size.y * 0.5f, 0f);
            collider.size = size;
            GameObject detailed = UnityObjectFactory.Empty("Detailed building", Vector3.zero, root.transform);
            Material facade = Mat(name + " facade", color, 0.25f, 0.45f);
            UnityObjectFactory.Cube("Facade", new Vector3(0f, size.y * 0.5f, 0f), size, facade, detailed.transform);
            UnityObjectFactory.Cube("Roof trim", new Vector3(0f, size.y + 0.2f, 0f), new Vector3(size.x + 0.5f, 0.4f, size.z + 0.5f), dark, detailed.transform);
            Material windowMat = Mat("Lit windows", new Color(0.95f, 0.72f, 0.30f), 0.25f, 0.18f);
            int floors = Mathf.Max(2, Mathf.RoundToInt(size.y / 5f));
            int columns = Mathf.Max(2, Mathf.RoundToInt(size.x / 4f));
            for (int floor = 1; floor < floors; floor++)
            {
                for (int column = 0; column < columns; column++)
                {
                    float x = -size.x * 0.38f + (float)column / Mathf.Max(1, columns - 1) * size.x * 0.76f;
                    float y = floor * size.y / floors;
                    UnityObjectFactory.Cube("Window", new Vector3(x, y, -size.z * 0.5f - 0.04f), new Vector3(1.1f, 1.35f, 0.08f), windowMat, detailed.transform);
                    UnityObjectFactory.Cube("Window", new Vector3(x, y, size.z * 0.5f + 0.04f), new Vector3(1.1f, 1.35f, 0.08f), glass, detailed.transform);
                }
            }
            UnityObjectFactory.Cube("Entrance", new Vector3(0f, 1.4f, -size.z * 0.5f - 0.08f), new Vector3(2.4f, 2.8f, 0.12f), dark, detailed.transform);
            GameObject low = UnityObjectFactory.Empty("LOD building", Vector3.zero, root.transform);
            UnityObjectFactory.Cube("Low poly facade", new Vector3(0f, size.y * 0.5f, 0f), size, facade, low.transform);
            LODGroup lod = root.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.55f, detailed.GetComponentsInChildren<Renderer>()), new LOD(0.12f, low.GetComponentsInChildren<Renderer>()) });
        }

        private void CreatePalace()
        {
            Vector3 origin = new Vector3(-105f, 0f, 95f);
            GameObject palace = UnityObjectFactory.Empty("Massive Royal Palace", origin, Root);
            Transform p = palace.transform;
            UnityObjectFactory.Cube("Palace foundation", new Vector3(0f, 0.10f, 0f), new Vector3(90f, 0.20f, 80f), wall, p, true);
            // Outer walls have a real south entrance and interior door gaps.
            UnityObjectFactory.Cube("Palace back wall", new Vector3(0f, 4f, 40f), new Vector3(90f, 8f, 1f), wall, p, true);
            UnityObjectFactory.Cube("Palace left wall", new Vector3(-45f, 4f, 0f), new Vector3(1f, 8f, 80f), wall, p, true);
            UnityObjectFactory.Cube("Palace right wall", new Vector3(45f, 4f, 0f), new Vector3(1f, 8f, 80f), wall, p, true);
            UnityObjectFactory.Cube("Front wall left", new Vector3(-27f, 4f, -40f), new Vector3(36f, 8f, 1f), wall, p, true);
            UnityObjectFactory.Cube("Front wall right", new Vector3(27f, 4f, -40f), new Vector3(36f, 8f, 1f), wall, p, true);
            UnityObjectFactory.Cube("Grand entrance lintel", new Vector3(0f, 7f, -40f), new Vector3(18f, 2f, 1.2f), gold, p, true);
            // Interior partitions leave wide, usable doorways.
            UnityObjectFactory.Cube("West room divider", new Vector3(-15f, 3f, 10f), new Vector3(1f, 6f, 50f), wall, p, true);
            UnityObjectFactory.Cube("East room divider", new Vector3(15f, 3f, 10f), new Vector3(1f, 6f, 50f), wall, p, true);
            UnityObjectFactory.Cube("North room divider left", new Vector3(-28f, 3f, 5f), new Vector3(30f, 6f, 1f), wall, p, true);
            UnityObjectFactory.Cube("North room divider right", new Vector3(28f, 3f, 5f), new Vector3(30f, 6f, 1f), wall, p, true);
            CreatePalaceDoor(p, new Vector3(-15f, 0f, -10f), 0f);
            CreatePalaceDoor(p, new Vector3(15f, 0f, -10f), 0f);
            CreatePalaceDoor(p, new Vector3(-5f, 0f, 5f), 90f);
            CreatePalaceDoor(p, new Vector3(5f, 0f, 5f), 90f);
            // Throne room, gold trim and red velvet.
            Material red = Mat("Throne velvet", new Color(0.48f, 0.015f, 0.035f), 0.05f, 0.35f);
            UnityObjectFactory.Cube("Throne dais", new Vector3(0f, 0.45f, 28f), new Vector3(12f, 0.7f, 10f), gold, p, true);
            UnityObjectFactory.Cube("Throne seat", new Vector3(0f, 1.35f, 28f), new Vector3(3.2f, 1.8f, 2.5f), red, p, true);
            UnityObjectFactory.Cube("Throne back", new Vector3(0f, 3.0f, 29f), new Vector3(3.5f, 3.5f, 0.6f), gold, p, true);
            for (int i = -3; i <= 3; i++) UnityObjectFactory.Cylinder("Golden column", new Vector3(i * 10f, 3.5f, 36f), new Vector3(0.65f, 7f, 0.65f), gold, p, true);
            // Swimming pool and fountain.
            UnityObjectFactory.Cube("Swimming pool water", new Vector3(27f, 0.28f, 22f), new Vector3(22f, 0.25f, 15f), water, p);
            UnityObjectFactory.Cube("Pool edge north", new Vector3(27f, 0.45f, 30f), new Vector3(24f, 0.5f, 1f), gold, p, true);
            UnityObjectFactory.Cube("Pool edge south", new Vector3(27f, 0.45f, 14f), new Vector3(24f, 0.5f, 1f), gold, p, true);
            UnityObjectFactory.Cylinder("Fountain basin", new Vector3(0f, 0.35f, -18f), new Vector3(6f, 0.7f, 6f), gold, p, true);
            UnityObjectFactory.Cylinder("Fountain water", new Vector3(0f, 0.75f, -18f), new Vector3(4.8f, 0.15f, 4.8f), water, p);
            UnityObjectFactory.Cylinder("Fountain spout", new Vector3(0f, 1.6f, -18f), new Vector3(0.45f, 2.5f, 0.45f), gold, p, true);
            // Bedroom, living room, office and treasure room are distinct furnished spaces.
            UnityObjectFactory.Cube("Bedroom bed", new Vector3(-30f, 0.7f, 25f), new Vector3(8f, 1.2f, 12f), red, p, true);
            UnityObjectFactory.Cube("Bedroom canopy", new Vector3(-30f, 3.5f, 25f), new Vector3(9f, 0.3f, 13f), gold, p);
            UnityObjectFactory.Cube("Living sofa", new Vector3(29f, 0.8f, -15f), new Vector3(10f, 1.3f, 3f), red, p, true);
            UnityObjectFactory.Cube("Office desk", new Vector3(-30f, 0.9f, -20f), new Vector3(8f, 1.5f, 3f), dark, p, true);
            UnityObjectFactory.Cube("Treasure chest", new Vector3(30f, 0.8f, 25f), new Vector3(4f, 1.5f, 3f), gold, p, true);
            for (int i = 0; i < 8; i++) UnityObjectFactory.Sphere("Treasure coin", new Vector3(28f + (i % 4) * 0.7f, 1.7f, 24f + (i / 4) * 0.7f), new Vector3(0.35f, 0.12f, 0.35f), gold, p);
            CreateGoldenLion(p, new Vector3(-10f, 0f, -34f));
            CreateGoldenLion(p, new Vector3(10f, 0f, -34f));
            // Palace garden and exterior helipad.
            CreateTree(p, new Vector3(-36f, 0f, -32f), 1.2f);
            CreateTree(p, new Vector3(36f, 0f, -32f), 1.2f);
            CreateTree(p, new Vector3(-36f, 0f, 34f), 1.1f);
            CreateHelipad(new Vector3(-155f, 0f, 125f));
            RegisterLocation("Royal Palace", "Palace", new Vector3(-105f, 0f, 48f), 18f);
            RegisterLocation("Throne Room", "Palace", new Vector3(-105f, 0f, 119f), 8f);
            RegisterLocation("Swimming Pool", "Palace", new Vector3(-78f, 0f, 117f), 8f);
            RegisterLocation("Treasure Room", "Palace", new Vector3(-75f, 0f, 120f), 7f);
            RegisterLocation("Palace Bedroom", "Palace", new Vector3(-135f, 0f, 120f), 7f);
            RegisterLocation("Palace Office", "Palace", new Vector3(-135f, 0f, 75f), 7f);
            RegisterLocation("Palace Garage", "Garage", new Vector3(-75f, 0f, 70f), 7f);
            RegisterLocation("Palace Helipad", "Airport", new Vector3(-155f, 0f, 125f), 9f);
        }

        private void CreatePalaceDoor(Transform parent, Vector3 position, float rotation)
        {
            GameObject hinge = UnityObjectFactory.Empty("Working palace door", position, parent);
            hinge.transform.localRotation = Quaternion.Euler(0f, rotation, 0f);
            DoorController door = hinge.AddComponent<DoorController>();
            UnityObjectFactory.Cube("Velvet door panel", new Vector3(2.5f, 2.5f, 0f), new Vector3(5f, 5f, 0.25f), Mat("Door velvet", new Color(0.32f, 0.015f, 0.03f), 0.1f, 0.35f), hinge.transform, true);
            door.Configure(hinge.transform);
        }

        private void CreateGoldenLion(Transform parent, Vector3 position)
        {
            UnityObjectFactory.Cube("Statue pedestal", position + Vector3.up * 0.6f, new Vector3(2.5f, 1.2f, 2.5f), gold, parent, true);
            UnityObjectFactory.Sphere("Golden lion body", position + Vector3.up * 2.1f, new Vector3(1.5f, 1.8f, 1.1f), gold, parent);
            UnityObjectFactory.Sphere("Golden lion mane", position + Vector3.up * 3.0f + Vector3.forward * -0.3f, new Vector3(1.6f, 1.6f, 1.1f), gold, parent);
            UnityObjectFactory.Sphere("Golden lion face", position + Vector3.up * 3.0f + Vector3.forward * -0.9f, new Vector3(0.9f, 0.8f, 0.6f), gold, parent);
        }

        private void CreateLandmarks()
        {
            CreateBuilding("Police Station", new Vector3(45f, 0f, 35f), new Vector3(24f, 14f, 20f), new Color(0.12f, 0.20f, 0.36f));
            CreateBuilding("General Hospital", new Vector3(-45f, 0f, 35f), new Vector3(26f, 18f, 22f), new Color(0.82f, 0.84f, 0.82f));
            Material red = Mat("Hospital red", new Color(0.8f, 0.03f, 0.04f), 0.1f, 0.4f);
            UnityObjectFactory.Cube("Hospital cross vertical", new Vector3(-45f, 12f, 23.9f), new Vector3(2f, 7f, 0.2f), red, Root);
            UnityObjectFactory.Cube("Hospital cross horizontal", new Vector3(-45f, 12f, 23.8f), new Vector3(7f, 2f, 0.2f), red, Root);
            CreateBuilding("Shopping Mall", new Vector3(45f, 0f, -40f), new Vector3(34f, 20f, 26f), new Color(0.35f, 0.24f, 0.42f));
            CreateBuilding("Car Showroom", new Vector3(-45f, 0f, -40f), new Vector3(28f, 10f, 22f), new Color(0.18f, 0.35f, 0.42f));
            CreateBuilding("Vehicle Garage", new Vector3(-45f, 0f, -75f), new Vector3(24f, 10f, 20f), new Color(0.24f, 0.25f, 0.28f));
            // Airport runway, hangar and landing pads.
            UnityObjectFactory.Cube("Airport runway", new Vector3(105f, 0.20f, -75f), new Vector3(18f, 0.12f, 150f), road, Root, true);
            for (int i = 0; i < 15; i++) UnityObjectFactory.Cube("Runway marking", new Vector3(105f, 0.30f, -145f + i * 10f), new Vector3(0.35f, 0.03f, 4f), marking, Root);
            CreateBuilding("Airport Hangar", new Vector3(135f, 0f, -75f), new Vector3(30f, 12f, 25f), new Color(0.40f, 0.43f, 0.46f));
            CreateHelipad(new Vector3(75f, 0f, -110f));
            RegisterLocation("Royal Airport", "Airport", new Vector3(75f, 0f, -110f), 12f);
            // Stadium with a field, running track and stands.
            UnityObjectFactory.Cylinder("Stadium track", new Vector3(120f, 0.20f, 35f), new Vector3(72f, 0.35f, 56f), Mat("Running track", new Color(0.55f, 0.12f, 0.08f), 0f, 0.8f), Root, true);
            UnityObjectFactory.Cube("Stadium field", new Vector3(120f, 0.42f, 35f), new Vector3(48f, 0.10f, 34f), grass, Root);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 2f / 8f;
                UnityObjectFactory.Cube("Stadium stand", new Vector3(120f + Mathf.Cos(angle) * 39f, 2.5f, 35f + Mathf.Sin(angle) * 30f), new Vector3(8f, 5f, 5f), wall, Root, true);
            }
            RegisterLocation("Royal Stadium", "Stadium", new Vector3(120f, 0f, 5f), 15f);
            // Village and luxury/residential districts.
            for (int i = 0; i < 5; i++)
            {
                Vector3 position = new Vector3(125f + (i % 3) * 20f, 0f, 90f + (i / 3) * 25f);
                CreateBuilding("Village house " + i, position, new Vector3(13f, 8f, 12f), new Color(0.65f, 0.43f, 0.25f));
            }
            RegisterLocation("Royal Village", "Village", new Vector3(145f, 0f, 105f), 18f);
            for (int i = 0; i < 3; i++) CreateBuilding("Luxury villa " + i, new Vector3(65f + i * 18f, 0f, 85f), new Vector3(14f, 10f, 14f), new Color(0.72f, 0.66f, 0.52f));
            RegisterLocation("Luxury Houses", "Residential", new Vector3(75f, 0f, 65f), 14f);
            RegisterLocation("Residential Area", "Residential", new Vector3(-80f, 0f, -125f), 16f);
            CreatePetrolPump(new Vector3(25f, 0f, -100f));
            CreatePetrolPump(new Vector3(-25f, 0f, 100f));
            RegisterLocation("Petrol Pump", "Fuel", new Vector3(25f, 0f, -100f), 7f);
            // Bridge over the ocean inlet and a drive-through tunnel on the northern highway.
            CreateBridge(new Vector3(155f, 0f, -170f));
            CreateTunnel(new Vector3(0f, 0f, 160f));
            RegisterLocation("Ocean Bridge", "Bridge", new Vector3(155f, 0f, -170f), 10f);
            RegisterLocation("Royal Tunnel", "Tunnel", new Vector3(0f, 0f, 160f), 10f);
        }

        private void CreatePetrolPump(Vector3 position)
        {
            UnityObjectFactory.Cube("Petrol station canopy", position + Vector3.up * 5f, new Vector3(14f, 0.5f, 10f), gold, Root, true);
            UnityObjectFactory.Cylinder("Canopy support", position + new Vector3(-5f, 2.5f, 0f), new Vector3(0.35f, 5f, 0.35f), dark, Root, true);
            UnityObjectFactory.Cylinder("Canopy support", position + new Vector3(5f, 2.5f, 0f), new Vector3(0.35f, 5f, 0.35f), dark, Root, true);
            UnityObjectFactory.Cube("Fuel pump", position + Vector3.up * 1.2f, new Vector3(1.2f, 2.4f, 1f), dark, Root, true);
            UnityObjectFactory.Cube("Fuel display", position + new Vector3(0f, 1.8f, -0.53f), new Vector3(0.8f, 0.5f, 0.08f), marking, Root);
        }

        private void CreateHelipad(Vector3 position)
        {
            UnityObjectFactory.Cylinder("Helicopter landing pad", position + Vector3.up * 0.15f, new Vector3(14f, 0.3f, 14f), dark, Root, true);
            UnityObjectFactory.Cube("Helipad H left", position + new Vector3(-2f, 0.34f, 0f), new Vector3(0.6f, 0.05f, 5f), marking, Root);
            UnityObjectFactory.Cube("Helipad H right", position + new Vector3(2f, 0.34f, 0f), new Vector3(0.6f, 0.05f, 5f), marking, Root);
            UnityObjectFactory.Cube("Helipad H bar", position + new Vector3(0f, 0.34f, 0f), new Vector3(4f, 0.05f, 0.6f), marking, Root);
        }

        private void CreateBridge(Vector3 position)
        {
            UnityObjectFactory.Cube("Ocean bridge deck", position + Vector3.up * 0.25f, new Vector3(75f, 0.5f, 12f), road, Root, true);
            UnityObjectFactory.Cube("Bridge rail north", position + new Vector3(0f, 1.2f, 5.5f), new Vector3(75f, 1.8f, 0.4f), gold, Root, true);
            UnityObjectFactory.Cube("Bridge rail south", position + new Vector3(0f, 1.2f, -5.5f), new Vector3(75f, 1.8f, 0.4f), gold, Root, true);
            for (int i = -2; i <= 2; i++) UnityObjectFactory.Cylinder("Bridge support", position + new Vector3(i * 15f, -3f, 0f), new Vector3(1.2f, 6f, 1.2f), rock, Root, true);
        }

        private void CreateTunnel(Vector3 position)
        {
            UnityObjectFactory.Cube("Tunnel left wall", position + new Vector3(-9f, 4f, 0f), new Vector3(2f, 8f, 22f), rock, Root, true);
            UnityObjectFactory.Cube("Tunnel right wall", position + new Vector3(9f, 4f, 0f), new Vector3(2f, 8f, 22f), rock, Root, true);
            UnityObjectFactory.Cube("Tunnel ceiling", position + Vector3.up * 8f, new Vector3(20f, 1f, 22f), rock, Root, true);
            UnityObjectFactory.Cube("Tunnel portal", position + new Vector3(0f, 7.5f, -11f), new Vector3(20f, 2f, 1f), dark, Root, true);
        }

        private void CreateNature()
        {
            // Trees, street lights and traffic signals line the connected streets.
            Vector3[] treePositions = {
                new Vector3(-20f, 0f, 65f), new Vector3(20f, 0f, 65f), new Vector3(-65f, 0f, 15f), new Vector3(65f, 0f, 15f),
                new Vector3(-65f, 0f, -20f), new Vector3(65f, 0f, -20f), new Vector3(-20f, 0f, -90f), new Vector3(20f, 0f, -90f),
                new Vector3(-60f, 0f, 125f), new Vector3(-20f, 0f, 125f), new Vector3(130f, 0f, 130f), new Vector3(160f, 0f, 130f),
                new Vector3(-140f, 0f, 100f), new Vector3(-170f, 0f, 150f), new Vector3(140f, 0f, -110f), new Vector3(170f, 0f, -110f)
            };
            foreach (Vector3 position in treePositions) CreateTree(Root, position, 1f);
            for (int i = -180; i <= 180; i += 45)
            {
                CreateStreetLight(new Vector3(i, 0f, 9f));
                CreateStreetLight(new Vector3(9f, 0f, i));
            }
            CreateTrafficLight(new Vector3(10f, 0f, 10f));
            CreateTrafficLight(new Vector3(-10f, 0f, -10f));
            // Mountain cones form actual 3D terrain landmarks at the island edge.
            Vector3[] mountains = { new Vector3(-175f, 0f, -145f), new Vector3(-145f, 0f, -175f), new Vector3(-190f, 0f, -105f), new Vector3(175f, 0f, 150f) };
            foreach (Vector3 position in mountains)
            {
                GameObject mountain = UnityObjectFactory.Primitive(PrimitiveType.Cone, "Mountain", position + Vector3.up * 18f, new Vector3(45f, 38f, 45f), rock, Root, true);
                GameObject cap = UnityObjectFactory.Primitive(PrimitiveType.Cone, "Snow cap", position + Vector3.up * 34f, new Vector3(18f, 12f, 18f), Mat("Snow", Color.white, 0f, 0.7f), Root);
                StreamingObjects.Add(mountain);
                StreamingObjects.Add(cap);
            }
            // Desert dunes and beach palms.
            for (int i = 0; i < 8; i++) UnityObjectFactory.Sphere("Desert dune", new Vector3(-185f + i * 10f, 1f, 145f + (i % 2) * 12f), new Vector3(14f, 4f, 10f), sand, Root);
            for (int i = 0; i < 6; i++) CreateTree(Root, new Vector3(130f + i * 10f, -0.4f, -135f), 0.8f);
            // Clouds are volumetric-looking original primitive clusters, not a flat sky image.
            for (int i = 0; i < 10; i++)
            {
                Vector3 position = new Vector3(-180f + i * 40f, 48f + (i % 3) * 5f, -120f + (i % 4) * 70f);
                GameObject cloud = UnityObjectFactory.Empty("Streamed cloud cluster", position, Root);
                UnityObjectFactory.Sphere("Cloud", Vector3.zero, new Vector3(18f, 5f, 10f), Mat("Cloud", new Color(0.85f, 0.88f, 0.92f), 0f, 1f), cloud.transform);
                UnityObjectFactory.Sphere("Cloud", new Vector3(10f, 1f, 0f), new Vector3(12f, 4f, 8f), materials["Cloud"], cloud.transform);
                StreamingObjects.Add(cloud);
            }
        }

        private void CreateTree(Transform parent, Vector3 position, float scale)
        {
            GameObject tree = UnityObjectFactory.Empty("Tree", position, parent);
            tree.transform.localScale = Vector3.one * scale;
            UnityObjectFactory.Cylinder("Tree trunk", new Vector3(0f, 1.5f, 0f), new Vector3(0.45f, 3f, 0.45f), Mat("Trunk", new Color(0.28f, 0.16f, 0.07f), 0f, 0.9f), tree.transform, true);
            UnityObjectFactory.Sphere("Tree canopy", new Vector3(0f, 3.8f, 0f), new Vector3(3.2f, 3.8f, 3.2f), foliage, tree.transform);
            UnityObjectFactory.Sphere("Tree canopy", new Vector3(0.8f, 4.5f, 0.2f), new Vector3(2.2f, 2.8f, 2.2f), foliage, tree.transform);
        }

        private void CreateStreetLight(Vector3 position)
        {
            UnityObjectFactory.Cylinder("Street light pole", position + Vector3.up * 2.5f, new Vector3(0.16f, 5f, 0.16f), dark, Root, true);
            UnityObjectFactory.Sphere("Street light bulb", position + Vector3.up * 5.1f, new Vector3(0.55f, 0.35f, 0.55f), Mat("Street bulb", new Color(1f, 0.75f, 0.30f), 0.1f, 0.1f), Root);
        }

        private void CreateTrafficLight(Vector3 position)
        {
            UnityObjectFactory.Cylinder("Traffic light pole", position + Vector3.up * 2.5f, new Vector3(0.18f, 5f, 0.18f), dark, Root, true);
            UnityObjectFactory.Cube("Traffic light housing", position + Vector3.up * 5f, new Vector3(0.8f, 2.2f, 0.6f), dark, Root);
            UnityObjectFactory.Sphere("Red signal", position + new Vector3(0f, 5.7f, -0.35f), new Vector3(0.42f, 0.42f, 0.15f), Mat("Signal red", Color.red, 0.1f, 0.1f), Root);
            UnityObjectFactory.Sphere("Yellow signal", position + new Vector3(0f, 5f, -0.35f), new Vector3(0.42f, 0.42f, 0.15f), Mat("Signal yellow", Color.yellow, 0.1f, 0.1f), Root);
            UnityObjectFactory.Sphere("Green signal", position + new Vector3(0f, 4.3f, -0.35f), new Vector3(0.42f, 0.42f, 0.15f), Mat("Signal green", Color.green, 0.1f, 0.1f), Root);
        }

        private void RegisterLocation(string name, string kind, Vector3 position, float radius)
        {
            if (!Locations.Exists(location => location.Name == name)) Locations.Add(new WorldLocation(name, kind, position, radius));
        }

        private void CreateLocationMarkers()
        {
            Material markerMat = Mat("GPS marker", GameConstants.Gold, 0.4f, 0.2f);
            foreach (WorldLocation location in Locations)
            {
                GameObject marker = UnityObjectFactory.Cube(location.Name + " GPS marker", location.Position + Vector3.up * 4f, new Vector3(0.8f, 0.8f, 0.8f), markerMat, Root);
                marker.transform.rotation = Quaternion.Euler(0f, 45f, 45f);
                WorldMarker behaviour = marker.AddComponent<WorldMarker>();
                behaviour.LocationName = location.Name;
                behaviour.Destination = location.Position;
            }
        }
    }
}
