using System.Collections.Generic;
using Luban;

namespace cfg
{
	public class TbUnit
	{
		private readonly Dictionary<int, Unit> _dataMap;

		private readonly List<Unit> _dataList;

		public Dictionary<int, Unit> DataMap => _dataMap;

		public List<Unit> DataList => _dataList;

		public Unit this[int key] => _dataMap[key];

		public TbUnit(JSONNode _buf)
		{
			int count = _buf.Count;
			_dataMap = new Dictionary<int, Unit>(count);
			_dataList = new List<Unit>(count);
			foreach (JSONNode child in _buf.Children)
			{
				if (!child.IsObject)
				{
					throw new SerializationException();
				}
				Unit unit = Unit.DeserializeUnit(child);
				_dataList.Add(unit);
				_dataMap.Add(unit.Id, unit);
			}
		}

		public Unit GetOrDefault(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public Unit Get(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public void ResolveRef(Tables tables)
		{
			foreach (Unit data in _dataList)
			{
				data.ResolveRef(tables);
			}
		}
	}
}
