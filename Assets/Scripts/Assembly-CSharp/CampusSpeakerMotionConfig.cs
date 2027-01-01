using UnityEngine;

[DisallowMultipleComponent]
public sealed class CampusSpeakerMotionConfig : MonoBehaviour
{
	[SerializeField]
	private TextAsset firstTrack;

	[SerializeField]
	private TextAsset secondTrack;

	private byte[] firstFrames;

	private byte[] secondFrames;

	internal byte[] GetFrames(bool second)
	{
		if (second)
		{
			return secondFrames ?? (secondFrames = secondTrack.bytes);
		}
		return firstFrames ?? (firstFrames = firstTrack.bytes);
	}

	internal static float Sample(byte[] frames, float seconds)
	{
		float num = Mathf.Min(seconds * 60f, frames.Length - 1);
		int num2 = (int)num;
		return (Mathf.Lerp((int)frames[num2], (int)frames[Mathf.Min(num2 + 1, frames.Length - 1)], num - (float)num2) - 64f) / 128f;
	}
}
