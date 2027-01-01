using UnityEngine;

public static class SyncTransformCompression
{
	private const float PositionPrecision = 100f;

	private const float VelocityPrecision = 10f;

	private const float RotationPrecision = 182.04167f;

	public static int QuantizeHorizontalPosition(float value)
	{
		return Mathf.RoundToInt(value * 100f);
	}

	public static float DequantizeHorizontalPosition(int value)
	{
		return (float)value / 100f;
	}

	public static short QuantizeVerticalPosition(float value)
	{
		return (short)Mathf.Clamp(Mathf.RoundToInt(value * 100f), -32768, 32767);
	}

	public static float DequantizeVerticalPosition(short value)
	{
		return (float)value / 100f;
	}

	public static short QuantizeVelocity(float value)
	{
		return (short)Mathf.Clamp(Mathf.RoundToInt(value * 10f), -32768, 32767);
	}

	public static float DequantizeVelocity(short value)
	{
		return (float)value / 10f;
	}

	public static ushort QuantizeRotation(float value)
	{
		return (ushort)Mathf.Clamp(Mathf.RoundToInt(Mathf.Repeat(value, 360f) * 182.04167f), 0, 65535);
	}

	public static float DequantizeRotation(ushort value)
	{
		return (float)(int)value / 182.04167f;
	}
}
