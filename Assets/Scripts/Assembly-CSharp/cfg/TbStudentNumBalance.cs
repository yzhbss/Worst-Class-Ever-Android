using System.Collections.Generic;
using Luban;

namespace cfg
{
	public class TbStudentNumBalance
	{
		private readonly Dictionary<int, StudentNumBalance> _dataMap;

		private readonly List<StudentNumBalance> _dataList;

		public Dictionary<int, StudentNumBalance> DataMap => _dataMap;

		public List<StudentNumBalance> DataList => _dataList;

		public StudentNumBalance this[int key] => _dataMap[key];

		public TbStudentNumBalance(JSONNode _buf)
		{
			int count = _buf.Count;
			_dataMap = new Dictionary<int, StudentNumBalance>(count);
			_dataList = new List<StudentNumBalance>(count);
			foreach (JSONNode child in _buf.Children)
			{
				if (!child.IsObject)
				{
					throw new SerializationException();
				}
				StudentNumBalance studentNumBalance = StudentNumBalance.DeserializeStudentNumBalance(child);
				_dataList.Add(studentNumBalance);
				_dataMap.Add(studentNumBalance.Id, studentNumBalance);
			}
		}

		public StudentNumBalance GetOrDefault(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public StudentNumBalance Get(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public void ResolveRef(Tables tables)
		{
			foreach (StudentNumBalance data in _dataList)
			{
				data.ResolveRef(tables);
			}
		}
	}
}
