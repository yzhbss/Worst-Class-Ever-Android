using System;
using FMOD;
using FMOD.Studio;
using UnityEngine;

namespace WorstClassEver.Music
{
	[SharedBetweenAnimators]
	public sealed class CleaningBeatAnimation : StateMachineBehaviour
	{
		private const float PrankSecondsPerBeat = 0.47592607f;

		private const float DefaultSecondsPerBeat = 0.4347826f;

		private const float DefaultFirstBeatSeconds = 0.235f;

		private static EventInstance music;

		private static AudioEvents track;

		private static int sampledFrame = -1;

		private static bool playing;

		private static float beat;

		[SerializeField]
		private AnimationClip clip;

		[SerializeField]
		private string speedParameter = "CleaningWalkRate";

		[SerializeField]
		[Min(0.01f)]
		private float beatsPerCycle = 1f;

		[Tooltip("第一处落脚或扫把换向在动画循环中的归一化时间。")]
		[SerializeField]
		[Range(0f, 1f)]
		private float contactPhase;

		internal static bool IsPrankMusicPlaying
		{
			get
			{
				if (track == AudioEvents.bgm_520)
				{
					return TrySampleBeat();
				}
				return false;
			}
		}

		internal static void StartMusic(EventInstance instance, AudioEvents currentTrack)
		{
			music = instance;
			track = currentTrack;
			sampledFrame = -1;
		}

		internal static void StopMusic(EventInstance instance)
		{
			if (!(music.handle != instance.handle))
			{
				music = default;
				track = AudioEvents.None;
				playing = false;
			}
		}

		internal static float GetSpeakerScale(EventInstance instance)
		{
			if (instance.handle != music.handle || !TrySampleBeat())
			{
				return 1f;
			}
			bool num = track == AudioEvents.bgm_menghe;
			float num2 = (num ? (beat * 0.25f) : beat);
			float t = 0.5f + 0.5f * Mathf.Cos(num2 * (MathF.PI * 2f));
			float num3 = Mathf.Lerp(0.7f, 1.1f, t);
			if (!num)
			{
				return num3;
			}
			return Mathf.Lerp(1f, num3, 0.5f);
		}

		private static bool TrySampleBeat()
		{
			if (!music.hasHandle())
			{
				return false;
			}
			if (sampledFrame == Time.frameCount)
			{
				return playing;
			}
			sampledFrame = Time.frameCount;
			playing = music.getPlaybackState(out var state) == RESULT.OK && state == PLAYBACK_STATE.PLAYING && music.getPaused(out var paused) == RESULT.OK && !paused;
			if (playing)
			{
				playing = music.getTimelinePosition(out var position) == RESULT.OK;
				float num = (float)position * 0.001f;
				beat = ((track == AudioEvents.bgm_menghe) ? ((num - 0.235f) / 0.4347826f) : (num / 0.47592607f));
			}
			return playing;
		}

		public override void OnStateEnter(Animator animator, AnimatorStateInfo state, int layerIndex)
		{
			ApplySpeed(animator, state);
		}

		public override void OnStateUpdate(Animator animator, AnimatorStateInfo state, int layerIndex)
		{
			ApplySpeed(animator, state);
		}

		public override void OnStateExit(Animator animator, AnimatorStateInfo state, int layerIndex)
		{
			animator.SetFloat(speedParameter, 1f);
		}

		private void ApplySpeed(Animator animator, AnimatorStateInfo state)
		{
			if (!IsPrankMusicPlaying || clip == null)
			{
				if (state.speedMultiplier != 1f)
				{
					animator.SetFloat(speedParameter, 1f);
				}
				return;
			}
			float num = animator.speed * ((animator.updateMode == AnimatorUpdateMode.UnscaledTime) ? 1f : Time.timeScale);
			if (!(num <= 0f))
			{
				float num2 = Mathf.Repeat(beat / beatsPerCycle + contactPhase - Mathf.Repeat(state.normalizedTime, 1f) + 0.25f, 0.5f) - 0.25f;
				float num3 = 1f + Mathf.Clamp(4f * num2, -0.4f, 0.4f);
				animator.SetFloat(speedParameter, clip.length * num3 / (beatsPerCycle * 0.47592607f * num));
			}
		}
	}
}
