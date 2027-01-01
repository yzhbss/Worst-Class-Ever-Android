using System.Collections.Generic;
using Luban;

namespace cfg
{
	public class TbFx
	{
		private readonly Dictionary<int, Fx> _dataMap;

		private readonly List<Fx> _dataList;

		public Dictionary<int, Fx> DataMap => _dataMap;

		public List<Fx> DataList => _dataList;

		public Fx this[int key] => _dataMap[key];

		public TbFx(JSONNode _buf)
		{
			int count = _buf.Count;
			_dataMap = new Dictionary<int, Fx>(count);
			_dataList = new List<Fx>(count);
			foreach (JSONNode child in _buf.Children)
			{
				if (!child.IsObject)
				{
					throw new SerializationException();
				}
				Fx fx = Fx.DeserializeFx(child);
				_dataList.Add(fx);
				_dataMap.Add(fx.ID, fx);
			}
		}

		public Fx GetOrDefault(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public Fx Get(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public void ResolveRef(Tables tables)
		{
			foreach (Fx data in _dataList)
			{
				data.ResolveRef(tables);
			}
		}
	}
}
