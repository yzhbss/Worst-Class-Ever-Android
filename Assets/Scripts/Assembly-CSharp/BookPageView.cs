using UnityEngine;

public sealed class BookPageView : MonoBehaviour
{
	public Material[] chinesePages;

	public Material[] mathPages;

	public Material[] englishPages;

	private Renderer[] bookMeshes;

	private SkinnedMeshRenderer[] bookSkins;

	private Mesh colliderMesh;

	private bool refreshPoseColliders;

	private Animator bookAnimator;

	private bool standing;

	private static readonly int BookStand = Animator.StringToHash("BookStand");

	private static readonly int TurnPage = Animator.StringToHash("TurnPage");

	private static readonly int TurnState = Animator.StringToHash("Base Layer.Turn");

	private static readonly int StandTurnState = Animator.StringToHash("Base Layer.StandTurn");

	private static readonly int IdleState = Animator.StringToHash("Base Layer.Idle");

	private static readonly int StandState = Animator.StringToHash("Base Layer.Stand");

	private Material turningTo;

	private Material latestPage;

	public bool IsTurning => turningTo != null;

	private void OnEnable()
	{
		refreshPoseColliders = true;
		SetStanding(standing);
	}

	public void SetStanding(bool value)
	{
		if (standing != value)
		{
			refreshPoseColliders = true;
		}
		standing = value;
		if (bookAnimator == null)
		{
			bookAnimator = GetComponentInChildren<Animator>(includeInactive: true);
		}
		if (bookAnimator != null && bookAnimator.isActiveAndEnabled)
		{
			bookAnimator.SetBool(BookStand, standing);
		}
	}

	private void LateUpdate()
	{
		if (!refreshPoseColliders || bookAnimator == null || !bookAnimator.isInitialized || !bookAnimator.isActiveAndEnabled)
		{
			return;
		}
		if (bookSkins == null)
		{
			bookSkins = GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
		}
		SkinnedMeshRenderer[] array = bookSkins;
		foreach (SkinnedMeshRenderer skinnedMeshRenderer in array)
		{
			if (skinnedMeshRenderer.enabled && skinnedMeshRenderer.gameObject.activeInHierarchy && !(skinnedMeshRenderer.sharedMesh == null) && skinnedMeshRenderer.TryGetComponent<BoxCollider>(out var component))
			{
				if (colliderMesh == null)
				{
					colliderMesh = new Mesh
					{
						name = "BookColliderPose"
					};
				}
				skinnedMeshRenderer.BakeMesh(colliderMesh, useScale: true);
				colliderMesh.RecalculateBounds();
				Bounds bounds = colliderMesh.bounds;
				component.center = bounds.center;
				component.size = bounds.size;
			}
		}
		AnimatorStateInfo currentAnimatorStateInfo = bookAnimator.GetCurrentAnimatorStateInfo(0);
		if (!bookAnimator.IsInTransition(0) && currentAnimatorStateInfo.fullPathHash == (standing ? StandState : IdleState))
		{
			refreshPoseColliders = false;
		}
	}

	private void OnDestroy()
	{
		if (colliderMesh != null)
		{
			Object.Destroy(colliderMesh);
		}
	}

	public void ShowPage(EBookSubject subject, int page, bool animate)
	{
		Material[] array = subject switch
		{
			EBookSubject.Math => mathPages, 
			EBookSubject.English => englishPages, 
			_ => chinesePages, 
		};
		if (array == null || page < 1 || page > array.Length || array[page - 1] == null)
		{
			return;
		}
		Material material = array[page - 1];
		if (!animate && turningTo != null && latestPage == material)
		{
			return;
		}
		latestPage = material;
		if (animate && base.isActiveAndEnabled)
		{
			if (bookAnimator == null)
			{
				bookAnimator = GetComponentInChildren<Animator>(includeInactive: true);
			}
			if (bookAnimator != null && bookAnimator.isActiveAndEnabled && bookAnimator.HasState(0, standing ? StandTurnState : TurnState))
			{
				if (IsTurning)
				{
					turningTo = material;
				}
				else
				{
					StartTurn(material);
				}
				return;
			}
		}
		turningTo = null;
		ApplyMaterial(material);
	}

	private void StartTurn(Material destination)
	{
		turningTo = destination;
		bookAnimator.SetTrigger(TurnPage);
	}

	public void FinishTurn()
	{
		if (!(turningTo == null))
		{
			ApplyMaterial(turningTo);
			turningTo = null;
		}
	}

	private void OnDisable()
	{
		if (!(turningTo == null))
		{
			if (bookAnimator != null)
			{
				bookAnimator.ResetTrigger(TurnPage);
			}
			turningTo = null;
			ApplyMaterial(latestPage);
		}
	}

	private void ApplyMaterial(Material material)
	{
		if (bookMeshes == null)
		{
			bookMeshes = GetComponentsInChildren<Renderer>(includeInactive: true);
		}
		Renderer[] array = bookMeshes;
		foreach (Renderer renderer in array)
		{
			Material[] sharedMaterials = renderer.sharedMaterials;
			for (int j = 0; j < sharedMaterials.Length; j++)
			{
				sharedMaterials[j] = material;
			}
			renderer.sharedMaterials = sharedMaterials;
		}
	}
}
