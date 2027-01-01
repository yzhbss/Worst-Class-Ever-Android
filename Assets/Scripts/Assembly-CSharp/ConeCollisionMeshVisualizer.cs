using System;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
[DisallowMultipleComponent]
public class ConeCollisionMeshVisualizer : MonoBehaviour
{
	[SerializeField]
	private float mHeight = 5f;

	[SerializeField]
	private float mFullAngle = 60f;

	[SerializeField]
	private int mSegments = 24;

	[SerializeField]
	private Color mColor = new Color(1f, 0.55f, 0.1f, 0.22f);

	private Mesh mMesh;

	private MeshFilter mMeshFilter;

	private MeshRenderer mMeshRenderer;

	private Material mMaterial;

	public void Apply(float height, float fullAngle, Color? fillColor = null, int? segments = null)
	{
		mHeight = height;
		mFullAngle = fullAngle;
		if (fillColor.HasValue)
		{
			mColor = fillColor.Value;
		}
		if (segments.HasValue)
		{
			mSegments = Mathf.Max(8, segments.Value);
		}
		RefreshVisual();
	}

	private void OnEnable()
	{
		RefreshVisual();
	}

	private void OnValidate()
	{
		RefreshVisual();
	}

	private void RefreshVisual()
	{
		if (!ConeCollision3D.IsEditorVisual)
		{
			HideVisual();
			return;
		}
		EnsureComponents();
		RebuildMesh();
	}

	private void HideVisual()
	{
		if (mMeshRenderer != null)
		{
			mMeshRenderer.enabled = false;
		}
		if (mMeshFilter != null)
		{
			mMeshFilter.sharedMesh = null;
		}
	}

	private void EnsureComponents()
	{
		if (mMeshFilter == null)
		{
			mMeshFilter = GetComponent<MeshFilter>();
		}
		if (mMeshFilter == null)
		{
			mMeshFilter = base.gameObject.AddComponent<MeshFilter>();
		}
		if (mMeshRenderer == null)
		{
			mMeshRenderer = GetComponent<MeshRenderer>();
		}
		if (mMeshRenderer == null)
		{
			mMeshRenderer = base.gameObject.AddComponent<MeshRenderer>();
		}
		mMeshRenderer.enabled = true;
		mMeshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		mMeshRenderer.receiveShadows = false;
		mMeshRenderer.lightProbeUsage = LightProbeUsage.Off;
		mMeshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
		if (mMaterial == null)
		{
			Shader shader = Shader.Find("Sprites/Default");
			if (shader == null)
			{
				shader = Shader.Find("Unlit/Color");
			}
			mMaterial = new Material(shader)
			{
				hideFlags = HideFlags.DontSave,
				renderQueue = 3000
			};
		}
		mMeshRenderer.sharedMaterial = mMaterial;
	}

	private void RebuildMesh()
	{
		if (mHeight <= 0f || mFullAngle <= 0f)
		{
			HideVisual();
			return;
		}
		EnsureComponents();
		if (mMesh == null)
		{
			mMesh = new Mesh
			{
				name = "ConeCollisionVisual"
			};
			mMesh.hideFlags = HideFlags.DontSave;
		}
		BuildConeMesh(mMesh, mHeight, mFullAngle, Mathf.Max(8, mSegments));
		mMeshFilter.sharedMesh = mMesh;
		if (mMaterial != null)
		{
			mMaterial.color = mColor;
			if (mMaterial.HasProperty("_BaseColor"))
			{
				mMaterial.SetColor("_BaseColor", mColor);
			}
		}
	}

	private static void BuildConeMesh(Mesh mesh, float height, float fullAngleDeg, int segments)
	{
		float f = fullAngleDeg * 0.5f * (MathF.PI / 180f);
		float num = height * Mathf.Tan(f);
		Vector3[] array = new Vector3[segments + 2];
		array[0] = Vector3.zero;
		array[1] = Vector3.forward * height;
		for (int i = 0; i < segments; i++)
		{
			float f2 = (float)i / (float)segments * MathF.PI * 2f;
			float x = Mathf.Cos(f2) * num;
			float y = Mathf.Sin(f2) * num;
			array[i + 2] = new Vector3(x, y, height);
		}
		int[] array2 = new int[segments * 6];
		int num2 = 0;
		for (int j = 0; j < segments; j++)
		{
			int num3 = 0;
			int num4 = 2 + j;
			int num5 = 2 + (j + 1) % segments;
			array2[num2++] = num3;
			array2[num2++] = num4;
			array2[num2++] = num5;
			array2[num2++] = 1;
			array2[num2++] = num5;
			array2[num2++] = num4;
		}
		mesh.Clear();
		mesh.vertices = array;
		mesh.triangles = array2;
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
	}
}
