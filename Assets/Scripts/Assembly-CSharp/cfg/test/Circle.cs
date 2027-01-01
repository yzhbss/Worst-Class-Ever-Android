using Luban;

namespace cfg.test
{
	public sealed class Circle : Shape
	{
		public readonly float Radius;

		public const int __ID__ = 2131829196;

		public Circle(JSONNode _buf)
			: base(_buf)
		{
			if (!_buf["radius"].IsNumber)
			{
				throw new SerializationException();
			}
			Radius = _buf["radius"];
		}

		public static Circle DeserializeCircle(JSONNode _buf)
		{
			return new Circle(_buf);
		}

		public override int GetTypeId()
		{
			return 2131829196;
		}

		public override void ResolveRef(Tables tables)
		{
			base.ResolveRef(tables);
		}

		public override string ToString()
		{
			float radius = Radius;
			return "{ radius:" + radius + ",}";
		}
	}
}
