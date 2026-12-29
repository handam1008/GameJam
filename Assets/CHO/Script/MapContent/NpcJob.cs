using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public class TalkOption
    {
        public int number;
        public string label;
        public Action pick;
        public string question;
        public List<TalkOption> next;
    }

    public abstract class NpcJob : MonoBehaviour
    {
        public abstract List<TalkOption> Options { get; }
    }
}
