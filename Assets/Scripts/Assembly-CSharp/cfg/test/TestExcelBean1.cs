using Luban;

namespace cfg.test
{
	public sealed class TestExcelBean1 : BeanBase
	{
		public readonly int X1;

		public readonly string X2;

		public readonly int X3;

		public readonly float X4;

		public const int __ID__ = -1738345160;

		public TestExcelBean1(JSONNode _buf)
		{
			if (!_buf["x1"].IsNumber)
			{
				throw new SerializationException();
			}
			X1 = _buf["x1"];
			if (!_buf["x2"].IsString)
			{
				throw new SerializationException();
			}
			X2 = _buf["x2"];
			if (!_buf["x3"].IsNumber)
			{
				throw new SerializationException();
			}
			X3 = _buf["x3"];
			if (!_buf["x4"].IsNumber)
			{
				throw new SerializationException();
			}
			X4 = _buf["x4"];
		}

		public static TestExcelBean1 DeserializeTestExcelBean1(JSONNode _buf)
		{
			return new TestExcelBean1(_buf);
		}

		public override int GetTypeId()
		{
			return -1738345160;
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] obj = new string[9] { "{ x1:", null, null, null, null, null, null, null, null };
			int x = X1;
			obj[1] = x.ToString();
			obj[2] = ",x2:";
			obj[3] = X2;
			obj[4] = ",x3:";
			x = X3;
			obj[5] = x.ToString();
			obj[6] = ",x4:";
			float x2 = X4;
			obj[7] = x2.ToString();
			obj[8] = ",}";
			return string.Concat(obj);
		}
	}
}
