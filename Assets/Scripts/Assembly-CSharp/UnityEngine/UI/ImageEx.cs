namespace UnityEngine.UI
{
	public class ImageEx : Image
	{
		public string Key;

		public void SetImage()
		{
			string.IsNullOrEmpty(Key);
		}

		protected override void OnPopulateMesh(VertexHelper toFill)
		{
			if ((base.overrideSprite != null && base.overrideSprite.texture == null) || base.overrideSprite == null)
			{
				toFill.Clear();
			}
			else
			{
				base.OnPopulateMesh(toFill);
			}
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			if (!string.IsNullOrEmpty(Key))
			{
				SetImage();
			}
		}

		protected override void OnDisable()
		{
			base.OnDisable();
			string.IsNullOrEmpty(Key);
		}
	}
}
