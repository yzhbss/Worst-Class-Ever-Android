using Luban;

namespace cfg.test
{
	public sealed class Rectangle : Shape
	{
		public readonly float Width;

		public readonly float Height;

		public const int __ID__ = -31893773;

		public Rectangle(JSONNode _buf)
			: base(_buf)
		{
			if (!_buf["width"].IsNumber)
			{
				throw new SerializationException();
			}
			Width = _buf["width"];
			if (!_buf["height"].IsNumber)
			{
				throw new SerializationException();
			}
			Height = _buf["height"];
		}

		public static Rectangle DeserializeRectangle(JSONNode _buf)
		{
			return new Rectangle(_buf);
		}

		public override int GetTypeId()
		{
			return -31893773;
		}

		public override void ResolveRef(Tables tables)
		{
			base.ResolveRef(tables);
		}

		public override string ToString()
		{
			string[] obj = new string[5] { "{ width:", null, null, null, null };
			float width = Width;
			obj[1] = width.ToString();
			obj[2] = ",height:";
			width = Height;
			obj[3] = width.ToString();
			obj[4] = ",}";
			return string.Concat(obj);
		}
	}
}
