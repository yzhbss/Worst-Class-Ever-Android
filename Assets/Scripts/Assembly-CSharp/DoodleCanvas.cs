using System;
using System.Runtime.CompilerServices;
using Unity.Burst;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Profiling;
using UnityEngine;

[BurstCompile]
internal sealed class DoodleCanvas
{
	internal unsafe delegate int RasterRows_000020C6_0024PostfixBurstDelegate(ref DoodleStroke stroke, float pixelAspect, byte* mask, Color32* pixels, byte* stencil, ushort* bounds, Color32* colors, byte* visited, ref int coveredPixels);

	internal static class RasterRows_000020C6_0024BurstDirectCall
	{
		private static IntPtr Pointer;

		private static IntPtr DeferredCompilation;

		[BurstDiscard]
		private unsafe static void GetFunctionPointerDiscard(ref IntPtr P_0)
		{
			if (Pointer == (IntPtr)0)
			{
				Pointer = (nint)BurstCompiler.GetILPPMethodFunctionPointer2(DeferredCompilation, (RuntimeMethodHandle)/*OpCode not supported: LdMemberToken*/, typeof(RasterRows_000020C6_0024PostfixBurstDelegate).TypeHandle);
			}
			P_0 = Pointer;
		}

		private static IntPtr GetFunctionPointer()
		{
			nint result = 0;
			GetFunctionPointerDiscard(ref result);
			return result;
		}

		public static void Constructor()
		{
			DeferredCompilation = BurstCompiler.CompileILPPMethod2((RuntimeMethodHandle)/*OpCode not supported: LdMemberToken*/);
		}

		public static void Initialize()
		{
		}

		static RasterRows_000020C6_0024BurstDirectCall()
		{
			Constructor();
		}

		public unsafe static int Invoke(ref DoodleStroke stroke, float pixelAspect, byte* mask, Color32* pixels, byte* stencil, ushort* bounds, Color32* colors, byte* visited, ref int coveredPixels)
		{
			if (BurstCompiler.IsEnabled)
			{
				IntPtr functionPointer = GetFunctionPointer();
				if (functionPointer != (IntPtr)0)
				{
					return ((delegate* unmanaged[Cdecl]<ref DoodleStroke, float, byte*, Color32*, byte*, ushort*, Color32*, byte*, ref int, int>)functionPointer)(ref stroke, pixelAspect, mask, pixels, stencil, bounds, colors, visited, ref coveredPixels);
				}
			}
			return RasterRows_0024BurstManaged(ref stroke, pixelAspect, mask, pixels, stencil, bounds, colors, visited, ref coveredPixels);
		}
	}

	internal const int Width = 768;

	internal const int Height = 576;

	private const byte Painted = 128;

	private static readonly ProfilerMarker uploadMarker = new ProfilerMarker("Doodle.UploadTexture");

	private readonly Color32[] pattern;

	private readonly byte[] covered;

	private readonly byte[] coverageBits;

	private readonly ushort[] inkRowBounds;

	private readonly int targetPixels;

	private readonly float pixelAspect;

	private int coveredPixels;

	internal readonly Texture2D Texture;

	internal readonly bool IsScratchMask;

	private bool dirty;

	internal float Coverage
	{
		get
		{
			if (targetPixels != 0)
			{
				return (float)coveredPixels / (float)targetPixels;
			}
			return 0f;
		}
	}

	internal unsafe DoodleCanvas(DoodlePropPattern template, bool scratch, float pixelAspect)
	{
		coverageBits = template.CoverageBits;
		inkRowBounds = template.InkRowBounds;
		if (!scratch || coverageBits == null)
		{
			pattern = template.Pixels;
		}
		targetPixels = template.TargetPixels;
		this.pixelAspect = pixelAspect;
		IsScratchMask = scratch;
		Texture = new Texture2D(768, 576, scratch ? TextureFormat.Alpha8 : TextureFormat.RGBA32, !scratch, scratch)
		{
			wrapMode = TextureWrapMode.Clamp,
			filterMode = (scratch ? FilterMode.Bilinear : FilterMode.Trilinear)
		};
		if (scratch)
		{
			UnsafeUtility.MemClear(Texture.GetPixelData<byte>(0).GetUnsafePtr(), 442368L);
		}
		else
		{
			covered = new byte[55296];
			UnsafeUtility.MemSet(Texture.GetPixelData<Color32>(0).GetUnsafePtr(), byte.MaxValue, 1769472L);
		}
		dirty = true;
	}

	internal void Flush()
	{
		if (!dirty)
		{
			return;
		}
		using (uploadMarker.Auto())
		{
			Texture.Apply(!IsScratchMask);
			dirty = false;
		}
	}

	internal unsafe bool Draw(DoodleStroke stroke)
	{
		byte* unsafePtr = (byte*)Texture.GetPixelData<byte>(0).GetUnsafePtr();
		fixed (byte* stencil = coverageBits)
		{
			fixed (byte* visited = covered)
			{
				fixed (ushort* bounds = inkRowBounds)
				{
					fixed (Color32* colors = pattern)
					{
						bool flag = RasterRows(ref stroke, pixelAspect, IsScratchMask ? unsafePtr : null, (Color32*)unsafePtr, stencil, bounds, colors, visited, ref coveredPixels) != 0;
						dirty |= flag;
						return flag;
					}
				}
			}
		}
	}

	[BurstCompile(FloatMode = FloatMode.Strict, CompileSynchronously = true)]
	private unsafe static int RasterRows(ref DoodleStroke stroke, float pixelAspect, byte* mask, Color32* pixels, byte* stencil, ushort* bounds, Color32* colors, byte* visited, ref int coveredPixels)
	{
		return RasterRows_000020C6_0024BurstDirectCall.Invoke(ref stroke, pixelAspect, mask, pixels, stencil, bounds, colors, visited, ref coveredPixels);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	[BurstCompile(FloatMode = FloatMode.Strict, CompileSynchronously = true)]
	internal unsafe static int RasterRows_0024BurstManaged(ref DoodleStroke stroke, float pixelAspect, byte* mask, Color32* pixels, byte* stencil, ushort* bounds, Color32* colors, byte* visited, ref int coveredPixels)
	{
		Vector2Int vector2Int = new Vector2Int(stroke.x0, stroke.y0);
		Vector2Int vector2Int2 = new Vector2Int(stroke.x1, stroke.y1);
		int radius = stroke.radius;
		DoodleBrushStyle style = (DoodleBrushStyle)stroke.style;
		bool flag = false;
		Vector2 vector = vector2Int;
		Vector2 vector2 = vector2Int2 - vector2Int;
		Vector2 vector3 = new Vector2(vector2.x * pixelAspect, vector2.y);
		float magnitude = vector3.magnitude;
		Vector2 rhs = ((magnitude > 0f) ? (vector3 / magnitude) : Vector2.right);
		Vector2 rhs2 = new Vector2(0f - rhs.y, rhs.x);
		float num = 1f / (float)radius;
		float num2 = (float)radius / pixelAspect;
		float contrast = stroke.contrast;
		int num3 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(vector.y, vector2Int2.y) - (float)radius));
		int num4 = Mathf.Min(575, Mathf.FloorToInt(Mathf.Max(vector.y, vector2Int2.y) + (float)radius));
		for (int i = num3; i <= num4; i++)
		{
			float num5 = ((vector2.y == 0f) ? 0f : Mathf.Clamp01(((float)(i - radius) - vector.y) / vector2.y));
			float num6 = ((vector2.y == 0f) ? 1f : Mathf.Clamp01(((float)(i + radius) - vector.y) / vector2.y));
			float a = vector.x + vector2.x * num5;
			float b = vector.x + vector2.x * num6;
			int num7 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(a, b) - num2));
			int num8 = Mathf.Min(767, Mathf.FloorToInt(Mathf.Max(a, b) + num2));
			if (bounds != null)
			{
				num7 = Mathf.Max(num7, bounds[2 * i]);
				num8 = Mathf.Min(num8, bounds[2 * i + 1] - 1);
			}
			for (int j = num7; j <= num8; j++)
			{
				int num9 = i * 768 + j;
				if ((stencil != null) ? ((stencil[num9 >> 3] & (1 << (num9 & 7))) == 0) : (colors[num9].a == 0))
				{
					continue;
				}
				Vector2 lhs = new Vector2(((float)j - vector.x) * pixelAspect, (float)i - vector.y);
				float num10 = Vector2.Dot(lhs, rhs2);
				float num11 = Vector2.Dot(lhs, rhs);
				float num12 = Mathf.Max(0f, Mathf.Max(0f - num11, num11 - magnitude));
				if (num12 * num12 + num10 * num10 > (float)(radius * radius))
				{
					continue;
				}
				float num13 = 0f;
				switch (style)
				{
				case DoodleBrushStyle.Oil:
				{
					float num15 = Mathf.Abs(num10) * num;
					float num16 = num15 * (3.6f + 0.85f * num15) + 0.24f;
					num13 = Mathf.Clamp01(1f - 4f * Mathf.Abs(num16 - Mathf.Floor(num16 + 0.5f)));
					break;
				}
				case DoodleBrushStyle.ColoredPencil:
				{
					int num14 = (2 * j - i) & 7;
					num13 = (float)Mathf.Max(0, 3 - Mathf.Abs(num14 - 3)) / 3f;
					break;
				}
				}
				if (mask != null)
				{
					byte b2 = (byte)(128 + Mathf.RoundToInt(127f * contrast * num13));
					if (mask[num9] != b2)
					{
						if (mask[num9] == 0)
						{
							coveredPixels++;
						}
						mask[num9] = b2;
						flag = true;
					}
					continue;
				}
				Color32 color = colors[num9];
				byte b3 = (byte)(1 << (num9 & 7));
				if ((visited[num9 >> 3] & b3) == 0)
				{
					byte* num17 = visited + (num9 >> 3);
					*num17 |= b3;
					coveredPixels++;
					flag = true;
				}
				Color32 color2 = color;
				float num18 = 1f - contrast * num13;
				color2.r = (byte)Mathf.RoundToInt((float)(int)color2.r * num18);
				color2.g = (byte)Mathf.RoundToInt((float)(int)color2.g * num18);
				color2.b = (byte)Mathf.RoundToInt((float)(int)color2.b * num18);
				color2.a = byte.MaxValue;
				Color32 color3 = pixels[num9];
				if (color3.r != color2.r || color3.g != color2.g || color3.b != color2.b)
				{
					pixels[num9] = color2;
					flag = true;
				}
			}
		}
		if (!flag)
		{
			return 0;
		}
		return 1;
	}
}
