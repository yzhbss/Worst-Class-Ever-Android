using System;
using UnityEngine;

[CreateAssetMenu(fileName = "RadioExerciseSetting", menuName = "Settings/RadioExerciseSetting")]
public sealed class RadioExerciseSetting : ScriptableObject
{
	internal readonly struct BeatGroup
	{
		public readonly int Start;

		public readonly int End;

		public readonly bool Rest;

		public BeatGroup(int start, int length, bool rest)
		{
			Start = start;
			End = start + length - 1;
			Rest = rest;
		}
	}

	[Header("布局与排期")]
	[InspectorName("布局单位编号")]
	public int layoutId = 7055;

	[InspectorName("首拍前集合时间（秒）")]
	[Min(0f)]
	public float startSeconds = 30f;

	[InspectorName("集合提示提前时间（秒）")]
	[Min(0f)]
	public int assembleLeadSeconds = 30;

	[InspectorName("七段谱面时长（秒）")]
	[Min(1f)]
	[Tooltip("用于计算拍速。歌曲连续播放，谱面按拍循环。")]
	public float roundDurationSeconds = 48f;

	[Header("匀速谱面")]
	[InspectorName("谱面编号")]
	public int chartId = 1;

	[InspectorName("前奏时长（毫秒）")]
	[Min(0f)]
	public int introMs = 4000;

	[InspectorName("曲目首拍偏移（毫秒）")]
	[Min(0f)]
	public int firstBeatOffsetMs;

	[InspectorName("完整曲目时长（毫秒）")]
	[Min(1f)]
	public int musicDurationMs = 270768;

	[InspectorName("各节正常操动画")]
	[Tooltip("每 32 拍切换到下一节。填写 RadioExercise 层的状态名，片段按自身时长循环。")]
	public string[] normalStates;

	[InspectorName("分段难度")]
	public RadioExerciseDifficulty[] difficulties;

	[Header("声音")]
	[InspectorName("音乐起播时间（秒）")]
	public float musicCueSeconds = -1f;

	[InspectorName("片头曲目")]
	public AudioEvents introMusic;

	[InspectorName("片头事件时长（毫秒）")]
	[Min(0f)]
	public int introMusicDurationMs;

	[InspectorName("捣蛋曲库")]
	public RadioExercisePrankTrack[] prankTracks;

	[InspectorName("正式曲目")]
	[Tooltip("正式曲目留空时按谱播放测试节拍。")]
	public AudioEvents music;

	[InspectorName("测试节拍音效")]
	public AudioEvents testBeat = AudioEvents.sfx_UIButtonClick_sfx;

	[InspectorName("做操期间广播柱音量")]
	[Range(0f, 1f)]
	public float duckVolume = 0.2f;

	[Header("踩拍判定（Perfect、Great、Cool、Bad）")]
	[InspectorName("每题开始后忽略提交的时长（秒）")]
	[Min(0f)]
	public float groupSubmitDelaySeconds = 0.5f;

	[InspectorName("判定窗口（毫秒）")]
	[Tooltip("由严至宽填写四档允许误差。最宽窗口达到一拍时，各档按比例缩短以在下一拍前结算。")]
	public Vector4 windowsMs = new Vector4(24f, 56f, 84f, 112f);

	[Header("动作反馈")]
	[InspectorName("失误动画状态名")]
	public string failState = "Bow";

	[InspectorName("镜头摆动错拍范围（毫秒）")]
	[Min(0f)]
	public int phaseJitterMs = 500;

	[InspectorName("失误动作过渡（秒）")]
	[Min(0f)]
	public float failFadeSeconds = 0.12f;

	[InspectorName("镜头摆动角度")]
	[Range(0f, 2f)]
	public float cameraMotionDegrees;

	public double BeatSeconds
	{
		get
		{
			if (TotalBeats <= 0)
			{
				return 0.0;
			}
			return (double)roundDurationSeconds / (double)TotalBeats;
		}
	}

	public double LeadSeconds => ((double)introMs + (double)firstBeatOffsetMs) / 1000.0;

	public float ClassSeconds => (float)Math.Ceiling(Math.Max(0.0, (double)startSeconds - (double)firstBeatOffsetMs / 1000.0) + (double)musicDurationMs / 1000.0);

	public double TrackStartSeconds
	{
		get
		{
			if (!(musicCueSeconds >= 0f))
			{
				return (double)ClassSeconds - (double)musicDurationMs / 1000.0;
			}
			return musicCueSeconds;
		}
	}

	public double FirstBeatSeconds => TrackStartSeconds + (double)firstBeatOffsetMs / 1000.0;

	public int TotalBeats
	{
		get
		{
			string[] array = normalStates;
			return ((array != null) ? array.Length : 0) * 32;
		}
	}

	public Vector4 JudgementWindowsMs
	{
		get
		{
			if (!(windowsMs.w > 0f))
			{
				return windowsMs;
			}
			return windowsMs * Mathf.Min(1f, (float)(BeatSeconds * 999.0 / (double)windowsMs.w));
		}
	}

	public Vector4 JudgementHalfWidths => JudgementWindowsMs * 0.00057142857f;

	internal BeatGroup GroupAt(int beat)
	{
		if (beat < 1 || TotalBeats == 0)
		{
			return new BeatGroup(beat, 1, rest: true);
		}
		RadioExerciseDifficulty radioExerciseDifficulty = DifficultyAt((beat - 1) / 4 + 1);
		if (radioExerciseDifficulty?.pattern != null)
		{
			int num = 1 + (beat - 1) / 32 * 32;
			int[] pattern = radioExerciseDifficulty.pattern;
			foreach (int num2 in pattern)
			{
				int num3 = ((num2 == 8) ? 8 : 4);
				if (beat < num + num3)
				{
					return new BeatGroup(num, num3, num2 < 0);
				}
				num += num3;
			}
		}
		return new BeatGroup(1 + (beat - 1) / 4 * 4, 4, (beat - 1) % TotalBeats >= TotalBeats - 4);
	}

	internal int FirstGroupStart(double elapsedBeats)
	{
		int num = (int)Math.Ceiling(Math.Max(0.0, elapsedBeats) - 1E-09);
		if (num > 0)
		{
			return GroupAt(num).End + 1;
		}
		return 1;
	}

	internal bool CanStart(float classSeconds)
	{
		if (startSeconds >= 0f && FirstBeatSeconds < (double)classSeconds && TotalBeats > 0 && roundDurationSeconds >= 1f && windowsMs.x >= 0f && windowsMs.y >= windowsMs.x && windowsMs.z >= windowsMs.y && windowsMs.w >= windowsMs.z)
		{
			return windowsMs.w < float.PositiveInfinity;
		}
		return false;
	}

	public int GetArrowCount(int seed, int group)
	{
		RadioExerciseDifficulty radioExerciseDifficulty = DifficultyAt(group);
		if (radioExerciseDifficulty == null)
		{
			return 2;
		}
		uint num = (uint)(seed + group * -1640531527);
		num ^= num >> 16;
		num *= 2246822507u;
		num ^= num >> 13;
		BeatGroup beatGroup = GroupAt(1 + (group - 1) * 4);
		bool flag = beatGroup.End - beatGroup.Start + 1 == 8;
		int num2 = Mathf.Max(1, flag ? radioExerciseDifficulty.longMinArrows : radioExerciseDifficulty.minArrows);
		int num3 = Mathf.Max(num2, flag ? radioExerciseDifficulty.longMaxArrows : radioExerciseDifficulty.maxArrows);
		return num2 + (int)(num % (uint)(num3 - num2 + 1));
	}

	private RadioExerciseDifficulty DifficultyAt(int group)
	{
		RadioExerciseDifficulty radioExerciseDifficulty = null;
		if (difficulties == null || TotalBeats == 0)
		{
			return null;
		}
		group = 1 + (group - 1) % (TotalBeats / 4);
		RadioExerciseDifficulty[] array = difficulties;
		foreach (RadioExerciseDifficulty radioExerciseDifficulty2 in array)
		{
			if (radioExerciseDifficulty2 != null && group >= radioExerciseDifficulty2.firstGroup && (radioExerciseDifficulty == null || radioExerciseDifficulty2.firstGroup > radioExerciseDifficulty.firstGroup))
			{
				radioExerciseDifficulty = radioExerciseDifficulty2;
			}
		}
		return radioExerciseDifficulty;
	}
}
