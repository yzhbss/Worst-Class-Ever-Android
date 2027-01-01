using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using cfg;

public sealed class ThrowTrajectoryPreview
{
	private const int MaxPhysicsSteps = 300;

	private const int StepsPerSweep = 4;

	private const int MaxPoints = 302;

	private const float MinSweepRadius = 0.015f;

	private static readonly ProfilerMarker PredictionMarker = new ProfilerMarker("ThrowPreview.Predict");

	private static readonly ProfilerMarker VisualMarker = new ProfilerMarker("ThrowPreview.Draw");

	private readonly GameObject root;

	private readonly ThrowTrajectorySettings settings;

	private readonly bool ownsSettings;

	private readonly Vector3[] screenPoints = new Vector3[302];

	private readonly Vector3[] displayPoints = new Vector3[302];

	private readonly Vector2[] ribbonSides = new Vector2[302];

	private readonly float[] progressAlongPath = new float[302];

	private readonly Mesh trailMesh;

	private readonly List<Vector3> trailVertices = new List<Vector3>(1208);

	private readonly List<Vector2> trailUVs = new List<Vector2>(1208);

	private readonly List<Color> trailColors = new List<Color>(1208);

	private readonly List<int> trailTriangles = new List<int>(1812);

	private readonly GameObject marker;

	private readonly Material lineMaterial;

	private readonly Material markerMaterial;

	private readonly int solidMask;

	private Collider[] overlapResults = new Collider[16];

	private RaycastHit[] sweepHits = new RaycastHit[16];

	private bool hasPrediction;

	private int predictionCount;

	private bool predictionLanded;

	private Vector3 predictedBodyEnd;

	private bool predictedFromHand;

	private float nextPredictionTime;

	private Rigidbody lastSourceBody;

	private readonly Vector3[] points = new Vector3[302];

	private readonly Vector3[] ballisticStepPoints = new Vector3[4];

	private readonly float[] sampleTimes = new float[302];

	private Unit item;

	private float sweepRadius;

	private Unit previewItem;

	private Unit previewThrower;

	private Camera previewCamera;

	private Rigidbody previewBody;

	private ObjectModel outlinedTarget;

	private ulong outlinedTargetUID;

	private bool previewHotPotThrow;

	private int scheduledFrame;

	private int renderedFrame = -1;

	private static float ThrowerCollisionIgnoreDuration => ConfigManager.GameSetting.ThrowIgnoreThrowerCollisionDuration;

	public ThrowTrajectoryPreview()
	{
		settings = ConfigManager.ThrowTrajectorySetting;
		ownsSettings = settings == null;
		if (ownsSettings)
		{
			settings = ScriptableObject.CreateInstance<ThrowTrajectorySettings>();
		}
		int num = LayerMask.NameToLayer("Interaction");
		for (int i = 0; i < 32; i++)
		{
			if (num < 0 || !Physics.GetIgnoreLayerCollision(num, i))
			{
				solidMask |= 1 << i;
			}
		}
		root = new GameObject("Throw trajectory preview");
		Shader shader = Resources.Load<Shader>("ThrowTrajectory");
		lineMaterial = new Material(shader);
		lineMaterial.SetFloat("_IsTrail", 1f);
		markerMaterial = new Material(shader);
		markerMaterial.SetFloat("_IsTrail", 0f);
		trailMesh = new Mesh
		{
			name = "Throw preview solid ribbon"
		};
		trailMesh.MarkDynamic();
		root.AddComponent<MeshFilter>().sharedMesh = trailMesh;
		MeshRenderer meshRenderer = root.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = lineMaterial;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		meshRenderer.lightProbeUsage = LightProbeUsage.Off;
		meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
		marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		marker.name = "Predicted landing";
		marker.transform.SetParent(root.transform);
		marker.transform.localScale = Vector3.one * 0.12f;
		Collider component = marker.GetComponent<Collider>();
		component.enabled = false;
		UnityEngine.Object.Destroy(component);
		Renderer component2 = marker.GetComponent<Renderer>();
		component2.sharedMaterial = markerMaterial;
		component2.shadowCastingMode = ShadowCastingMode.Off;
		component2.receiveShadows = false;
		Hide();
		RenderPipelineManager.beginCameraRendering += RenderPreview;
	}

	public void Hide()
	{
		SetTargetOutline(null);
		if (root.activeSelf)
		{
			root.SetActive(value: false);
		}
		previewItem = (previewThrower = null);
		previewCamera = null;
		previewBody = null;
		previewHotPotThrow = false;
		hasPrediction = false;
	}

	public void Dispose()
	{
		SetTargetOutline(null);
		RenderPipelineManager.beginCameraRendering -= RenderPreview;
		UnityEngine.Object.Destroy(root);
		UnityEngine.Object.Destroy(trailMesh);
		UnityEngine.Object.Destroy(lineMaterial);
		UnityEngine.Object.Destroy(markerMaterial);
		if (ownsSettings)
		{
			UnityEngine.Object.Destroy(settings);
		}
	}

	public void Show(Unit held, Unit thrower, Camera camera, Rigidbody source, bool hotPotThrow = false)
	{
		if (!settings.previewEnabled)
		{
			Hide();
			return;
		}
		previewItem = held;
		previewThrower = thrower;
		previewCamera = camera;
		previewBody = source;
		previewHotPotThrow = hotPotThrow;
		scheduledFrame = Time.frameCount;
	}

	private void RenderPreview(ScriptableRenderContext context, Camera camera)
	{
		int frameCount = Time.frameCount;
		if (camera != previewCamera || scheduledFrame != frameCount || renderedFrame == frameCount)
		{
			return;
		}
		renderedFrame = frameCount;
		if (previewItem == null || !previewItem.isActived || previewThrower == null || (previewBody == null && !previewHotPotThrow))
		{
			Hide();
			return;
		}
		if (!root.activeSelf)
		{
			root.SetActive(value: true);
		}
		lineMaterial.SetColor("_Color", settings.trailColor);
		markerMaterial.SetColor("_Color", settings.markerColor);
		float predictionUpdatesPerSecond = settings.predictionUpdatesPerSecond;
		bool flag = ThrowTrajectorySettings.TryGetHandLaunchPosition(previewThrower, previewItem, out var position);
		if (predictionUpdatesPerSecond <= 0f || !hasPrediction || predictedFromHand != flag || item != previewItem || lastSourceBody != previewBody || Time.unscaledTime >= nextPredictionTime)
		{
			predictedFromHand = flag;
			nextPredictionTime = Time.unscaledTime + 1f / Mathf.Max(1f, predictionUpdatesPerSecond);
			GameSetting gameSetting = ConfigManager.GameSetting;
			Vector3 impulse = camera.transform.forward * gameSetting.ThrowForwardImpulse + Vector3.up * gameSetting.ThrowUpwardImpulse;
			using (PredictionMarker.Auto())
			{
				if (previewHotPotThrow)
				{
					Vector3 end = HotPotPlateComponent.ResolveThrowAim(camera, out var target);
					RefreshCurvePrediction(previewItem, previewBody, InkComponent.GetLaunchPosition(camera, previewThrower, previewItem), end, target);
				}
				else if (previewItem.GetComponent<InkComponent>() != null)
				{
					RefreshInkPrediction(previewItem, previewThrower, camera, previewBody);
				}
				else
				{
					Vector3 vector5 = ThrowTrajectorySettings.GetBallisticLaunchPosition(camera, settings);
					if (flag)
					{
						impulse = GetHandThrowImpulse(previewItem, previewThrower, previewBody, vector5, impulse, position);
						vector5 = position;
					}
					RefreshPrediction(previewItem, previewThrower, vector5, impulse, previewBody);
				}
			}
		}
		using (VisualMarker.Auto())
		{
			UpdateTrailVisual(predictionCount, camera, flag, position);
		}
		bool flag2 = predictionLanded && settings.showMarker && !previewHotPotThrow && item.GetComponent<InkComponent>() == null;
		if (marker.activeSelf != flag2)
		{
			marker.SetActive(flag2);
		}
		if (flag2)
		{
			marker.transform.localScale = Vector3.one * Mathf.Max(0.01f, settings.markerDiameter);
			marker.transform.position = points[predictionCount - 1];
		}
	}

	private void SetTargetOutline(Unit target)
	{
		ObjectModel objectModel = target?.model;
		ulong num = target?.UID ?? 0;
		if (!(outlinedTarget == objectModel) || outlinedTargetUID != num)
		{
			if (outlinedTarget != null && outlinedTarget.UID == outlinedTargetUID)
			{
				outlinedTarget.SelectThrowTarget(select: false);
			}
			outlinedTarget = objectModel;
			outlinedTargetUID = num;
			if (objectModel != null)
			{
				objectModel.SelectThrowTarget(select: true, !previewHotPotThrow);
			}
		}
	}

	private void RefreshInkPrediction(Unit held, Unit thrower, Camera camera, Rigidbody source)
	{
		Ray aimRay = InkComponent.GetAimRay(camera);
		Vector3 end = InkComponent.ResolveAim(held, thrower, camera, aimRay, out var target);
		RefreshCurvePrediction(held, source, aimRay.origin, end, target);
	}

	private void RefreshCurvePrediction(Unit held, Rigidbody source, Vector3 start, Vector3 end, Unit target)
	{
		SetTargetOutline(target);
		predictionCount = 0;
		for (int i = 0; i <= 24; i++)
		{
			float num = (float)i / 24f;
			AddSample(InkComponent.SampleCurve(start, end, num), num);
		}
		item = held;
		lastSourceBody = source;
		predictionLanded = true;
		hasPrediction = true;
	}

	internal Vector3 GetHandThrowImpulse(Unit held, Unit thrower, Rigidbody source, Vector3 aimStart, Vector3 impulse, Vector3 hand)
	{
		RefreshPrediction(held, thrower, aimStart, impulse, source);
		float fixedDeltaTime = Time.fixedDeltaTime;
		Vector3 vector5 = Vector3.ClampMagnitude(source.velocity, ConfigManager.GameSetting.ThrowMaxSpeed);
		float num = Mathf.Max(1f, (vector5 + impulse / source.mass).magnitude);
		float num2 = Mathf.Max(fixedDeltaTime, Mathf.Max(sampleTimes[predictionCount - 1], Vector3.Distance(hand, predictedBodyEnd) / num));
		float num3 = Mathf.Max(0f, 1f - source.drag * fixedDeltaTime);
		float num4 = 1f;
		float num5 = 0f;
		float num6 = 0f;
		float num7 = 0f;
		for (int i = 0; i < 300 && (float)i * fixedDeltaTime < num2; i++)
		{
			float num8 = Mathf.Min(fixedDeltaTime, num2 - (float)i * fixedDeltaTime);
			num4 *= num3;
			num5 = (num5 + fixedDeltaTime) * num3;
			num6 += num4 * num8;
			num7 += num5 * num8;
		}
		if (num6 <= 1E-05f)
		{
			return impulse;
		}
		Vector3 vector6 = (source.useGravity ? Physics.gravity : Vector3.zero);
		return ((predictedBodyEnd - hand - vector6 * num7) / num6 - vector5) * source.mass;
	}

	private void RefreshPrediction(Unit held, Unit thrower, Vector3 start, Vector3 impulse, Rigidbody source)
	{
		SetTargetOutline(null);
		if (item != held || lastSourceBody != source)
		{
			item = held;
			lastSourceBody = source;
			sweepRadius = GetSweepRadius(held.transform);
		}
		float fixedDeltaTime = Time.fixedDeltaTime;
		int num = Mathf.Clamp(Mathf.CeilToInt(ThrowerCollisionIgnoreDuration / fixedDeltaTime), 0, 300);
		int mask = solidMask;
		QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore;
		Transform transform = thrower.transform;
		Vector3 a = Vector3.ClampMagnitude(source.velocity, ConfigManager.GameSetting.ThrowMaxSpeed) + impulse / source.mass;
		Vector3 a2 = (source.useGravity ? (Physics.gravity * fixedDeltaTime) : Vector3.zero);
		RigidbodyConstraints constraints = source.constraints;
		Vector3 b = new Vector3(((constraints & RigidbodyConstraints.FreezePositionX) == 0) ? 1f : 0f, ((constraints & RigidbodyConstraints.FreezePositionY) == 0) ? 1f : 0f, ((constraints & RigidbodyConstraints.FreezePositionZ) == 0) ? 1f : 0f);
		a = Vector3.Scale(a, b);
		a2 = Vector3.Scale(a2, b);
		float num2 = Mathf.Max(0f, 1f - source.drag * fixedDeltaTime);
		points[0] = start;
		sampleTimes[0] = 0f;
		predictionCount = 1;
		predictionLanded = false;
		int num3 = 0;
		Vector3 vector5 = start;
		while (num3 < 300)
		{
			bool flag = num3 < num;
			if ((num3 == 0 || num3 == num) && TryFindOverlap(vector5, mask, triggers, transform, flag, out var point))
			{
				AddSample(point, (float)num3 * fixedDeltaTime);
				predictionLanded = true;
				break;
			}
			int num4 = (flag ? num : 300);
			int num5 = Mathf.Min(4, num4 - num3);
			Vector3 vector6 = vector5;
			for (int i = 0; i < num5; i++)
			{
				a = (a + a2) * num2;
				vector6 += a * fixedDeltaTime;
				ballisticStepPoints[i] = vector6;
			}
			if (TrySweep(vector5, vector6, mask, triggers, transform, flag, out var point2, out var fraction))
			{
				float num6 = (float)num5 * fraction;
				for (int j = 0; (float)(j + 1) < num6; j++)
				{
					AddSample(ballisticStepPoints[j], (float)(num3 + j + 1) * fixedDeltaTime);
				}
				AddSample(point2, ((float)num3 + num6) * fixedDeltaTime);
				vector5 = Vector3.Lerp(vector5, vector6, fraction);
				predictionLanded = true;
				break;
			}
			if ((vector6 - vector5).sqrMagnitude < 1E-08f && a.sqrMagnitude < 1E-08f)
			{
				break;
			}
			for (int k = 0; k < num5; k++)
			{
				AddSample(ballisticStepPoints[k], (float)(num3 + k + 1) * fixedDeltaTime);
			}
			num3 += num5;
			vector5 = vector6;
		}
		predictedBodyEnd = vector5;
		hasPrediction = true;
	}

	private void AddSample(Vector3 point, float time)
	{
		points[predictionCount] = point;
		sampleTimes[predictionCount++] = time;
	}

	private bool TrySweep(Vector3 start, Vector3 end, int mask, QueryTriggerInteraction triggers, Transform throwerRoot, bool ignoreThrower, out Vector3 point, out float fraction)
	{
		Vector3 vector5 = end - start;
		float magnitude = vector5.magnitude;
		point = end;
		fraction = 1f;
		if (magnitude <= 1E-05f)
		{
			return false;
		}
		int num;
		while ((num = Physics.SphereCastNonAlloc(start, sweepRadius, vector5 / magnitude, sweepHits, magnitude, mask, triggers)) == sweepHits.Length)
		{
			Array.Resize(ref sweepHits, sweepHits.Length * 2);
		}
		float num2 = float.PositiveInfinity;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = sweepHits[i];
			if (!(raycastHit.distance >= num2) && CanHit(raycastHit.collider, throwerRoot, ignoreThrower))
			{
				num2 = raycastHit.distance;
				point = ((raycastHit.distance > 0f) ? raycastHit.point : start);
			}
		}
		if (float.IsPositiveInfinity(num2))
		{
			return false;
		}
		fraction = Mathf.Clamp01(num2 / magnitude);
		return true;
	}

	private bool TryFindOverlap(Vector3 position, int mask, QueryTriggerInteraction triggers, Transform throwerRoot, bool ignoreThrower, out Vector3 point)
	{
		int num;
		while ((num = Physics.OverlapSphereNonAlloc(position, sweepRadius, overlapResults, mask, triggers)) == overlapResults.Length)
		{
			Array.Resize(ref overlapResults, overlapResults.Length * 2);
		}
		float num2 = float.PositiveInfinity;
		point = position;
		for (int i = 0; i < num; i++)
		{
			Collider collider = overlapResults[i];
			if (CanHit(collider, throwerRoot, ignoreThrower))
			{
				Vector3 vector5 = ((collider is BoxCollider || collider is SphereCollider || collider is CapsuleCollider || collider is MeshCollider { convex: not false }) ? collider.ClosestPoint(position) : position);
				float sqrMagnitude = (vector5 - position).sqrMagnitude;
				if (!(sqrMagnitude >= num2))
				{
					num2 = sqrMagnitude;
					point = vector5;
				}
			}
		}
		return !float.IsPositiveInfinity(num2);
	}

	private bool CanHit(Collider collider, Transform throwerRoot, bool ignoreThrower)
	{
		if (collider == null || collider.transform.IsChildOf(item.transform) || (ignoreThrower && collider.transform.IsChildOf(throwerRoot)))
		{
			return false;
		}
		return !collider.isTrigger;
	}

	private static float GetSweepRadius(Transform itemRoot)
	{
		float num = 0.015f;
		Vector3 lossyScale = itemRoot.lossyScale;
		Collider[] componentsInChildren = itemRoot.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren)
		{
			if (collider.enabled && collider.gameObject.activeInHierarchy && !collider.CompareTag("IgnoreMountCol"))
			{
				Vector3 lossyScale2 = collider.transform.lossyScale;
				lossyScale2 = new Vector3(Mathf.Abs(lossyScale2.x) / Mathf.Max(0.0001f, Mathf.Abs(lossyScale.x)), Mathf.Abs(lossyScale2.y) / Mathf.Max(0.0001f, Mathf.Abs(lossyScale.y)), Mathf.Abs(lossyScale2.z) / Mathf.Max(0.0001f, Mathf.Abs(lossyScale.z)));
				if (collider is SphereCollider sphereCollider)
				{
					num = Mathf.Max(num, sphereCollider.radius * Mathf.Max(lossyScale2.x, Mathf.Max(lossyScale2.y, lossyScale2.z)));
					continue;
				}
				if (collider is CapsuleCollider capsuleCollider)
				{
					float num2 = ((capsuleCollider.direction == 0) ? Mathf.Max(lossyScale2.y, lossyScale2.z) : ((capsuleCollider.direction == 1) ? Mathf.Max(lossyScale2.x, lossyScale2.z) : Mathf.Max(lossyScale2.x, lossyScale2.y)));
					num = Mathf.Max(num, capsuleCollider.radius * num2);
					continue;
				}
				Collider collider2 = collider;
				Vector3 vector5 = ((collider2 is BoxCollider boxCollider) ? boxCollider.size : ((!(collider2 is MeshCollider meshCollider) || !(meshCollider.sharedMesh != null)) ? Vector3.zero : meshCollider.sharedMesh.bounds.size));
				Vector3 a = vector5;
				a = Vector3.Scale(a, lossyScale2);
				num = Mathf.Max(num, 0.5f * Mathf.Min(a.x, Mathf.Min(a.y, a.z)));
			}
		}
		return num;
	}

	private void UpdateTrailVisual(int count, Camera camera, bool fromHand, Vector3 hand)
	{
		trailVertices.Clear();
		trailUVs.Clear();
		trailColors.Clear();
		trailTriangles.Clear();
		if (camera != null && count > 1)
		{
			bool flag = item.GetComponent<InkComponent>() != null;
			float num = camera.nearClipPlane + 0.001f;
			if (settings.enableNearFade && !fromHand && !flag && !previewHotPotThrow)
			{
				num = Mathf.Max(num, settings.hideNearDistance);
			}
			float num2 = 0f;
			progressAlongPath[0] = 0f;
			for (int i = 1; i < count; i++)
			{
				num2 += Vector3.Distance(points[i - 1], points[i]);
				progressAlongPath[i] = num2;
			}
			Vector3 vector5 = Vector3.zero;
			if (fromHand)
			{
				vector5 = hand - points[0];
			}
			else if (flag)
			{
				vector5 = InkComponent.GetLaunchPosition(camera, previewThrower, previewItem) - points[0];
			}
			float num3 = sampleTimes[count - 1];
			for (int j = 0; j < count; j++)
			{
				float num4 = ((num2 > 0.0001f) ? (progressAlongPath[j] / num2) : 1f);
				progressAlongPath[j] = num4;
				float num5 = ((num3 > 0f) ? (sampleTimes[j] / num3) : 1f);
				displayPoints[j] = points[j] + vector5 * (1f - num5);
				screenPoints[j] = camera.WorldToScreenPoint(displayPoints[j]);
			}
			for (int k = 0; k < count; k++)
			{
				Vector2 vector6 = ((k > 0 && screenPoints[k - 1].z >= num) ? ((Vector2)(screenPoints[k] - screenPoints[k - 1])).normalized : Vector2.zero);
				Vector2 vector7 = ((k + 1 < count && screenPoints[k + 1].z >= num) ? ((Vector2)(screenPoints[k + 1] - screenPoints[k])).normalized : Vector2.zero);
				if (vector6.sqrMagnitude < 0.01f)
				{
					vector6 = vector7;
				}
				if (vector7.sqrMagnitude < 0.01f)
				{
					vector7 = vector6;
				}
				Vector2 vector8 = new Vector2(0f - vector7.y, vector7.x);
				Vector2 normalized = (vector6 + vector7).normalized;
				Vector2 vector9 = new Vector2(0f - normalized.y, normalized.x);
				ribbonSides[k] = ((normalized.sqrMagnitude > 0.01f) ? (vector9 / Mathf.Max(0.5f, Vector2.Dot(vector9, vector8))) : vector8);
			}
			for (int l = 1; l < count; l++)
			{
				float z = screenPoints[l - 1].z;
				float z2 = screenPoints[l].z;
				if (!(z < num) || !(z2 < num))
				{
					float num6 = ((z < num) ? ((num - z) / (z2 - z)) : 0f);
					float num7 = ((z2 < num) ? ((num - z) / (z2 - z)) : 1f);
					Vector3 vector10 = ((num6 > 0f) ? camera.WorldToScreenPoint(Vector3.Lerp(displayPoints[l - 1], displayPoints[l], num6)) : screenPoints[l - 1]);
					Vector3 vector11 = ((num7 < 1f) ? camera.WorldToScreenPoint(Vector3.Lerp(displayPoints[l - 1], displayPoints[l], num7)) : screenPoints[l]);
					Vector2 normalized2 = ((Vector2)(vector11 - vector10)).normalized;
					if (!(normalized2.sqrMagnitude < 0.01f))
					{
						Vector2 vector12 = new Vector2(0f - normalized2.y, normalized2.x);
						int count2 = trailVertices.Count;
						AddRibbonPair(camera, vector10, (num6 > 0f) ? vector12 : ribbonSides[l - 1], Mathf.Lerp(progressAlongPath[l - 1], progressAlongPath[l], num6), num);
						AddRibbonPair(camera, vector11, (num7 < 1f) ? vector12 : ribbonSides[l], Mathf.Lerp(progressAlongPath[l - 1], progressAlongPath[l], num7), num);
						trailTriangles.Add(count2);
						trailTriangles.Add(count2 + 2);
						trailTriangles.Add(count2 + 1);
						trailTriangles.Add(count2 + 1);
						trailTriangles.Add(count2 + 2);
						trailTriangles.Add(count2 + 3);
					}
				}
			}
		}
		trailMesh.Clear();
		trailMesh.SetVertices(trailVertices);
		trailMesh.SetUVs(0, trailUVs);
		trailMesh.SetColors(trailColors);
		trailMesh.SetTriangles(trailTriangles, 0, calculateBounds: false);
		trailMesh.RecalculateBounds();
	}

	private void AddRibbonPair(Camera camera, Vector3 centre, Vector2 side, float progress, float minDepth)
	{
		float num = Mathf.Max(0.5f, settings.lineWidthPixels) * 0.5f * Mathf.Max(0f, settings.widthAlongPath?.Evaluate(progress) ?? 1f);
		float num2 = Mathf.Clamp01(settings.opacityAlongPath?.Evaluate(progress) ?? 1f);
		if (settings.enableNearFade && settings.nearFadeDistance > 0f)
		{
			num2 *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(minDepth, minDepth + settings.nearFadeDistance, centre.z));
		}
		for (int i = 0; i < 2; i++)
		{
			Vector2 vector5 = side * ((i == 0) ? num : (0f - num));
			Vector3 position = centre + new Vector3(vector5.x, vector5.y, 0f);
			trailVertices.Add(root.transform.InverseTransformPoint(camera.ScreenToWorldPoint(position)));
			trailUVs.Add(new Vector2(progress, i));
			trailColors.Add(new Color(1f, 1f, 1f, num2));
		}
	}
}
