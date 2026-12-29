using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace TinyWorld
{
    public class TalkPanel : MonoBehaviour
    {
        static readonly List<TalkOption> Nothing = new List<TalkOption>();

        public Text speaker;
        public Text line;
        public Text next;
        public Button[] choices;
        public Text[] choiceLabels;

        SnailNpc npc;
        string[] lines;
        List<TalkOption> options;
        int index, shownFrame;
        bool choosing;
        ButtonControl held;

        void Awake()
        {
            for (int i = 0; i < choices.Length; i++)
            {
                int picked = i;
                choices[i].onClick.AddListener(() => options[picked].pick());
            }
        }

        public void Open(SnailNpc npc)
        {
            this.npc = npc;
            speaker.text = npc.Speaker;
            Say(npc.Greeting, npc.dialogue.choices.Select((c, i) => new TalkOption { number = i + 1, label = c.label, pick = () => Pick(c) }).ToList());
            GameManager.Instance.TogglePage(Page.Talk);
        }

        /// <summary>대화 파일 없이 바로 하는 말</summary>
        public void Open(string name, string[] lines, params TalkOption[] options)
        {
            npc = null;
            speaker.text = name;
            foreach (var option in options) Link(option);
            Say(lines, options.ToList());
            GameManager.Instance.TogglePage(Page.Talk);
        }

        void Say(string[] lines, List<TalkOption> options)
        {
            this.lines = lines;
            this.options = options;
            index = 0;
            Show();
        }

        void Show()
        {
            held = null;
            shownFrame = Time.frameCount;
            line.text = lines[index];
            UiMotion.Appear(line, 0.25f);
            choosing = index == lines.Length - 1 && options.Count > 0;
            next.gameObject.SetActive(!choosing);
            for (int i = 0; i < choices.Length; i++)
            {
                bool used = choosing && i < options.Count;
                choices[i].gameObject.SetActive(used);
                if (!used) continue;
                choiceLabels[i].text = $"{options[i].number}  {options[i].label}";
                UiMotion.Pop(choices[i].transform, 0.5f, i * 0.04f);
            }
        }

        void Update()
        {
            if (Time.frameCount == shownFrame) return;
            var keyboard = Keyboard.current;
            if (choosing)
            {
                var tapped = options.Find(o => Tapped(keyboard[Key.Digit1 + o.number - 1]));
                if (tapped != null) tapped.pick();
            }
            else if (Tapped(keyboard.eKey) || Tapped(Mouse.current.leftButton)) Next();
        }

        bool Tapped(ButtonControl key)
        {
            if (key.wasPressedThisFrame) held = key;
            return held == key && key.wasReleasedThisFrame;
        }

        void Next()
        {
            if (index == lines.Length - 1) { Close(); return; }
            index++;
            Show();
            Sfx.Play(Sound.Hover, 0.6f);
        }

        void Pick(Dialogue.Choice choice)
        {
            npc.Chosen(choice);
            speaker.text = npc.Speaker;
            var jobs = choice.startsJob ? npc.job.Options : Nothing;
            foreach (var job in jobs) Link(job);
            var answer = choice.startsJob && jobs.Count == 0 ? choice.notReady : choice.reply;
            if (answer.Length == 0) Close();
            else Say(answer, jobs);
        }

        void Link(TalkOption option)
        {
            var start = option.pick;
            if (option.next == null)
            {
                option.pick = () => { Close(); start(); };
                return;
            }
            foreach (var next in option.next) Link(next);
            option.pick = () => Say(new[] { option.question }, option.next);
        }

        void Close()
        {
            if (npc != null) npc.Remember();
            GameManager.Instance.ClosePage();
        }
    }
}
