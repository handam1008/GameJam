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
        public GameObject crown;
        public GameObject saddle;
        public GameObject egg;
        public GameObject berry;
        public GameObject cake;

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
        public Mesh blobMesh;

        public SpeciesData SpeciesNamed(string name) => Array.Find(species, s => s.name == name);
        public PropData PropNamed(string name) => Array.Find(props, p => p.name == name);
        public SpeciesData SpeciesOf(Element e) => Array.Find(species, s => s.element == e);
        public SpeciesData[] AllSpeciesOf(Element e) => Array.FindAll(species, s => s.element == e);
    }
}
