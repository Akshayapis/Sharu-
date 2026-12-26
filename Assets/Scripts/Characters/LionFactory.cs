using UnityEngine;
using RoyalSheru.Utils;

namespace RoyalSheru.Characters
{
    /// <summary>Builds an original anthropomorphic white lion, royal suit, mane, chain and sunglasses.</summary>
    public static class LionFactory
    {
        public static GameObject CreateLion(string name, Color fur, Color suit, bool royal = true, float scale = 1f)
        {
            GameObject root = UnityObjectFactory.Empty(name, Vector3.zero);
            root.transform.localScale = Vector3.one * scale;
            LionRig rig = root.AddComponent<LionRig>();
            Material furMat = UnityObjectFactory.CreateMaterial(name + " fur", fur, 0f, 0.8f);
            Material suitMat = UnityObjectFactory.CreateMaterial(name + " velvet", suit, 0.05f, 0.35f);
            Material goldMat = UnityObjectFactory.CreateMaterial(name + " gold", new Color(1f, 0.72f, 0.16f), 0.85f, 0.25f);
            Material darkMat = UnityObjectFactory.CreateMaterial(name + " dark", new Color(0.025f, 0.025f, 0.035f), 0.1f, 0.2f);
            Material eyeMat = UnityObjectFactory.CreateMaterial(name + " eyes", new Color(0.95f, 0.75f, 0.12f), 0.1f, 0.2f, true);
            rig.FurMaterial = furMat;
            rig.SuitMaterial = suitMat;
            rig.GoldMaterial = goldMat;

            GameObject visual = UnityObjectFactory.Empty("Articulated lion", Vector3.zero, root.transform);
            // The modeled face looks down -Z; rotate the rig so the character root uses Unity +Z forward.
            visual.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            rig.VisualRoot = visual.transform;
            // Torso, white chest and tailored royal velvet jacket.
            UnityObjectFactory.Capsule("Royal suit torso", new Vector3(0f, 1.45f, 0f), new Vector3(0.82f, 1.05f, 0.52f), suitMat, visual.transform);
            UnityObjectFactory.Sphere("White chest", new Vector3(0f, 1.58f, -0.28f), new Vector3(0.42f, 0.58f, 0.12f), furMat, visual.transform);
            UnityObjectFactory.Cube("Gold belt", new Vector3(0f, 1.02f, 0f), new Vector3(0.86f, 0.12f, 0.58f), goldMat, visual.transform);
            UnityObjectFactory.Cube("Belt buckle", new Vector3(0f, 1.02f, -0.32f), new Vector3(0.22f, 0.18f, 0.08f), goldMat, visual.transform);
            // Mane is a ring of individually modeled locks, not a flat texture.
            GameObject mane = UnityObjectFactory.Sphere("Golden white mane", new Vector3(0f, 2.28f, 0.12f), new Vector3(1.12f, 1.12f, 0.72f), furMat, visual.transform);
            rig.Mane = mane.transform;
            for (int i = 0; i < 14; i++)
            {
                float angle = i * Mathf.PI * 2f / 14f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * 0.52f, 2.28f + Mathf.Sin(angle) * 0.52f, 0.16f);
                UnityObjectFactory.Sphere("Mane lock", pos, new Vector3(0.28f, 0.34f, 0.25f), furMat, visual.transform);
            }
            GameObject head = UnityObjectFactory.Empty("Lion head", new Vector3(0f, 2.32f, -0.18f), visual.transform);
            rig.Head = head.transform;
            UnityObjectFactory.Sphere("Lion face", Vector3.zero, new Vector3(0.72f, 0.68f, 0.62f), furMat, head.transform);
            UnityObjectFactory.Sphere("Muzzle", new Vector3(0f, -0.13f, -0.34f), new Vector3(0.48f, 0.32f, 0.30f), furMat, head.transform);
            UnityObjectFactory.Sphere("Nose", new Vector3(0f, -0.02f, -0.59f), new Vector3(0.18f, 0.12f, 0.10f), darkMat, head.transform);
            UnityObjectFactory.Sphere("Left ear", new Vector3(-0.29f, 0.36f, 0.02f), new Vector3(0.22f, 0.28f, 0.16f), furMat, head.transform);
            UnityObjectFactory.Sphere("Right ear", new Vector3(0.29f, 0.36f, 0.02f), new Vector3(0.22f, 0.28f, 0.16f), furMat, head.transform);
            UnityObjectFactory.Sphere("Left eye", new Vector3(-0.17f, 0.10f, -0.51f), new Vector3(0.10f, 0.10f, 0.06f), eyeMat, head.transform);
            UnityObjectFactory.Sphere("Right eye", new Vector3(0.17f, 0.10f, -0.51f), new Vector3(0.10f, 0.10f, 0.06f), eyeMat, head.transform);
            GameObject glasses = UnityObjectFactory.Empty("Premium sunglasses", Vector3.zero, head.transform);
            rig.Glasses = glasses.transform;
            UnityObjectFactory.Cube("Left lens", new Vector3(-0.17f, 0.11f, -0.59f), new Vector3(0.25f, 0.16f, 0.06f), darkMat, glasses.transform);
            UnityObjectFactory.Cube("Right lens", new Vector3(0.17f, 0.11f, -0.59f), new Vector3(0.25f, 0.16f, 0.06f), darkMat, glasses.transform);
            UnityObjectFactory.Cube("Glasses bridge", Vector3.zero + new Vector3(0f, 0.11f, -0.62f), new Vector3(0.12f, 0.04f, 0.05f), goldMat, glasses.transform);
            // Articulated limbs use pivots so the animator produces walk/run/jump poses.
            rig.LeftArm = MakeLimb(visual.transform, "Left arm", new Vector3(-0.52f, 1.78f, 0f), suitMat, furMat, goldMat, false);
            rig.RightArm = MakeLimb(visual.transform, "Right arm", new Vector3(0.52f, 1.78f, 0f), suitMat, furMat, goldMat, true);
            rig.LeftLeg = MakeLimb(visual.transform, "Left leg", new Vector3(-0.25f, 0.94f, 0f), suitMat, furMat, darkMat, false, true);
            rig.RightLeg = MakeLimb(visual.transform, "Right leg", new Vector3(0.25f, 0.94f, 0f), suitMat, furMat, darkMat, true, true);
            // Gold chain and luxury shoes.
            for (int i = 0; i < 7; i++)
            {
                float x = (i - 3) * 0.105f;
                float y = 1.82f - Mathf.Abs(i - 3) * 0.055f;
                UnityObjectFactory.Sphere("Gold chain link", new Vector3(x, y, -0.34f), new Vector3(0.09f, 0.09f, 0.055f), goldMat, visual.transform);
            }
            UnityObjectFactory.Sphere("Chain medallion", new Vector3(0f, 1.48f, -0.39f), new Vector3(0.18f, 0.18f, 0.07f), goldMat, visual.transform);
            GameObject tail = UnityObjectFactory.Empty("Tail", new Vector3(0f, 1.25f, 0.32f), visual.transform);
            rig.Tail = tail.transform;
            UnityObjectFactory.Cylinder("Tail stem", new Vector3(0f, -0.25f, 0.18f), new Vector3(0.10f, 0.65f, 0.10f), furMat, tail.transform);
            UnityObjectFactory.Sphere("Tail tuft", new Vector3(0f, -0.58f, 0.28f), new Vector3(0.22f, 0.28f, 0.22f), furMat, tail.transform);
            CharacterAnimator animator = root.AddComponent<CharacterAnimator>();
            animator.Rig = rig;
            root.SetActive(true);
            return root;
        }

        private static Transform MakeLimb(Transform parent, string name, Vector3 position, Material sleeve, Material fur, Material accent, bool right, bool leg = false)
        {
            GameObject pivot = UnityObjectFactory.Empty(name, position, parent);
            float length = leg ? 0.72f : 0.68f;
            UnityObjectFactory.Capsule(name + " sleeve", new Vector3(0f, -length * 0.45f, 0f), new Vector3(leg ? 0.28f : 0.24f, length, 0.26f), sleeve, pivot.transform);
            UnityObjectFactory.Sphere(name + (leg ? " shoe" : " paw"), new Vector3(0f, -length * 0.92f, leg ? -0.10f : -0.03f), new Vector3(leg ? 0.34f : 0.25f, leg ? 0.18f : 0.24f, leg ? 0.48f : 0.25f), leg ? accent : fur, pivot.transform);
            if (!leg) UnityObjectFactory.Cube(name + " cuff", new Vector3(0f, -length * 0.78f, 0f), new Vector3(0.27f, 0.08f, 0.28f), accent, pivot.transform);
            return pivot.transform;
        }
    }
}
