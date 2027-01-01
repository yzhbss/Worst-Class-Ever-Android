using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

internal static class FakeBellSeatPlan
{
	[CompilerGenerated]
	private sealed class _003CChoose_003Ed__0 : IEnumerable<(int student, int seat)>, IEnumerable, IEnumerator<(int student, int seat)>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private (int student, int seat) _003C_003E2__current;

		private int _003C_003El__initialThreadId;

		private int[] original;

		public int[] _003C_003E3__original;

		private sbyte[,] reachable;

		public sbyte[,] _003C_003E3__reachable;

		private int[] seatFor;

		public int[] _003C_003E3__seatFor;

		private int _003Cstudents_003E5__2;

		private int _003Cseats_003E5__3;

		private int[] _003Csitter_003E5__4;

		private int[] _003CstudentCost_003E5__5;

		private int[] _003CseatCost_003E5__6;

		private int[] _003Cvia_003E5__7;

		private Queue<int> _003Cqueue_003E5__8;

		private int _003Cstudent_003E5__9;

		private int _003Cseat_003E5__10;

		private int _003Ccost_003E5__11;

		(int student, int seat) IEnumerator<(int student, int seat)>.Current
		{
			[DebuggerHidden]
			get
			{
				return System_002ECollections_002EGeneric_002EIEnumerator_003C_0028System_002EInt32student_002CSystem_002EInt32seat_0029_003E_002Eget_Current();
			}
		}

		object IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		[DebuggerHidden]
		public _003CChoose_003Ed__0(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
			_003C_003El__initialThreadId = Environment.CurrentManagedThreadId;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			int num = _003C_003E1__state;
			if (num != 0)
			{
				if (num != 1)
				{
					return false;
				}
				_003C_003E1__state = -1;
				goto IL_01b1;
			}
			_003C_003E1__state = -1;
			_003Cstudents_003E5__2 = original.Length;
			_003Cseats_003E5__3 = reachable.GetLength(1);
			_003Csitter_003E5__4 = new int[_003Cseats_003E5__3];
			Array.Fill(seatFor, -1);
			Array.Fill(_003Csitter_003E5__4, -1);
			_003CstudentCost_003E5__5 = new int[_003Cstudents_003E5__2];
			_003CseatCost_003E5__6 = new int[_003Cseats_003E5__3];
			_003Cvia_003E5__7 = new int[_003Cseats_003E5__3];
			_003Cqueue_003E5__8 = new Queue<int>();
			goto IL_00a1;
			IL_00a1:
			Array.Fill(_003CstudentCost_003E5__5, int.MaxValue);
			Array.Fill(_003CseatCost_003E5__6, int.MaxValue);
			for (int i = 0; i < _003Cstudents_003E5__2; i++)
			{
				if (seatFor[i] < 0)
				{
					_003CstudentCost_003E5__5[i] = 0;
					_003Cqueue_003E5__8.Enqueue(i);
				}
			}
			goto IL_0265;
			IL_0242:
			_003Cseat_003E5__10++;
			goto IL_0254;
			IL_0265:
			if (_003Cqueue_003E5__8.Count > 0)
			{
				_003Cstudent_003E5__9 = _003Cqueue_003E5__8.Dequeue();
				_003Cseat_003E5__10 = 0;
				goto IL_0254;
			}
			int num2 = -1;
			for (int j = 0; j < _003Cseats_003E5__3; j++)
			{
				if (_003Csitter_003E5__4[j] < 0 && _003CseatCost_003E5__6[j] < ((num2 < 0) ? int.MaxValue : _003CseatCost_003E5__6[num2]))
				{
					num2 = j;
				}
			}
			if (num2 < 0)
			{
				return false;
			}
			while (num2 >= 0)
			{
				int num3 = _003Cvia_003E5__7[num2];
				_003Csitter_003E5__4[num2] = num3;
				int num4 = seatFor[num3];
				seatFor[num3] = num2;
				num2 = num4;
			}
			goto IL_00a1;
			IL_01b1:
			if (reachable[_003Cstudent_003E5__9, _003Cseat_003E5__10] > 0)
			{
				_003CseatCost_003E5__6[_003Cseat_003E5__10] = _003Ccost_003E5__11;
				_003Cvia_003E5__7[_003Cseat_003E5__10] = _003Cstudent_003E5__9;
				int num5 = _003Csitter_003E5__4[_003Cseat_003E5__10];
				if (num5 >= 0)
				{
					int num6 = _003Ccost_003E5__11 - ((_003Cseat_003E5__10 == original[num5]) ? 1 : 0);
					if (num6 < _003CstudentCost_003E5__5[num5])
					{
						_003CstudentCost_003E5__5[num5] = num6;
						_003Cqueue_003E5__8.Enqueue(num5);
					}
				}
			}
			goto IL_0242;
			IL_0254:
			if (_003Cseat_003E5__10 < _003Cseats_003E5__3)
			{
				if (_003Cseat_003E5__10 != seatFor[_003Cstudent_003E5__9])
				{
					_003Ccost_003E5__11 = _003CstudentCost_003E5__5[_003Cstudent_003E5__9] + ((_003Cseat_003E5__10 == original[_003Cstudent_003E5__9]) ? 1 : 0);
					if (_003Ccost_003E5__11 < _003CseatCost_003E5__6[_003Cseat_003E5__10])
					{
						if (reachable[_003Cstudent_003E5__9, _003Cseat_003E5__10] == 0)
						{
							_003C_003E2__current = (student: _003Cstudent_003E5__9, seat: _003Cseat_003E5__10);
							_003C_003E1__state = 1;
							return true;
						}
						goto IL_01b1;
					}
				}
				goto IL_0242;
			}
			goto IL_0265;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		[DebuggerHidden]
		private (int student, int seat) System_002ECollections_002EGeneric_002EIEnumerator_003C_0028System_002EInt32student_002CSystem_002EInt32seat_0029_003E_002Eget_Current()
		{
			return _003C_003E2__current;
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}

		[DebuggerHidden]
		IEnumerator<(int student, int seat)> IEnumerable<(int student, int seat)>.GetEnumerator()
		{
			_003CChoose_003Ed__0 obj;
			if (_003C_003E1__state == -2 && _003C_003El__initialThreadId == Environment.CurrentManagedThreadId)
			{
				_003C_003E1__state = 0;
				obj = this;
			}
			else
			{
				obj = new _003CChoose_003Ed__0(0);
			}
			obj.reachable = _003C_003E3__reachable;
			obj.original = _003C_003E3__original;
			obj.seatFor = _003C_003E3__seatFor;
			return obj;
		}

		[DebuggerHidden]
		IEnumerator IEnumerable.GetEnumerator()
		{
			return ((IEnumerable<(int, int)>)this).GetEnumerator();
		}
	}

	[IteratorStateMachine(typeof(_003CChoose_003Ed__0))]
	internal static IEnumerable<(int student, int seat)> Choose(sbyte[,] reachable, int[] original, int[] seatFor)
	{
		//yield-return decompiler failed: Could not find currentField
		return new _003CChoose_003Ed__0(-2)
		{
			_003C_003E3__reachable = reachable,
			_003C_003E3__original = original,
			_003C_003E3__seatFor = seatFor
		};
	}
}
