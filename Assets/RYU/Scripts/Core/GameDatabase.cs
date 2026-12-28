using System;
using UnityEngine;

namespace TinyWorld
{
    /// 모든 데이터와 공용 프리팹을 모아 두는 에셋. 씬의 GameManager가 참조한다.
    public class GameDatabase : ScriptableObject
    {
        public SpeciesData[] species;
        public PropData[] props;
        public GameObject bossModel;
        public GameObject projectile;
        public GameObject net;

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

        /// 그 속성의 대표 종. 수호자가 된다.
        public SpeciesData SpeciesOf(Element e) => Array.Find(species, s => s.element == e);
        public SpeciesData[] AllSpeciesOf(Element e) => Array.FindAll(species, s => s.element == e);
        public PropData PropOf(Element e) => Array.Find(props, p => p.element == e);
    }
}
