using UnityEngine;

namespace RoyalSheru.Utils
{
    /// <summary>Small, dependency-free helpers for the original procedural art pipeline.</summary>
    public static class UnityObjectFactory
    {
        public static Material CreateMaterial(string name, Color color, float metallic = 0f, float smoothness = 0.45f, bool emissive = false)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            Material material = new Material(shader) { name = name, color = color };
            if (shader.name.Contains("Universal") || shader.name == "Standard")
            {
                material.SetFloat("_Metallic", metallic);
                material.SetFloat("_Smoothness", smoothness);
                if (emissive)
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", color * 1.8f);
                }
            }
            return material;
        }

        public static GameObject Empty(string name, Vector3 position, Transform parent = null)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            return obj;
        }

        public static GameObject Primitive(PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material, Transform parent = null, bool addCollider = false)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            if (material != null)
            {
                Renderer renderer = obj.GetComponent<Renderer>();
                if (renderer != null) renderer.sharedMaterial = material;
            }
            Collider col = obj.GetComponent<Collider>();
            if (col != null && !addCollider) Object.Destroy(col);
            return obj;
        }

        public static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material, Transform parent = null, bool addCollider = false)
        {
            return Primitive(PrimitiveType.Cube, name, position, scale, material, parent, addCollider);
        }

        public static GameObject Sphere(string name, Vector3 position, Vector3 scale, Material material, Transform parent = null, bool addCollider = false)
        {
            return Primitive(PrimitiveType.Sphere, name, position, scale, material, parent, addCollider);
        }

        public static GameObject Cylinder(string name, Vector3 position, Vector3 scale, Material material, Transform parent = null, bool addCollider = false)
        {
            return Primitive(PrimitiveType.Cylinder, name, position, scale, material, parent, addCollider);
        }

        public static GameObject Capsule(string name, Vector3 position, Vector3 scale, Material material, Transform parent = null, bool addCollider = false)
        {
            return Primitive(PrimitiveType.Capsule, name, position, scale, material, parent, addCollider);
        }

        public static void SetLayerRecursive(GameObject obj, int layer)
        {
            obj.layer = layer;
            foreach (Transform child in obj.transform) SetLayerRecursive(child.gameObject, layer);
        }

        public static Vector3 FlatDirection(Vector3 from, Vector3 to)
        {
            Vector3 direction = to - from;
            direction.y = 0f;
            return direction.sqrMagnitude < 0.001f ? Vector3.forward : direction.normalized;
        }

        public static float Distance2D(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
