using UnityEngine;

namespace SpiritMod;

public sealed class CachedRef<T> where T : class
{
	private T _value;

	public T Value => _value;

	public bool IsValid()
	{
		if (_value == null)
		{
			return false;
		}
		T value = _value;
		Object val = (Object)(object)((value is Object) ? value : null);
		if (val != null)
		{
			return val != (Object)null;
		}
		return true;
	}

	public void Update(T newValue)
	{
		_value = newValue;
	}

	public void Invalidate()
	{
		_value = null;
	}
}
