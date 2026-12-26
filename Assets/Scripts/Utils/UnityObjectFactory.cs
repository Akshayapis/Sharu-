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
            if (shader == null)
            {
                Debug.LogWarning("Royal Sheru could not find a fallback shader for " + name + ".");
                return null;
            }

            Material material = new Material(shader) { name = name };
            SetMaterialColor(material, color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (emissive && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 1.8f);
            }
            return material;
        }

        /// <summary>Sets the main color using the property exposed by the active shader.</summary>
        public static void SetMaterialColor(Material material, Color color)
        {
            if (material == null) return;
            // URP Lit/Unlit expose _BaseColor; Standard and Unlit/Color expose _Color.
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            else if (material.HasProperty("_Color")) material.SetColor("_Color", color);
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
            if (obj == null) return;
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
