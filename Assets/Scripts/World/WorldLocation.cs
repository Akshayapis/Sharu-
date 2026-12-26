using System;
using UnityEngine;

namespace RoyalSheru.World
{
    [Serializable]
    public class WorldLocation
    {
        public string Name;
        public string Kind;
        public Vector3 Position;
        public float Radius;

        public WorldLocation(string name, string kind, Vector3 position, float radius = 8f)
        {
            Name = name;
            Kind = kind;
            Position = position;
            Radius = radius;
        }
    }
}
