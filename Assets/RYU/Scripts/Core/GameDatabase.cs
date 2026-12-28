using System;
using UnityEngine;

namespace TinyWorld
{
    public class GameDatabase : ScriptableObject
    {
        public SpeciesData[] species;
        public PropData[] props;
        public GameObject bossModel;
        public GameObject projectile;
        public GameObject netCover;

        [Header("효과")]
        public Material glowDot;
        public Material glowSpark;
        public Material glowRing;
        public Material glowTrail;
        public Material magicCircle;
        public Material solidPiece;
        public Mesh crystalMesh;
        public Mesh dropMesh;
        public Mesh rockMesh;

        public SpeciesData SpeciesOf(Element e) => Array.Find(species, s => s.element == e);
        public SpeciesData[] AllSpeciesOf(Element e) => Array.FindAll(species, s => s.element == e);
    }
}
