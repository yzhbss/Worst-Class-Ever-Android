using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

public class ObjectModel : MonoBehaviour, IRecycle
{
	private struct ColliderState
	{
		public Collider collider;

		public bool enabled;

		public bool isTrigger;

		public int layer;

		public int excludeLayers;

		public CapsuleCollider capsule;

		public Vector3 center;

		public float height;

		public float radius;

		public int direction;
	}

	private struct BodyState
	{
		public Rigidbody body;

		public bool isKinematic;

		public bool useGravity;

		public bool detectCollisions;

		public RigidbodyConstraints constraints;

		public CollisionDetectionMode collisionDetection;

		public RigidbodyInterpolation interpolation;

		public float mass;

		public float drag;

		public float angularDrag;
	}

	public const uint OUTLINE_RENDERING_LAYER = 2u;

	internal const uint DetectorOutlineLayer = 4u;

	private List<Renderer> detectorRenderers;

	private static readonly Dictionary<Renderer, int> outlineOwners = new Dictionary<Renderer, int>();

	private static bool suppressCharacterSelection;

	[NonSerialized]
	private List<Renderer> selectedRenderers;

	[NonSerialized]
	private List<Renderer> throwTargetRenderers;

	public int markUnitID;

	public ulong UID;

	[SerializeField]
	protected bool IsLocal;

	public bool IsNeedParts;

	private Dictionary<EUnitPartType, Transform> mParts = new Dictionary<EUnitPartType, Transform>();

	private bool baselineCaptured;

	private Scene sourceScene;

	private Transform sourceParent;

	private Vector3 sourcePosition;

	private Quaternion sourceRotation;

	private Vector3 sourceScale;

	private Vector3 sourceWorldPosition;

	private Quaternion sourceWorldRotation;

	private readonly List<ColliderState> colliderStates = new List<ColliderState>();

	private readonly List<BodyState> bodyStates = new List<BodyState>();

	public string path { get; set; }

	internal GroundItemMovementComponent GroundItemMovement { get; private set; }

	public Dictionary<EUnitPartType, Transform> Parts => mParts;

	internal static uint BindingVersion { get; private set; }

	public void PrepareForBind()
	{
		if (!baselineCaptured)
		{
			baselineCaptured = true;
			sourceScene = base.gameObject.scene;
			sourceParent = base.transform.parent;
			sourcePosition = base.transform.localPosition;
			sourceRotation = base.transform.localRotation;
			sourceScale = base.transform.localScale;
			sourceWorldPosition = base.transform.position;
			sourceWorldRotation = base.transform.rotation;
			Collider[] componentsInChildren = GetComponentsInChildren<Collider>(includeInactive: true);
			foreach (Collider collider in componentsInChildren)
			{
				if (!(collider.GetComponentInParent<ObjectModel>(includeInactive: true) != this))
				{
					CapsuleCollider capsuleCollider = collider as CapsuleCollider;
					colliderStates.Add(new ColliderState
					{
						collider = collider,
						enabled = collider.enabled,
						isTrigger = collider.isTrigger,
						layer = collider.gameObject.layer,
						excludeLayers = collider.excludeLayers,
						capsule = capsuleCollider,
						center = ((capsuleCollider != null) ? capsuleCollider.center : default(Vector3)),
						height = ((capsuleCollider != null) ? capsuleCollider.height : 0f),
						radius = ((capsuleCollider != null) ? capsuleCollider.radius : 0f),
						direction = ((capsuleCollider != null) ? capsuleCollider.direction : 0)
					});
				}
			}
			Rigidbody[] componentsInChildren2 = GetComponentsInChildren<Rigidbody>(includeInactive: true);
			foreach (Rigidbody rigidbody in componentsInChildren2)
			{
				if (!(rigidbody.GetComponentInParent<ObjectModel>(includeInactive: true) != this))
				{
					bodyStates.Add(new BodyState
					{
						body = rigidbody,
						isKinematic = rigidbody.isKinematic,
						useGravity = rigidbody.useGravity,
						detectCollisions = rigidbody.detectCollisions,
						constraints = rigidbody.constraints,
						collisionDetection = rigidbody.collisionDetectionMode,
						interpolation = rigidbody.interpolation,
						mass = rigidbody.mass,
						drag = rigidbody.drag,
						angularDrag = rigidbody.angularDrag
					});
				}
			}
		}
		else
		{
			RestorePhysics();
		}
	}

	internal void SetSolidColliderExclusions(int layers, bool exclude)
	{
		foreach (ColliderState colliderState in colliderStates)
		{
			Collider collider = colliderState.collider;
			if (!(collider == null) && !(collider.GetComponentInParent<ObjectModel>(includeInactive: true) != this))
			{
				int num = layers & ~colliderState.excludeLayers;
				int num2 = collider.excludeLayers;
				int num3 = ((exclude && !collider.isTrigger) ? (num2 | num) : (num2 & ~num));
				if (num3 != num2)
				{
					collider.excludeLayers = num3;
				}
			}
		}
	}

	private void RestorePhysics()
	{
		foreach (ColliderState colliderState in colliderStates)
		{
			if (colliderState.collider == null || colliderState.collider.GetComponentInParent<ObjectModel>(includeInactive: true) != this)
			{
				continue;
			}
			if (colliderState.collider.enabled != colliderState.enabled)
			{
				colliderState.collider.enabled = colliderState.enabled;
			}
			if (colliderState.collider.isTrigger != colliderState.isTrigger)
			{
				colliderState.collider.isTrigger = colliderState.isTrigger;
			}
			if (colliderState.collider.gameObject.layer != colliderState.layer)
			{
				colliderState.collider.gameObject.layer = colliderState.layer;
			}
			if (colliderState.capsule != null)
			{
				if (colliderState.capsule.center != colliderState.center)
				{
					colliderState.capsule.center = colliderState.center;
				}
				if (colliderState.capsule.height != colliderState.height)
				{
					colliderState.capsule.height = colliderState.height;
				}
				if (colliderState.capsule.radius != colliderState.radius)
				{
					colliderState.capsule.radius = colliderState.radius;
				}
				if (colliderState.capsule.direction != colliderState.direction)
				{
					colliderState.capsule.direction = colliderState.direction;
				}
			}
		}
		foreach (BodyState bodyState in bodyStates)
		{
			Rigidbody body = bodyState.body;
			if (body == null || body.GetComponentInParent<ObjectModel>(includeInactive: true) != this)
			{
				continue;
			}
			if (body.velocity.sqrMagnitude > 0f || body.angularVelocity.sqrMagnitude > 0f)
			{
				if (body.isKinematic)
				{
					body.isKinematic = false;
				}
				body.velocity = Vector3.zero;
				body.angularVelocity = Vector3.zero;
			}
			if (body.useGravity != bodyState.useGravity)
			{
				body.useGravity = bodyState.useGravity;
			}
			if (body.detectCollisions != bodyState.detectCollisions)
			{
				body.detectCollisions = bodyState.detectCollisions;
			}
			if (body.constraints != bodyState.constraints)
			{
				body.constraints = bodyState.constraints;
			}
			if (body.interpolation != bodyState.interpolation)
			{
				body.interpolation = bodyState.interpolation;
			}
			if (body.mass != bodyState.mass)
			{
				body.mass = bodyState.mass;
			}
			if (body.drag != bodyState.drag)
			{
				body.drag = bodyState.drag;
			}
			if (body.angularDrag != bodyState.angularDrag)
			{
				body.angularDrag = bodyState.angularDrag;
			}
			if (body.isKinematic != bodyState.isKinematic)
			{
				if (bodyState.isKinematic && body.collisionDetectionMode != CollisionDetectionMode.Discrete && body.collisionDetectionMode != CollisionDetectionMode.ContinuousSpeculative)
				{
					body.collisionDetectionMode = CollisionDetectionMode.Discrete;
				}
				body.isKinematic = bodyState.isKinematic;
			}
			if (body.collisionDetectionMode != bodyState.collisionDetection)
			{
				body.collisionDetectionMode = bodyState.collisionDetection;
			}
		}
	}

	public void Recycle()
	{
		Select(select: false);
	}

	public virtual void OnBind(LogicObject logicObject)
	{
		BindingVersion++;
		UID = logicObject.UID;
		IsLocal = logicObject.isLocal;
		GroundItemMovement = (logicObject as Unit)?.GetComponent<GroundItemMovementComponent>();
		mParts.Clear();
		if (!IsNeedParts)
		{
			return;
		}
		UnitPart[] componentsInChildren = base.transform.GetComponentsInChildren<UnitPart>(includeInactive: true);
		if (componentsInChildren == null)
		{
			return;
		}
		UnitPart[] array = componentsInChildren;
		foreach (UnitPart unitPart in array)
		{
			if (unitPart != null && unitPart.GetComponentInParent<ObjectModel>(includeInactive: true) == this)
			{
				mParts[unitPart.PartType] = unitPart.transform;
			}
		}
	}

	public virtual void OnDisBind()
	{
		BindingVersion++;
		GroundItemMovement = null;
		ClearOutline(ref selectedRenderers);
		ClearOutline(ref throwTargetRenderers);
		SetDetectorOutline(selected: false);
		base.gameObject.SetActive(value: false);
		RestorePhysics();
		if (!string.IsNullOrEmpty(path))
		{
			base.transform.SetParent(GameRoot.Inst.ObjPoolRoot);
			base.transform.localPosition = Vector3.zero;
			base.transform.localRotation = Quaternion.identity;
			base.transform.localScale = sourceScale;
		}
		else if (baselineCaptured && sourceScene.IsValid() && sourceScene.isLoaded)
		{
			Transform transform = ((sourceParent != null && sourceParent.gameObject.scene == sourceScene) ? sourceParent : null);
			if (base.gameObject.scene != sourceScene)
			{
				base.transform.SetParent(null, worldPositionStays: true);
				UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(base.gameObject, sourceScene);
			}
			if (base.transform.parent != transform)
			{
				base.transform.SetParent(transform, worldPositionStays: true);
			}
			if (transform != null)
			{
				base.transform.localPosition = sourcePosition;
				base.transform.localRotation = sourceRotation;
			}
			else
			{
				base.transform.SetPositionAndRotation(sourceWorldPosition, sourceWorldRotation);
			}
			base.transform.localScale = sourceScale;
		}
		else
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
		UID = 0uL;
		IsLocal = false;
		mParts.Clear();
	}

	public void Select(bool select)
	{
		SetOutline(select, ref selectedRenderers);
	}

	internal void SelectPart(Transform part)
	{
		SetOutline(part != null, ref selectedRenderers, includeMountedModels: true, part);
	}

	internal void SelectThrowTarget(bool select, bool includeMountedModels = true)
	{
		SetOutline(select, ref throwTargetRenderers, includeMountedModels);
	}

	internal static void SetCharacterSelectionSuppressed(bool suppressed)
	{
		if (suppressCharacterSelection == suppressed)
		{
			return;
		}
		suppressCharacterSelection = suppressed;
		foreach (Renderer key in outlineOwners.Keys)
		{
			if (key != null)
			{
				ApplySelectionLayer(key);
			}
		}
	}

	private static void ApplySelectionLayer(Renderer render)
	{
		if ((render.renderingLayerMask & 4) != 0 || (suppressCharacterSelection && render.GetComponentInParent<CharacterLayerLayout>(includeInactive: true) != null))
		{
			render.renderingLayerMask &= 4294967293u;
		}
		else
		{
			render.renderingLayerMask |= 2u;
		}
	}

	internal void SetDetectorOutline(bool selected)
	{
		if (selected == (detectorRenderers != null))
		{
			return;
		}
		if (selected)
		{
			detectorRenderers = CollectionPool<List<Renderer>, Renderer>.Get();
			GetComponentsInChildren(includeInactive: true, detectorRenderers);
			for (int num = detectorRenderers.Count - 1; num >= 0; num--)
			{
				Renderer renderer = detectorRenderers[num];
				if ((!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) || renderer.GetComponentInParent<ObjectModel>(includeInactive: true) != this || renderer.CompareTag("NoHighLight") || renderer.TryGetComponent<TMP_Text>(out var _))
				{
					detectorRenderers.RemoveAt(num);
				}
				else
				{
					renderer.renderingLayerMask = (renderer.renderingLayerMask & 0xFFFFFFFDu) | 4;
				}
			}
			return;
		}
		foreach (Renderer detectorRenderer in detectorRenderers)
		{
			if (!(detectorRenderer == null))
			{
				detectorRenderer.renderingLayerMask &= 4294967291u;
				if (outlineOwners.ContainsKey(detectorRenderer))
				{
					ApplySelectionLayer(detectorRenderer);
				}
			}
		}
		CollectionPool<List<Renderer>, Renderer>.Release(detectorRenderers);
		detectorRenderers = null;
	}

	private void SetOutline(bool select, ref List<Renderer> renderers, bool includeMountedModels = true, Transform root = null)
	{
		ClearOutline(ref renderers);
		if (!select)
		{
			return;
		}
		renderers = CollectionPool<List<Renderer>, Renderer>.Get();
		((root != null) ? root : base.transform).GetComponentsInChildren(includeInactive: true, renderers);
		for (int num = renderers.Count - 1; num >= 0; num--)
		{
			Renderer renderer = renderers[num];
			if (renderer.gameObject.CompareTag("NoHighLight") || (!includeMountedModels && renderer.GetComponentInParent<ObjectModel>(includeInactive: true) != this))
			{
				renderers.RemoveAt(num);
			}
			else
			{
				outlineOwners.TryGetValue(renderer, out var value);
				outlineOwners[renderer] = value + 1;
				ApplySelectionLayer(renderer);
			}
		}
	}

	private void ClearOutline(ref List<Renderer> renderers)
	{
		if (renderers == null)
		{
			return;
		}
		foreach (Renderer renderer in renderers)
		{
			int num = outlineOwners[renderer] - 1;
			if (num > 0)
			{
				outlineOwners[renderer] = num;
				continue;
			}
			outlineOwners.Remove(renderer);
			if (renderer != null)
			{
				renderer.renderingLayerMask &= 4294967293u;
			}
		}
		CollectionPool<List<Renderer>, Renderer>.Release(renderers);
		renderers = null;
	}

	private void OnDestroy()
	{
		BindingVersion++;
		ClearOutline(ref selectedRenderers);
		ClearOutline(ref throwTargetRenderers);
		SetDetectorOutline(selected: false);
	}

	public static bool HasOutlineTarget(int cameraCullingMask)
	{
		foreach (Renderer key in outlineOwners.Keys)
		{
			if (key != null && (key.renderingLayerMask & 2) != 0 && key.enabled && !key.forceRenderingOff && key.gameObject.activeInHierarchy && (cameraCullingMask & (1 << key.gameObject.layer)) != 0)
			{
				return true;
			}
		}
		return false;
	}

	public Transform GetPart(EUnitPartType unitPartType)
	{
		return mParts.GetValueOrDefault(unitPartType);
	}
}
