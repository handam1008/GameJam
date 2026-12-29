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
        [Tooltip("잠자리채, 긴 나비채, 대형 뜰채, 그물 총 순서")] public GameObject[] weapons;
        public GameObject cotton;

        [Header("효과")]
        public Material glowDot;
        public Material glowRing;
        public Material glowTrail;
        public Material fxSheet;
        public Material fxShock;
        public Material fxSnail;
        public Material solidPiece;
        public Mesh crystalMesh;
        public Mesh dropMesh;
        public Mesh rockMesh;
        public Mesh blobMesh;

        public SpeciesData SpeciesNamed(string name) => Array.Find(species, s => s.name == name);
        public PropData PropNamed(string name) => Array.Find(props, p => p.name == name);
        public SpeciesData SpeciesOf(Element e) => Array.Find(species, s => s.element == e);
        public SpeciesData MixOf(SpeciesData a, SpeciesData b) => Array.Find(species, s => s.parents.Length == 2
            && (s.parents[0].name == a.name && s.parents[1].name == b.name || s.parents[0].name == b.name && s.parents[1].name == a.name));
        public SpeciesData[] AllSpeciesOf(Element e) => Array.FindAll(species, s => s.element == e);
    }
}
