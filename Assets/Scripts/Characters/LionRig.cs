using UnityEngine;
using RoyalSheru.Utils;

namespace RoyalSheru.Characters
{
    /// <summary>References the articulated parts of an original procedural lion character.</summary>
    public class LionRig : MonoBehaviour
    {
        public Transform VisualRoot;
        public Transform Head;
        public Transform Mane;
        public Transform LeftArm;
        public Transform RightArm;
        public Transform LeftLeg;
        public Transform RightLeg;
        public Transform Tail;
        public Transform Glasses;
        public Material FurMaterial;
        public Material SuitMaterial;
        public Material GoldMaterial;

        public void SetColors(Color fur, Color suit)
        {
            UnityObjectFactory.SetMaterialColor(FurMaterial, fur);
            UnityObjectFactory.SetMaterialColor(SuitMaterial, suit);
        }

        public void ApplyAppearance(string appearance)
        {
            switch (appearance)
            {
                case "Midnight Lion":
                    SetColors(new Color(0.12f, 0.14f, 0.18f), new Color(0.12f, 0.12f, 0.16f));
                    break;
                case "Crimson Royalty":
                    SetColors(new Color(0.95f, 0.93f, 0.85f), new Color(0.65f, 0.025f, 0.04f));
                    break;
                case "Royal White":
                default:
                    SetColors(new Color(0.96f, 0.94f, 0.86f), new Color(0.48f, 0.025f, 0.055f));
                    break;
            }
            if (Glasses != null) Glasses.gameObject.SetActive(appearance != "Midnight Lion");
        }
    }
}
