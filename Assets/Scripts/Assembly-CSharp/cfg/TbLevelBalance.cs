using System.Collections.Generic;
using Luban;

namespace cfg
{
	public class TbLevelBalance
	{
		private readonly Dictionary<int, LevelBalance> _dataMap;

		private readonly List<LevelBalance> _dataList;

		public Dictionary<int, LevelBalance> DataMap => _dataMap;

		public List<LevelBalance> DataList => _dataList;

		public LevelBalance this[int key] => _dataMap[key];

		public TbLevelBalance(JSONNode _buf)
		{
			int count = _buf.Count;
			_dataMap = new Dictionary<int, LevelBalance>(count);
			_dataList = new List<LevelBalance>(count);
			foreach (JSONNode child in _buf.Children)
			{
				if (!child.IsObject)
				{
					throw new SerializationException();
				}
				LevelBalance levelBalance = LevelBalance.DeserializeLevelBalance(child);
				_dataList.Add(levelBalance);
				_dataMap.Add(levelBalance.FloorId, levelBalance);
			}
		}

		public LevelBalance GetOrDefault(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public LevelBalance Get(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public void ResolveRef(Tables tables)
		{
			foreach (LevelBalance data in _dataList)
			{
				data.ResolveRef(tables);
			}
		}
	}
}
