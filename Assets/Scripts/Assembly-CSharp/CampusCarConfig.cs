using System;
using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
public sealed class CampusCarConfig : AutoSyncObject
{
	[Serializable]
	internal struct RoutePoint
	{
		public Vector3 position;

		public Vector3 heading;

		public float distance;
	}

	[Serializable]
	internal struct RouteData
	{
		public Transform source;

		public Vector3 origin;

		public Vector3 scale;

		public Vector3 parked;

		public Quaternion rotation;

		public RoutePoint[] points;

		public float startDistance;
	}

	[InspectorName("车辆刚体")]
	public Rigidbody body;

	[InspectorName("推挤范围")]
	public BoxCollider bumper;

	[Tooltip("路线子节点按行车方向排列。车辆在场地远端回绕。")]
	public Transform route;

	[Min(0f)]
	[Tooltip("路线首尾的进出过渡长度，设为零时沿用原有回绕显示。")]
	public float loopFadeDistance;

	[FormerlySerializedAs("resumeFromStop")]
	[Tooltip("勾选后，车辆沿不经过校园斑马线的路线连续行驶。经过斑马线的支路车辆由对应信号灯放行。")]
	public bool ignoreCrosswalkSignal;

	[Tooltip("模型车头与路线方向之间的角度差。")]
	public float modelYaw;

	[Tooltip("用于替换原车外观的纯模型预制体。留空则沿用原车外观。")]
	public GameObject vehicleVisual;

	[Tooltip("新模型相对行驶方向的 Y 轴修正角度。")]
	public float visualYaw;

	[Tooltip("沿车道局部 X 轴向正方向行驶")]
	public bool eastbound;

	[Min(1f)]
	[InspectorName("车道半长（米）")]
	public float laneHalfLength = 22f;

	[Min(0f)]
	[InspectorName("车速（米／秒）")]
	public float speed = 4.5f;

	[Min(0f)]
	[InspectorName("停车间距（米）")]
	public float stopGap = 0.65f;

	[Min(0f)]
	[InspectorName("加减速时间（秒）")]
	public float rampSeconds = 0.65f;

	[Min(0f)]
	[InspectorName("起步延迟（秒）")]
	public float startDelay;

	[SerializeField]
	[HideInInspector]
	private RouteData bakedRoute;

	internal RouteData GetRoute()
	{
		if (bakedRoute.source == route && bakedRoute.points?.Length == route.childCount && bakedRoute.scale == route.lossyScale && bakedRoute.rotation == route.rotation && (body.transform.position - route.position - bakedRoute.parked).sqrMagnitude < 1E-06f)
		{
			return bakedRoute;
		}
		return BuildRoute();
	}

	private RouteData BuildRoute()
	{
		RoutePoint[] array = new RoutePoint[route.childCount];
		Vector3 position = body.transform.position;
		RouteData result = new RouteData
		{
			source = route,
			origin = route.position,
			rotation = route.rotation,
			scale = route.lossyScale,
			parked = position - route.position,
			points = array
		};
		float num = float.PositiveInfinity;
		array[0].position = route.GetChild(0).position;
		for (int i = 1; i < array.Length; i++)
		{
			ref RoutePoint reference = ref array[i - 1];
			ref RoutePoint reference2 = ref array[i];
			reference2.position = route.GetChild(i).position;
			Vector3 vector = reference2.position - reference.position;
			Vector3 normalized = vector.normalized;
			reference.heading = ((i == 1) ? normalized : (reference.heading + normalized).normalized);
			reference2.heading = normalized;
			float magnitude = vector.magnitude;
			reference2.distance = reference.distance + magnitude;
			if (!(magnitude <= 0.001f))
			{
				float num2 = Mathf.Clamp01(Vector3.Dot(position - reference.position, vector) / (magnitude * magnitude));
				float sqrMagnitude = (position - (reference.position + vector * num2)).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result.startDistance = reference.distance + magnitude * num2;
				}
			}
		}
		return result;
	}
}
