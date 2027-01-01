using Luban;

namespace cfg.test
{
	public abstract class Shape : BeanBase
	{
		public Shape(JSONNode _buf)
		{
		}

		public static Shape DeserializeShape(JSONNode _buf)
		{
			string text = _buf["$type"];
			if (!(text == "Circle"))
			{
				if (text == "Rectangle")
				{
					return new Rectangle(_buf);
				}
				throw new SerializationException();
			}
			return new Circle(_buf);
		}

		public virtual void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			return "{ }";
		}
	}
}
