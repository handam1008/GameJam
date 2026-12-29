using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>버섯 북 따라 치기. 빛나는 차례를 외웠다가 그대로 친다. 한 판마다 하나씩 길어진다.</summary>
    public class DrumGame : MiniGame
    {
        const int First = 3, Most = 10;
        const float Patience = 7f, Stray = 16f;

        public MushroomDrum[] drums;

        readonly List<int> song = new List<int>();
        int step, cleared;
        bool listening;
        float left;

        protected override void Begin()
        {
            song.Clear();
            for (int i = 1; i < First; i++) Add();
            cleared = 0;
            StartCoroutine(Show());
        }

        protected override void Clear()
        {
            listening = false;
            StopAllCoroutines();
        }

        void Add()
        {
            int next = Random.Range(0, drums.Length);
            // 같은 북이 세 번 이어지지 않게 한다
            if (song.Count > 1 && song[song.Count - 1] == next && song[song.Count - 2] == next) next = (next + 1) % drums.Length;
            song.Add(next);
        }

        IEnumerator Show()
        {
            listening = false;
            Add();
            PlayBoard.Show($"{cleared + 1}판", "잘 보세요");
            yield return new WaitForSeconds(0.9f);
            float beat = Mathf.Lerp(0.62f, 0.36f, cleared / 8f);
            foreach (int i in song)
            {
                while (!Game.CanControl) yield return null;
                drums[i].Ring();
                yield return new WaitForSeconds(beat);
            }
            step = 0;
            left = Patience;
            listening = true;
        }

        void Update()
        {
            if (!Playing || !Game.CanControl) return;
            if (Vector3.Distance(Game.player.transform.position, transform.position) > Stray)
            {
                Finish(cleared);
                return;
            }
            if (!listening) return;
            left -= Time.deltaTime;
            PlayBoard.Show($"{step}/{song.Count}", "그대로 치세요", left / Patience);
            if (left > 0f) return;
            Sfx.Play(Sound.Deny);
            Finish(cleared);
        }

        public void Struck(int number)
        {
            if (!Playing || !listening) return;
            if (song[step] != number)
            {
                Sfx.Play(Sound.Deny);
                Feel.Shake(0.25f);
                Finish(cleared);
                return;
            }
            left = Patience;
            if (++step < song.Count) return;
            cleared++;
            Fx.Confetti(transform.position + Vector3.up * 2f, 12);
            Sfx.Play(Sound.LevelUp, 0.6f);
            if (cleared == Most) Finish(cleared);
            else StartCoroutine(Show());
        }
    }
}
