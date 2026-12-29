using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PuffleWild
{
    [RequireComponent(typeof(Animator))]
    public class ClipPlayer : MonoBehaviour
    {
        [SerializeField] AnimationClip playOnStart;
        [SerializeField] bool loop = true;
        [SerializeField] float speed = 1f;

        PlayableGraph graph;
        AnimationClipPlayable playable;
        AnimationClip current;
        bool looping;
        bool finished;

        public event Action<AnimationClip> Finished;

        public AnimationClip Current => current;
        public bool IsFinished => finished;
        public bool IsPlaying => current != null && !finished;
        public float Time => graph.IsValid() && playable.IsValid() ? (float)playable.GetTime() : 0f;

        public float Speed
        {
            get => speed;
            set
            {
                speed = value;
                if (graph.IsValid() && playable.IsValid()) playable.SetSpeed(value);
            }
        }

        void Awake()
        {
            if (playOnStart != null && current == null) Play(playOnStart, loop);
        }

        public void Play(AnimationClip clip, bool repeat)
        {
            Stop();
            if (clip == null) return;
            current = clip;
            looping = repeat;
            finished = false;
            graph = PlayableGraph.Create(name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetApplyFootIK(false);
            playable.SetSpeed(speed);
            AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Clip", GetComponent<Animator>());
            output.SetSourcePlayable(playable);
            graph.Play();
            graph.Evaluate(0f);
        }

        public void Refresh()
        {
            if (graph.IsValid()) graph.Evaluate(0f);
        }

        public void Stop()
        {
            if (graph.IsValid()) graph.Destroy();
            current = null;
            finished = true;
        }

        void Update()
        {
            if (current == null || finished || !graph.IsValid()) return;
            double time = playable.GetTime();
            float length = Mathf.Max(current.length, 0.01f);
            if (time < length) return;
            if (looping)
            {
                playable.SetTime(time % length);
                return;
            }
            finished = true;
            AnimationClip done = current;
            playable.SetTime(length);
            playable.SetSpeed(0);
            Finished?.Invoke(done);
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
