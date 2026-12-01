//*****************************************************************************
//*                                                                           *
//*                                CGDK.buffer                                *
//*                        Ver 3.2 / Release 2023.12.1                        *
//*                                                                           *
//*                                                                           *
//*                                                                           *
//*                                                                           *
//*  This Program is programmed by Cho SangHyun. sangducks@cgcii.co.kr        *
//*  Best for Game Developement and Optimized for Game Developement.          *
//*                                                                           *
//*                    (C) 2008 CGLabs All right reserved.                    *
//*                          http://www.CGCII.co.kr                           *
//*                                                                           *
//*****************************************************************************
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Linq;

//----------------------------------------------------------------------------
//
//  class CGDK.buffer
//
//
//
//
//----------------------------------------------------------------------------
namespace CGDK
{
	namespace Attribute
	{
		/// <summary>
		/// 클래스를 직렬화/역직렬화 대상으로 설정
		/// </summary>
		[System.AttributeUsage(System.AttributeTargets.Class | System.AttributeTargets.Struct, Inherited = true)]
		public class Serializable : System.Attribute
		{
			/// <summary>
			/// 생성자
			/// </summary>
			public Serializable()
			{
			}
		}
		/// <summary>
		/// 멤버 변수 혹은 Property을 직렬화/역직렬화 대상으로 지정 혹은 제외
		/// </summary>
		/// <remarks>
		/// 
		/// </remarks>
		/// <param name="is_serializable"></param>
		[System.AttributeUsage(System.AttributeTargets.Field | System.AttributeTargets.Property)]
		public class Field(bool is_serializable = true) : System.Attribute
		{
			private readonly bool _is_serializable = is_serializable;

			/// <summary>
			/// 직렬화 대상 여부를 얻는다.
			/// </summary>
			/// <returns>true:직렬화 대상, false:직렬화 제외</returns>
			public bool IsSerializable
			{
				get => _is_serializable;
			}
		}
	}

	namespace Exception
	{
		/// <summary>
		/// 
		/// </summary>
		public class Serialize : System.Exception
		{
			/// <summary>
			/// 
			/// </summary>
			/// <param name="_offset"></param>
			public Serialize(long _offset)
			{
				this.m_Offset=_offset;
			}
			/// <summary>
			/// 
			/// </summary>
			/// <param name="_offset"></param>
			/// <param name="_message"></param>
			public Serialize(long _offset, string _message) : base(_message)
			{
				this.m_Offset=_offset;
			}

			/// <summary>
			/// 
			/// </summary>
			public long Offset	{ get {return this.m_Offset;}}

			private readonly long m_Offset;
		}
	}

	/// <summary>
	/// Offset값
	/// </summary>
	/// <remarks>
	/// 
	/// </remarks>
	/// <param name="_amount"></param>
	public struct Offset(in int _amount = 0)
	{
		/// <summary>
		/// Offset Bytes수
		/// </summary>
		public int amount = _amount;
	}

	/// <summary>
	/// 크기값
	/// </summary>
	public struct Size
	{
		/// <summary>
		/// 생성자
		/// </summary>
		public Size() { this.amount = 0; }
		/// <summary>
		/// 생성자
		/// </summary>
		/// <param name="_amount"></param>
		public Size(in int _amount) { this.amount = _amount; }
		/// <summary>
		/// 
		/// </summary>
		public int amount;
	}

	/// <summary>
	/// 버퍼 클래스
	/// </summary>
	public struct buffer
	{
        private static void ValidateRange(byte[]? data, int offset, int count)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (offset < 0 || count < 0 || offset > data.Length || count > data.Length - offset)
                throw new IndexOutOfRangeException("offset or count is out of range");
        }

        private void ValidateState()
        {
            ValidateRange(this.m_buffer, this.m_offset, this.m_count);
        }

        // - remaining size to append (validates the buffer state)
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private int ValidateAppendRemaining()
        {
            var data = this.m_buffer;
            if (data == null) throw new ArgumentNullException("buffer");
            ValidateRange(data, this.m_offset, this.m_count);
            return data.Length - this.m_offset - this.m_count;
        }
        // - full buffer (cold path) : throws unless the value has no data
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ValidateAppendFull<T>(T _value)
        {
            if (GetSizeOf(_value) > 0)
                throw new OverflowException("buffer size overflow");
        }

        private void ValidateAppend(int size)
        {
            var data = this.m_buffer;
            if (data == null) throw new ArgumentNullException("buffer");
            ValidateRange(data, this.m_offset, this.m_count);
            if (size < 0 || size > data.Length - this.m_offset - this.m_count)
                throw new OverflowException("buffer size overflow");
        }

		// ----------------------------------------------------------------
		//
		// Constructor/Destruction
		//
		// ----------------------------------------------------------------

		/// <summary>
		/// 생성자
		/// </summary>
		/// <param name="_buffer">메모리 버퍼</param>
		/// <param name="_offset">오프셋(bytes)</param>
		/// <param name="_count">크기(bytes)</param>
		public buffer(in byte[]? _buffer, in int _offset = 0, in int _count = 0)
		{
            ValidateRange(_buffer, _offset, _count);
			// check)

			// check)
			if ((_buffer == null) || (_buffer.Length < (_offset + _count)))
				throw new System.IndexOutOfRangeException("offset or count is out of range");

			Debug.Assert((_buffer == null) || (_buffer.Length >= (_offset + _count)));

			// check)

			// check)
			if ((_buffer == null) && (_offset != 0 || _count != 0))
				throw new System.IndexOutOfRangeException("invaild parameter");

			Debug.Assert((_buffer != null) || (_offset == 0 && _count == 0));

			// 1) initialize value
			this.m_buffer = _buffer;
			this.m_offset = _offset;
			this.m_count = _count;
		}
		/// <summary>
		/// 얕은 복사 생성자
		/// </summary>
		/// <param name="_buffer">원본 버퍼</param>
		public buffer(in buffer _buffer)
		{
            ValidateRange(_buffer.m_buffer, _buffer.m_offset, _buffer.m_count);
			// check)

			// check)
			if ((_buffer.m_buffer == null) || (_buffer.m_buffer.Length < (_buffer.m_offset + _buffer.m_count)))
				throw new System.IndexOutOfRangeException("offset or count is out of range");

			Debug.Assert((_buffer.m_buffer == null) || (_buffer.m_buffer.Length >= (_buffer.m_offset + _buffer.m_count)));

			// check)

			// check)
			if ((_buffer.m_buffer == null) && (_buffer.m_offset != 0 || _buffer.m_count != 0))
				throw new System.IndexOutOfRangeException("invaild parameter");

			Debug.Assert((_buffer.m_buffer != null) || (_buffer.m_offset == 0 && _buffer.m_count == 0));

			// 1) initialize value
			this.m_buffer = _buffer.m_buffer;
			this.m_offset = _buffer.m_offset;
			this.m_count = _buffer.m_count;
		}
		/// <summary>
		/// 생성과 동시에 메모리를 할당 받는다.
		/// </summary>
		/// <param name="_Size">생성할 메모리 크기</param>
		public buffer(in int _Size)
		{
			// 1) alloc memory & initialize value
			this.m_buffer = new byte[_Size];
			this.m_offset = 0;
			this.m_count = 0;
		}


		// ----------------------------------------------------------------
		//
		// Alloc/SetBuffer/Clear/...s
		//
		// ----------------------------------------------------------------

		/// <summary>
		/// 깊은 복사로 복제 생성합니다.
		/// </summary>
		/// <returns>복제 생성된 버퍼</returns>
		public readonly buffer Clone()
		{
			// check)
			if (this.m_buffer == null)
				return new buffer();

			// check)

			// check)
			if ((this.m_buffer.Length < (this.m_offset + this.m_count)))
				throw new System.IndexOutOfRangeException("offset or count is out of range");

			Debug.Assert(this.m_buffer.Length >= (this.m_offset + this.m_count));

			// 1) get capacity
			var temp_capacity = this.m_buffer.Length;

			// 2) 새로운 버퍼를 생성한다.
			byte[] temp = new byte[temp_capacity];

			// 3) [문자열]을 복사해 넣는다.
			if(this.m_buffer != null)
				System.Buffer.BlockCopy(this.m_buffer, 0, temp, 0, temp_capacity);

			// 4) 적용한다.
			return new buffer(temp, m_offset, m_count);
		}

		// 1) 생성/버퍼설정
		/// <summary>
		/// 메모리를 할당받습니다.
		/// </summary>
		/// <param name="_Size">할당할 메모리의 크기</param> 
		public void			Alloc(in int _Size)
		{
			this.m_buffer = new byte[_Size];
			this.m_offset = 0;
			this.m_count = 0;
		}

		/// <summary>
		/// 외부에서 할당 받은 메모리 배열을 설정합니다.
		/// </summary>
		/// <param name="_buffer">메모리</param>
		/// <param name="_offset">오프셋</param>
		/// <param name="_length">크기</param>
		/// <exception cref="CGDK.Exception.Serialize"></exception>
		public void			SetBuffer(byte[] _buffer, in int _offset, in int _length)
		{
            ValidateRange(_buffer, _offset, _length);
			// check) _offset+_length가 _buffer의 크기보다 크면 안됀다.

			// check) _offset이나 _length의 길이가 _buffer의 크기를 초과할 경우 Exception을 던진다.
			if ((_offset+_length) > _buffer.Length)
				throw new CGDK.Exception.Serialize(_offset, "[CGDK.buffer] buffer size is short");

			Debug.Assert((_offset+_length) <= _buffer.Length);

			// 1) 값을 적용
			this.m_buffer = _buffer;
			this.m_offset = _offset;
			this.m_count = _length;
		}

		/// <summary>
		/// 외부에서 할당 받은 메모리 배열을 설정합니다.<br/>
		/// 크기는 메모리 배열 크기에서 _offset을 뺀 크기로 설정됩니다.<br/>
		/// </summary>
		/// <param name="_buffer"></param>
		/// <param name="_offset"></param>
		/// <exception cref="CGDK.Exception.Serialize"></exception>
		public void			SetBuffer(byte[] _buffer, in int _offset)
		{
            if (_buffer == null || _offset < 0 || _offset > _buffer.Length) throw new IndexOutOfRangeException("offset is out of range");
			// check) _offset+_length가 _buffer의 크기보다 크면 안됀다.

			// check) _offset이나 _length의 길이가 _buffer의 크기를 초과할 경우 Exception을 던진다.
			if (_offset>_buffer.Length)
				throw new CGDK.Exception.Serialize(_offset, "[CGDK.buffer] buffer size is short");

			Debug.Assert(_offset <= _buffer.Length);

			// 1) 값을 적용한다.
			this.m_buffer = _buffer;
			this.m_offset = _offset;
			this.m_count = _buffer.Length - _offset;
		}

		/// <summary>
		/// 버퍼를 null로 리셋하며 오프셋과 크기 모두 0으로 리셋gkqslek.<br/>
		/// </summary>
		/// <returns>설정되어 있던 버퍼를 돌려준다.</returns>
		public byte[]?		Clear()
		{
			// 1) 임시로 보관
			var temp = this.m_buffer;

			// 2) Reset한다.
			this.m_buffer = null;
			this.m_offset = 0;
			this.m_count = 0;

			// 3) 저장되어 있던 byte[]를 리턴해 준다.
			return temp;
		}


		// ----------------------------------------------------------------
		//
		// Properties
		//
		// ----------------------------------------------------------------

		/// <summary>
		/// 메모리 배열의 설정 존재 여부를 검사합니다.
		/// 배열을 할당받거나 설정하지 않으면 false를 리턴한다.
		/// </summary>
		/// <returns>메모리 배열이 존재하면  true</returns>
		public readonly bool IsEmpty() 
		{
			return this.m_buffer == null;
		}

		/// <summary>
		/// 할당 받은 메모리 크기를 돌려줍니다.
		/// </summary>
		public readonly int Capacity 
		{
			get { return (this.m_buffer != null) ? this.m_buffer.Length : 0; }
		}

		/// <summary>
		/// 설정된 메모리에서 버퍼의 끝부터 남은 량을 돌려줍니다.
		/// 즉, Capacity - m_offset - m_count 값을 돌려줍니다.
		/// </summary>
		/// <returns>byte 크기</returns>
		public readonly int RemainedSize 
		{
			get { return (this.m_buffer != null) ? (this.m_buffer.Length - this.m_offset - this.m_count) : 0; }
		}

		/// <summary>
		/// 설정된 메모리 배열(Array와 같은값)
		/// </summary>
		public readonly byte[]? Data 
		{
			get { return this.m_buffer;}
		}

		/// <summary>
		/// 메모리 배열(Data와 같은 값)
		/// </summary>
		public byte[]?		Array 
		{
			readonly get { return this.m_buffer; }
			set { this.m_buffer = value; } 
		}

		/// <summary>
		/// 오프셋 값 (m_offset값)
		/// </summary>
		public int			Offset 
		{
			readonly get { return this.m_offset;}
			set { this.m_offset = value;}
		}

		/// <summary>
		/// 데이터 크기 (m_Count값)
		/// </summary>
		public int			Count
		{
			readonly get { return this.m_count;}
			set { this.m_count = value;}
		}


		// ----------------------------------------------------------------
		//
		// Operator overload
		//
		//   1) static buffer operator + (buffer,Offset)
		//   2) static buffer operator + (buffer,int)
		//   3) static buffer operator - (buffer,Offset)
		//   4) static buffer operator - (buffer,int)
		//   5) static buffer operator + (buffer,Size)
		//   6) static buffer operator - (buffer,Size)
		//   7) static buffer operator ^ (buffer,Offset)
		//   8) static buffer operator ^ (buffer,Size)
		//   9) static buffer operator ^ (buffer,(Offset,Size))
		//
		// ----------------------------------------------------------------

		/// <summary>
		/// 오프셋(_offset)만큼 앞을 줄인 버퍼를 얻는다
		/// </summary>
		/// <param name="_lhs">완본 버퍼</param>
		/// <param name="_offset">오프셋</param> 
		/// <returns>생성된 버퍼</returns>
		/// <exception cref="System.NullReferenceException">원본 버퍼(_lhs)가 비어 있을 경우(m_buffer가 null)(</exception>
		/// <exception cref="System.IndexOutOfRangeException">원본 버퍼(_lhs)의 할당된 버퍼 범위를 초과한 경우</exception>
		/// <remarks>
		/// 원본 버퍼(_lhs)의 앞쪽을 offset(bytes)만큼 포인터를 옮긴 줄인 버퍼를 얻는다.(Extract한 것과 같은 효과)<br/>
		/// offset을 옮긴 만큼 크기(count)도 줄인다.(offset이 음수일 경우 반대)<br/>
		/// 원본 버퍼는 변경되지 않으며 메모리를 새로 할당해 복사하지는 않는다.(얕은 복사(swallow copy))<br/>
		/// 즉,CGDK.buffer(_lhs.m_buffer, _lhs.m_offset + _offset.amount, _lhs.m_count - _offset.amount)를  생성한 돌려 받는다.<br/>
		/// _offset값이 음수도 가능하다.<br/>
		/// 원본 버퍼의 범위를 벗어난 설정을 할 수는 없다.<br/>
		/// </remarks>
		/// <example>
		/// <code>
		///		var buf_source = new CGDK.buffer(1000);
		///		buf_source.append&lt;int &gt;(100);
		///		buf_source.append&lt;int &gt;(10);
		/// 
		///		var buf_new = buf_source + CGDK.Offset(4); // 4byte만큼 offset을 준 버퍼를 얻는다.
		///		var value = buf_new.extract&lt;int &gt;(); // value값은 10
		/// </code>
		/// </example>
		public static		buffer operator + (in buffer _lhs, in Offset _offset)
		{
			// check)
			if(_lhs.IsEmpty())
				throw new System.NullReferenceException("buffer is not allocated");

			// check) 

			// check)
			if((_offset.amount >= 0) ? (_offset.amount > _lhs.Count) : (-_offset.amount > _lhs.Offset))
				throw new System.IndexOutOfRangeException("buffer overflow");

			Debug.Assert((_offset.amount >= 0) ? (_offset.amount <= _lhs.Count) : (-_offset.amount <= _lhs.Offset));

			// 1) create
			return new buffer(_lhs.Array, _lhs.Offset + _offset.amount, _lhs.Count - _offset.amount);
		}

		/// <summary>
		/// 오프셋(_offset)만큼 앞을 줄인 버퍼를 얻는다(_lhs + CGDK.Offset(_offset)과 동일)
		/// </summary>
		/// <param name="_lhs">완본 버퍼</param>
		/// <param name="_offset">옮길 오프셋값</param> 
		/// <returns>생성된 버퍼</returns>
		/// operator + (in buffer _lhs, in Offset _offset)과 동일하다.
		public static		buffer operator +(in buffer _lhs, in int _offset)
		{
			return _lhs + new CGDK.Offset(_offset);
		}

		/// <summary>
		/// 오프셋(_offset)만큼 앞을 늘린 버퍼를 얻는다
		/// </summary>
		/// <param name="_lhs">완본 버퍼</param>
		/// <param name="_offset">오프셋</param> 
		/// <returns>생성된 버퍼</returns>
		/// <exception cref="System.NullReferenceException">원본 버퍼(_lhs)가 비어 있을 경우(m_buffer가 null)</exception>
		/// <exception cref="System.IndexOutOfRangeException">원본 버퍼(_lhs)의 할당된 버퍼 범위를 초과한 경우</exception>
		/// <remarks>
		/// 원본 버퍼(_lhs)에서 offset(bytes)만큼 앞쪽으로 포인터를 옮긴 늘린 버퍼를 얻는다.(Extract를 Rollback한 것과 같은 효과)<br/>
		/// offset을 옮긴 크기(count)는 늘인다.(offset이 음수일 경우 반대)<br/>
		/// 원본 버퍼는 변경되지 않으며 메모리를 새로 할당해 복사하지는 않는다.(얕은 복사(swallow copy))<br/>
		/// 즉,CGDK.buffer(_lhs.m_buffer, _lhs.m_offset - _offset.amount, _lhs.m_count + _offset.amount)를  생성한 돌려 받는다.<br/>
		/// _offset값이 음수도 가능하다.<br/>
		/// 원본 버퍼의 범위를 벗어난 설정을 할 수는 없다.<br/>
		/// </remarks>
		/// <example>
		///		var buf_source = new CGDK.buffer(1000);
		///		buf_source.append&lt;int &gt;(100);
		///		buf_source.append&lt;int &gt;(10);
		/// 
		///		var value1 = buf_source.extract&lt;int &gt;(); // value값은 100
		/// 
		///		var buf_new = buf_source - CGDK.Offset(4); // 4byte만큼 offset을 앞으로 다시 늘린 버퍼를 얻는다.
		///		var value = buf_new.extract&lt;int &gt;(); // value값은 100
		/// </example>
		public static		buffer operator - (in buffer _lhs, in Offset _offset)
		{
			// check)
			if(_lhs.IsEmpty())
				throw new System.NullReferenceException("buffer is not allocated");

			// check) 

			// check)
			if((_offset.amount >= 0) ? (-_offset.amount > _lhs.Offset) : (-_offset.amount > _lhs.Count))
				throw new System.IndexOutOfRangeException("buffer overflow");

			Debug.Assert((_offset.amount >= 0) ? (-_offset.amount <= _lhs.Offset) : (-_offset.amount <= _lhs.Count) );

			// 1) create
			return new buffer(_lhs.Array, _lhs.Offset - _offset.amount, _lhs.Count + _offset.amount);
		}

		/// <summary>
		/// 앞을 늘린 버퍼를 얻는다(_lhs - CGDK.Offset(_offset)과 동일)
		/// </summary>
		/// <param name="_lhs">완본 버퍼</param>
		/// <param name="_offset">오프셋</param> 
		/// <returns>생성된 버퍼</returns>
		/// <exception cref="System.NullReferenceException">원본 버퍼(_lhs)가 비어 있을 경우(m_buffer가 null)</exception>
		/// <exception cref="System.IndexOutOfRangeException">원본 버퍼(_lhs)의 할당된 버퍼 범위를 초과한 경우</exception>
		/// <remarks>
		/// operator - (in buffer _lhs, in Offset _offset)과 동일하다.
		/// </remarks>
		public static		buffer operator -(in buffer _lhs, in int _offset)
		{
			return _lhs - new CGDK.Offset(_offset);
		}

		/// <summary>
		/// 끝을 늘린 버퍼를 얻는다
		/// </summary>
		/// <param name="_lhs">원본 버퍼</param>
		/// <param name="_size">크기</param>
		/// <returns>생성된 버퍼</returns>
		/// <exception cref="System.NullReferenceException">원본 버퍼(_lhs)가 비어 있을 경우(m_buffer가 null)</exception>
		/// <exception cref="System.IndexOutOfRangeException">원본 버퍼(_lhs)의 할당된 버퍼 범위를 초과한 경우</exception>
		public static		buffer operator + (in buffer _lhs, in Size _size)
		{
			// check)
			if(_lhs.IsEmpty())
				throw new System.NullReferenceException("buffer is not allocated");

			// check) 

			// check)
			if ((_size.amount > 0) ? (_lhs.Offset + _lhs.Count + _size.amount > _lhs.Capacity) : (-_size.amount > _lhs.Count))
				throw new System.IndexOutOfRangeException("buffer overflow");

			Debug.Assert((_size.amount >= 0) ? (_lhs.Offset + _lhs.Count + _size.amount <= _lhs.Capacity) : (-_size.amount <= _lhs.Count));

			// 1) create
			return new buffer(_lhs.Array, _lhs.Offset, _lhs.Count + _size.amount);
		}

		/// <summary>
		/// 크기(offset)만큼 끝을 줄여 버퍼를 얻는다
		/// </summary>
		/// <param name="_lhs">원본 버퍼</param>
		/// <param name="_size">크기</param>
		/// <returns>생성된 버퍼</returns>
		/// <exception cref="System.NullReferenceException">원본 버퍼(_lhs)가 비어 있을 경우(m_buffer가 null)</exception>
		/// <exception cref="System.IndexOutOfRangeException">원본 버퍼(_lhs)의 할당된 버퍼 범위를 초과한 경우</exception>
		/// <remarks>
		/// '크기'값만큼 버퍼의 크기(count)를 줄인 새로운 버퍼를 돌려준다.<br/>
		/// 원본 버퍼는 변경되지 않으며 메모리를 새로 할당해 복사하지는 않는다.(얕은 복사(swallow copy))<br/>
		/// 즉,CGDK.buffer(_lhs.m_buffer, _lhs.m_offset, _lhs.m_count + _size.amount)를  생성한 돌려 받는다.<br/>
		/// '크기'값은 음수도 가능하며 음수일 경우 버퍼의 크기를 늘린 버퍼를 돌려준다.<br/>
		/// 원본 버퍼의 범위를 벗어난 설정을 할 수는 없다.<br/>
		/// </remarks>
		public static		buffer operator - (in buffer _lhs, in Size _size)
		{
			// check)
			if (_lhs.IsEmpty())
				throw new System.NullReferenceException("buffer is not allocated");

			// check) 

			// check)
			if ((_size.amount >= 0) ? (_size.amount > _lhs.Count) : (_lhs.Offset + _lhs.Count - _size.amount > _lhs.Capacity))
				throw new System.IndexOutOfRangeException("buffer overflow");

			Debug.Assert((_size.amount >= 0) ? (_size.amount <= _lhs.Count) : (_lhs.Offset + _lhs.Count - _size.amount <= _lhs.Capacity));

			// 1) create
			return new buffer(_lhs.Array, _lhs.Offset, _lhs.Count - _size.amount);
		}

		/// <summary>
		/// offset을 변경한 버퍼를 얻는다.
		/// </summary>
		/// <param name="_lhs">원본 버퍼</param>
		/// <param name="_offset">오프셋</param>
		/// <returns></returns>
		/// <exception cref="System.NullReferenceException">원본 버퍼(_lhs)가 비어 있을 경우(m_buffer가 null)</exception>
		/// <exception cref="System.IndexOutOfRangeException">원본 버퍼(_lhs)의 할당된 버퍼 범위를 초과한 경우</exception>
		/// <remarks>
		/// 원본 buffer에서 offset만 _offset으로 교체한 버퍼를 돌려준다.<br/>
		/// 원본 버퍼는 변경되지 않으며 메모리를 새로 할당해 복사하지는 않는다.(얕은 복사,swallow copy)<br/>
		/// 즉,CGDK.buffer(_lhs.m_buffer, _offset.amount, _lhs.m_count)를 돌려준다.<br/>
		/// _offset값은 음수를 허용하지 않는다. 음수일 경우 예뢰를 던집니다.<br/>
		/// 원본 버퍼의 범위를 벗어난 설정을 할 수는 없다.<br/>
		/// </remarks>
		public static		buffer operator ^(in buffer _lhs, in Offset _offset)
		{
			// check)
			if (_lhs.IsEmpty())
				throw new System.NullReferenceException("buffer is 'null'");

			// check) 

			// check)
			if (_offset.amount < 0 || (_offset.amount + _lhs.Count) > _lhs.Capacity)
				throw new System.IndexOutOfRangeException("'offset' out of range");

			Debug.Assert(_offset.amount >= 0 && (_offset.amount + _lhs.Count) <= _lhs.Capacity);

			// 1) create 
			return new buffer(_lhs.Array, _offset.amount, _offset.amount);
		}

		/// <summary>
		/// 크기를 변경한 버퍼를 얻는다.
		/// </summary>
		/// <param name="_lhs">원본 버퍼</param>
		/// <param name="_count">크기</param>
		/// <returns></returns>
		/// <exception cref="System.NullReferenceException">원본 버퍼(_lhs)가 비어 있을 경우(m_buffer가 null)</exception>
		/// <exception cref="System.IndexOutOfRangeException">원본 버퍼(_lhs)의 할당된 버퍼 범위를 초과한 경우</exception>
		/// <remarks>
		/// 원본 buffer에서 크기(size)만 _cize로 교체한 버퍼를 돌려준다.<br/>
		/// 원본 버퍼는 변경되지 않으며 메모리를 새로 할당해 복사하지는 않는다.(얕은 복사,swallow copy)<br/>
		/// 즉,CGDK.buffer(_lhs.m_buffer, _offset.amount, _lhs.m_count)를  돌려준다.<br/>
		/// _count값은 음수를 허용하지 않습니다. 음수일 경우 예뢰를 던진다.<br/>
		/// 원본 버퍼의 범위를 벗어난 설정을 할 수는 없다.<br/>
		/// </remarks>
		public static		buffer operator ^(in buffer _lhs, in Size _count)
		{
			// check)
			if (_lhs.IsEmpty())
				throw new System.NullReferenceException("buffer is 'null'");

			// check) 

			// check)
			if (_count.amount < 0 || (_lhs.Offset + _count.amount) > _lhs.Capacity)
				throw new System.IndexOutOfRangeException("'offset' out of range");

			Debug.Assert(_count.amount >= 0 && (_lhs.Offset + _count.amount) <= _lhs.Capacity);

			// 1) create 
			return new buffer(_lhs.Array, _lhs.Offset, _count.amount);
		}

		/// <summary>
		/// offset과 count를 동시에 변경한 버퍼를 얻는다.
		/// </summary>
		/// <param name="_lhs"></param>
		/// <param name="_rhs"></param>
		/// <returns>복제된 buffer</returns>
		/// <exception cref="System.NullReferenceException">원본 버퍼(_lhs)가 비어 있을 경우(m_buffer가 null)</exception>
		/// <exception cref="System.IndexOutOfRangeException">원본 버퍼(_lhs)의 할당된 버퍼 범위를 초과한 경우</exception>
		/// <remarks>
		/// 원본 buffer의 offset과 크기(size)를 교체한 버퍼를 돌려준다.<br/>
		/// 원본 버퍼는 변경되지 않으며 메모리를 새로 할당해 복사하지는 않는다.(얕은 복사(swallow copy))<br/>
		/// 즉,CGDK.buffer(_lhs.m_buffer, _rhs.offset.amount, _rhs.size.amount)를 돌려준다.<br/>
		/// _rhs.offset과 _rsh.size 값은 음수를 허용하지 않습니다. 음수일 경우 예뢰를 던진다.<br/>
		/// 원본 버퍼의 할당받은 메모리 범위를 벗어난 설정을 할 수는 없다.<br/>
		/// </remarks>
		public static		buffer operator ^(in buffer _lhs, in (Offset offset,Size size) _rhs)
		{
			// check)
			if (_lhs.IsEmpty())
				throw new System.NullReferenceException("buffer is 'null'");

			// check) 

			// check)
			if (_rhs.offset.amount < 0 || _rhs.size.amount < 0 || (_rhs.offset.amount + _rhs.size.amount) > _lhs.Capacity)
				throw new System.IndexOutOfRangeException("'offset' out of range");

			Debug.Assert(_rhs.offset.amount >= 0 && _rhs.size.amount >= 0 && ((_rhs.offset.amount + _rhs.size.amount) <= _lhs.Capacity));

			// 1) create 
			return new buffer(_lhs.Array, _rhs.offset.amount, _rhs.size.amount);
		}

		/// <summary>
		/// [변환 연산자] 버퍼를 ArraySegment로 변환한다.
		/// </summary>
		/// <param name="_rhs">원본 버퍼</param>
		/// <remarks>
		/// 네트워크 송수신시 ArraySegment&lt;byte&gt;형을 요구할 경우가 있다.
		/// 이때 CGDK.buffer를 사용하면 자동적으로 변환된다.
		/// </remarks>
		public static implicit operator ArraySegment<byte>(in buffer _rhs)
		{
			// check) 

			// check)
			if (_rhs.IsEmpty())
				throw new System.NullReferenceException("buffer is 'null'");

			Debug.Assert(_rhs.Array != null);

			// 1) create 
			return new ArraySegment<byte>(_rhs.Array, _rhs.Offset, _rhs.Count);
		}

		/// <summary>
		/// [변환 연산자] ArraySegment를 buffer로 변환한다.
		/// </summary>
		/// <param name="_rhs">원본 배열어레이</param>
		/// <remarks>
		/// ArraySegment&lt;byte&gt;형으로 buffer를 바로 생성해 사용할 있도록 해준다.
		/// </remarks>
		public static explicit operator buffer(in ArraySegment<byte> _rhs)
		{
			// 1) create 
			return new buffer(_rhs.Array, _rhs.Offset, _rhs.Count);
		}

		/// <summary>
		/// 써넣지 않고 공간만 추가한다.
		/// </summary>
		/// <param name="_amount">Bytes수</param>
		/// <remarks>
		/// Bytes수만큼 공간을 띄어야할 경우 사용한다.
		/// 해당 공간은 아무런 데이트를 써넣지 않고 단지 공간의 뛰운다.
		/// 즉, m_count수만 늘린다.
		/// </remarks>
		public void AppendSkip(in int _amount)
		{
			// check) 

			// check)
			if (this.IsEmpty())
				throw new System.NullReferenceException("buffer is 'null'");

			Debug.Assert(this.m_buffer != null);

			// check) 

			// check)
			if ((this.m_buffer.Length - this.m_offset - this.m_count) < _amount)
				throw new System.IndexOutOfRangeException("offset' out of range");

			Debug.Assert((this.m_buffer.Length - this.m_offset - this.m_count) >= _amount);

			// 1) add size			
			this.m_count += _amount;
		}


		// ----------------------------------------------------------------
		//
		// Append (serialize)
		//
		//	1) void Append<T>(T)
		//  2) void Append(byte[], int, int)
		//	3) void AppendText(string)
		//	4) void AppendText(ICollection<string>)
		//  5) void Append<K,V>(Dictionary<K,V>)
		//  6) void Append<T>(List<T>)
		//
		// ----------------------------------------------------------------

		/// <summary>
		/// 데이터를 직렬화해 버퍼에 써넣는다.
		/// </summary>
		/// <typeparam name="T">직렬화할 대상 클래스</typeparam> 
		/// <param name="_value">대상 객체</param> 
		/// <remarks>
		/// 다양한 데이터를 직렬화 하여 버퍼에 써 넣는다.<br/>
		/// 직렬화가 가능한 자료형는 다음과 같다.<br/>
		/// <br/>
		/// - 기본적인 자료형(byte, shor, int, long, float 등)<br/>
		/// - 제네릭형 자료형(List&lt;T&gt;, Dictionary&lt;,V&gt;, ...) <br/>
		/// - 구조체<br/>
		/// - 클래스 (attribute의 설정을 필요하다.)<br/>
		/// - 사용자 정의 클래스 (IBufferSerializer::IBase&lt;T&gt;를 상속받은 객체)<br/>
		/// <br/>
		/// 정적함수인 GetSizeOf&lt;T&gt;()함수를 하면 직렬화 크기를 미리 얻을 수 있다.<br/>
		/// </remarks>
		/// <see cref="AppendSkip(in int)"/>
		/// <see cref="Append(in byte[], in int, in int)"/>
		/// <see cref="Append{K, V}(in Dictionary{K, V})"/>
		/// <see cref="Append{T}(in List{T})"/>
		/// <see cref="AppendText(in string)"/>
		/// <see cref="AppendText(string[])"/>
		/// <see cref="Extract{T}"/>
		/// <see cref="GetSizeOf{T}(in T)"/>
		public unsafe void	Append<T>(in T _value)
		{
            // - every write checks the bound (the custom serializers are wrapped by a size check) : the size is calculated first only for a full buffer
            if (ValidateAppendRemaining() == 0)
                ValidateAppendFull(_value);
			//  [동작설명]
			//
			//  1. 먼저해당 Serializer를 얻어 온다.(이것은 처음에 생성해 static 변수에 저장해 놓고 계속 사용한다.
			//     (BufferSerializer.Get_List<T>.instance 가 Caching된 Serializer)
			//  2. 처음 Serialize가 생성될 때만 Reflection을 사용해 T 클래스에 적합한 Serialize를 생성한다.
			//  3. Serializer가 Extract나 GetSizeOf 과정에서 만들어 질 수도 있다.
			//  4. 직렬화에 필요한 파라미터들을 얻는다.
			//
			//     ptr_pre   -> ProcessAppend 함수가 수행된 후 쓰여진 길이를 구하기 위해 저장해 놓는다.
			//     ptr_now   -> 쓰여질 위치 포인터. 버퍼에서 쓰여진 멘 끝을 가르킨다.(m_buffer + m_offset + m_count)
			//    ptr_bound -> 할당된 버퍼의 제일 끝을 가르킨다. bound 검사에 사용된다.
			//
			//  5. Serializer에 이 파라미터들을 넘겨 ProcessAppend를 호출하면 직렬화를 시작한다.
			//  6. 직렬화가 모두 끝난후 ptr_now - ptr_pre를 해서 쓰여진 길이를 구해 m_count에 더해 준다.
			//  7. 직렬화 끝!

			// check) 
			Debug.Assert(this.m_buffer != null);

		#if _USE_BOUND_CHECK
			// check)
			if(this.m_buffer == null)
				throw new System.NullReferenceException("buffer is not allocated");
		#endif
			fixed (byte* ptr = this.m_buffer)
			{
				// 1) calculare ptr_now & ptr_bound
				var ptr_pre = (long)ptr + this.m_offset + this.m_count;
				var ptr_now = ptr_pre;
				var ptr_bound = (long)ptr + this.m_buffer.Length;

				// 2) append
				BufferSerializer.Get<T>.instance.ProcessAppend(ref ptr_now, ptr_bound, _value);

				// 3) update offset & count
				this.m_count += (int)(ptr_now - ptr_pre);
			}
		}

		/// <summary>
		/// 데이터를 직렬화해 버퍼에 써는 함수이다. 
		/// </summary>
		/// <param name="_buffer">메모리 배열 m_buffer에 설정된다.</param>
		/// <param name="_offset">오프셋</param>
		/// <param name="_count">복사할 크기</param>
		/// <remarks>
		/// </remarks>
		/// <see cref="Append{T}(in T)"/>
		/// <see cref="AppendSkip(in int)"/>
		/// <see cref="Append{K, V}(in Dictionary{K, V})"/>
		/// <see cref="Append{T}(in List{T})"/>
		/// <see cref="AppendText(in string)"/>
		/// <see cref="AppendText(string[])"/>
		/// <see cref="Extract{T}"/>
		/// <see cref="GetSizeOf{T}(in T)"/>
		public void			Append (in byte[] _buffer, in int _offset, in int _count)
		{
			// check)
			if (this.m_buffer == null)
				throw new System.NullReferenceException("buffer is 'null'");

			// check) 

			// check)
			if((this.m_buffer.Length - this.m_offset - this.m_count) < _count)
				throw new System.IndexOutOfRangeException("offset' out of range");

			Debug.Assert(this.m_buffer != null && (this.m_buffer.Length - this.m_offset - this.m_count) >= _count);

			// 1) block copy
			System.Buffer.BlockCopy(_buffer, _offset, this.m_buffer, this.m_offset + this.m_count, _count);

			this.m_count += _count; 
		}

		/// <summary>
		/// 헤더 정보 없이 문자열을 직렬화 써넣는다.
		/// </summary>
		/// <param name="_object"></param>
		/// <remarks>
		/// Append&lt;string&gt;()을 사용해 문자열을 직렬화할 경우 문자열 크기를 써 넣은 후 문자열을 복사해 넣는다.<br/>
		/// 하지만 이 함수는 문자열 크기 정보를 쓰지 않고 바로 문자열을 복사해 넣는다.<br/>
		/// 웹과 같은 문자열 기반 프로토콜 통신을 할 때에도 유용하다.<br/>
		/// 또 화면 출력이나 저장을 위한 문서나 문자열을 만들어야 할 때 유용하다.<br/>
		/// 문자열 끝에 개행이나 NULL을 자동 삽입하지 않으므로 필요하면 직접 써넣어 주어야 한다.<br/>
		/// </remarks>
		/// <see cref="Append{T}(in T)"/>
		/// <see cref="AppendSkip(in int)"/>
		/// <see cref="Append(in byte[], in int, in int)"/>
		/// <see cref="Append{K, V}(in Dictionary{K, V})"/>
		/// <see cref="Append{T}(in List{T})"/>
		/// <see cref="AppendText(string[])"/>
		/// <see cref="Extract{T}"/>
		/// <see cref="GetSizeOf{T}(in T)"/>
		public void			AppendText (in string _object)
		{
			//  [동작설명]
			//
			//  1. string을 append할 경우 먼저 Int32크기의 문자열 길이를 저장한 후 문자열을 저장한다.
			//     하지만 AppendText는 문자열의 길이 정보(Int32)를 쓰지 않고 그냥 바로 문자열 정보만 저장해 놓는다.
			//  2. 여러 문자열을 합쳐야 할 경우 혹은 문자열 데이터만 만들어야 할 경우(대표적으로 Web)에서 유용한다.			        

			// check)
			if (this.m_buffer == null)
				throw new System.NullReferenceException("buffer is 'null'");

			// 1) 문자열을 배열로 변경하고 길이를 구한다.
			var temp_array = _object.ToCharArray();
			var string_length_bytes = temp_array.Length * sizeof(char);

			// check) 버퍼의 크기가 충분한가 확인한다.

			// check)
			if ((this.m_buffer.Length - this.m_offset - this.m_count) < string_length_bytes)
				throw new System.IndexOutOfRangeException("buffer overflow");

			Debug.Assert((this.m_offset + this.m_count + string_length_bytes) <= this.m_buffer.Length);

			// 2) [문자열]을 복사해 넣는다.
			System.Buffer.BlockCopy(temp_array, 0, this.m_buffer, this.m_offset + this.m_count, string_length_bytes);

			// 3) [버퍼_길이]를 더해준다.
			this.m_count += string_length_bytes;
		}

		/// <summary>
		/// 다수의 문자열을 헤더 정보 없이 버퍼에 써넣는다.
		/// </summary>
		/// <param name="_Collection">문자열을 담은 Collection</param>
		/// <remarks>
		/// Collection을 사용해 다수의 문자열을 한번에 복사해 넣을 때 사용한다.<br/>
		/// </remarks>
		/// <see cref="Append{T}(in T)"/>
		/// <see cref="AppendSkip(in int)"/>
		/// <see cref="Append(in byte[], in int, in int)"/>
		/// <see cref="Append{K, V}(in Dictionary{K, V})"/>
		/// <see cref="Append{T}(in List{T})"/>
		/// <see cref="AppendText(in string)"/>
		/// <see cref="AppendText(string[])"/>
		/// <see cref="Extract{T}"/>
		/// <see cref="GetSizeOf{T}(in T)"/>
		public void			AppendText (in ICollection<string> _Collection)
		{
			foreach (var iter in _Collection)
			{
				this.AppendText(iter);
			}
		}

		/// <summary>
		/// 여러 개의 파라미터로 나열된 문자열을 헤더 정보 없이 버퍼에 써넣는다.
		/// </summary>
		/// <param name="_Array">문자열드</param>
		/// <see cref="Append{T}(in T)"/>
		/// <see cref="AppendSkip(in int)"/>
		/// <see cref="Append(in byte[], in int, in int)"/>
		/// <see cref="Append{K, V}(in Dictionary{K, V})"/>
		/// <see cref="Append{T}(in List{T})"/>
		/// <see cref="AppendText(in string)"/>
		/// <see cref="Extract{T}"/>
		/// <see cref="GetSizeOf{T}(in T)"/>
		public void			AppendText (params string[] _Array)
		{
			foreach (var iter in _Array)
			{
				this.AppendText(iter);
			}
		}

		/// <summary>
		/// Dictionary&lt;K,V&gt;를 직렬화해 버퍼에 써넣는다.
		/// </summary>
		/// <typeparam name="K">Dictionary의 '키' 타입</typeparam>
		/// <typeparam name="V">Dictionary의 '값' 타입</typeparam>
		/// <param name="_value">Dictionary 데이터</param>
		/// <remarks>
		/// 제너릭 타입의 명시 없이 Apppend()를 호출 했을 때 데이터가 Dictionary라면 이 함수가 호출된다.<br/>
		/// K,V 타입을 알 수 있어 조금 더 나은 성능을 제공해 줄 수 있다.<br/>
		/// </remarks>
		/// <see cref="Append{T}(in T)"/>
		/// <see cref="AppendSkip(in int)"/>
		/// <see cref="Append(in byte[], in int, in int)"/>
		/// <see cref="Append{T}(in List{T})"/>
		/// <see cref="AppendText(in string)"/>
		/// <see cref="AppendText(string[])"/>
		/// <see cref="Extract{T}"/>
		/// <see cref="GetSizeOf{T}(in T)"/>
		public unsafe void	Append<K, V>(in Dictionary<K, V> _value) where K : notnull
		{
            // - every write checks the bound (the custom serializers are wrapped by a size check) : the size is calculated first only for a full buffer
            if (ValidateAppendRemaining() == 0)
                ValidateAppendFull(_value);
			// check) 

			// check)
			if (this.m_buffer == null)
				throw new System.NullReferenceException("buffer is 'null'");

			Debug.Assert(this.m_buffer != null);

			fixed (byte* ptr = this.m_buffer)
			{
				// 1) calculare ptr_now & ptr_bound
				var ptr_pre = (long)ptr + this.m_offset + this.m_count;
				var ptr_now = ptr_pre;
				var ptr_bound = (long)ptr + this.m_buffer.Length;

				// 2) append
				BufferSerializer.Get_Dictionary<K, V>.instance.ProcessAppend(ref ptr_now, ptr_bound, _value);

				// 3) update offset & count
				this.m_count += (int)(ptr_now - ptr_pre);
			}
		}

		/// <summary>
		/// List&lt;K,V&gt;를 직렬화해 버퍼에 써넣는다.
		/// </summary>
		/// <typeparam name="T">List의 값 타입</typeparam>
		/// <param name="_value">List 데이터</param>
		/// <remarks>
		/// 제너릭 타입의 명시 없이 Apppend()를 호출 했을 때 데이터가 List라면 이 함수가 호출된다.<br/>
		/// T 타입을 알 수 있어 조금 더 나은 성능을 제공해 줄 수 있다.<br/>
		/// </remarks>
		/// <see cref="Append{T}(in T)"/>
		/// <see cref="AppendSkip(in int)"/>
		/// <see cref="Append(in byte[], in int, in int)"/>
		/// <see cref="Append{K, V}(in Dictionary{K, V})"/>
		/// <see cref="AppendText(in string)"/>
		/// <see cref="AppendText(string[])"/>
		/// <see cref="Extract{T}"/>
		/// <see cref="GetSizeOf{T}(in T)"/>
		public unsafe void	Append<T>(in List<T> _value)
		{
            // - every write checks the bound (the custom serializers are wrapped by a size check) : the size is calculated first only for a full buffer
            if (ValidateAppendRemaining() == 0)
                ValidateAppendFull(_value);
			// 설명) 직렬화 함수
			//
			//       1. 먼저해당 Serializer를 얻어 온다.(이것은 처음에 생성해 static 변수에 저장해 놓고 계속 사용한다.
			//          (BufferSerializer.Get_List<T>.instance 가 Caching된 Serializer)
			//       2. 처음 Serialize가 생성될 때만 Reflection을 사용해 T 클래스에 적합한 Serialize를 생성한다.
			//       3. Serializer가 Extract나 GetSizeOf 과정에서 만들어 질 수도 있다.
			//       4. 직렬화에 필요한 파라미터들을 얻는다.
			//          ptr_pre   -> ProcessAppend 함수가 수행된 후 쓰여진 길이를 구하기 위해 저장해 놓는다.
			//          ptr_now   -> 쓰여질 위치 포인터. 버퍼에서 쓰여진 멘 끝을 가르킨다.(m_buffer + m_offset + m_count)
			//	   	    ptr_bound -> 할당된 버퍼의 제일 끝을 가르킨다. bound 검사에 사용된다.
			//       5. Serializer에 이 파라미터들을 넘겨 ProcessAppend를 호출하면 이 함수에서 실직적으로 직렬화를 수행한다.
			//       6. 직렬화가 모두 끝난후 ptr_now - ptr_pre를 해서 쓰여진 길이를 구해 m_count에 더해 준다.
			//       7. 직렬화 끝!

			// check) 

			// check)
			if(this.m_buffer == null)
				throw new System.NullReferenceException("buffer is not allocated");

			Debug.Assert(this.m_buffer != null);

			fixed (byte* ptr = this.m_buffer)
			{
				// 1) calculare ptr_now & ptr_bound
				var ptr_pre = (long)ptr + this.m_offset + this.m_count;
				var ptr_now = ptr_pre;
				var ptr_bound = (long)ptr + this.m_buffer.Length;

				// 2) append
				BufferSerializer.Get_List<T>.instance.ProcessAppend(ref ptr_now, ptr_bound, _value);

				// 3) update offset & count
				this.m_count += (int)(ptr_now - ptr_pre);
			}
		}


		// ----------------------------------------------------------------
		//
		// Extract (de-serialize)
		//
		//  1) T? Extract<T>()
		//
		// ----------------------------------------------------------------

		/// <summary>
		/// 데이터를 역직렬화한다.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <returns>생성된 객체</returns>
		/// <remarks>
		/// T형 데이터를 역직렬화 한다.
		/// Append&lt;T&gt;로 직렬화한 데이터는 Extract&lt;T&gt;로 역직렬화가 가능하다.
		/// </remarks>
		/// <see cref="Append{T}(in T)"/>
		/// <see cref="AppendSkip(in int)"/>
		/// <see cref="Append(in byte[], in int, in int)"/>
		/// <see cref="Append{K, V}(in Dictionary{K, V})"/>
		/// <see cref="AppendText(in string)"/>
		/// <see cref="AppendText(string[])"/>
		/// <see cref="Extract{T}"/>
		/// <see cref="GetSizeOf{T}(in T)"/>
		public unsafe T?	Extract<T>()
		{
            ValidateState();
			// 설명) 역직렬화 함수
			// 
			//  1. 먼저 해당 Serializer를 얻어 온다.(이것은 처음에 생성해 static 변수에 저장해 놓고 계속 사용한다.
			//     (BufferSerializer.Get_List<T>.instance 가 Caching된 Serializer)
			//  2. 처음 Serialize가 생성될 때만 Reflection을 사용해 T 클래스에 적합한 Serialize를 생성한다.
			//  3. Serializer가 Append나 GetSizeOf 과정에서 만들어 질 수도 있다.
			//  4. 역직렬화에 필요한 파라미터들을 얻는다.
			//
			//     ptr_now -> 현재 읽어낼 위치 버퍼 데이터의 제일 처음을 가르킨다.(m_buffer + m_offset)
			//	   count -> 현재 남은 데이터의 길이. Bound 체크 정보로 사용한다.
			//
			//  5. Serializer에 이 파라미터들을 넘겨 ProcessExtract를 호출하면 직렬화를 시작한다.
			//  6. 역직렬화가 모두 끝아면 return값으로 역직렬화한 데이터가 넘어 온다.
			//  7. 역직렬화가 읽어낸 만큼 m_offert 값을 옮겨주모 _count는 그대로 m_cout에 저장한다.
			//  8. 역직렬화 끝!

			// check) 

			// check)
			if(this.IsEmpty())
				throw new System.NullReferenceException("buffer is not allocated");

			Debug.Assert(this.m_buffer != null);

			// 1) get count
			var count = this.m_count;

			fixed (byte* ptr = this.m_buffer)
			{
				// 2) prepare extract
				var ptr_now = (long)ptr + this.m_offset;

				// 3) extract
				var temp = BufferSerializer.Get<T>.instance.ProcessExtract(ref ptr_now, ref count);

				// 4) update offset & count
				this.m_offset = (int)(ptr_now - (long)ptr);
				this.m_count = count;

				// check)
				// Null is a valid serialized value.

				// retrn) 
				return temp;
			}
		}
		/// <summary>
		/// 데이터는 읽지 않고 _amount 만큼 버퍼를 데이트를 줄인다.
		/// Count는 _acmount만큼 줄어들고 Offset는 _account만큼 늘어난다.
		/// </summary>
		/// <param name="_amount">줄일 데이터의 bytes 크기</param>
		/// <returns></returns>
		/// <exception cref="System.NullReferenceException"></exception>
		/// <exception cref="System.OverflowException"></exception>
		/// <see cref="Extract{T}"/>
		public void			Extract(int _amount)
		{
			// check) 

			// check)
			if (this.IsEmpty())
				throw new System.NullReferenceException("buffer is not allocated");

			Debug.Assert(this.m_buffer != null);

			// 1) get count
			var count = this.m_count;

			// check)
			if (_amount < 0 || count < _amount)
				throw new System.OverflowException("buffer size overflow");

			// 2) set offset & count
			this.m_offset += _amount;
			this.m_count = count - _amount;
		}


		// ----------------------------------------------------------------
		//
		// SetFront/GetFront
		//
		//   1) void SetFront<T>(T,int)
		//   2) T? GetFront<T>(int)
		//
		// ----------------------------------------------------------------

		/// <summary>
		/// 데이터를 써넣는다.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="_object">써넣을 데이터</param>
		/// <param name="_offset">써넣은 위치 오프셋</param>
		/// <remarks>
		/// 버퍼의 offset이나 count값을 변경하지 않고 특정 위치에서 값을 써넣는다.<br/>
		/// Append로 직렬화 후 값을 수정해야할 경우 많이 사용한다.<br/>
		/// 데이터 경계 내만 변경 가능하다.
		/// </remarks>
		/// <see cref="GetFront{T}(in int)"/>
		public unsafe int	SetFront<T>(in T _object, in int _offset = 0)
		{
            ValidateState();
            int writeSize = GetSizeOf(_object);
            if (_offset < 0 || _offset > this.m_count || writeSize < 0 || writeSize > this.m_count - _offset)
                throw new OverflowException("buffer size overflow");
			// 설명) Poke함수
			//
			//  1. 버퍼 데이터의 크기에는 아무런 영향없이 특정 위치의 데이터를 써넣을 때 사용횐다.
			//  2. _offset 만큼 떠어진 위치에 데이터를 써넣는다.
			//  3. 이 함수는 Append기능이 아니므로 써넣은 이후 버퍼의 Offset이나 Count값에 영향을 주지 않는다.ㄴ
			//  4. 버퍼의 데이터가 존재하는 영역 내에서만 쓰기가 가능하다.
			//      즉 m_buffer + m_offset 에서 m_bufer + m_offset + m_count 안에만 변경할 수 있다.
			//  5. 써넣는 데이터는 임의의 자료형도 모두 가능하지만 자료형 안정성(Type Safe)는 제공하지 않는다.

			// check) 

			// check)
			if (this.IsEmpty())
				throw new System.NullReferenceException("buffer is 'null'");

			Debug.Assert(this.m_buffer != null);

			fixed (byte* ptr = this.m_buffer)
			{
				// 1) calculare ptr_now & ptr_bound
				var ptr_now = (long)ptr + this.m_offset + _offset;
				var ptr_bound = (long)ptr + this.m_buffer.Length;

				// 2) append
				BufferSerializer.Get<T>.instance.ProcessAppend(ref ptr_now, ptr_bound, _object);

				// return)
				return (int)(ptr_now - (long)ptr);
			}
		}

		/// <summary>
		/// 데이터를 읽어낸다.
		/// </summary>
		/// <typeparam name="T">일어낼 데이터형</typeparam>
		/// <param name="_offset">읽은 위치 오프셋</param>
		/// <returns>읽어낸 데이터</returns>
		/// <remarks>
		/// 버퍼의 offset이나 count값을 변경하지 않고 특정 위치에서 데이터를 읽어온다.<br/>
		/// </remarks>
		/// <see cref="SetFront{T}(in T, in int)"/>
		public unsafe T?	GetFront<T>(in int _offset = 0)
		{
            ValidateState();
            if (_offset < 0 || _offset > this.m_count) throw new OverflowException("offset is out of range");
			// 설명) Peek함수
			//
			//  1. 버퍼 데이터의 크기에는 아무런 영향없이 특정 위치의 데이터를 읽어 올 때  사용횐다.
			//  2. _offset 만큼 떠어진 위치에 데이터를 읽어 온다.
			//  3. 이 함수는 Extract가 아니므로 Offset이나 Count값에 영향을 주지 않는다.
			//  4. 버퍼의 데이터가 존재하는 영역 내에서만 쓰기가 가능하다.
			//      즉 m_buffer + m_offset 에서 m_bufer + m_offset + m_count 안에만 변경할 수 있다.
			//  5. 읽어내는 데이터는 임의의 자료형도 모두 가능하지만 자료형 안정성(Type Safe)는 제공하지 않는다.

			// check) 

			// check)
			if (this.IsEmpty())
				throw new System.NullReferenceException("buffer is 'null'");

			Debug.Assert(this.IsEmpty() == false);

			// 1) get count
			var count = this.m_count - _offset;

			fixed (byte* ptr = this.m_buffer)
			{
				// 2) prepare extract
				var ptr_now = (long)ptr + this.m_offset + _offset;

				// 3) extract
				return BufferSerializer.Get<T>.instance.ProcessExtract(ref ptr_now, ref count);
			}
		}

		/// <summary>
		/// 데이터를 읽어낸다.
		/// </summary>
		/// <typeparam name="T">일어낼 데이터형</typeparam>
		/// <param name="_offset">읽은 위치 오프셋</param>
		/// <returns>읽어낸 데이터</returns>
		/// <remarks>
		/// 버퍼의 offset이나 count값을 변경하지 않고 특정 위치에서 데이터를 읽어온다.<br/>
		/// </remarks>
		/// <see cref="SetFront{T}(in T, in int)"/>
		public unsafe T? GetFront<T>(ref Offset _offset)
		{
            ValidateState();
            if (_offset.amount < 0 || _offset.amount > this.m_count) throw new OverflowException("offset is out of range");
			// 설명) Peek함수
			//
			//  1. 버퍼 데이터의 크기에는 아무런 영향없이 특정 위치의 데이터를 읽어 올 때  사용횐다.
			//  2. _offset 만큼 떠어진 위치에 데이터를 읽어 온다.
			//  3. 이 함수는 Extract가 아니므로 Offset이나 Count값에 영향을 주지 않는다.
			//  4. 버퍼의 데이터가 존재하는 영역 내에서만 쓰기가 가능하다.
			//      즉 m_buffer + m_offset 에서 m_bufer + m_offset + m_count 안에만 변경할 수 있다.
			//  5. 읽어내는 데이터는 임의의 자료형도 모두 가능하지만 자료형 안정성(Type Safe)는 제공하지 않는다.

			// check) 

			// check)
			if (this.IsEmpty())
				throw new System.NullReferenceException("buffer is 'null'");

			Debug.Assert(this.IsEmpty() == false);

			// 1) get count
			var count = this.m_count - _offset.amount;

			fixed (byte* ptr = this.m_buffer)
			{
				// 2) prepare extract
				var ptr_now = (long) ptr + this.m_offset + _offset.amount;

				// 3) extract
				var temp = BufferSerializer.Get<T>.instance.ProcessExtract(ref ptr_now, ref count);

				// 4) offset 값 updatek
				_offset.amount = (int)(ptr_now - (long)ptr) - this.m_offset;

				// 5) return
				return temp;
			}
		}


		// ----------------------------------------------------------------
		//
		// GetSizeOf
		//
		// ----------------------------------------------------------------

		/// <summary>
		/// 데이터의 직렬화 크기를 구한다.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="_object"></param>
		/// <returns></returns>
		/// <remarks>
		/// 데이터 객체가 직렬화/역직렬화 되었을 때 필요한 크기를 byte단위로 구한다.
		/// </remarks>
		/// <see cref="Append{T}(in T)"/>
		/// <see cref="AppendSkip(in int)"/>
		/// <see cref="Append(in byte[], in int, in int)"/>
		/// <see cref="Append{K, V}(in Dictionary{K, V})"/>
		/// <see cref="AppendText(in string)"/>
		/// <see cref="AppendText(string[])"/>
		/// <see cref="Extract{T}"/>
		public static int	GetSizeOf<T>(in T _object)
		{
			// 설명) 직렬화 크기 구하는 정적(static)함수
			//
			//  1. _object를 직렬화했을 때 메모리 크기를 구한다.
			//  2. 정적함수이므로 객체 없이 클래스명으로 바로 실행이 가능하다.
			//  3. 데이터의 크기가 실시간으로 계산되므로 성능에는 영향을 미친다.

			return BufferSerializer.Get<T>.instance.ProcessGetSizeOf(_object);
		}
		/// <summary>
		/// 데이터형의 직렬화 형식 hash를 구한다. (32 bits, C++ CGDK::get_type_hash_of&lt;T&gt;()와 같은 값)
		/// </summary>
		/// <typeparam name="T">대상 데이터형</typeparam>
		/// <returns>32 bits hash</returns>
		/// <see cref="BufferSerializer.TypeHash"/>
		public static uint	GetTypeHashOf<T>()
		{
			return BufferSerializer.TypeHash.Get<T>();
		}
		/// <summary>
		/// 데이터형의 직렬화 형식 hash를 구한다. (64 bits, C++ CGDK::get_type_hash_of&lt;T, uint64_t&gt;()와 같은 값)
		/// </summary>
		/// <typeparam name="T">대상 데이터형</typeparam>
		/// <returns>64 bits hash</returns>
		/// <see cref="BufferSerializer.TypeHash"/>
		public static ulong	GetTypeHashOf64<T>()
		{
			return BufferSerializer.TypeHash.Get64<T>();
		}


		// ----------------------------------------------------------------
		// member variable
		// ----------------------------------------------------------------

		// 1) Buffer
		private byte[]?		m_buffer;

		// 2) Buffer중 시작 위치
		private int			m_offset;

		// 3) 사용 길이 (m_iOffset부터 Buffer중 사용하는 끝까지의 길이)
		private int			m_count;
	}

	namespace BufferSerializer
	{
		/// <summary>
		/// Serializable의 Interface class
		/// </summary>
		/// <typeparam name="T">직렬화/역직렬화할 대상 데이터형</typeparam>
		public interface IBase<T>
		{
			/// <summary>
			/// 직렬화한다.
			/// </summary>
			/// <param name="_ptr">버퍼 포인터</param>
			/// <param name="_ptr_bound">상부 버퍼 경계</param>
			/// <param name="_object">직렬화할 대상 객체</param>
			void ProcessAppend(ref long _ptr, long _ptr_bound, T? _object);
			/// <summary>
			/// 역직렬화한다.
			/// </summary>
			/// <param name="_ptr">버퍼 포인터</param>
			/// <param name="_count">상부 버퍼 경계</param>
			/// <returns>역직렬화해 생성한 객체</returns>
			T? ProcessExtract(ref long _ptr, ref int _count);
			/// <summary>
			/// 크기를 구한다.
			/// </summary>
			/// <param name="_object"></param>
			/// <returns>대상 객채</returns>
			int ProcessGetSizeOf(T? _object);
		}

		/// <summary>
		/// 
		/// </summary>
		public class Common
		{
			/// <summary>
			/// 
			/// </summary>
			/// <typeparam name="T"></typeparam>
			/// <param name="_ptr"></param>
			/// <param name="_value"></param>
			public static unsafe void ProcessWrite<T>(long _ptr, T _value) where T:unmanaged { *(T*)_ptr = _value; }
			/// <summary>
			/// 
			/// </summary>
			/// <typeparam name="T"></typeparam>
			/// <param name="_ptr"></param>
			/// <returns></returns>
			public static unsafe T ProcessRead<T>(long _ptr) where T : unmanaged { return *(T*)_ptr; }
			/// <summary>
			/// 버퍼 경계를 확인하고 값을 쓴 후 _ptr을 이동한다. (CGDK.buffer.Generator가 생성한 serializer가 사용)
			/// </summary>
			/// <typeparam name="T">값의 데이터형</typeparam>
			/// <param name="_ptr">쓸 위치 (쓴 크기만큼 증가한다.)</param>
			/// <param name="_ptr_bound">버퍼의 상부 경계</param>
			/// <param name="_value">쓸 값</param>
			/// <exception cref="OverflowException">버퍼의 남은 크기가 부족할 때</exception>
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public static unsafe void ProcessWrite<T>(ref long _ptr, long _ptr_bound, T _value) where T : unmanaged
			{
				WriteChecked(_ptr, _ptr_bound, _value);
				_ptr += sizeof(T);
			}
			/// <summary>
			/// 버퍼 경계를 확인하고 값을 쓴다. (_ptr은 이동하지 않는다.)
			/// </summary>
			/// <exception cref="OverflowException">버퍼의 남은 크기가 부족할 때</exception>
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public static unsafe void WriteChecked<T>(long _ptr, long _ptr_bound, T _value) where T : unmanaged
			{
				if (sizeof(T) > _ptr_bound - _ptr)
					ThrowOverflow();
				Unsafe.WriteUnaligned((void*)_ptr, _value);
			}
			/// <summary>
			/// _size 만큼 쓸 수 있는지 확인한다.
			/// </summary>
			/// <exception cref="OverflowException">버퍼의 남은 크기가 부족할 때</exception>
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public static void CheckBound(long _ptr, long _ptr_bound, long _size)
			{
				if (_size > _ptr_bound - _ptr)
					ThrowOverflow();
			}
			/// <summary>
			/// 역직렬화할 때 읽어낸 요소 개수를 확인한다. (요소 하나의 최소 크기 _min_size, 0이면 음수만 확인)
			/// </summary>
			/// <exception cref="OverflowException">개수가 음수이거나 남은 데이터보다 클 때</exception>
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public static void ValidateItemCount(int _item_count, int _count, int _min_size)
			{
				if (_item_count < 0 || (long)_item_count * _min_size > _count)
					throw new OverflowException("[CGDK.buffer] invalid item count or buffer size is short");
			}
			/// <summary>
			/// 남은 데이터(_count)가 _size 이상인지 확인한다. (CGDK.buffer.Generator가 생성한 역직렬화 코드가 사용)
			/// </summary>
			/// <exception cref="OverflowException">남은 데이터가 부족할 때</exception>
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public static void CheckRead(int _count, int _size)
			{
				if (_size > _count)
					throw new OverflowException("buffer size is short");
			}
			private static void ThrowOverflow()
			{
				throw new OverflowException("buffer size overflow");
			}
		}

		internal class SerializerPrimitive<T> : IBase<T> where T : unmanaged
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, T _object)
			{
                if (_ptr > _ptr_bound || sizeof(T) > _ptr_bound - _ptr) throw new OverflowException("buffer size overflow");
				// 1) write
				Unsafe.Write<T>((void*)_ptr, _object);

				// 2) update ptr
				_ptr += sizeof(T);
			}
			public unsafe T ProcessExtract(ref long _ptr, ref int _count)
			{
                if (_count < sizeof(T)) throw new OverflowException("buffer size is short");
				// 1) read
				var p = Unsafe.Read<T>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(T);
				_count -= sizeof(T);

				// return) 
				return p;
			}
			public unsafe int ProcessGetSizeOf(T _object) { return sizeof(T); }
		}
		internal class SerializerPrimitive_object<T> : IBase<object> where T : unmanaged
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
                if (_ptr > _ptr_bound || sizeof(T) > _ptr_bound - _ptr) throw new OverflowException("buffer size overflow");
				// check)
				Debug.Assert(_object != null);

				// 1) write
				Unsafe.Write<T>((void*)_ptr, (T)_object);

				// 2) update ptr
				_ptr += sizeof(T);
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
                if (_count < sizeof(T)) throw new OverflowException("buffer size is short");
				// 1) read
				var p = Unsafe.Read<T>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(T);
				_count -= sizeof(T);

				// return) 
				return p;
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				return sizeof(T);
			}
		}
		internal class SerializerDateTime : IBase<DateTime>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, DateTime _object) 
			{ 
				Common.WriteChecked<long>(_ptr, _ptr_bound, _object.Ticks);
				_ptr += sizeof(long);
			}
			public unsafe DateTime ProcessExtract(ref long _ptr, ref int _count)
			{
				Common.CheckRead(_count, 8);
				var p = _ptr; _ptr += sizeof(long);
				_count -= sizeof(long); 
				return new DateTime(Unsafe.AsRef<long>((void*)p)); 
			}
			public unsafe int ProcessGetSizeOf(DateTime _object) 
			{
				return sizeof(long); 
			}
		}
		internal class Serialize_DateTime_object : IBase<object>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object) 
			{
				Debug.Assert(_object != null); 
				Common.WriteChecked<long>(_ptr, _ptr_bound, ((DateTime)_object).Ticks);
				_ptr += sizeof(long);
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count) 
			{
				Common.CheckRead(_count, 8);
				var p = _ptr; _ptr += sizeof(long);
				_count -= sizeof(long);
				return new DateTime(Unsafe.AsRef<long>((void*)p));
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				return sizeof(long);
			}
		}
		internal class SerializerVector2 : IBase<Vector2>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, Vector2 _object)
			{
				// 1) write
				Common.CheckBound(_ptr, _ptr_bound, 8);
				*(float*)_ptr = _object.X; _ptr += sizeof(float);
				*(float*)_ptr = _object.Y; _ptr += sizeof(float);
			}
			public unsafe Vector2 ProcessExtract(ref long _ptr, ref int _count)
			{
				Common.CheckRead(_count, 8);
				// 1) make 
				var temp = new Vector2(
						*(float*)(_ptr +  0),
						*(float*)(_ptr +  4)
					);

				// 2) update count
				_ptr += sizeof(float) * 2;
				_count -= sizeof(float) * 2;

				// return) 
				return temp;
			}
			public unsafe int ProcessGetSizeOf(Vector2 _object) { return sizeof(float) * 2; }
		}
		internal class SerializerVector2_object : IBase<object>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_object != null);

				// 1) casting
				Vector2 temp = (Vector2)_object;

				// 2) write
				Common.CheckBound(_ptr, _ptr_bound, 8);
				*(float*)_ptr = temp.X; _ptr += sizeof(float);
				*(float*)_ptr = temp.Y; _ptr += sizeof(float);
			}
			public unsafe object ProcessExtract(ref long _ptr, ref int _count)
			{
				Common.CheckRead(_count, 8);
				// 1) make 
				var temp = new Vector2(
						*(float*)(_ptr +  0),
						*(float*)(_ptr +  4)
					);

				// 2) update count
				_ptr += sizeof(float) * 2;
				_count -= sizeof(float) * 2;

				// return) 
				return temp;
			}
			public unsafe int ProcessGetSizeOf(object? _object) { return sizeof(float) * 2; }
		}
		internal class SerializerVector3 : IBase<Vector3>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, Vector3 _object)
			{
				// 1) write
				Common.CheckBound(_ptr, _ptr_bound, 12);
				*(float*)_ptr = _object.X; _ptr += sizeof(float);
				*(float*)_ptr = _object.Y; _ptr += sizeof(float);
				*(float*)_ptr = _object.Z; _ptr += sizeof(float);
			}
			public unsafe Vector3 ProcessExtract(ref long _ptr, ref int _count)
			{
				Common.CheckRead(_count, 12);
				// 1) make 
				var temp = new Vector3(
						*(float*)(_ptr +  0),
						*(float*)(_ptr +  4),
						*(float*)(_ptr +  8)
					);

				// 2) update count
				_ptr += sizeof(float) * 3;
				_count -= sizeof(float) * 3;

				// return) 
				return temp;
			}
			public unsafe int ProcessGetSizeOf(Vector3 _object) { return sizeof(float) * 3; }
		}
		internal class SerializerVector3_object : IBase<object>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_object != null);

				// 1) casting
				Vector3 temp = (Vector3)_object;

				// 2) write
				Common.CheckBound(_ptr, _ptr_bound, 12);
				*(float*)_ptr = temp.X; _ptr += sizeof(float);
				*(float*)_ptr = temp.Y; _ptr += sizeof(float);
				*(float*)_ptr = temp.Z; _ptr += sizeof(float);
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				Common.CheckRead(_count, 12);
				// 1) make 
				var temp = new Vector3(
						*(float*)(_ptr + 0),
						*(float*)(_ptr + 4),
						*(float*)(_ptr + 8)
					);

				// 2) update count
				_ptr += sizeof(float) * 3;
				_count -= sizeof(float) * 3;

				// return) 
				return temp;
			}
			public unsafe int ProcessGetSizeOf(object? _object) { return sizeof(float) * 3; }
		}
		internal class SerializerVector4 : IBase<Vector4>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, Vector4 _object)
			{
				// 1) write
				Common.CheckBound(_ptr, _ptr_bound, 16);
				*(float*)_ptr = _object.X; _ptr += sizeof(float);
				*(float*)_ptr = _object.Y; _ptr += sizeof(float);
				*(float*)_ptr = _object.Z; _ptr += sizeof(float);
				*(float*)_ptr = _object.W; _ptr += sizeof(float);
			}
			public unsafe Vector4 ProcessExtract(ref long _ptr, ref int _count)
			{
				Common.CheckRead(_count, 16);
				// 1) make 
				var temp = new Vector4(
						*(float*)(_ptr + 0),
						*(float*)(_ptr + 4),
						*(float*)(_ptr + 8),
						*(float*)(_ptr + 12)
					);

				// 2) update count
				_ptr += sizeof(float) * 4;
				_count -= sizeof(float) * 4;

				// return) 
				return temp;
			}
			public unsafe int ProcessGetSizeOf(Vector4 _object) { return sizeof(float) * 4; }
		}
		internal class SerializerVector4_object : IBase<object>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_object != null);

				// 1) casting
				Vector4 temp = (Vector4)_object;

				// 2) write
				Common.CheckBound(_ptr, _ptr_bound, 16);
				*(float*)_ptr = temp.X; _ptr += sizeof(float);
				*(float*)_ptr = temp.Y; _ptr += sizeof(float);
				*(float*)_ptr = temp.Z; _ptr += sizeof(float);
				*(float*)_ptr = temp.W; _ptr += sizeof(float);
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				Common.CheckRead(_count, 16);
				// 1) make 
				var temp = new Vector4(
						*(float*)(_ptr + 0),
						*(float*)(_ptr + 4),
						*(float*)(_ptr + 8),
						*(float*)(_ptr + 12)
					);

				// 2) update count
				_ptr += sizeof(float) * 4;
				_count -= sizeof(float) * 4;

				// return) 
				return temp;
			}
			public unsafe int ProcessGetSizeOf(object? _object) { return sizeof(float) * 4; }
		}
		internal class SerializerPlane : IBase<Plane>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, Plane _object)
			{
				// 1) write
				Common.CheckBound(_ptr, _ptr_bound, 16);
				*(float*)_ptr = _object.Normal.X; _ptr += sizeof(float);
				*(float*)_ptr = _object.Normal.Y; _ptr += sizeof(float);
				*(float*)_ptr = _object.Normal.Z; _ptr += sizeof(float);
				*(float*)_ptr = _object.D; _ptr += sizeof(float);
			}
			public unsafe Plane ProcessExtract(ref long _ptr, ref int _count)
			{
				Common.CheckRead(_count, 16);
				var temp = new Plane(
						*(float*)(_ptr + 0),
						*(float*)(_ptr + 4),
						*(float*)(_ptr + 8),
						*(float*)(_ptr + 12)
					);

				// 2) update count
				_ptr += sizeof(float) * 4;
				_count -= sizeof(float) * 4;

				// return) 
				return temp;
			}
			public unsafe int ProcessGetSizeOf(Plane _object) { return sizeof(float) * 4; }
		}
		internal class SerializerPlane_object : IBase<object>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_object != null);

				// 1) casting
				Plane temp = (Plane)_object;

				// 2) write
				Common.CheckBound(_ptr, _ptr_bound, 16);
				*(float*)_ptr = temp.Normal.X; _ptr += sizeof(float);
				*(float*)_ptr = temp.Normal.Y; _ptr += sizeof(float);
				*(float*)_ptr = temp.Normal.Z; _ptr += sizeof(float);
				*(float*)_ptr = temp.D; _ptr += sizeof(float);
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				Common.CheckRead(_count, 16);
				// 1) make
				var temp = new Plane(
						*(float*)(_ptr + 0),
						*(float*)(_ptr + 4),
						*(float*)(_ptr + 8),
						*(float*)(_ptr + 12)
					);

				// 2) update count
				_ptr += sizeof(float) * 4;
				_count -= sizeof(float) * 4;

				// return) 
				return temp;
			}
			public unsafe int ProcessGetSizeOf(object? _object) { return sizeof(float) * 4; }
		}
		internal class SerializerQuaternion : IBase<Quaternion>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, Quaternion _object)
			{
				// 1) write
				Common.CheckBound(_ptr, _ptr_bound, 16);
				*(float*)_ptr = _object.X; _ptr += sizeof(float);
				*(float*)_ptr = _object.Y; _ptr += sizeof(float);
				*(float*)_ptr = _object.Z; _ptr += sizeof(float);
				*(float*)_ptr = _object.W; _ptr += sizeof(float);
			}
			public unsafe Quaternion ProcessExtract(ref long _ptr, ref int _count)
			{
				Common.CheckRead(_count, 16);
				// 1) make 
				var temp = new Quaternion(
						*(float*)(_ptr + 0),
						*(float*)(_ptr + 4),
						*(float*)(_ptr + 8),
						*(float*)(_ptr + 12)
					);

				// 2) update count
				_ptr += sizeof(float) * 4;
				_count -= sizeof(float) * 4;

				// return) 
				return temp;
			}
			public unsafe int ProcessGetSizeOf(Quaternion _object) { return sizeof(float) * 4; }
		}
		internal class SerializerQuaternion_object : IBase<object>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_object != null);

				// 1) casting
				Quaternion temp = (Quaternion)_object;

				// 2) write
				Common.CheckBound(_ptr, _ptr_bound, 16);
				*(float*)_ptr = temp.X; _ptr += sizeof(float);
				*(float*)_ptr = temp.Y; _ptr += sizeof(float);
				*(float*)_ptr = temp.Z; _ptr += sizeof(float);
				*(float*)_ptr = temp.W; _ptr += sizeof(float);
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				Common.CheckRead(_count, 16);
				// 1) make 
				var temp = new Quaternion(
						*(float*)(_ptr + 0),
						*(float*)(_ptr + 4),
						*(float*)(_ptr + 8),
						*(float*)(_ptr + 12)
					);

				// 2) update count
				_ptr += sizeof(float) * 4;
				_count -= sizeof(float) * 4;

				// return) 
				return temp;
			}
			public unsafe int ProcessGetSizeOf(object? _object) { return sizeof(float) * 4; }
		}
		internal class SerializerMatrix3x2 : IBase<Matrix3x2>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, Matrix3x2 _object)
			{
				// 1) write data
				Common.CheckBound(_ptr, _ptr_bound, 24);
				*(float*)_ptr = _object.M11; _ptr += sizeof(float);
				*(float*)_ptr = _object.M12; _ptr += sizeof(float);

				*(float*)_ptr = _object.M21; _ptr += sizeof(float);
				*(float*)_ptr = _object.M22; _ptr += sizeof(float);

				*(float*)_ptr = _object.M31; _ptr += sizeof(float);
				*(float*)_ptr = _object.M32; _ptr += sizeof(float);
			}
			public unsafe Matrix3x2 ProcessExtract(ref long _ptr, ref int _count)
			{
				Common.CheckRead(_count, 24);
				// 1) make 
				var temp = new Matrix3x2(
						*(float*)(_ptr + 0),
						*(float*)(_ptr + 4),

						*(float*)(_ptr + 8),
						*(float*)(_ptr + 12),

						*(float*)(_ptr + 16),
						*(float*)(_ptr + 20)
					);

				// 2) update count
				_ptr += sizeof(float) * 6;
				_count -= sizeof(float) * 6;

				// return) 
				return temp;
			}
			public unsafe int ProcessGetSizeOf(Matrix3x2 _object)
			{
				return sizeof(float) * 6;
			}
		}
		internal class SerializerMatrix3x2_object : IBase<object>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_object != null);

				// 1) casting
				var temp = (Matrix3x2)_object;

				// 2) write data
				Common.CheckBound(_ptr, _ptr_bound, 24);
				*(float*)_ptr = temp.M11; _ptr += sizeof(float);
				*(float*)_ptr = temp.M12; _ptr += sizeof(float);

				*(float*)_ptr = temp.M21; _ptr += sizeof(float);
				*(float*)_ptr = temp.M22; _ptr += sizeof(float);

				*(float*)_ptr = temp.M31; _ptr += sizeof(float);
				*(float*)_ptr = temp.M32; _ptr += sizeof(float);
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				Common.CheckRead(_count, 24);
				// 1) make 
				var temp = new Matrix3x2(
						*(float*)(_ptr + 0),
						*(float*)(_ptr + 4),

						*(float*)(_ptr + 8),
						*(float*)(_ptr + 12),

						*(float*)(_ptr + 16),
						*(float*)(_ptr + 20)
					);

				// 2) update count
				_ptr += sizeof(float) * 6;
				_count -= sizeof(float) * 6;

				// return) 
				return temp;
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				return sizeof(float) * 6;
			}
		}
		internal class SerializerMatrix4x4 : IBase<Matrix4x4>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, Matrix4x4 _object)
			{
				// 1) write data
				Common.CheckBound(_ptr, _ptr_bound, 64);
				*(float*)_ptr = _object.M11; _ptr += sizeof(float);
				*(float*)_ptr = _object.M12; _ptr += sizeof(float);
				*(float*)_ptr = _object.M13; _ptr += sizeof(float);
				*(float*)_ptr = _object.M14; _ptr += sizeof(float);

				*(float*)_ptr = _object.M21; _ptr += sizeof(float);
				*(float*)_ptr = _object.M22; _ptr += sizeof(float);
				*(float*)_ptr = _object.M23; _ptr += sizeof(float);
				*(float*)_ptr = _object.M24; _ptr += sizeof(float);

				*(float*)_ptr = _object.M31; _ptr += sizeof(float);
				*(float*)_ptr = _object.M32; _ptr += sizeof(float);
				*(float*)_ptr = _object.M33; _ptr += sizeof(float);
				*(float*)_ptr = _object.M34; _ptr += sizeof(float);

				*(float*)_ptr = _object.M41; _ptr += sizeof(float);
				*(float*)_ptr = _object.M42; _ptr += sizeof(float);
				*(float*)_ptr = _object.M43; _ptr += sizeof(float);
				*(float*)_ptr = _object.M44; _ptr += sizeof(float);
			}
			public unsafe Matrix4x4 ProcessExtract(ref long _ptr, ref int _count)
			{
				Common.CheckRead(_count, 64);
				// 1) make 
				var temp = new Matrix4x4(
						*(float*)(_ptr + 0),
						*(float*)(_ptr + 4),
						*(float*)(_ptr + 8),
						*(float*)(_ptr + 12),

						*(float*)(_ptr + 16),
						*(float*)(_ptr + 20),
						*(float*)(_ptr + 24),
						*(float*)(_ptr + 28),

						*(float*)(_ptr + 32),
						*(float*)(_ptr + 36),
						*(float*)(_ptr + 40),
						*(float*)(_ptr + 44),

						*(float*)(_ptr + 48),
						*(float*)(_ptr + 52),
						*(float*)(_ptr + 56),
						*(float*)(_ptr + 60)
					);

				// 2) update count
				_ptr += sizeof(float) * 16;
				_count -= sizeof(float) * 16;

				// return) 
				return temp;
			}
			public unsafe int ProcessGetSizeOf(Matrix4x4 _object)
			{
				return sizeof(float) * 16;
			}
		}
		internal class SerializerMatrix4x4_object : IBase<object>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_object != null);

				// 1) casting
				var temp = (Matrix4x4)_object;

				// 2) write data
				Common.CheckBound(_ptr, _ptr_bound, 64);
				*(float*)_ptr = temp.M11; _ptr += sizeof(float);
				*(float*)_ptr = temp.M12; _ptr += sizeof(float);
				*(float*)_ptr = temp.M13; _ptr += sizeof(float);
				*(float*)_ptr = temp.M14; _ptr += sizeof(float);

				*(float*)_ptr = temp.M21; _ptr += sizeof(float);
				*(float*)_ptr = temp.M22; _ptr += sizeof(float);
				*(float*)_ptr = temp.M23; _ptr += sizeof(float);
				*(float*)_ptr = temp.M24; _ptr += sizeof(float);

				*(float*)_ptr = temp.M31; _ptr += sizeof(float);
				*(float*)_ptr = temp.M32; _ptr += sizeof(float);
				*(float*)_ptr = temp.M33; _ptr += sizeof(float);
				*(float*)_ptr = temp.M34; _ptr += sizeof(float);

				*(float*)_ptr = temp.M41; _ptr += sizeof(float);
				*(float*)_ptr = temp.M42; _ptr += sizeof(float);
				*(float*)_ptr = temp.M43; _ptr += sizeof(float);
				*(float*)_ptr = temp.M44; _ptr += sizeof(float);
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				Common.CheckRead(_count, 64);
				// 1) make 
				var temp = new Matrix4x4(
						*(float*)(_ptr + 0),
						*(float*)(_ptr + 4),
						*(float*)(_ptr + 8),
						*(float*)(_ptr + 12),

						*(float*)(_ptr + 16),
						*(float*)(_ptr + 20),
						*(float*)(_ptr + 24),
						*(float*)(_ptr + 28),

						*(float*)(_ptr + 32),
						*(float*)(_ptr + 36),
						*(float*)(_ptr + 40),
						*(float*)(_ptr + 44),

						*(float*)(_ptr + 48),
						*(float*)(_ptr + 52),
						*(float*)(_ptr + 56),
						*(float*)(_ptr + 60)
					);

				// 2) update count
				_ptr += sizeof(float) * 16;
				_count -= sizeof(float) * 16;

				// return) 
				return temp;
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				return sizeof(float) * 16;
			}
		}

		// - enum : the underlying type (sbyte, byte, short, ushort, int, uint, long, ulong) as is (C++ enum class : intN_t / uintN_t)
		internal class SerializerEnum<T> : IBase<T>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, T? _object)
			{
				// check) 
				Debug.Assert(_object != null);

				// 1) write
				Common.CheckBound(_ptr, _ptr_bound, Unsafe.SizeOf<T>());
				Unsafe.WriteUnaligned<T>((void*)_ptr, _object);

				// 2) update ptr
				_ptr += Unsafe.SizeOf<T>();
			}
			public unsafe T? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				if (_count < Unsafe.SizeOf<T>())
					throw new OverflowException("buffer size is short");

				// 1) read
				var p = Unsafe.ReadUnaligned<T>((void*)_ptr);

				// 2) update ptr & count
				_ptr += Unsafe.SizeOf<T>();
				_count -= Unsafe.SizeOf<T>();

				// return) 
				return p;
			}
			public unsafe int ProcessGetSizeOf(T? _object)
			{
				// return) 
				return Unsafe.SizeOf<T>();
			}
		}
		internal class SerializerEnum_object : IBase<object>
		{
			public SerializerEnum_object(Type _type)
			{
				this.type = _type;
				var type_underlying = Enum.GetUnderlyingType(_type);
				this.code = Type.GetTypeCode(type_underlying);
				this.size = System.Runtime.InteropServices.Marshal.SizeOf(type_underlying);
			}

			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_object != null);

				// 1) write the value in the size of the underlying type
				Common.CheckBound(_ptr, _ptr_bound, this.size);
				var value = (IConvertible)_object!;
				switch (this.code)
				{
				case TypeCode.SByte:	*(sbyte*)_ptr = value.ToSByte(null); break;
				case TypeCode.Byte:		*(byte*)_ptr = value.ToByte(null); break;
				case TypeCode.Int16:	Common.WriteChecked<short>(_ptr, _ptr_bound, value.ToInt16(null)); break;
				case TypeCode.UInt16:	Common.WriteChecked<ushort>(_ptr, _ptr_bound, value.ToUInt16(null)); break;
				case TypeCode.Int32:	Common.WriteChecked<int>(_ptr, _ptr_bound, value.ToInt32(null)); break;
				case TypeCode.UInt32:	Common.WriteChecked<uint>(_ptr, _ptr_bound, value.ToUInt32(null)); break;
				case TypeCode.Int64:	Common.WriteChecked<long>(_ptr, _ptr_bound, value.ToInt64(null)); break;
				case TypeCode.UInt64:	Common.WriteChecked<ulong>(_ptr, _ptr_bound, value.ToUInt64(null)); break;
				default:				throw new NotSupportedException("[CGDK.buffer] not supported enum type");
				}

				// 2) add ptr
				_ptr += this.size;
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				if (_count < this.size)
					throw new OverflowException("buffer size is short");

				// 1) read the value of the underlying type
				object value;
				switch (this.code)
				{
				case TypeCode.SByte:	value = *(sbyte*)_ptr; break;
				case TypeCode.Byte:		value = *(byte*)_ptr; break;
				case TypeCode.Int16:	value = Common.ProcessRead<short>(_ptr); break;
				case TypeCode.UInt16:	value = Common.ProcessRead<ushort>(_ptr); break;
				case TypeCode.Int32:	value = Common.ProcessRead<int>(_ptr); break;
				case TypeCode.UInt32:	value = Common.ProcessRead<uint>(_ptr); break;
				case TypeCode.Int64:	value = Common.ProcessRead<long>(_ptr); break;
				case TypeCode.UInt64:	value = Common.ProcessRead<ulong>(_ptr); break;
				default:				throw new NotSupportedException("[CGDK.buffer] not supported enum type");
				}

				// 2) update ptr & count
				_ptr += this.size;
				_count -= this.size;

				// return) enum value (not the underlying integer)
				return Enum.ToObject(this.type, value);
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				return this.size;
			}

			private readonly Type type;
			private readonly TypeCode code;
			private readonly int size;
		}
		internal class SerializerBuffer : IBase<buffer>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, buffer _object)
			{
				// Attention) buffer의 size는 int64이다.

				// 1) get buffer
				var buf = _object.Data;

				// check)
				if (buf == null)
				{
					// - 0을 쓰고 끝낸다.
					Common.WriteChecked<Int64>(_ptr, _ptr_bound, 0);
					_ptr += sizeof(Int64);
					return;
				}

				fixed (byte* buf_source = buf)
				{
					// check)
					Common.CheckBound(_ptr, _ptr_bound, sizeof(Int64) + (long)_object.Count);

					// 1) [문자열 길이]를 써넣는다. (NULL을 포함한 문자열의 길이)
					Common.WriteChecked<Int64>(_ptr, _ptr_bound, _object.Count);
					_ptr += sizeof(Int64);

					// check)
					if (_object.Count == 0)
						return;

					// 3) 복사해 붙인다.
					Common.CheckBound(_ptr, _ptr_bound, _object.Count);
					System.Buffer.MemoryCopy(buf_source + _object.Offset, (void*)_ptr, _ptr_bound - _ptr, _object.Count); // NULL 포함 복사

					// 6) [버퍼_길이]를 더해준다. (NULL문자열의 길이까지 포함한다.)
					_ptr += _object.Count;
				}
			}
			public unsafe buffer ProcessExtract(ref long _ptr, ref int _count)
			{
				// Attention) buffer의 size는 int64이다.

				// check) Buffer의 길이가 String 최소크기보다 작을 경우 Assert!
				if (sizeof(Int64) > _count) throw new OverflowException("buffer size is short");
                Debug.Assert(sizeof(Int64) <= _count);
                if (sizeof(Int64) > _count) throw new OverflowException("buffer size is short");

				// 1) extract  string length
Common.CheckRead(_count, sizeof(Int64));
				var size_temp = Unsafe.AsRef<Int64>((void*)_ptr);
				if (size_temp < 0 || size_temp > int.MaxValue) throw new OverflowException("invalid buffer length");
                var buf_size = (int)size_temp;

				// 2) update ptr & count
				_ptr += sizeof(Int64);
				_count -= sizeof(Int64);

				// check) length가 -1이면 null을 리턴한다.
				if (buf_size <= 0)
					return new buffer();

				// check) String 길이에 비해 Buffer의 길이가 짧으면 Assert!
				Debug.Assert(buf_size <= _count);

				// check) String 길이에 비해 Buffer의 길이가 짧으면 Exception!
				if (buf_size > _count)
					throw new CGDK.Exception.Serialize(_count, "[CGDK.buffer] Not Supported TYPE.");

				// 3) alloc buffer
				var new_buf = new byte[buf_size];

				// 4) block copy
				fixed (byte* buf_dest = new_buf)
				{
					System.Buffer.MemoryCopy((void*)_ptr, buf_dest, buf_size, buf_size);
				}

				// 5) [버퍼_길이]와 [버퍼_어프셋]을 갱신한다.
				_ptr += buf_size;
				_count -= buf_size;

				// 6) [string]로 변환해 최종 리턴한다.
				return new buffer(new_buf, 0, buf_size);
			}
			public unsafe int ProcessGetSizeOf(buffer _object)
			{
				return sizeof(Int64) + _object.Count;
			}
		}
		internal class SerializerBuffer_object : IBase<object>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// Attention) buffer의 size는 int64이다.

				// check)
				Debug.Assert(_object != null);

				// 1) casting to 
				var temp = (buffer?)_object;

				// check)
				// Null is a valid serialized value.

				// 2) get buf
				var temp_buf = temp.Value;

				// check)
				Debug.Assert(temp_buf.Count >= 0);

				// 3) get buffer
				var buf = temp_buf.Array;

				// check)
				if (buf == null || temp_buf.Count <= 0)
				{
					// - 0을 쓰고 끝낸다.
					Common.WriteChecked<Int64>(_ptr, _ptr_bound, 0);
					_ptr += sizeof(Int64);
					return;
				}

				// 4) write to buffer
				fixed (byte* buf_source = buf)
				{
					// check)
					Common.CheckBound(_ptr, _ptr_bound, sizeof(Int64) + (long)temp_buf.Count);

					// - [문자열 길이]를 써넣는다. (NULL을 포함한 문자열의 길이)
					Common.WriteChecked<Int64>(_ptr, _ptr_bound, temp_buf.Count);
					_ptr += sizeof(Int64);

					// check)
					if (temp_buf.Count == 0)
						return;

					// - 복사해 붙인다.
					Common.CheckBound(_ptr, _ptr_bound, temp_buf.Count);
					System.Buffer.MemoryCopy(buf_source + temp_buf.Offset, (void*)_ptr, _ptr_bound - _ptr, temp_buf.Count); // NULL 포함 복사

					// - [버퍼_길이]를 더해준다. (NULL문자열의 길이까지 포함한다.)
					_ptr += temp_buf.Count;
				}
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				// Attention) buffer의 size는 int64이다.

				// check) Buffer의 길이가 String 최소크기보다 작을 경우 Assert!
				if (sizeof(Int64) > _count) throw new OverflowException("buffer size is short");
                Debug.Assert(sizeof(Int64) <= _count);
                if (sizeof(Int64) > _count) throw new OverflowException("buffer size is short");

				// 1) extract  string length
Common.CheckRead(_count, sizeof(Int64));
				var size_temp = Unsafe.AsRef<Int64>((void*)_ptr);
				if (size_temp < 0 || size_temp > int.MaxValue) throw new OverflowException("invalid buffer length");
                var buf_size = (int)size_temp;

				// 2) update ptr & count
				_ptr += sizeof(Int64);
				_count -= sizeof(Int64);

				// check) length가 -1이면 null을 리턴한다.
				if (buf_size <= 0)
					return new buffer();

				// check) String 길이에 비해 Buffer의 길이가 짧으면 Assert!
				Debug.Assert(buf_size <= _count);

				// check) String 길이에 비해 Buffer의 길이가 짧으면 Exception!
				if (buf_size > _count)
					throw new CGDK.Exception.Serialize(_count, "[CGDK.buffer] Not Supported TYPE.");

				// 3) alloc buffer
				var new_buf = new byte[buf_size];

				// 4) block copy
				fixed (byte* buf_dest = new_buf)
				{
					System.Buffer.MemoryCopy((void*)_ptr, buf_dest, buf_size, buf_size);
				}

				// 5) [버퍼_길이]와 [버퍼_어프셋]을 갱신한다.
				_ptr += buf_size;
				_count -= buf_size;

				// 6) [string]로 변환해 최종 리턴한다.
				return new buffer(new_buf, 0, buf_size);
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				// 1) casting to 
				var temp_buf = (buffer?)_object;

				// check)
				Debug.Assert(temp_buf != null);

				// return) 
				return sizeof(Int64) + temp_buf.Value.Count;
			}
		}

		internal class SerializerString : IBase<string>
		{
			public static unsafe void XProcessAppend(ref long _ptr, long _ptr_bound, string? _object)
			{
				// check) 데이터가 null이면 -1만 쓰고 끝냄.
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) [문자열]을 [문자배열]로 변경하고 길이를 구한다.(NULL 포함 크기)
				var string_length_bytes = _object.Length * sizeof(char) + sizeof(char);

				// check)
				Common.CheckBound(_ptr, _ptr_bound, sizeof(Int32) + (long)string_length_bytes);

				// 2) [문자열 길이]를 써넣는다. (NULL을 포함한 문자열의 길이)
				Unsafe.WriteUnaligned<Int32>((void*)_ptr, _object.Length + 1);

				// 3) add size
				_ptr += sizeof(Int32);

				// 4) [문자열]을 복사해 넣는다.
				fixed (char* str = (string?)_object)
					System.Buffer.MemoryCopy(str, (void*)_ptr, _ptr_bound - _ptr, string_length_bytes); // NULL 포함 복사

				// 5) 써넣은 bytes만큼 더해준다. (NULL문자열의 길이까지 포함)
				_ptr += string_length_bytes;
			}
			public static unsafe string? XProcessExtract(ref long _ptr, ref int _count)
			{
				// check) Buffer의 길이가 String 최소크기보다 작을 경우 Assert!
				Debug.Assert(sizeof(Int32) <= _count);

				// check) Buffer의 길이가 String 최소크기보다 작을 경우 Exception
				if(sizeof(int) > _count) 
					throw new CGDK.Exception.Serialize(_count, "[CGDK.buffer] buffer size is short");

				// 1) extract  string length
				Common.CheckRead(_count, sizeof(Int32));
				var length_string = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check) length가 -1이면 null을 리턴한다.
				if (length_string == -1)
					return null;

				// 3) 복사할 [문자열_길이]를 구한다. (NULL를 포함한 길이다.)
				int size_copy_bytes = length_string * sizeof(char);

				// check) String 길이에 비해 Buffer의 길이가 짧으면 Assert!
				Debug.Assert(size_copy_bytes <= _count);

				// check) String 길이에 비해 Buffer의 길이가 짧으면 Exception!
				if (size_copy_bytes > _count)
					throw new CGDK.Exception.Serialize(_count, "[CGDK.buffer] Not Supported TYPE.");

				// check) [문자열]의 제일 끝이 NULL인지 확인한다.
				if (*(char*)(_ptr + size_copy_bytes - sizeof(char)) != 0)
					throw new CGDK.Exception.Serialize(_count, "[CGDK.buffer] string terminate No-'NULL' value");

				// 4) get '_ptr' before update
				var p = _ptr;

				// 5) [버퍼_길이]와 [버퍼_어프셋]을 갱신한다.
				_ptr += size_copy_bytes;
				_count -= size_copy_bytes;

				// 6) [string]로 변환해 최종 리턴한다.
				return new string((char*)p, 0, length_string - 1);
			}
			public static unsafe int XProcessGetSizeOf(string? _object)
			{
				// check)
				if (_object == null)
					return sizeof(Int32);

				// 1) process get size of
				return sizeof(Int32) + (_object.Length + 1) * sizeof(char);
			}

			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, string? _object)
			{
				XProcessAppend(ref _ptr, _ptr_bound, _object);
			}
			public unsafe string? ProcessExtract(ref long _ptr, ref int _count)
			{
				return XProcessExtract(ref _ptr, ref _count);
			}
			public unsafe int ProcessGetSizeOf(string? _object)
			{
				return XProcessGetSizeOf(_object);
			}
		}
		internal class SerializerString_object : IBase<object>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				SerializerString.XProcessAppend(ref _ptr, _ptr_bound, (string?)_object);
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				return SerializerString.XProcessExtract(ref _ptr, ref _count);
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				return SerializerString.XProcessGetSizeOf((string?)_object);
			}
		}

		internal class SerializerArray_typed<V> : IBase<V[]>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, V[]? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check)
				Debug.Assert(serializer_value != null);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) write count 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, _object.Length);

				// 2) update ptr
				_ptr += sizeof(Int32);

				// 3) write
				var iter_item = ((IEnumerable<V>)_object).GetEnumerator();
				while (iter_item.MoveNext())
				{
					serializer_value.ProcessAppend(ref _ptr, _ptr_bound, iter_item.Current);
				}
			}
			public unsafe V[]? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(serializer_value != null);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return default;

				// 3) create list
				Common.ValidateItemCount(item_count, _count, sizeof(Int32));
				var obj_array = new V[item_count];

				// check)
				Debug.Assert(obj_array != null);

				// 4) write items
				for (int i = 0; i < item_count; ++i)
				{
					// - get item
					var item = serializer_value.ProcessExtract(ref _ptr, ref _count);

					// - add item
					obj_array.SetValue(item, i);
				}

				// check)
				Debug.Assert(obj_array != null);

				// return) 
				return obj_array;
			}
			public unsafe int ProcessGetSizeOf(V[]? _object)
			{
				// check)
				Debug.Assert(serializer_value != null);

				// check)
				if (_object == null)
					return sizeof(Int32);

				// 1) 'count'
				int size = sizeof(Int32);

				// 2) 'items'
				var iter_item = ((IEnumerable<V>)_object).GetEnumerator();
				while (iter_item.MoveNext())
				{
					size += serializer_value.ProcessGetSizeOf(iter_item.Current);
				}

				// return) 
				return size;
			}

			private static readonly IBase<V>? serializer_value = Builder.ProcessGetSerializer<V>();
		}
		internal class SerializerArray_typed_primitive<V> : IBase<V[]> where V:unmanaged
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, V[]? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) write count 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, _object.Length);

				// 2) update ptr
				_ptr += sizeof(Int32);

				// 3) write
				fixed(void* ptr_src = _object)
				{
					Common.CheckBound(_ptr, _ptr_bound, _object.Length * sizeof(V));
					System.Buffer.MemoryCopy(ptr_src, (void*)_ptr, _ptr_bound - _ptr,  _object.Length * sizeof(V)); // NULL 포함 복사
				}

				// 4) add ptr
				_ptr += _object.Length * sizeof(V);
			}
			public unsafe V[]? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return default;

				// 3) create list
				Common.ValidateItemCount(item_count, _count, sizeof(V));
#if NET5_0_OR_GREATER
				var obj_array = GC.AllocateUninitializedArray<V>(item_count);
#else
				var obj_array = new V[item_count];
#endif

				// check)
				Debug.Assert(obj_array != null);

				// 4) write items
				fixed (void* ptr_dest = obj_array)
				{
					System.Buffer.MemoryCopy((void*)_ptr, ptr_dest, _count, item_count * sizeof(V)); // NULL 포함 복사
				}

				// 5) update count
				_ptr += item_count * sizeof(V);
				_count -= item_count * sizeof(V);

				// check)
				Debug.Assert(obj_array != null);

				// return) 
				return obj_array;
			}
			public unsafe int ProcessGetSizeOf(V[]? _object)
			{
				// check)
				if (_object == null)
					return sizeof(Int32);

				// return 
				return sizeof(Int32) + _object.Length * sizeof(V);
			}
		}
		internal class SerializerArray_no_typed<T> : IBase<T>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, T? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check)
				Debug.Assert(serializer_value != null);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) casting to list
				var obj_list = Unsafe.As<IList>(_object);

				// 2) write count 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, obj_list.Count);

				// 3) update ptr
				_ptr += sizeof(Int32);

				// check)
				Debug.Assert(obj_list != null);

				// 4) write
				var iter_item = obj_list.GetEnumerator();
				while (iter_item.MoveNext())
				{
					serializer_value.ProcessAppend(ref _ptr, _ptr_bound, iter_item.Current);
				}
			}
			public unsafe T? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(serializer_value != null);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return default;

				// 3) create list
				Common.ValidateItemCount(item_count, _count, 0);
				var obj = (T?)Activator.CreateInstance(typeof(T), item_count);

				// check)
				Debug.Assert(obj != null);

				// 4) casting to IList
				var obj_list = Unsafe.As<IList>(obj);

				// check)
				Debug.Assert(obj_list != null);

				// 5) write items
				while (item_count > 0)
				{
					// - get item
					var item = serializer_value.ProcessExtract(ref _ptr, ref _count);

					// - add item
					obj_list[obj_list.Count - item_count] = item;

					// - count down
					--item_count;
				}

				// check)
				Debug.Assert(obj != null);

				// return) 
				return obj;
			}
			public unsafe int ProcessGetSizeOf(T? _object)
			{
				// check)
				Debug.Assert(serializer_value != null);

				// check)
				if (_object == null)
					return sizeof(Int32);

				// 1) 'count'
				int size = sizeof(Int32);

				// 2) casting to IList
				var obj_list = Unsafe.As<IList>(_object);

				// check)
				Debug.Assert(obj_list != null);

				// 3) 'items'
				var iter_item = obj_list.GetEnumerator();
				while (iter_item.MoveNext())
				{
					size += serializer_value.ProcessGetSizeOf(iter_item.Current);
				}

				// return) 
				return size;
			}

			private static readonly IBase<object>? serializer_value = (IBase<object>?)Builder.ProcessGetSerializer_object(typeof(T).GetElementType());
		}
		internal class SerializerArray_object_typed<V> : IBase<object>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(serializer_value != null);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) casting to list
				var obj_list = Unsafe.As<V[]>(_object);

				// 2) write -1 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, obj_list.Length);

				// 3) update ptr
				_ptr += sizeof(Int32);

				// check)
				Debug.Assert(obj_list != null);

				// 4) write all items
				var iter_item = ((IEnumerable<V>)obj_list).GetEnumerator();
				while (iter_item.MoveNext())
				{
					serializer_value.ProcessAppend(ref _ptr, _ptr_bound, iter_item.Current);
				}
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(serializer_value != null);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return null;

				// 3) create list
				Common.ValidateItemCount(item_count, _count, sizeof(Int32));
				var obj_array = new V[item_count];

				// 4) read all items
				for (int i = 0; i < item_count; ++i)
				{
					// - get item
					var item = serializer_value.ProcessExtract(ref _ptr, ref _count);

					// -set value
					obj_array.SetValue(item, i);
				}

				// return) 
				return obj_array;
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				// check)
				Debug.Assert(serializer_value != null);

				// check)
				if (_object == null)
					return sizeof(Int32);

				// 1) 'item count'
				int size = sizeof(Int32);

				// 2) cast to 'List<V>;
				var obj_array = Unsafe.As<V[]>(_object);

				// check)
				Debug.Assert(obj_array != null);

				// 3) add size of 'items'
				var iter_item = ((IEnumerable<V>)obj_array).GetEnumerator();
				while (iter_item.MoveNext())
				{
					size += serializer_value.ProcessGetSizeOf(iter_item.Current);
				}

				// return) 
				return size;
			}

			private readonly IBase<V>? serializer_value = Builder.ProcessGetSerializer<V>();
		}
		internal class SerializerArray_object_typed_primitive<V> : IBase<object> where V : unmanaged
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) casting to list
				var obj_array= Unsafe.As<V[]>(_object);

				// 2) write count 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, obj_array.Length);

				// 3) update ptr
				_ptr += sizeof(Int32);

				// 4) write
				fixed (void* ptr_src = obj_array)
				{
					Common.CheckBound(_ptr, _ptr_bound, obj_array.Length * sizeof(V));
					System.Buffer.MemoryCopy(ptr_src, (void*)_ptr, _ptr_bound - _ptr, obj_array.Length * sizeof(V)); // NULL 포함 복사
				}

				// 5) add ptr
				_ptr += sizeof(V) * obj_array.Length;
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return default;

				// 3) create list
				Common.ValidateItemCount(item_count, _count, sizeof(V));
#if NET5_0_OR_GREATER
				var obj_array = GC.AllocateUninitializedArray<V>(item_count);
#else
				var obj_array = new V[item_count];
#endif

				// check)
				Debug.Assert(obj_array != null);

				// 4) write items
				fixed (void* ptr_dest = obj_array)
				{
					System.Buffer.MemoryCopy((void*)_ptr, ptr_dest, _count, item_count * sizeof(V)); // NULL 포함 복사
				}

				// 5) update count
				_ptr += item_count * sizeof(V);
				_count -= item_count * sizeof(V);

				// check)
				Debug.Assert(obj_array != null);

				// return) 
				return obj_array;
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				// check)
				if (_object == null)
					return sizeof(Int32);

				// 1) casting to list
				var obj_array = Unsafe.As<V[]>(_object);

				// return 
				return sizeof(Int32) + obj_array.Length * sizeof(V);
			}
		}
		internal class SerializerArray_object_no_typed : IBase<object>
		{
			public SerializerArray_object_no_typed(Type? _type_create, IBase<object>? _serializer_value)
			{
				this.type_create = _type_create;
				this.serializer_value = _serializer_value;

				// check)
				Debug.Assert(this.serializer_value != null);
			}

			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check)
				Debug.Assert(serializer_value != null);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) casting to list
				var obj_list = Unsafe.As<IList>(_object);

				// 2) write -1 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, obj_list.Count);

				// 3) update ptr
				_ptr += sizeof(Int32);

				// check)
				Debug.Assert(obj_list != null);

				// 4) write
				var iter_item = obj_list.GetEnumerator();
				while (iter_item.MoveNext())
				{
					serializer_value.ProcessAppend(ref _ptr, _ptr_bound, iter_item.Current);
				}
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(type_create != null);

				// check)
				Debug.Assert(serializer_value != null);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return null;

				// 3) create list
				Common.ValidateItemCount(item_count, _count, 0);
				var obj = Activator.CreateInstance(type_create, item_count);

				// 4) casting to IList
				var obj_list = Unsafe.As<IList>(obj);

				// check)
				Debug.Assert(obj_list != null);

				// 5) write items
				while (item_count > 0)
				{
					// - get item
					var item = serializer_value.ProcessExtract(ref _ptr, ref _count);

					// - add item
					obj_list[obj_list.Count - item_count] = item;

					// - count down
					--item_count;
				}

				// check)
				Debug.Assert(obj != null);

				// return) 
				return obj;
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				// check)
				Debug.Assert(serializer_value != null);

				// check)
				if (_object == null)
					return sizeof(Int32);

				// 1) 'count'
				int size = sizeof(Int32);

				// 2) 'items'
				var iter_item = Unsafe.As<IList>(_object).GetEnumerator();
				while (iter_item.MoveNext())
				{
					size += serializer_value.ProcessGetSizeOf(iter_item.Current);
				}

				// return) 
				return size;
			}

			private readonly Type? type_create;
			private readonly IBase<object>? serializer_value;
		}

		internal class SerializerDictionary<K, V> : IBase<Dictionary<K, V>> where K : notnull
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, Dictionary<K, V>? _object)
			{
				// check)
				Debug.Assert(serializer_key != null);

				// check)
				Debug.Assert(serializer_value != null);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) write -1 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, _object.Count);

				// 2) update ptr
				_ptr += sizeof(Int32);

				// check)
				Debug.Assert(_object != null);

				// 3) write items
				var iter_item = _object.GetEnumerator();
				while (iter_item.MoveNext())
				{
					// - write key & value
					serializer_key.ProcessAppend(ref _ptr, _ptr_bound, iter_item.Current.Key);
					serializer_value.ProcessAppend(ref _ptr, _ptr_bound, iter_item.Current.Value);
				}
			}
			public unsafe Dictionary<K, V>? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(serializer_key != null);

				// check)
				Debug.Assert(serializer_value != null);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return null;

				// 3) create list
				var obj_create = new Dictionary<K,V>();

				// 4) Ensure Capacity
				Common.ValidateItemCount(item_count, _count, 0);
				obj_create.EnsureCapacity(Math.Min(item_count, _count));

				// 5) write items
				while (item_count > 0)
				{
					// - get key & value
					var item_key = (K)serializer_key.ProcessExtract(ref _ptr, ref _count)!;
					var item_value = serializer_value.ProcessExtract(ref _ptr, ref _count)!;

					// check) 
					Debug.Assert(item_key != null);

					// - add item(key & value)
					obj_create.Add(item_key, item_value);

					// - count down!
					--item_count;
				}

				// return) 
				return obj_create;
			}
			public unsafe int ProcessGetSizeOf(Dictionary<K, V>? _object)
			{
				// chaeck)
				Debug.Assert(serializer_key != null);

				// chaeck)
				Debug.Assert(serializer_value != null);

				// 1) get header size
				int size = sizeof(Int32);

				// check)
				if (_object == null)
					return size;

				// 2) get Dictionary
				var iter_item = _object.GetEnumerator();

				// 3) add size of items
				while (iter_item.MoveNext())
				{
					// - add size of 'key' & 'value'
					size += serializer_key.ProcessGetSizeOf(iter_item.Current.Key);
					size += serializer_value.ProcessGetSizeOf(iter_item.Current.Value);
				}

				// return) 
				return size;

			}

			private static readonly IBase<K>? serializer_key = Builder.ProcessGetSerializer<K>();
			private static readonly IBase<V>? serializer_value = Builder.ProcessGetSerializer<V>();
		}
		internal class SerializerDictionary_primitive_primitive<K,V> : IBase<Dictionary<K, V>> where K : unmanaged where V : unmanaged
		{
			public static unsafe void Xprocess_append(ref long _ptr, long _ptr_bound, Dictionary<K,V>? _object)
			{
				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) write -1 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, _object.Count);

				// check)
				Common.CheckBound(_ptr, _ptr_bound, sizeof(Int32) + (long)(sizeof(K) + sizeof(V)) * _object.Count);

				// check)
				if((_ptr + sizeof(Int32) + (long)(sizeof(K) + sizeof(V)) * _object.Count) > _ptr_bound)
					throw new OverflowException("buffer size overflow");

				// 2) update ptr
				_ptr += sizeof(Int32);

				// 3) write items
				var iter_item = _object.GetEnumerator();
				while (iter_item.MoveNext())
				{
					// - write key & value
					*(K*)_ptr = iter_item.Current.Key;
					_ptr += sizeof(K);

					*(V*)_ptr = iter_item.Current.Value;
					_ptr += sizeof(V);
				}
			}

			public static unsafe Dictionary<K,V>? Xprocess_extract(ref long _ptr, ref int _count)
			{
				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return null;

				// 3) create list
				var obj_create = new Dictionary<K, V>();

				// check)
				Debug.Assert(obj_create != null);

				// check)
				Common.ValidateItemCount(item_count, _count, sizeof(K) + sizeof(V));
				Debug.Assert((sizeof(K) + sizeof(V)) * item_count <= _count);

				// check)
				if((sizeof(K) + sizeof(V)) * item_count > _count)
					throw new System.IndexOutOfRangeException("buffer overflow");

				// 4) count
				_count -= (sizeof(K) + sizeof(V)) * item_count;

				// 5) Ensure Capacity
				Common.ValidateItemCount(item_count, _count, 0);
				obj_create.EnsureCapacity(item_count);

				// 6) write items
				while (item_count > 0)
				{
					// - get key & value
					var item_key = *(K*)_ptr; 
					_ptr += sizeof(K);

					var item_value = *(V*)_ptr;
					_ptr += sizeof(V);

					// - add item(key & value)
					obj_create.Add((K)item_key, item_value);

					// - count down!
					--item_count;
				}

				// return) 
				return obj_create;
			}
			public static unsafe int Xprocess_get_size_of(Dictionary<K, V>? _object)
			{
				// check)
				if (_object == null)
					return sizeof(Int32);

				// 1) get Dictionary
				return sizeof(UInt32) + (sizeof(K) + sizeof(V)) * _object.Count;
			}

			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, Dictionary<K, V>? _object)
			{
				Xprocess_append(ref _ptr, _ptr_bound, _object);
			}
			public unsafe Dictionary<K,V>? ProcessExtract(ref long _ptr, ref int _count)
			{
				return Xprocess_extract(ref _ptr, ref _count);
			}
			public unsafe int ProcessGetSizeOf(Dictionary<K,V>? _object)
			{
				return Xprocess_get_size_of(_object);
			}
		}
		internal class SerializerDictionary<T, K, V> : IBase<T> where K : notnull
		{
			public SerializerDictionary(IBase<K>? _serializer_key, IBase<V> _serializer_value) 
			{
				this.serializer_key = _serializer_key;
				this.serializer_value = _serializer_value;

				// check)
				Debug.Assert(this.serializer_key != null);
				Debug.Assert(this.serializer_value != null);
			}
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, T? _object)
			{
				// check)
				Debug.Assert(serializer_key != null);

				// check)
				Debug.Assert(serializer_value != null);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) casting
				var dictionary_object = (IDictionary)_object;

				// 2) write -1 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, dictionary_object.Count);

				// 3) update ptr
				_ptr += sizeof(Int32);

				// check)
				Debug.Assert(dictionary_object != null);

				// 4) write items
				var iter_item = dictionary_object.GetEnumerator();
				while (iter_item.MoveNext())
				{
					// - write key & value
					serializer_key.ProcessAppend(ref _ptr, _ptr_bound, (K)iter_item.Key);
					serializer_value.ProcessAppend(ref _ptr, _ptr_bound, (V)iter_item.Value);
				}
			}
			public unsafe T? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(serializer_key != null);

				// check)
				Debug.Assert(serializer_value != null);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return default;

				// 3) create list
				var obj_create = (T?)Activator.CreateInstance(typeof(T));

				// check)
				Debug.Assert(obj_create != null);

				// 4) casting
				var dictionary_object = (IDictionary)obj_create;

				// 5) write items
				while (item_count > 0)
				{
					// - get key & value
					var item_key = serializer_key.ProcessExtract(ref _ptr, ref _count);
					var item_value = serializer_value.ProcessExtract(ref _ptr, ref _count)!;

					// check) 
					Debug.Assert(item_key != null);

					// - add item(key & value)
					dictionary_object.Add(item_key, item_value);

					// - count down!
					--item_count;
				}

				// return) 
				return obj_create;
			}
			public unsafe int ProcessGetSizeOf(T? _object)
			{
				// chaeck)
				Debug.Assert(serializer_key != null);

				// chaeck)
				Debug.Assert(serializer_value != null);

				// 1) get header size
				int size = sizeof(Int32);

				// check)
				if (_object == null)
					return size;

				// 2) casting
				var dictionary_object = (IDictionary)_object;

				// 3) get Dictionary
				var iter_item = dictionary_object.GetEnumerator();

				// 4) add size of items
				while (iter_item.MoveNext())
				{
					// - add size of 'key' & 'value'
					size += serializer_key.ProcessGetSizeOf((K)iter_item.Key);
					size += serializer_value.ProcessGetSizeOf((V)iter_item.Value);
				}

				// return) 
				return size;
			}

			private readonly IBase<K>? serializer_key;
			private readonly IBase<V>? serializer_value;
		}
		internal class SerializerDictionary_object_typed<K, V> : IBase<object> where K : notnull
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check)
				Debug.Assert(serializer_key != null);

				// check)
				Debug.Assert(serializer_value != null);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) casting to list
				var obj_dictionary = Unsafe.As<Dictionary<K,V>>(_object);

				// 2) write -1 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, obj_dictionary.Count);

				// 3) update ptr
				_ptr += sizeof(Int32);

				// check)
				Debug.Assert(obj_dictionary != null);

				// 4) write
				var iter_item = obj_dictionary.GetEnumerator();
				while (iter_item.MoveNext())
				{
					serializer_key.ProcessAppend(ref _ptr, _ptr_bound, iter_item.Current.Key);
					serializer_value.ProcessAppend(ref _ptr, _ptr_bound, iter_item.Current.Value);
				}
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(serializer_key != null);

				// check)
				Debug.Assert(serializer_value != null);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return null;

				// 3) create list
				var obj = new Dictionary<K, V>();

				// check)
				Debug.Assert(obj != null);

				// 4) get Dictionary
				var obj_dictionary = Unsafe.As<Dictionary<K, V>>(obj);

				// check)
				Debug.Assert(obj_dictionary != null);

				// 5) Ensure Capacity
				Common.ValidateItemCount(item_count, _count, 0);
				obj_dictionary.EnsureCapacity(Math.Min(item_count, _count));

				// 6) write items
				while (item_count > 0)
				{
					// - get key & value
					var item_key = serializer_key.ProcessExtract(ref _ptr, ref _count);
					var item_value = serializer_value.ProcessExtract(ref _ptr, ref _count)!;

					// check)
					Debug.Assert(item_key != null);

					// - add item
					obj_dictionary.Add(item_key, item_value);

					// - count down
					--item_count;
				}

				// return) 
				return obj;
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				// check)
				Debug.Assert(serializer_key != null);

				// check)
				Debug.Assert(serializer_value != null);

				// 1) get header size
				int size = sizeof(Int32);

				// check)
				if (_object == null)
					return size;

				// 2) get Dictionary
				var iter_item = Unsafe.As<Dictionary<K, V>>(_object).GetEnumerator();

				// 3) add size of items
				while (iter_item.MoveNext())
				{
					size += serializer_key.ProcessGetSizeOf(iter_item.Current.Key);
					size += serializer_value.ProcessGetSizeOf(iter_item.Current.Value);
				}

				// return) 
				return size;
			}

			private readonly IBase<K>? serializer_key = Builder.ProcessGetSerializer<K>();
			private readonly IBase<V>? serializer_value = Builder.ProcessGetSerializer<V>();
		}
		internal class SerializerDictionary_object_primitive_primitive<K, V> : IBase<object> where K : unmanaged where V : unmanaged
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				SerializerDictionary_primitive_primitive<K, V>.Xprocess_append(ref _ptr, _ptr_bound, (Dictionary<K, V>?)_object);
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				return SerializerDictionary_primitive_primitive<K, V>.Xprocess_extract(ref _ptr, ref _count);
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				return SerializerDictionary_primitive_primitive<K, V>.Xprocess_get_size_of((Dictionary<K, V>?)_object);
			}
		}
		internal class SerializerDictionary_object_no_typed<K, V> : IBase<object> where K:notnull
		{
			public SerializerDictionary_object_no_typed(Type? _type_create, IBase<K>? _serializer_key, IBase<V>? _serializer_value)
			{
				this.type_create = _type_create;
				this.serializer_key = _serializer_key;
				this.serializer_value = _serializer_value;

				// check)
				Debug.Assert(this.serializer_key != null);
				Debug.Assert(this.serializer_value != null);
			}

			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check)
				Debug.Assert(serializer_key != null);

				// check)
				Debug.Assert(serializer_value != null);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) casting to list
				var obj_dictionary = ((IDictionary)_object);

				// 2) write -1 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, obj_dictionary.Count);

				// 3) update ptr
				_ptr += sizeof(Int32);

				// check)
				Debug.Assert(obj_dictionary != null);

				// 4) write
				var iter_item = obj_dictionary.GetEnumerator();
				while (iter_item.MoveNext())
				{
					serializer_key.ProcessAppend(ref _ptr, _ptr_bound, (K)iter_item.Key);
					serializer_value.ProcessAppend(ref _ptr, _ptr_bound, (V)iter_item.Value);
				}
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(serializer_key != null);

				// check)
				Debug.Assert(serializer_value != null);

				// check)
				Debug.Assert(type_create != null);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return null;

				// 3) create list
				var obj = (IDictionary)Activator.CreateInstance(type_create);

				// check)
				Debug.Assert(obj != null);

				// 4) Ensure Capacity
				

				// 5) write items
				while (item_count > 0)
				{
					// - get key & value
					var item_key = serializer_key.ProcessExtract(ref _ptr, ref _count);
					var item_value = serializer_value.ProcessExtract(ref _ptr, ref _count)!;

					// check)
					Debug.Assert(item_key != null);

					// - add item
					obj.Add(item_key, item_value);

					// - count down
					--item_count;
				}

				// return) 
				return obj;
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				// check)
				Debug.Assert(serializer_key != null);

				// check)
				Debug.Assert(serializer_value != null);

				// 1) get header size
				int size = sizeof(Int32);

				// check)
				if (_object == null)
					return size;

				// 2) get Dictionary
				var iter_item = ((IDictionary)_object).GetEnumerator();

				// 3) add size of items
				while (iter_item.MoveNext())
				{
					size += serializer_key.ProcessGetSizeOf((K)iter_item.Key);
					size += serializer_value.ProcessGetSizeOf((V)iter_item.Value);
				}

				// return) 
				return size;
			}

			private readonly Type? type_create;
			private readonly IBase<K>? serializer_key;
			private readonly IBase<V>? serializer_value;
		}
		internal class SerializerDictionary_object : IBase<object>
		{
			public SerializerDictionary_object(Type? _type_create, IBase<object>? _serializer_key, IBase<object>? _serializer_value)
			{
				this.type_create = _type_create;
				this.serializer_key = _serializer_key;
				this.serializer_value = _serializer_value;

				// check)
				Debug.Assert(this.serializer_key != null);
				Debug.Assert(this.serializer_value != null);
			}
			public static unsafe void XProcessAppend<X, Y>(ref long _ptr, long _ptr_bound, object? _object, IBase<X> _serializer_key, IBase<Y> _serializer_value) where X:notnull
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) casting to list
				var obj_dictionary = ((IDictionary)_object);

				// 2) write -1 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, obj_dictionary.Count);

				// 3) update ptr
				_ptr += sizeof(Int32);

				// check)
				Debug.Assert(obj_dictionary != null);

				// 4) write
				var iter_item = obj_dictionary.GetEnumerator();
				while (iter_item.MoveNext())
				{
					_serializer_key.ProcessAppend(ref _ptr, _ptr_bound, (X)iter_item.Key);
					_serializer_value.ProcessAppend(ref _ptr, _ptr_bound, (Y)iter_item.Value);
				}
			}
			public static unsafe object? XProcessExtract<X, Y>(ref long _ptr, ref int _count, Type _type_create, IBase<X> _serializer_key, IBase<Y> _serializer_value) where X : notnull
			{
				// check)
				Debug.Assert(_ptr != 0);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return null;

				// 3) create list
				var obj = Activator.CreateInstance(_type_create);

				// check)
				Debug.Assert(obj != null);

				// 4) casting to IList
				var obj_dictionary = ((IDictionary)obj);

				// check)
				Debug.Assert(obj_dictionary != null);

				// 5) write items
				while (item_count > 0)
				{
					// - get key & value
					var item_key = _serializer_key.ProcessExtract(ref _ptr, ref _count);
					var item_value = _serializer_value.ProcessExtract(ref _ptr, ref _count)!;

					// check)
					Debug.Assert(item_key != null);

					// - add item
					obj_dictionary.Add(item_key, item_value);

					// - count down
					--item_count;
				}

				// return) 
				return obj;
			}
			public static unsafe int XProcessGetSizeOf<X, Y>(object? _object, IBase<X> _serializer_key, IBase<Y> _serializer_value) where X : notnull
			{
				// 1) get header size
				int size = sizeof(Int32);

				// check)
				if (_object == null)
					return size;

				// 2) get Dictionary
				var iter_item = ((IDictionary)_object).GetEnumerator();

				// 3) add size of items
				while (iter_item.MoveNext())
				{
					size += _serializer_key.ProcessGetSizeOf((X)iter_item.Key);
					size += _serializer_value.ProcessGetSizeOf((Y)iter_item.Value);
				}

				// return) 
				return size;
			}

			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check)
				Debug.Assert(serializer_key != null);

				// check)
				Debug.Assert(serializer_value != null);

				// 1) press append
				XProcessAppend(ref _ptr, _ptr_bound, _object, serializer_key, serializer_value);
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(type_create != null);

				// check)
				Debug.Assert(serializer_key != null);

				// check)
				Debug.Assert(serializer_value != null);

				// 1) process extract
				return XProcessExtract(ref _ptr, ref _count, type_create, serializer_key, serializer_value);
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				// check)
				Debug.Assert(serializer_key != null);

				// check)
				Debug.Assert(serializer_value != null);

				// 1) process get size of
				return XProcessGetSizeOf(_object, serializer_key, serializer_value);
			}

			private readonly Type? type_create;
			private readonly IBase<object>? serializer_key;
			private readonly IBase<object>? serializer_value;
		}

		internal class SerializerList_typed<V> : IBase<List<V>>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, List<V>? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check)
				Debug.Assert(serializer_value != null);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) casting to list
				var obj_list = Unsafe.As<List<V>>(_object);

				// 2) write count 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, obj_list.Count);

				// 3) update ptr
				_ptr += sizeof(Int32);

				// check)
				Debug.Assert(obj_list != null);

				// 4) write
				var iter_item = obj_list.GetEnumerator();
				while (iter_item.MoveNext())
				{
					serializer_value.ProcessAppend(ref _ptr, _ptr_bound, iter_item.Current);
				}
			}
			public unsafe List<V>? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(serializer_value != null);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return default;

				// 3) create list
				var obj = new List<V>();

				// 4) set capacity
				Common.ValidateItemCount(item_count, _count, 0);
				obj.Capacity = Math.Min(item_count, _count);

				// 5) write items
				while (item_count > 0)
				{
					// - get item
					var item = serializer_value.ProcessExtract(ref _ptr, ref _count)!;

					// - add item
					obj.Add(item);

					// - count down
					--item_count;
				}

				// return) 
				return obj;
			}
			public unsafe int ProcessGetSizeOf(List<V>? _object)
			{
				// check)
				Debug.Assert(serializer_value != null);

				// check)
				if (_object == null)
					return sizeof(Int32);

				// 1) 'count'
				int size = sizeof(Int32);

				// 2) 'items'
				var iter_item = _object.GetEnumerator();
				while (iter_item.MoveNext())
				{
					size += serializer_value.ProcessGetSizeOf(iter_item.Current);
				}

				// return) 
				return size;
			}

			private static readonly IBase<V>? serializer_value = Builder.ProcessGetSerializer<V>();
		}
		internal class SerializerList_typed_primitive<V> : IBase<List<V>> where V: unmanaged
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, List<V>? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) write count 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, _object.Count);

				// 2) update ptr
				_ptr += sizeof(Int32);

				// 3) write (V : sbyte, byte, short, ushort, int, uint, long, ulong, float, double, char - no padding)
			#if NET5_0_OR_GREATER
				// - bulk copy as bytes (no alignment requirement)
				var source = MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(_object));
				Common.CheckBound(_ptr, _ptr_bound, source.Length);
				source.CopyTo(new Span<byte>((void*)_ptr, source.Length));
				_ptr += source.Length;
			#else
				var iter_item = _object.GetEnumerator();
				while (iter_item.MoveNext())
				{
					// - copy
					Common.WriteChecked(_ptr, _ptr_bound, iter_item.Current);

					// - add ptr
					_ptr += sizeof(V);
				}
			#endif
			}
			public unsafe List<V>? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				if (_count < sizeof(Int32))
					throw new OverflowException("buffer size is short");

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.ReadUnaligned<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return default;

				// check) item_count * sizeof(V) <= _count
				Common.ValidateItemCount(item_count, _count, sizeof(V));

				// 3) create list & copy items
				var size_items = item_count * sizeof(V);
			#if NET8_0_OR_GREATER
				// - bulk copy as bytes (no alignment requirement)
				var obj = new List<V>(item_count);
				CollectionsMarshal.SetCount(obj, item_count);
				new ReadOnlySpan<byte>((void*)_ptr, size_items).CopyTo(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(obj)));
			#elif NETCOREAPP
				// - bulk copy as bytes through List<V>.AddRange(ICollection<V>) -> ICollection<V>.CopyTo()
				var obj = new List<V>(item_count);
				var copier = BulkCopier.Get(_ptr, item_count);
				obj.AddRange(copier);
				copier.Reset();
			#else
				var obj = new List<V>(item_count);
				for (var i = 0; i < item_count; ++i)
					obj.Add(Unsafe.ReadUnaligned<V>((void*)(_ptr + i * sizeof(V))));
			#endif

				// 4) update ptr & count
				_ptr += size_items;
				_count -= size_items;

				// return)
				return obj;
			}
		#if NETCOREAPP && !NET8_0_OR_GREATER
			// - ICollection<V> over the buffer for List<V>.AddRange() (copies the bytes in CopyTo())
			private sealed class BulkCopier : ICollection<V>
			{
				[ThreadStatic] private static BulkCopier? instance;
				private long ptr;
				private int count;

				public static BulkCopier Get(long _ptr, int _count)
				{
					var copier = instance ??= new BulkCopier();
					copier.ptr = _ptr;
					copier.count = _count;
					return copier;
				}
				public void Reset() { this.ptr = 0; this.count = 0; }

				public int Count => this.count;
				public bool IsReadOnly => true;
				public unsafe void CopyTo(V[] _array, int _index)
				{
					new ReadOnlySpan<byte>((void*)this.ptr, this.count * sizeof(V)).CopyTo(MemoryMarshal.AsBytes(_array.AsSpan(_index, this.count)));
				}
				public void Add(V _item) => throw new NotSupportedException();
				public void Clear() => throw new NotSupportedException();
				public bool Contains(V _item) => throw new NotSupportedException();
				public bool Remove(V _item) => throw new NotSupportedException();
				public IEnumerator<V> GetEnumerator() => throw new NotSupportedException();
				System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => throw new NotSupportedException();
			}
		#endif
			public unsafe int ProcessGetSizeOf(List<V>? _object)
			{
				// check)
				if (_object == null)
					return sizeof(Int32);

				// return) 
				return sizeof(Int32) + _object.Count * sizeof(V);
			}
		}
		internal class SerializerList_string : IBase<List<string>>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, List<string>? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) write -1 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, _object.Count);

				// 2) update ptr
				_ptr += sizeof(Int32);

				// 3) write
				var iter_item = _object.GetEnumerator();
				while (iter_item.MoveNext())
				{
					SerializerString.XProcessAppend(ref _ptr, _ptr_bound, iter_item.Current);
				}
			}
			public unsafe List<string>? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return default;

				// 3) create list
				var obj = new List<string>();

				// 4) set capacity
				Common.ValidateItemCount(item_count, _count, sizeof(Int32));
				obj.Capacity = item_count;

				// 5) write items
				while (item_count > 0)
				{
					// - get 
					var item_string = SerializerString.XProcessExtract(ref _ptr, ref _count)!;

					// - add item
					obj.Add(item_string);

					// - count down
					--item_count;
				}

				// return) 
				return obj;
			}
			public unsafe int ProcessGetSizeOf(List<string>? _object)
			{
				// check)
				if (_object == null)
					return sizeof(Int32);

				// 1) 'item count'
				int size = sizeof(Int32);

				// 2) add size of 'items'
				var iter_item = _object.GetEnumerator();
				while (iter_item.MoveNext())
				{
					size += SerializerString.XProcessGetSizeOf(iter_item.Current);
				}

				return size;
			}
		}
		internal class SerializerList_no_typed<T> : IBase<T>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, T? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check)
				Debug.Assert(serializer_value != null);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) casting to list
				var obj_list = Unsafe.As<IList>(_object);

				// 2) write count 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, obj_list.Count);

				// 3) update ptr
				_ptr += sizeof(Int32);

				// check)
				Debug.Assert(obj_list != null);

				// 4) write
				var iter_item = obj_list.GetEnumerator();
				while (iter_item.MoveNext())
				{
					serializer_value.ProcessAppend(ref _ptr, _ptr_bound, iter_item.Current);
				}
			}
			public unsafe T? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(serializer_value != null);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return default;

				// 3) create list
				var obj = (T?)Activator.CreateInstance(typeof(T));

				// check)
				Debug.Assert(obj != null);

				// 4) casting to IList
				var obj_list = Unsafe.As<IList>(obj);

				// check)
				Debug.Assert(obj_list != null);

				// 5) write items
				while (item_count > 0)
				{
					// - get item
					var item = serializer_value.ProcessExtract(ref _ptr, ref _count);

					// - add item
					obj_list.Add(item);

					// - count down
					--item_count;
				}

				// check)
				Debug.Assert(obj != null);

				// return) 
				return obj;
			}
			public unsafe int ProcessGetSizeOf(T? _object)
			{
				// check)
				Debug.Assert(serializer_value != null);

				// check)
				if (_object == null)
					return sizeof(Int32);

				// 1) 'count'
				int size = sizeof(Int32);

				// 2) casting to IList
				var obj_list = Unsafe.As<IList>(_object);

				// check)
				Debug.Assert(obj_list != null);

				// 3) 'items'
				var iter_item = obj_list.GetEnumerator();
				while (iter_item.MoveNext())
				{
					size += serializer_value.ProcessGetSizeOf(iter_item.Current);
				}

				// return) 
				return size;
			}

			private static readonly IBase<object>? serializer_value = (IBase<object>?)Builder.ProcessGetSerializer_object(typeof(T).GetGenericArguments()[0]);
		}
		internal class SerializerList_object_typed_primitive<V> : IBase<object> where V : unmanaged
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) casting to list
				var obj_list = Unsafe.As<List<V>>(_object);

				// 2) write -1 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, obj_list.Count);

				// 3) update ptr
				_ptr += sizeof(Int32);

				// check)
				Debug.Assert(obj_list != null);

				// 4) write all items
				var iter_item = obj_list.GetEnumerator();
				while (iter_item.MoveNext())
				{
					// - copy
					Common.CheckBound(_ptr, _ptr_bound, sizeof(V));
					*(V*)_ptr = iter_item.Current;

					// - add ptr
					_ptr += sizeof(V);
				}
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return null;

				// 3) create list
				var obj = new List<V>();

				// 4) sub count
				Common.ValidateItemCount(item_count, _count, sizeof(V));
				_count -= sizeof(V) * item_count;

				// 5) set capacity
				obj.Capacity = item_count;

				// 7) read all items
				while (item_count > 0)
				{
					// - add item
					obj.Add(*(V*)_ptr);

					// - update ptr
					_ptr += sizeof(V);

					// - count down
					--item_count;
				}

				// return) 
				return obj;
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				// check)
				if (_object == null)
					return sizeof(Int32);

				// 1) casting to IList
				var obj_list = Unsafe.As<List<V>>(_object);

				// return) 
				return sizeof(Int32) + obj_list.Count * sizeof(V);
			}
		}
		internal class SerializerList_obejct_string : IBase<object>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) casting to list
				var obj_list = Unsafe.As<List<string>>(_object);

				// 2) write -1 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, obj_list.Count);

				// 3) update ptr
				_ptr += sizeof(Int32);

				// 4) write
				var iter_item = obj_list.GetEnumerator();
				while (iter_item.MoveNext())
				{
					SerializerString.XProcessAppend(ref _ptr, _ptr_bound, iter_item.Current);
				}
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return default;

				// 3) create list
				var obj = new List<string>();

				// 4) set capacity
				Common.ValidateItemCount(item_count, _count, sizeof(Int32));
				obj.Capacity = item_count;

				// 5) write items
				while (item_count > 0)
				{
					// - get 
					var item_string = SerializerString.XProcessExtract(ref _ptr, ref _count)!;

					// - add item
					obj.Add(item_string);

					// - count down
					--item_count;
				}

				// return) 
				return obj;
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				// check)
				if (_object == null)
					return sizeof(Int32);

				// 1) 'item count'
				int size = sizeof(Int32);

				// 2) casting to IList
				var obj_list = Unsafe.As<List<string>>(_object);

				// 3) add size of 'items'
				var iter_item = obj_list.GetEnumerator();
				while (iter_item.MoveNext())
				{
					size += SerializerString.XProcessGetSizeOf(iter_item.Current);
				}

				return size;
			}
		}

		internal class SerializerList_object_no_typed(Type? _type_create, IBase<object>? _serializer_value) : IBase<object>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check)
				Debug.Assert(serializer_value != null);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) casting to list
				var obj_list = Unsafe.As<IList>(_object);

				// 2) write -1 
				Common.WriteChecked<Int32>(_ptr, _ptr_bound, obj_list.Count);

				// 3) update ptr
				_ptr += sizeof(Int32);

				// check)
				Debug.Assert(obj_list != null);

				// 4) write
				var iter_item = obj_list.GetEnumerator();
				while (iter_item.MoveNext())
				{
					serializer_value.ProcessAppend(ref _ptr, _ptr_bound, iter_item.Current);
				}
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(type_create != null);

				// check)
				Debug.Assert(serializer_value != null);

				// 1) get count of list
				Common.CheckRead(_count, sizeof(Int32));
				Int32 item_count = Unsafe.AsRef<Int32>((void*)_ptr);

				// 2) update ptr & count
				_ptr += sizeof(Int32);
				_count -= sizeof(Int32);

				// check)
				if (item_count == -1)
					return null;

				// 3) create list
				var obj = Activator.CreateInstance(type_create);

				// 4) casting to IList
				var obj_list = Unsafe.As<IList>(obj);

				// check)
				Debug.Assert(obj_list != null);

				// 5) write items
				while (item_count > 0)
				{
					// - get item
					var item = serializer_value.ProcessExtract(ref _ptr, ref _count);

					// - add item
					obj_list.Add(item);

					// - count down
					--item_count;
				}

				// check)
				Debug.Assert(obj != null);

				// return) 
				return obj;
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				// check)
				Debug.Assert(serializer_value != null);

				// check)
				if (_object == null)
					return sizeof(Int32);

				// 1) 'count'
				int size = sizeof(Int32);

				// 2) 'items'
				var iter_item = Unsafe.As<IList>(_object).GetEnumerator();
				while (iter_item.MoveNext())
				{
					size += serializer_value.ProcessGetSizeOf(iter_item.Current);
				}

				// return) 
				return size;
			}

			private readonly Type? type_create = _type_create;
			private readonly IBase<object>? serializer_value = _serializer_value;
		}

		internal readonly struct MemberSerializationInfo(FieldInfo _field_info, IBase<object> _serializer, int _offset)
		{
			public readonly FieldInfo field_info = _field_info;
			public readonly IBase<object> serializer = _serializer;
			public readonly int offset = _offset;
		}
		internal class SerializerClass<T>(List<MemberSerializationInfo> _list_member_serialization_info) : IBase<T>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, T? _object)
			{
				// check)
				Debug.Assert(list_member_serialization_info != null);

				// 1) append - members
				SerializerClass_object.Xprocess_append(ref _ptr, _ptr_bound, _object, list_member_serialization_info);
			}
			public unsafe T? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(list_member_serialization_info != null);

				// 1) extract - members
				return (T?)SerializerClass_object.XProcessExtract(ref _ptr, ref _count, typeof(T), list_member_serialization_info);
			}
			public unsafe int ProcessGetSizeOf(T? _object)
			{
				// check)
				Debug.Assert(list_member_serialization_info != null);

				// 1) process get_size_of - memeber
				return SerializerClass_object.XProcessGetSizeOf(_object, list_member_serialization_info);
			}

			public readonly List<MemberSerializationInfo> list_member_serialization_info = _list_member_serialization_info;
		}
		internal class SerializerClass_object(Type? _type_create, List<MemberSerializationInfo> _list_member_serialization_info) : IBase<object>
		{
			public static unsafe void Xprocess_append(ref long _ptr, long _ptr_bound, object? _object, List<MemberSerializationInfo> _list_member_serialization_info)
			{
				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) append all members
				var iter_member = _list_member_serialization_info.GetEnumerator();
				while (iter_member.MoveNext())
					iter_member.Current.serializer.ProcessAppend(ref _ptr, _ptr_bound, iter_member.Current.field_info.GetValue(_object));
			}
			public static unsafe object? XProcessExtract(ref long _ptr, ref int _count, Type _type_create, List<MemberSerializationInfo> _list_member_serialization_info)
			{
				// 1) 객체를 생성한다.
				var temp_object = Activator.CreateInstance(_type_create);

				// check) 
				Debug.Assert(temp_object != null);

				// 2) 각 Field값을 읽어 써넣는다.
				var iter_member = _list_member_serialization_info.GetEnumerator();
				while (iter_member.MoveNext())
					iter_member.Current.field_info.SetValue(temp_object, iter_member.Current.serializer.ProcessExtract(ref _ptr, ref _count));

				// return) 
				return temp_object;
			}
			public static unsafe int XProcessGetSizeOf(object? _object, List<MemberSerializationInfo> _list_member_serialization_info)
			{
				// check)
				if (_object == null)
					return sizeof(Int32);

				// declare)
				int size = 0;

				// 1) add all member size
				var iter_member = _list_member_serialization_info.GetEnumerator();
				while (iter_member.MoveNext())
					size += iter_member.Current.serializer.ProcessGetSizeOf(iter_member.Current.field_info.GetValue(_object));

				// return) 
				return size;
			}

			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// 1) process append
				Xprocess_append(ref _ptr, _ptr_bound, _object, list_member_serialization_info);
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(type_create != null);

				// check)
				Debug.Assert(list_member_serialization_info != null);

				// 1) process extract
				return XProcessExtract(ref _ptr, ref _count, type_create, list_member_serialization_info);
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				// 1) process get size of
				return XProcessGetSizeOf(_object, list_member_serialization_info);
			}

			private readonly Type? type_create = _type_create;
			private readonly List<MemberSerializationInfo> list_member_serialization_info = _list_member_serialization_info;
		}

		internal class SerializerStruct<T>(List<MemberSerializationInfo> _list_member_serialization_info) : IBase<T>
		{
			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, T? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check)
				Debug.Assert(list_member_serialization_info != null);

				// 1) process append
				SerializerStruct_object.Xprocess_append(ref _ptr, _ptr_bound, _object, list_member_serialization_info);
			}
			public unsafe T? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(list_member_serialization_info != null);

				// 1) process extract
				return (T?)SerializerStruct_object.XProcessExtract(ref _ptr, ref _count, typeof(T), list_member_serialization_info);
			}
			public unsafe int ProcessGetSizeOf(T? _object)
			{
				// check)
				Debug.Assert(list_member_serialization_info != null);

				// 1) process get size of
				return SerializerStruct_object.XProcessGetSizeOf(_object, list_member_serialization_info);
			}

			private readonly List<MemberSerializationInfo> list_member_serialization_info = _list_member_serialization_info;
		}
		internal class SerializerStruct_object(Type? _type_create, List<MemberSerializationInfo> _list_member_serialization_info) : IBase<object>
		{
			public static unsafe void Xprocess_append(ref long _ptr, long _ptr_bound, object? _object, List<MemberSerializationInfo> _list_member_serialization_info)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check) is null?
				if (_object == null)
				{
					Builder.ProcessAppend_Empty(ref _ptr, _ptr_bound);
					return;
				}

				// 1) append all members
				var iter_member = _list_member_serialization_info.GetEnumerator();
				while (iter_member.MoveNext())
				{
					iter_member.Current.serializer.ProcessAppend(ref _ptr, _ptr_bound, iter_member.Current.field_info.GetValue(_object));
				}
			}
			public static unsafe object XProcessExtract(ref long _ptr, ref int _count, Type _type_create, List<MemberSerializationInfo>? _list_member_serialization_info)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check) 
				Debug.Assert(_list_member_serialization_info != null);

				// 1) 객체를 생성한다.
				var temp_object = Activator.CreateInstance(_type_create);

				// check) 
				Debug.Assert(temp_object != null);

				// 2) 각 Field값을 읽어 써넣는다.
				var iter_member = _list_member_serialization_info.GetEnumerator();
				while (iter_member.MoveNext())
				{
					iter_member.Current.field_info.SetValue(temp_object, iter_member.Current.serializer.ProcessExtract(ref _ptr, ref _count));
				}

				// return) 
				return temp_object;
			}
			public static unsafe int XProcessGetSizeOf(object? _object, List<MemberSerializationInfo>? _list_member_serialization_info)
			{
				// check) 
				Debug.Assert(_list_member_serialization_info != null);

				// check) 
				if (_object == null)
					return sizeof(Int32);

				// declare) 
				int size = 0;

				// 1) add all member size
				var iter_member = _list_member_serialization_info.GetEnumerator();
				while (iter_member.MoveNext())
				{
					size += iter_member.Current.serializer.ProcessGetSizeOf(iter_member.Current.field_info.GetValue(_object));
				}

				// return) 
				return size;
			}

			public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(_ptr_bound != 0);

				// check)
				Debug.Assert(list_member_serialization_info != null);

				// 1) process append
				Xprocess_append(ref _ptr, _ptr_bound, _object, list_member_serialization_info);
			}
			public unsafe object? ProcessExtract(ref long _ptr, ref int _count)
			{
				// check)
				Debug.Assert(_ptr != 0);

				// check)
				Debug.Assert(type_create != null);

				// check)
				Debug.Assert(list_member_serialization_info != null);

				// 1) process extract
				return XProcessExtract(ref _ptr, ref _count, type_create, list_member_serialization_info);
			}
			public unsafe int ProcessGetSizeOf(object? _object)
			{
				// check)
				Debug.Assert(list_member_serialization_info != null);

				// 1) process get size of
				return XProcessGetSizeOf(_object, list_member_serialization_info);
			}

			private readonly Type? type_create = _type_create;
			private readonly List<MemberSerializationInfo> list_member_serialization_info = _list_member_serialization_info;
		}

		internal class Builder
		{
			public static unsafe void ProcessAppend_Empty(ref long _ptr, long _ptr_bound)
			{
				Common.WriteChecked<int>(_ptr, _ptr_bound, -1);
				_ptr += sizeof(int);
			}

			public static unsafe void ProcessAppend_Zero(ref long _ptr, long _ptr_bound)
			{
				Common.WriteChecked<int>(_ptr, _ptr_bound, 0);
				_ptr += sizeof(int);
			}


			private static bool IsSerializableType(Type _type)
			{
				// check) 
			#if NET5_0_OR_GREATER
				object obj = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(_type);
			#else
				object obj = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(_type);
			#endif
				// check) 
				if (obj == null)
					return false;

				// 1) get attribute list
				var list_att = _type.GetCustomAttributes(typeof(CGDK.Attribute.Serializable), true);

				// return) get Attribute
				return list_att.Length != 0;
			}

			private static readonly Dictionary<Type, object> dictionary_serializer = [];
			private static readonly Dictionary<Type, object> dictionary_serializer_object = [];

			private static object BuildSerialize<T>()
			{
				// 1) get type
				Type type = typeof(T);

				// declare) 
				object? result = null;

				// 2) build by type
				if (type.IsPrimitive)
					result = BuildSerailizer_Primitive(type);
				else if (type.IsEnum)
					result = new SerializerEnum<T>();
				else if (type.IsValueType)
					result = BuildSerailizer_ValueType<T>(type);
				else if (typeof(string).Equals(type))
					result = new SerializerString();
				else if (type.IsArray)
					result = BuildSerializer_Array<T>();
				else if (typeof(System.Collections.IDictionary).IsAssignableFrom(type))
					result = BuildSerailizer_Dictionary<T>();
				else if (typeof(System.Collections.IList).IsAssignableFrom(type))
					result = BuildSerailizer_List<T>();
				else if (typeof(System.Collections.ICollection).IsAssignableFrom(type))
					result = BuildSerailizer_Collection<T>();
				else if (type.IsClass && IsSerializableType(type))
					result = BuildSerializer_Class<T>();
				else
					Debug.Assert(false, "[CGDK.buffer] Not Supported TYPE.");

				// check)
				Debug.Assert(result != null);

				// check) 
				if (result == null)
					throw new CGDK.Exception.Serialize(0, "[CGDK.buffer] Not Supported TYPE.");

				// return) 
				return result;
			}
			private static object BuildSerialize_object(Type _type)
			{
				// declare) 
				object? result = null;

				// 1) build by type
				if (_type.IsPrimitive)
					result = BuildSerailizer_Primitive_object(_type);
				else if (_type.IsEnum)
					result = new SerializerEnum_object(_type);
				else if (_type.IsValueType)
					result = BuildSerailizer_ValueType_object(_type);
				else if (typeof(string).Equals(_type))
					result = new SerializerString_object();
				else if (_type.IsArray)
					result = BuildSerializer_Array_object(_type);
				else if (typeof(System.Collections.IDictionary).IsAssignableFrom(_type))
					result = BuildSerializer_Dictionary_object(_type);
				else if (typeof(System.Collections.IList).IsAssignableFrom(_type))
					result = BuildSerailizer_List_object(_type);
				else if (typeof(System.Collections.ICollection).IsAssignableFrom(_type))
					result = BuildSerailizer_Collection_object();
				else if (_type.IsClass && IsSerializableType(_type))
					result = BuildSerializer_Class_object(_type);
				else
					Debug.Assert(false, "[CGDK.buffer] Not Supported TYPE.");

				// check)
				Debug.Assert(result != null);

				// check) 
				if (result == null)
					throw new CGDK.Exception.Serialize(0, "[CGDK.buffer] Not Supported TYPE.");

				// return) 
				return result;
			}

			private static object? BuildSerailizer_Primitive(Type _type)
			{
				if (_type == typeof(long))
					return new SerializerPrimitive<long>();
				else if (_type == typeof(ulong))
					return new SerializerPrimitive<ulong>();
				else if (_type == typeof(double))
					return new SerializerPrimitive<double>();
				else if (_type == typeof(int))
					return new SerializerPrimitive<int>();
				else if (_type == typeof(uint))
					return new SerializerPrimitive<uint>();
				else if (_type == typeof(float))
					return new SerializerPrimitive<float>();
				else if (_type == typeof(short))
					return new SerializerPrimitive<short>();
				else if (_type == typeof(ushort))
					return new SerializerPrimitive<ushort>();
				else if (_type == typeof(sbyte))
					return new SerializerPrimitive<sbyte>();
				else if (_type == typeof(byte))
					return new SerializerPrimitive<byte>();
				else if (_type == typeof(char))
					return new SerializerPrimitive<char>();
				else
					return null;
			}
			private static object? BuildSerailizer_Primitive_object(Type _type)
			{
				if (_type == typeof(long))
					return new SerializerPrimitive_object<long>();
				else if (_type == typeof(ulong))
					return new SerializerPrimitive_object<ulong>();
				else if (_type == typeof(double))
					return new SerializerPrimitive_object<double>();
				else if (_type == typeof(int))
					return new SerializerPrimitive_object<int>();
				else if (_type == typeof(uint))
					return new SerializerPrimitive_object<uint>();
				else if (_type == typeof(float))
					return new SerializerPrimitive_object<float>();
				else if (_type == typeof(short))
					return new SerializerPrimitive_object<short>();
				else if (_type == typeof(ushort))
					return new SerializerPrimitive_object<ushort>();
				else if (_type == typeof(sbyte))
					return new SerializerPrimitive_object<sbyte>();
				else if (_type == typeof(byte))
					return new SerializerPrimitive_object<byte>();
				else if (_type == typeof(char))
					return new SerializerPrimitive_object<char>();
				else
					return null;
			}

			private static object? BuildSerailizer_ValueType<T>(Type _type)
			{
				if (typeof(DateTime).Equals(_type))
					return new SerializerDateTime();
				else if (typeof(CGDK.buffer).Equals(_type))
					return new SerializerBuffer();
				else if (typeof(Vector2).Equals(_type))
					return new SerializerVector2();
				else if (typeof(Vector3).Equals(_type))
					return new SerializerVector3();
				else if (typeof(Vector4).Equals(_type))
					return new SerializerVector4();
				else if (typeof(Plane).Equals(_type))
					return new SerializerPlane();
				else if (typeof(Quaternion).Equals(_type))
					return new SerializerQuaternion();
				else if (typeof(Matrix3x2).Equals(_type))
					return new SerializerMatrix3x2();
				else if (typeof(Matrix4x4).Equals(_type))
					return new SerializerMatrix4x4();
				else
					return BuildSerializer_struct<T>();
			}
			private static object? BuildSerailizer_ValueType_object(Type _type)
			{
				if (typeof(DateTime).Equals(_type))
					return new Serialize_DateTime_object();
				else if (typeof(CGDK.buffer).Equals(_type))
					return new SerializerBuffer_object();
				else if (typeof(Vector2).Equals(_type))
					return new SerializerVector2_object();
				else if (typeof(Vector3).Equals(_type))
					return new SerializerVector3_object();
				else if (typeof(Vector4).Equals(_type))
					return new SerializerVector4_object();
				else if (typeof(Plane).Equals(_type))
					return new SerializerPlane_object();
				else if (typeof(Quaternion).Equals(_type))
					return new SerializerQuaternion_object();
				else if (typeof(Matrix3x2).Equals(_type))
					return new SerializerMatrix3x2_object();
				else if (typeof(Matrix4x4).Equals(_type))
					return new SerializerMatrix4x4_object();
				else
					return BuildSerializer_struct_object(_type);
			}

			private static void BuildSerializer_struct_serailization_list(Type _type, ref List<MemberSerializationInfo> _list_member_serialization_info)
			{
				// 1) Field 정보를 얻는다.
				var temp_field = _type.GetFields(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);

				// 2) 각 Field값을 읽어 써넣는다.
				foreach (var iter in temp_field)
				{
					// check)
					if (iter.GetCustomAttributes(typeof(CGDK.Attribute.Field), false).Where(x => ((CGDK.Attribute.Field)x).IsSerializable == false).Any())
						continue;

					// check) static일 경우 제외한다.
					if (iter.IsStatic == true)
						continue;

					// check) public이 아니면 제외한다.
					if (iter.IsPublic == false)
						continue;

					// - ger serializer
					var serializer = (IBase<object>?)ProcessGetSerializer_object(iter.FieldType);

					// check)
					Debug.Assert(serializer != null);

					// - set
					var temp_membeer_serialization_info = new MemberSerializationInfo(iter, serializer, 0);  //temp_membeer_serialization_info.offset = Marshal.OffsetOf(typeof(T), iter.Name).ToInt32();

					// - add serializer
					_list_member_serialization_info.Add(temp_membeer_serialization_info);
				}
			}

			private static SerializerStruct<T> BuildSerializer_struct<T>()
			{
				// 1) create list field info
				var list_member_serialization_info = new List<MemberSerializationInfo>();

				// 2) get serilization list
				BuildSerializer_struct_serailization_list(typeof(T), ref list_member_serialization_info);

				// 3) create and return
				return new SerializerStruct<T>(list_member_serialization_info);
			}
			private static SerializerStruct_object BuildSerializer_struct_object(Type _type)
			{
				// 1) create member_serialization_info
				var list_member_serialization_info = new List<MemberSerializationInfo>();

				// 2) get serilization list
				BuildSerializer_struct_serailization_list(_type, ref list_member_serialization_info);

				// 3) create BufferSerializer and return
				return new SerializerStruct_object (_type, list_member_serialization_info);
			} 

			private static object? BuildSerailizer_Dictionary<T>()
			{
				// declare) 
				object? result;

				// 1) try make knowed parametered
				result = BuildSerializer_Dictionary_typed<T>() 
					  ?? BuildSerializer_Dictionary_typed_o_o<T>();

				// return)
				return result;
			}
			private static object? BuildSerializer_Dictionary_typed<T>()
			{
				// 1) get argument type
				var types = typeof(T).GetGenericArguments();
				var type_key = types[0];
				var type_value = types[1];

				if (type_key == typeof(char))
					return BuildSerializer_Dictionary_typed_key_primitive<T, char>(type_value);
				else if (type_key == typeof(sbyte))
					return BuildSerializer_Dictionary_typed_key_primitive<T, sbyte>(type_value);
				else if (type_key == typeof(byte))
					return BuildSerializer_Dictionary_typed_key_primitive<T, byte>(type_value);
				else if (type_key == typeof(short))
					return BuildSerializer_Dictionary_typed_key_primitive<T, short>(type_value);
				else if (type_key == typeof(ushort))
					return BuildSerializer_Dictionary_typed_key_primitive<T, ushort>(type_value);
				else if (type_key == typeof(int))
					return BuildSerializer_Dictionary_typed_key_primitive<T, int>(type_value);
				else if (type_key == typeof(uint))
					return BuildSerializer_Dictionary_typed_key_primitive<T, uint>(type_value);
				else if (type_key == typeof(long))
					return BuildSerializer_Dictionary_typed_key_primitive<T, long>(type_value);
				else if (type_key == typeof(ulong))
					return BuildSerializer_Dictionary_typed_key_primitive<T, ulong>(type_value);
				else if (type_key == typeof(float))
					return BuildSerializer_Dictionary_typed_key_primitive<T, float>(type_value);
				else if (type_key == typeof(double))
					return BuildSerializer_Dictionary_typed_key_primitive<T, double>(type_value);
				else if (type_key == typeof(string))
					return BuildSerializer_Dictionary_typed_key_string<T>(type_value);
				else
					return BuildSerializer_Dictionary_typed_o<T>(type_value);
			}
			private static object? BuildSerializer_Dictionary_typed_key_primitive<T, K>(Type _type_second) where K : unmanaged
			{
				if (_type_second == typeof(char))
					return BuildSerializer_Dictionary_typed_key_value_primitive<K, char>();
				else if (_type_second == typeof(sbyte))
					return BuildSerializer_Dictionary_typed_key_value_primitive<K, sbyte>();
				else if (_type_second == typeof(byte))
					return BuildSerializer_Dictionary_typed_key_value_primitive<K, byte>();
				else if (_type_second == typeof(short))
					return BuildSerializer_Dictionary_typed_key_value_primitive<K, short>();
				else if (_type_second == typeof(ushort))
					return BuildSerializer_Dictionary_typed_key_value_primitive<K, ushort>();
				else if (_type_second == typeof(int))
					return BuildSerializer_Dictionary_typed_key_value_primitive<K, int>();
				else if (_type_second == typeof(uint))
					return BuildSerializer_Dictionary_typed_key_value_primitive<K, uint>();
				else if (_type_second == typeof(long))
					return BuildSerializer_Dictionary_typed_key_value_primitive<K, long>();
				else if (_type_second == typeof(ulong))
					return BuildSerializer_Dictionary_typed_key_value_primitive<K, ulong>();
				else if (_type_second == typeof(float))
					return BuildSerializer_Dictionary_typed_key_value_primitive<K, float>();
				else if (_type_second == typeof(double))
					return BuildSerializer_Dictionary_typed_key_value_primitive<K, double>();
				else if (_type_second == typeof(string))
					return BuildSerializer_Dictionary_typed_key_value<K, string>();
				else if (typeof(System.Collections.IList).IsAssignableFrom(_type_second))
					return BuildSerializer_Dictionary_typed_key_List<T, K>(_type_second);
				else if (typeof(System.Collections.IDictionary).IsAssignableFrom(_type_second))
					return BuildSerializer_Dictionary_typed_key_Directory<T, K>();
				else
					return BuildSerializer_Dictionary_typed_key_o<T, K>();
			}
			private static object? BuildSerializer_Dictionary_typed_key_string<T>(Type _type_second)
			{
				if (_type_second == typeof(char))
					return BuildSerializer_Dictionary_typed_key_value<string, char>();
				else if (_type_second == typeof(sbyte))
					return BuildSerializer_Dictionary_typed_key_value<string, sbyte>();
				else if (_type_second == typeof(byte))
					return BuildSerializer_Dictionary_typed_key_value<string, byte>();
				else if (_type_second == typeof(short))
					return BuildSerializer_Dictionary_typed_key_value<string, short>();
				else if (_type_second == typeof(ushort))
					return BuildSerializer_Dictionary_typed_key_value<string, ushort>();
				else if (_type_second == typeof(int))
					return BuildSerializer_Dictionary_typed_key_value<string, int>();
				else if (_type_second == typeof(uint))
					return BuildSerializer_Dictionary_typed_key_value<string, uint>();
				else if (_type_second == typeof(long))
					return BuildSerializer_Dictionary_typed_key_value<string, long>();
				else if (_type_second == typeof(ulong))
					return BuildSerializer_Dictionary_typed_key_value<string, ulong>();
				else if (_type_second == typeof(float))
					return BuildSerializer_Dictionary_typed_key_value<string, float>();
				else if (_type_second == typeof(double))
					return BuildSerializer_Dictionary_typed_key_value<string, double>();
				else if (_type_second == typeof(string))
					return BuildSerializer_Dictionary_typed_key_value<string, string>();
				else if (typeof(System.Collections.IList).IsAssignableFrom(_type_second))
					return BuildSerializer_Dictionary_typed_key_List<T, string>(_type_second);
				else if (typeof(System.Collections.IDictionary).IsAssignableFrom(_type_second))
					return BuildSerializer_Dictionary_typed_key_Directory<T, string>();
				else
					return BuildSerializer_Dictionary_typed_key_o<T, string>();
			}
			private static object? BuildSerializer_Dictionary_typed_key_List<T, K>(Type _type_second) where K : notnull
			{
				// 1) get type of param
				var type_param = _type_second.GetGenericArguments()[0];

				// 2) create builder by type
				if (type_param == typeof(char))
					return BuildSerializer_Dictionary_typed_key_value<K, List<char>>();
				else if (type_param == typeof(sbyte))
					return BuildSerializer_Dictionary_typed_key_value<K, List<sbyte>>();
				else if (type_param == typeof(byte))
					return BuildSerializer_Dictionary_typed_key_value<K, List<byte>>();
				else if (type_param == typeof(short))
					return BuildSerializer_Dictionary_typed_key_value<K, List<short>>();
				else if (type_param == typeof(ushort))
					return BuildSerializer_Dictionary_typed_key_value<K, List<ushort>>();
				else if (type_param == typeof(int))
					return BuildSerializer_Dictionary_typed_key_value<K, List<int>>();
				else if (type_param == typeof(uint))
					return BuildSerializer_Dictionary_typed_key_value<K, List<uint>>();
				else if (type_param == typeof(long))
					return BuildSerializer_Dictionary_typed_key_value<K, List<long>>();
				else if (type_param == typeof(ulong))
					return BuildSerializer_Dictionary_typed_key_value<K, List<ulong>>();
				else if (type_param == typeof(float))
					return BuildSerializer_Dictionary_typed_key_value<K, List<float>>();
				else if (type_param == typeof(double))
					return BuildSerializer_Dictionary_typed_key_value<K, List<double>>();
				else if (type_param == typeof(string))
					return BuildSerializer_Dictionary_typed_key_value<K, List<string>>();
				else
					return BuildSerializer_Dictionary_typed_key_o<T, K>();
			}
			private static object? BuildSerializer_Dictionary_typed_key_Directory<T, K>() where K : notnull
			{
				return BuildSerializer_Dictionary_typed_key_o<T, K>();
			}
			private static object? BuildSerializer_Dictionary_typed_o<T>(Type _type_second)
			{
				if (_type_second == typeof(char))
					return BuildSerializer_Dictionary_typed_o_value<T, char>();
				else if (_type_second == typeof(sbyte))
					return BuildSerializer_Dictionary_typed_o_value<T, sbyte>();
				else if (_type_second == typeof(byte))
					return BuildSerializer_Dictionary_typed_o_value<T, byte>();
				else if (_type_second == typeof(short))
					return BuildSerializer_Dictionary_typed_o_value<T, short>();
				else if (_type_second == typeof(ushort))
					return BuildSerializer_Dictionary_typed_o_value<T, ushort>();
				else if (_type_second == typeof(int))
					return BuildSerializer_Dictionary_typed_o_value<T, int>();
				else if (_type_second == typeof(uint))
					return BuildSerializer_Dictionary_typed_o_value<T, uint>();
				else if (_type_second == typeof(long))
					return BuildSerializer_Dictionary_typed_o_value<T, long>();
				else if (_type_second == typeof(ulong))
					return BuildSerializer_Dictionary_typed_o_value<T, ulong>();
				else if (_type_second == typeof(float))
					return BuildSerializer_Dictionary_typed_o_value<T, float>();
				else if (_type_second == typeof(double))
					return BuildSerializer_Dictionary_typed_o_value<T, double>();
				else if (_type_second == typeof(string))
					return BuildSerializer_Dictionary_typed_o_value<T, string>();
				else
					return null;
			}
			private static object? BuildSerializer_Dictionary_object(Type _type)
			{
                if (_type.GetGenericTypeDefinition() != typeof(Dictionary<,>)) return BuildSerializer_Dictionary_object_o_o(_type);

				return BuildSerializer_Dictionary_object_typed(_type) 
					?? BuildSerializer_Dictionary_object_o_o(_type);
			}
			private static object? BuildSerializer_Dictionary_object_typed(Type _type_object)
			{
				// 1) get argument type
				var types = _type_object.GetGenericArguments();
				var type_key = types[0];

				// 2) create by type
				if (type_key == typeof(char))
					return BuildSerializer_Dictionary_object_typed_key_primitive<char>(_type_object);
				else if (type_key == typeof(sbyte))
					return BuildSerializer_Dictionary_object_typed_key_primitive<sbyte>(_type_object);
				else if (type_key == typeof(byte))
					return BuildSerializer_Dictionary_object_typed_key_primitive<byte>(_type_object);
				else if (type_key == typeof(short))
					return BuildSerializer_Dictionary_object_typed_key_primitive<short>(_type_object);
				else if (type_key == typeof(ushort))
					return BuildSerializer_Dictionary_object_typed_key_primitive<ushort>(_type_object);
				else if (type_key == typeof(int))
					return BuildSerializer_Dictionary_object_typed_key_primitive<int>(_type_object);
				else if (type_key == typeof(uint))
					return BuildSerializer_Dictionary_object_typed_key_primitive<uint>(_type_object);
				else if (type_key == typeof(long))
					return BuildSerializer_Dictionary_object_typed_key_primitive<long>(_type_object);
				else if (type_key == typeof(ulong))
					return BuildSerializer_Dictionary_object_typed_key_primitive<ulong>(_type_object);
				else if (type_key == typeof(float))
					return BuildSerializer_Dictionary_object_typed_key_primitive<float>(_type_object);
				else if (type_key == typeof(double))
					return BuildSerializer_Dictionary_object_typed_key_primitive<double>(_type_object);
				else if (type_key == typeof(string))
					return BuildSerializer_Dictionary_object_typed_key_string(_type_object);
				else
					return null;
			}
			private static object? BuildSerializer_Dictionary_object_typed_key_primitive<K>(Type _type_object) where K : unmanaged
			{
				// 1) get argument type
				var types = _type_object.GetGenericArguments();
				var type_value = types[1];

				// 2) create builder by type
				if (type_value == typeof(char))
					return BuildSerializer_Dictionary_object_typed_key_value_primitivie<K, char>();
				else if (type_value == typeof(sbyte))
					return BuildSerializer_Dictionary_object_typed_key_value_primitivie<K, sbyte>();
				else if (type_value == typeof(byte))
					return BuildSerializer_Dictionary_object_typed_key_value_primitivie<K, byte>();
				else if (type_value == typeof(short))
					return BuildSerializer_Dictionary_object_typed_key_value_primitivie<K, short>();
				else if (type_value == typeof(ushort))
					return BuildSerializer_Dictionary_object_typed_key_value_primitivie<K, ushort>();
				else if (type_value == typeof(int))
					return BuildSerializer_Dictionary_object_typed_key_value_primitivie<K, int>();
				else if (type_value == typeof(uint))
					return BuildSerializer_Dictionary_object_typed_key_value_primitivie<K, uint>();
				else if (type_value == typeof(long))
					return BuildSerializer_Dictionary_object_typed_key_value_primitivie<K, long>();
				else if (type_value == typeof(ulong))
					return BuildSerializer_Dictionary_object_typed_key_value_primitivie<K, ulong>();
				else if (type_value == typeof(float))
					return BuildSerializer_Dictionary_object_typed_key_value_primitivie<K, float>();
				else if (type_value == typeof(double))
					return BuildSerializer_Dictionary_object_typed_key_value_primitivie<K, double>();
				else if (type_value == typeof(string))
					return BuildSerializer_Dictionary_object_typed_key_value<K, string>();
				else if (typeof(System.Collections.IList).IsAssignableFrom(type_value))
					return BuildSerializer_Dictionary_object_typed_key_List<K>(_type_object);
				else if (typeof(System.Collections.IDictionary).IsAssignableFrom(type_value))
					return BuildSerializer_Dictionary_object_typed_key_Directory<K>();
				else
					return BuildSerializer_Dictionary_object_key_o<K>(_type_object); ;
			}
			private static object? BuildSerializer_Dictionary_object_typed_key_string(Type _type_object)
			{
				// 1) get argument type
				var types = _type_object.GetGenericArguments();
				var type_value = types[1];

				// 2) create builder by type
				if (type_value == typeof(char))
					return BuildSerializer_Dictionary_object_typed_key_value<string, char>();
				else if (type_value == typeof(sbyte))
					return BuildSerializer_Dictionary_object_typed_key_value<string, sbyte>();
				else if (type_value == typeof(byte))
					return BuildSerializer_Dictionary_object_typed_key_value<string, byte>();
				else if (type_value == typeof(short))
					return BuildSerializer_Dictionary_object_typed_key_value<string, short>();
				else if (type_value == typeof(ushort))
					return BuildSerializer_Dictionary_object_typed_key_value<string, ushort>();
				else if (type_value == typeof(int))
					return BuildSerializer_Dictionary_object_typed_key_value<string, int>();
				else if (type_value == typeof(uint))
					return BuildSerializer_Dictionary_object_typed_key_value<string, uint>();
				else if (type_value == typeof(long))
					return BuildSerializer_Dictionary_object_typed_key_value<string, long>();
				else if (type_value == typeof(ulong))
					return BuildSerializer_Dictionary_object_typed_key_value<string, ulong>();
				else if (type_value == typeof(float))
					return BuildSerializer_Dictionary_object_typed_key_value<string, float>();
				else if (type_value == typeof(double))
					return BuildSerializer_Dictionary_object_typed_key_value<string, double>();
				else if (type_value == typeof(string))
					return BuildSerializer_Dictionary_object_typed_key_value<string, string>();
				else if (typeof(System.Collections.IList).IsAssignableFrom(type_value))
					return BuildSerializer_Dictionary_object_typed_key_List<string>(_type_object);
				else if (typeof(System.Collections.IDictionary).IsAssignableFrom(type_value))
					return BuildSerializer_Dictionary_object_typed_key_Directory<string>();
				else
					return BuildSerializer_Dictionary_object_key_o<string>(_type_object); ;
			}
			private static object? BuildSerializer_Dictionary_object_typed_key_List<K>(Type _type_object) where K : notnull
			{
				// 1) get argument type
				var types = _type_object.GetGenericArguments();
				var type_value = types[1];
				var type_param = type_value.GetGenericArguments()[0];

				// 2) create builder by type
				if (type_param == typeof(char))
					return BuildSerializer_Dictionary_object_typed_key_value<K, List<char>>();
				else if (type_param == typeof(sbyte))
					return BuildSerializer_Dictionary_object_typed_key_value<K, List<sbyte>>();
				else if (type_param == typeof(byte))
					return BuildSerializer_Dictionary_object_typed_key_value<K, List<byte>>();
				else if (type_param == typeof(short))
					return BuildSerializer_Dictionary_object_typed_key_value<K, List<short>>();
				else if (type_param == typeof(ushort))
					return BuildSerializer_Dictionary_object_typed_key_value<K, List<ushort>>();
				else if (type_param == typeof(int))
					return BuildSerializer_Dictionary_object_typed_key_value<K, List<int>>();
				else if (type_param == typeof(uint))
					return BuildSerializer_Dictionary_object_typed_key_value<K, List<uint>>();
				else if (type_param == typeof(long))
					return BuildSerializer_Dictionary_object_typed_key_value<K, List<long>>();
				else if (type_param == typeof(ulong))
					return BuildSerializer_Dictionary_object_typed_key_value<K, List<ulong>>();
				else if (type_param == typeof(float))
					return BuildSerializer_Dictionary_object_typed_key_value<K, List<float>>();
				else if (type_param == typeof(double))
					return BuildSerializer_Dictionary_object_typed_key_value<K, List<double>>();
				else if (type_param == typeof(string))
					return BuildSerializer_Dictionary_object_typed_key_value<K, List<string>>();
				else
					return BuildSerializer_Dictionary_object_key_o<K>(_type_object);
			}
			private static object? BuildSerializer_Dictionary_object_typed_key_Directory<K>() where K : notnull
			{
				return null;
			}
			private static SerializerDictionary<K, V> BuildSerializer_Dictionary_typed_key_value<K, V>() where K : notnull
			{
				return new SerializerDictionary<K, V>();
			}
			private static SerializerDictionary_primitive_primitive<K, V> BuildSerializer_Dictionary_typed_key_value_primitive<K, V>() where K:unmanaged where V:unmanaged
			{
				return new SerializerDictionary_primitive_primitive<K, V>();
			}
			private static SerializerDictionary<T, K, object> BuildSerializer_Dictionary_typed_key_o<T, K>() where K : notnull
			{
				return new SerializerDictionary<T, K, object> (
					ProcessGetSerializer<K>(),
					(IBase<object>?)ProcessGetSerializer_object(typeof(T).GetGenericArguments()[1])!
				);
			}

			private static SerializerDictionary<T, object, V> BuildSerializer_Dictionary_typed_o_value<T, V>()
			{
				return new SerializerDictionary<T, object, V> (
					(IBase<object>?)ProcessGetSerializer_object(typeof(T).GetGenericArguments()[0]),
					ProcessGetSerializer<V>());
			}
			private static SerializerDictionary<T, object, object> BuildSerializer_Dictionary_typed_o_o<T>()
			{
				var types_argument = typeof(T).GetGenericArguments();
				return new SerializerDictionary<T, object, object> (
						(IBase<object>?)ProcessGetSerializer_object(types_argument[0]),
						(IBase<object>?)ProcessGetSerializer_object(types_argument[1])!
					);
			}
			private static SerializerDictionary_object_typed<K, V> BuildSerializer_Dictionary_object_typed_key_value<K, V>() where K : notnull
			{
				return new SerializerDictionary_object_typed<K, V>();
			}
			private static SerializerDictionary_object_primitive_primitive<K, V> BuildSerializer_Dictionary_object_typed_key_value_primitivie<K, V>() where K : unmanaged where V : unmanaged
			{
				return new SerializerDictionary_object_primitive_primitive<K, V>();
			}
			private static SerializerDictionary_object_no_typed<K, object> BuildSerializer_Dictionary_object_key_o<K>(Type _type) where K : notnull
			{
				return new SerializerDictionary_object_no_typed<K, object>(
					_type,
					ProcessGetSerializer<K>(),
					(IBase<object>?)ProcessGetSerializer_object(_type.GetGenericArguments()[1])
				);
			}
			private static SerializerDictionary_object BuildSerializer_Dictionary_object_o_o(Type _type)
			{
				return new SerializerDictionary_object (
						_type,
						(IBase<object>?)ProcessGetSerializer_object(_type.GetGenericArguments()[0]),
						(IBase<object>?)ProcessGetSerializer_object(_type.GetGenericArguments()[1])
					);
			}

			private static object? BuildSerializer_Array<T>()
			{
				// 1) try make knowed parametered
				return BuildSerializer_Array(typeof(T))
					   ?? BuildSerailizer_Array_no_typed<T>();
			}
			private static object? BuildSerializer_Array_object(Type _type)
			{
				// 1) try make knowed parametered
				return BuildSerializer_Array_object_primitive(_type)
					   ?? BuildSerailizer_Array_object_no_typed(_type);
			}
			private static object? BuildSerializer_Array(Type _type)
			{
				// 1) get argument type
				var type_param = _type.GetElementType();

				// 2) create by type
				if (type_param == typeof(char))
					return BuildSerailizer_Array_typed_primitive<char>();
				else if (type_param == typeof(sbyte))
					return BuildSerailizer_Array_typed_primitive<sbyte>();
				else if (type_param == typeof(byte))
					return BuildSerailizer_Array_typed_primitive<byte>();
				else if (type_param == typeof(short))
					return BuildSerailizer_Array_typed_primitive<short>();
				else if (type_param == typeof(ushort))
					return BuildSerailizer_Array_typed_primitive<ushort>();
				else if (type_param == typeof(int))
					return BuildSerailizer_Array_typed_primitive<int>();
				else if (type_param == typeof(uint))
					return BuildSerailizer_Array_typed_primitive<uint>();
				else if (type_param == typeof(long))
					return BuildSerailizer_Array_typed_primitive<long>();
				else if (type_param == typeof(ulong))
					return BuildSerailizer_Array_typed_primitive<ulong>();
				else if (type_param == typeof(float))
					return BuildSerailizer_Array_typed_primitive<float>();
				else if (type_param == typeof(double))
					return BuildSerailizer_Array_typed_primitive<double>();
				else if (type_param == typeof(string))
					return BuildSerailizer_Array_typed<string>();
				else if (typeof(System.Collections.IDictionary).IsAssignableFrom(type_param))
					return BuildSerailizer_Array_typed_Dictionary();
				else if (typeof(System.Collections.IList).IsAssignableFrom(type_param))
					return BuildSerailizer_Array_typed_List(_type);
				else
					return null;
			}
			private static object? BuildSerailizer_Array_typed_Dictionary()
			{
				return null;
			}
			private static object? BuildSerailizer_Array_typed_List(Type _type)
			{
				// 1) get argument type
				var type_value = _type.GetElementType();

				// check)
				Debug.Assert(type_value != null);

				// 2) get template argment type
				if (!type_value.IsGenericType || type_value.GetGenericTypeDefinition() != typeof(List<>)) return null;
				var type_param = type_value.GetGenericArguments()[0];

				// 3) ...
				if (type_param == typeof(char))
					return BuildSerailizer_Array_typed<List<char>>();
				else if (type_param == typeof(sbyte))
					return BuildSerailizer_Array_typed<List<sbyte>>();
				else if (type_param == typeof(byte))
					return BuildSerailizer_Array_typed<List<byte>>();
				else if (type_param == typeof(short))
					return BuildSerailizer_Array_typed<List<short>>();
				else if (type_param == typeof(ushort))
					return BuildSerailizer_Array_typed<List<ushort>>();
				else if (type_param == typeof(int))
					return BuildSerailizer_Array_typed<List<int>>();
				else if (type_param == typeof(uint))
					return BuildSerailizer_Array_typed<List<uint>>();
				else if (type_param == typeof(long))
					return BuildSerailizer_Array_typed<List<long>>();
				else if (type_param == typeof(ulong))
					return BuildSerailizer_Array_typed<List<ulong>>();
				else if (type_param == typeof(float))
					return BuildSerailizer_Array_typed<List<float>>();
				else if (type_param == typeof(double))
					return BuildSerailizer_Array_typed<List<double>>();
				else if (type_param == typeof(string))
					return BuildSerailizer_Array_typed<List<string>>();
				else
					return null;
			}
			private static object? BuildSerializer_Array_object_primitive(Type _type)
			{
				// 1) get argument type
				var type_param = _type.GetElementType();

				// 2) create by type
				if (type_param == typeof(char))
					return BuildSerailizer_Array_object_typed_primitive<char>();
				else if (type_param == typeof(sbyte))
					return BuildSerailizer_Array_object_typed_primitive<sbyte>();
				else if (type_param == typeof(byte))
					return BuildSerailizer_Array_object_typed_primitive<byte>();
				else if (type_param == typeof(short))
					return BuildSerailizer_Array_object_typed_primitive<short>();
				else if (type_param == typeof(ushort))
					return BuildSerailizer_Array_object_typed_primitive<ushort>();
				else if (type_param == typeof(int))
					return BuildSerailizer_Array_object_typed_primitive<int>();
				else if (type_param == typeof(uint))
					return BuildSerailizer_Array_object_typed_primitive<uint>();
				else if (type_param == typeof(long))
					return BuildSerailizer_Array_object_typed_primitive<long>();
				else if (type_param == typeof(ulong))
					return BuildSerailizer_Array_object_typed_primitive<ulong>();
				else if (type_param == typeof(float))
					return BuildSerailizer_Array_object_typed_primitive<float>();
				else if (type_param == typeof(double))
					return BuildSerailizer_Array_object_typed_primitive<double>();
				else if (type_param == typeof(string))
					return BuildSerailizer_Array_object_typed<string>();
				else
					return null;
			}
			private static SerializerArray_typed<V> BuildSerailizer_Array_typed<V>()
			{
				return new SerializerArray_typed<V>();
			}
			private static SerializerArray_typed_primitive<V> BuildSerailizer_Array_typed_primitive<V>() where V : unmanaged
			{
				return new SerializerArray_typed_primitive<V>();
			}
			private static SerializerArray_no_typed<T> BuildSerailizer_Array_no_typed<T>()
			{
				return new SerializerArray_no_typed<T>();
			}
			private static SerializerArray_object_typed<V> BuildSerailizer_Array_object_typed<V>()
			{
				return new SerializerArray_object_typed<V>();
			}
			private static SerializerArray_object_typed_primitive<V> BuildSerailizer_Array_object_typed_primitive<V>() where V:unmanaged
			{
				return new SerializerArray_object_typed_primitive<V>();
			}
			private static SerializerArray_object_no_typed BuildSerailizer_Array_object_no_typed(Type _type)
			{
				return new SerializerArray_object_no_typed (
						_type,
						(IBase<object>?)ProcessGetSerializer_object(_type.GetElementType())
					);
			}

			private static object? BuildSerailizer_List<T>()
			{
				return BuildSerializer_List_primitive(typeof(T))
					   ?? BuildSerailizer_List_no_typed<T>();
			}
			private static object? BuildSerailizer_List_object(Type _type)
			{
				// 1) try make knowed parametered
				return BuildSerializer_List_object_primitive(_type)
					   ?? BuildSerailizer_List_object_no_typed(_type);
			}
			private static object? BuildSerializer_List_primitive(Type _type)
			{
				// 1) get argument type
				var type_param = _type.GetGenericArguments()[0];

				// 2) create by type
				if (type_param == typeof(char))
					return BuildSerailizer_List_typed_primitive<char>();
				else if (type_param == typeof(sbyte))
					return BuildSerailizer_List_typed_primitive<sbyte>();
				else if (type_param == typeof(byte))
					return BuildSerailizer_List_typed_primitive<byte>();
				else if (type_param == typeof(short))
					return BuildSerailizer_List_typed_primitive<short>();
				else if (type_param == typeof(ushort))
					return BuildSerailizer_List_typed_primitive<ushort>();
				else if (type_param == typeof(int))
					return BuildSerailizer_List_typed_primitive<int>();
				else if (type_param == typeof(uint))
					return BuildSerailizer_List_typed_primitive<uint>();
				else if (type_param == typeof(long))
					return BuildSerailizer_List_typed_primitive<long>();
				else if (type_param == typeof(ulong))
					return BuildSerailizer_List_typed_primitive<ulong>();
				else if (type_param == typeof(float))
					return BuildSerailizer_List_typed_primitive<float>();
				else if (type_param == typeof(double))
					return BuildSerailizer_List_typed_primitive<double>();
				else if (type_param == typeof(string))
					return BuildSerailizer_List_string();
				else if (typeof(System.Collections.IDictionary).IsAssignableFrom(type_param))
					return BuildSerailizer_List_typed_Dictionary();
				else if (typeof(System.Collections.IList).IsAssignableFrom(type_param))
					return BuildSerailizer_List_typed_List(_type);
				else
					return null;
			}
			private static object? BuildSerailizer_List_typed_Dictionary()
			{
				return null;
			}
			private static object? BuildSerailizer_List_typed_List(Type _type)
			{
				// 1) get argument type
				var type_value = _type.GetGenericArguments()[0];

				// check)
				Debug.Assert(type_value != null);

				// 2) get template argment type
				if (type_value.IsArray) return null;
                var type_param = type_value.GetGenericArguments()[0];

				if (type_param == typeof(char))
					return BuildSerailizer_List_typed<List<char>>();
				else if (type_param == typeof(sbyte))
					return BuildSerailizer_List_typed<List<sbyte>>();
				else if (type_param == typeof(byte))
					return BuildSerailizer_List_typed<List<byte>>();
				else if (type_param == typeof(short))
					return BuildSerailizer_List_typed<List<short>>();
				else if (type_param == typeof(ushort))
					return BuildSerailizer_List_typed<List<ushort>>();
				else if (type_param == typeof(int))
					return BuildSerailizer_List_typed<List<int>>();
				else if (type_param == typeof(uint))
					return BuildSerailizer_List_typed<List<uint>>();
				else if (type_param == typeof(long))
					return BuildSerailizer_List_typed<List<long>>();
				else if (type_param == typeof(ulong))
					return BuildSerailizer_List_typed<List<ulong>>();
				else if (type_param == typeof(float))
					return BuildSerailizer_List_typed<List<float>>();
				else if (type_param == typeof(double))
					return BuildSerailizer_List_typed<List<double>>();
				else if (type_param == typeof(string))
					return BuildSerailizer_List_typed<List<string>>();
				else
					return null;
			}
			private static object? BuildSerializer_List_object_primitive(Type _type)
			{
				// 1) get argument type
				var type_param = _type.GetGenericArguments()[0];

				// 2) create by type
				if (type_param == typeof(char))
					return BuildSerailizer_List_object_typed_primitive<char>();
				else if (type_param == typeof(sbyte))
					return BuildSerailizer_List_object_typed_primitive<sbyte>();
				else if (type_param == typeof(byte))
					return BuildSerailizer_List_object_typed_primitive<byte>();
				else if (type_param == typeof(short))
					return BuildSerailizer_List_object_typed_primitive<short>();
				else if (type_param == typeof(ushort))
					return BuildSerailizer_List_object_typed_primitive<ushort>();
				else if (type_param == typeof(int))
					return BuildSerailizer_List_object_typed_primitive<int>();
				else if (type_param == typeof(uint))
					return BuildSerailizer_List_object_typed_primitive<uint>();
				else if (type_param == typeof(long))
					return BuildSerailizer_List_object_typed_primitive<long>();
				else if (type_param == typeof(ulong))
					return BuildSerailizer_List_object_typed_primitive<ulong>();
				else if (type_param == typeof(float))
					return BuildSerailizer_List_object_typed_primitive<float>();
				else if (type_param == typeof(double))
					return BuildSerailizer_List_object_typed_primitive<double>();
				else if (type_param == typeof(string))
					return BuildSerailizer_List_object_string();
				else
					return null;
			}
			private static SerializerList_typed<V> BuildSerailizer_List_typed<V>()
			{
				return new SerializerList_typed<V>();
			}
			private static SerializerList_string BuildSerailizer_List_string()
			{
				return new SerializerList_string();
			}

			private static SerializerList_typed_primitive<V> BuildSerailizer_List_typed_primitive<V>() where V : unmanaged
			{
				return new SerializerList_typed_primitive<V>();
			}
			private static SerializerList_no_typed<T> BuildSerailizer_List_no_typed<T>()
			{
				return new SerializerList_no_typed<T>();
			}
			private static SerializerList_object_typed_primitive<V> BuildSerailizer_List_object_typed_primitive<V>() where V:unmanaged
			{
				return new SerializerList_object_typed_primitive<V>();
			}
			private static SerializerList_obejct_string BuildSerailizer_List_object_string()
			{
				return new SerializerList_obejct_string();
			}

			private static SerializerList_object_no_typed BuildSerailizer_List_object_no_typed(Type _type)
			{
				return new SerializerList_object_no_typed (
						_type,
						(IBase<object>?)ProcessGetSerializer_object(_type.GetGenericArguments()[0])
					);
			}

			private static object? BuildSerailizer_Collection<T>()
			{
				return null;
			}
			private static object? BuildSerailizer_Collection_object()
			{
				return null;
			}

			private static void BuildSerializer_Class(Type _type, ref List<MemberSerializationInfo> _list_member_serialization_info)
			{
				// check)
				if (IsSerializableType(_type) == false)
					throw new System.NullReferenceException("class is not CGDK.serializable");

				// 1) 부모의 부모가 nullptr이면 object를 제외하고 최고 부모 클래스다.
				if (_type.BaseType != null && _type.BaseType.BaseType != null)
				{
					BuildSerializer_Class(_type.BaseType, ref _list_member_serialization_info);
				}

				// 2) member변수들을 얻는다.
				var temp_field = _type.GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

				// 3) 최상위 부모의 맴버부터 차례대로 buffer 에 append 한다
				foreach (var iter in temp_field)
				{
					// check)
					if (iter.GetCustomAttributes(typeof(CGDK.Attribute.Field), false).Where(x => ((CGDK.Attribute.Field)x).IsSerializable).Any() == false)
						continue;

					// check) static일 경우 예외를 던진다.
					if (iter.IsStatic == true)
						throw new System.MemberAccessException($"[{_type.Name}.{iter.Name}] is static");

					// check) public이 아니면 예외를 던진다.
					if (iter.IsPublic == false)
						throw new System.MemberAccessException($"[{_type.Name}.{iter.Name}] is not public.");

					// - set serializer
					var temp_membeer_serialization_info = new MemberSerializationInfo (
							iter,
							(IBase<object>?)ProcessGetSerializer_object(iter.FieldType)!,
							0
						);

					// check)
					Debug.Assert(temp_membeer_serialization_info.serializer != null);

					// - add serializer
					_list_member_serialization_info.Add(temp_membeer_serialization_info);
				}
			}

			private static SerializerClass<T> BuildSerializer_Class<T>()
			{
				// 1) 
				var list_member_serialization_info = new List<MemberSerializationInfo>();

				// 2) build class info
				BuildSerializer_Class(typeof(T), ref list_member_serialization_info);

				// 3) create and return 
				return new SerializerClass<T>(list_member_serialization_info);
			}
			private static SerializerClass_object BuildSerializer_Class_object(Type _type)
			{
				// check)
				if (IsSerializableType(_type) == false)
					throw new System.NullReferenceException("class is not CGDK.serializable");

				// 1) allloc List<member_inf>
				var temp_list_member_serialization_info = new List<MemberSerializationInfo>();

				// check)
				Debug.Assert(temp_list_member_serialization_info != null);
	
				// 2) build class info
				BuildSerializer_Class(_type, ref temp_list_member_serialization_info);

				// chekck)
				if (temp_list_member_serialization_info.Count == 0)
					throw new System.NullReferenceException("None member field serializable use 'CGDK.Attribute.Field'");

				// return) create and return 
				return new SerializerClass_object (	_type, temp_list_member_serialization_info);
			}

			internal static IBase<T> ProcessGetSerializer<T>()
			{
				// declare) 
				object? result = null;

				// 1) get type
				var type = typeof(T);

				lock (dictionary_serializer)
				{
					// 2) 이미 존재하는 가?
					var is_exist = dictionary_serializer.TryGetValue(type, out result);

					// 3) 존재하지 않으면 새로 만든다.
					if (is_exist == false)
					{
						// - 종류에 다라 생성
						result = BuildSerialize<T>();

						// - add to dictionary (내부적으로 Initializer 하면서 추가하는 것이 있으므로 이렇게 할 필요가 있다.
						if (dictionary_serializer.ContainsKey(type) == false)
						{
							dictionary_serializer.Add(type, result);
						}
					}
				}

				// 4) casting
				var result_casted = (IBase<T>?)result;

				// check)
				Debug.Assert(result_casted != null);

				// return) 
				return result_casted;
			}
			internal static IBase<Dictionary<K,V>> ProcessGetSerializer_Dictionary<K, V>() where K : notnull
			{
				// declare) 
				object? result = null;

				// 1) get type
				var type = typeof(Dictionary<K, V>);

				lock (dictionary_serializer)
				{
					// 2) 이미 존재하는 가?
					var is_exist = dictionary_serializer.TryGetValue(type, out result);

					// 3) 이미 serializer가 있더라도 후진 serializer라면 교체
					if (is_exist == true && result is IBase<Dictionary<K, V>>)
						is_exist = false;

					// 4) 존재하지 않으면 새로 만든다.
					if (is_exist == false)
					{
						// - 먼저 시돈
						result = BuildSerializer_Dictionary_typed<Dictionary<K, V>>()
							   ?? BuildSerializer_Dictionary_typed_key_value<K, V>();

						// check)
						Debug.Assert(result != null);

						// - 무조건 삽입 혹은 교체
						dictionary_serializer[type] = result;
					}
				}

				// 5) casting
				var result_casted = Unsafe.As<IBase<Dictionary<K, V>>?>(result);

				// check)
				Debug.Assert(result_casted != null);

				// return) 
				return result_casted;
			}
			internal static IBase<List<V>> ProcessSerializer_List<V>()
			{
				// declare) 
				object? result = null;

				// 1) get type
				var type = typeof(List<V>);

				lock (dictionary_serializer)
				{
					// 2) 이미 존재하는 가?
					var is_exist = dictionary_serializer.TryGetValue(type, out result);

					// 3) 이미 serializer가 있더라도 후진 serializer라면 교체
					if (is_exist == true && result is SerializerList_typed<V>)
						is_exist = false;

					// 4) 존재하지 않으면 새로 만든다.
					if (is_exist == false)
					{
						// - build
						result = BuildSerializer_List_primitive(typeof(List<V>))
							     ?? BuildSerailizer_List_typed<V>();

						// check)
						Debug.Assert(result != null);

						// - 무조건 삽입 혹은 교체
						dictionary_serializer[type] = result;
					}
				}

				// 5) casting
				var result_casted = Unsafe.As<IBase<List<V>>?>(result);

				// check)
				Debug.Assert(result_casted != null);

				// return) 
				return result_casted;
			}
			internal static object? ProcessGetSerializer_object(Type _type)
			{
				// declare) 
				object? result = null;

				lock (dictionary_serializer_object)
				{
					// 1) 이미 존재하는 가?
					var is_exist = dictionary_serializer_object.TryGetValue(_type, out result);

					// 2) 존재하지 않으면 새로 만든다.
					if (is_exist == false)
					{
						// - 종류에 다라 생성
						result = BuildSerialize_object(_type);

						// - add to dictionary
						dictionary_serializer_object.Add(_type, result);
					}
				}

				// check)
				Debug.Assert(result != null);

				// return) 
				return result;
			}
			internal static void ProcessRegisterCustomSerializer<T>(IBase<T> _serializer)
			{
				// check)
				if (_serializer == null)
					return;

				// 2) get type
				var type = typeof(T);

				lock (dictionary_serializer)
				{
					// 3) 이미 존재하는 가?
					var is_exist = dictionary_serializer.TryGetValue(type, out object? result);

					// 4) 존재하지 않으면 추가 존재하면 교체
					if (is_exist == false)
						dictionary_serializer.Add(type, _serializer);
					else
						dictionary_serializer[type] = _serializer;
				}
			}
			internal static void ProcessRegisterCustomSerializer<T>(IBase<object> _serializer)
			{
				// check)
				if (_serializer == null)
					return;

				// 1) get type
				var type = typeof(T);

				lock (dictionary_serializer_object)
				{
					// 2) 이미 존재하는 가?
					var is_exist = dictionary_serializer_object.TryGetValue(type, out object? result);

					// 3) 존재하지 않으면 추가 존재하면 교체
					if (is_exist == false)
						dictionary_serializer_object.Add(type, _serializer);
					else
						dictionary_serializer_object[type] = _serializer;
				}
			}
		}

		/// <summary>
		/// 데이터형을 Serializer를 얻는다.
		/// </summary>
		/// <typeparam name="T">직렬화/역직렬화할 데이터형</typeparam>
		public static class Get<T>
		{
			/// <summary>
			/// Serializer
			/// </summary>
			public static readonly IBase<T> instance = Builder.ProcessGetSerializer<T>();
		}
		internal static class Get_Dictionary<K,V> where K : notnull
		{
			static public readonly IBase<Dictionary<K,V>> instance = Builder.ProcessGetSerializer_Dictionary<K, V>();
		}
		internal static class Get_List<V>
		{
			static public readonly IBase<List<V>> instance = Builder.ProcessSerializer_List<V>();
		}

		// - user serializer registered by Custom.RegisterSerializer() : the bound check is unknown -> checks its size before it writes
		internal sealed class SerializerSizeChecked<T> : IBase<T>
		{
			public SerializerSizeChecked(IBase<T> _serializer) { this.serializer = _serializer; }

			public void ProcessAppend(ref long _ptr, long _ptr_bound, T? _object)
			{
				Common.CheckBound(_ptr, _ptr_bound, this.serializer.ProcessGetSizeOf(_object));
				this.serializer.ProcessAppend(ref _ptr, _ptr_bound, _object);
			}
			public T? ProcessExtract(ref long _ptr, ref int _count) { return this.serializer.ProcessExtract(ref _ptr, ref _count); }
			public int ProcessGetSizeOf(T? _object) { return this.serializer.ProcessGetSizeOf(_object); }

			private readonly IBase<T> serializer;
		}
		internal sealed class SerializerSizeChecked_object : IBase<object>
		{
			public SerializerSizeChecked_object(IBase<object> _serializer) { this.serializer = _serializer; }

			public void ProcessAppend(ref long _ptr, long _ptr_bound, object? _object)
			{
				Common.CheckBound(_ptr, _ptr_bound, this.serializer.ProcessGetSizeOf(_object));
				this.serializer.ProcessAppend(ref _ptr, _ptr_bound, _object);
			}
			public object? ProcessExtract(ref long _ptr, ref int _count) { return this.serializer.ProcessExtract(ref _ptr, ref _count); }
			public int ProcessGetSizeOf(object? _object) { return this.serializer.ProcessGetSizeOf(_object); }

			private readonly IBase<object> serializer;
		}

		/// <summary>
		/// 
		/// </summary>
		public static class Custom
		{
			/// <summary>
			/// 커스템 Serializer를 등록한다.(T 인터페이스 Serializer)
			/// </summary>
			/// <typeparam name="T">직렬화/역직럴화 데이터형</typeparam>
			/// <param name="_custom_stablilzer">등록할 Serializer</param>
			public static void RegisterSerializer<T>(IBase<T> _custom_stablilzer)
			{
				Builder.ProcessRegisterCustomSerializer<T>(_custom_stablilzer == null ? _custom_stablilzer : new SerializerSizeChecked<T>(_custom_stablilzer));
			}

			/// <summary>
			/// 커스템 Serializer를 등록한다.(object 인터페이스 Serializer)
			/// </summary>
			/// <typeparam name="T">직렬화/역직럴화 데이터형</typeparam>
			/// <param name="_custom_stablilzer">등록할 Serializer</param>
			public static void RegisterSerializer<T>(IBase<object> _custom_stablilzer)
			{
				Builder.ProcessRegisterCustomSerializer<T>(_custom_stablilzer == null ? _custom_stablilzer : new SerializerSizeChecked_object(_custom_stablilzer));
			}

			/// <summary>
			/// CGDK.buffer.Generator가 생성한 Serializer를 등록한다.(T 인터페이스 Serializer)
			/// </summary>
			/// <remarks>
			/// 버퍼의 경계(_ptr_bound)를 모든 쓰기에서 확인하는 Serializer만 등록해야 한다.
			/// </remarks>
			public static void RegisterGeneratedSerializer<T>(IBase<T> _serializer)
			{
				Builder.ProcessRegisterCustomSerializer<T>(_serializer);
			}

			/// <summary>
			/// CGDK.buffer.Generator가 생성한 Serializer를 등록한다.(object 인터페이스 Serializer)
			/// </summary>
			/// <remarks>
			/// 버퍼의 경계(_ptr_bound)를 모든 쓰기에서 확인하는 Serializer만 등록해야 한다.
			/// </remarks>
			public static void RegisterGeneratedSerializer<T>(IBase<object> _serializer)
			{
				Builder.ProcessRegisterCustomSerializer<T>(_serializer);
			}

		}

		/// <summary>
		/// 직렬화 형식(serialized format)의 hash를 구한다. (C++ CGDK::get_type_hash_of&lt;T&gt;()와 같은 값)
		/// </summary>
		/// <remarks>
		/// - 값(value)이 아니라 데이터형의 직렬화 형식(wire에 실제로 쓰여지는 형식)에 대한 hash다.<br/>
		///   ex) if (CGDK.buffer.GetTypeHashOf&lt;foo&gt;() != hash_received) -> 상대방의 foo가 다르다.<br/>
		/// - 32 bits(Get) 혹은 64 bits(Get64)<br/>
		/// - FNV-1a(각 값을 8 byte little endian으로 섞음) + murmur3 fmix64. 32 bits는 (uint)(hash ^ (hash &gt;&gt; 32))<br/>
		/// - C++ 대응 형식<br/>
		///   sbyte/short/int/long       = int8_t/int16_t/int32_t/int64_t<br/>
		///   byte/ushort/uint/ulong     = uint8_t/uint16_t/uint32_t/uint64_t<br/>
		///   float/double/bool          = float/double/bool<br/>
		///   char                       = char16_t<br/>
		///   string                     = std::u16string<br/>
		///   T[], List&lt;T&gt;, IList&lt;T&gt;, ICollection&lt;T&gt;, IReadOnlyList&lt;T&gt;, HashSet&lt;T&gt;(ISet&lt;T&gt;) = std::vector&lt;T&gt;, std::list&lt;T&gt;, std::set&lt;T&gt; (COUNT + elements)<br/>
		///   Dictionary&lt;K,V&gt;, IDictionary&lt;K,V&gt;, IReadOnlyDictionary&lt;K,V&gt; = std::map&lt;K,V&gt;, std::unordered_map&lt;K,V&gt;<br/>
		///   CGDK.buffer                = CGDK::buffer/shared_buffer/buffer_view<br/>
		///   enum : X                   = enum class : X<br/>
		///   struct                     = ENABLE_STRUCT_SERIALIZABLE 구조체 (직렬화되는 멤버들, 순서대로)<br/>
		///   [Serializable] class       = Ibuffer_serializable + DEFINE_BUFFER_SERIALIZE(직렬화되는 멤버들)<br/>
		///   DateTime                   = 8 bytes memcpy-able 형 (ex: std::chrono::system_clock::time_point)<br/>
		///   Vector2/3/4, Plane, Quaternion, Matrix3x2, Matrix4x4 = 같은 크기의 memcpy-able float 구조체<br/>
		/// - struct/class의 멤버는 실제 사용되는 serializer와 같다.<br/>
		///   CGDK.buffer.Generator가 만든 serializer(Generator.Initialize()로 등록)는 생성기가 등록한 멤버 목록(RegisterGenerated),<br/>
		///   그 외에는 reflection serializer의 규칙(struct: public field, class: 부모 먼저 [Field] field)을 따른다.<br/>
		/// - 이미 hash 중인 class를 다시 참조(재귀)하면 C++의 포인터(T*, object_ptr&lt;T&gt;, std::shared_ptr&lt;T&gt;)로 간주한다.<br/>
		///   ex) class Node { [Field] Node next; [Field] List&lt;Node&gt; children; }<br/>
		///    == class Node : Ibuffer_serializable { std::shared_ptr&lt;Node&gt; next; std::vector&lt;std::shared_ptr&lt;Node&gt;&gt; children; }<br/>
		///   그 외의 class 멤버는 값(value)으로 포함된 Ibuffer_serializable로 간주한다.<br/>
		/// - 그 외의 형은 Register&lt;T&gt;()로 hash를 등록해야 한다. (C++ serializer_hash&lt;T&gt; 특수화의 _get_hash() 값)<br/>
		/// - Get&lt;T&gt;()/Get64&lt;T&gt;()는 형별 정적 cache로 처리되므로 두번째 호출부터는 reflection이나 dictionary 검색이 없다.
		/// </remarks>
		public static class TypeHash
		{
			/// <summary>
			/// T의 32 bits 형식 hash (C++ get_type_hash_of&lt;T&gt;())
			/// </summary>
			public static uint Get<T>()
			{
				var hash = Get64<T>();
				return (uint)(hash ^ (hash >> 32));
			}
			/// <summary>
			/// T의 64 bits 형식 hash (C++ get_type_hash_of&lt;T, uint64_t&gt;())
			/// </summary>
			public static ulong Get64<T>()
			{
				// 1) cached? (hot path)
				if (System.Threading.Volatile.Read(ref Cache<T>.version) == version_registration)
					return Cache<T>.hash;

				// 2) calculate and cache
				return ProcessCacheMiss<T>();
			}
			/// <summary>
			/// _type의 32 bits 형식 hash
			/// </summary>
			public static uint Get(Type _type)
			{
				var hash = Get64(_type);
				return (uint)(hash ^ (hash >> 32));
			}
			/// <summary>
			/// _type의 64 bits 형식 hash
			/// </summary>
			public static ulong Get64(Type _type)
			{
				// check)
				if (_type == null)
					throw new ArgumentNullException(nameof(_type));

				lock (lockable)
				{
					// 1) cached?
					ulong hash;
					if (dictionary_hash.TryGetValue(_type, out hash))
						return hash;

					// 2) generated constant or calculate
					LayoutInfo layout;
					if (dictionary_layout.TryGetValue(_type, out layout) && layout.has_hash)
						hash = layout.hash;
					else
						hash = Finalize(ProcessGetHash(_type, new List<Type>(), true));

					// 3) cache
					dictionary_hash[_type] = hash;

					// return)
					return hash;
				}
			}
			/// <summary>
			/// cache와 생성기의 상수를 쓰지 않고 hash를 계산한다. (검증용)
			/// </summary>
			/// <param name="_type">대상 데이터형</param>
			/// <param name="_use_generated_layout">true면 생성기가 등록한 멤버 목록을 사용하고 false면 reflection serializer 규칙만 사용한다.</param>
			public static ulong Calculate64(Type _type, bool _use_generated_layout)
			{
				// check)
				if (_type == null)
					throw new ArgumentNullException(nameof(_type));

				lock (lockable)
				{
					return Finalize(ProcessGetHash(_type, new List<Type>(), _use_generated_layout));
				}
			}
			/// <summary>
			/// 직접 처리할 수 없는 형의 hash를 등록한다. (C++ serializer_hash&lt;T&gt;::_get_hash()에 해당하는 finalize 전의 값)
			/// </summary>
			public static void Register<T>(ulong _hash)
			{
				lock (lockable)
				{
					dictionary_custom[typeof(T)] = _hash;
					ProcessInvalidate();
				}
			}
			/// <summary>
			/// CGDK.buffer.Generator가 생성한 serializer의 멤버 목록을 등록한다. (생성된 Generator.Initialize()에서 호출된다.)
			/// </summary>
			/// <param name="_type">대상 데이터형</param>
			/// <param name="_is_class">class(Ibuffer_serializable)면 true, struct면 false</param>
			/// <param name="_member_types">직렬화되는 멤버들의 데이터형(순서대로)</param>
			public static void RegisterGenerated(Type _type, bool _is_class, Type[] _member_types)
			{
				ProcessRegisterGenerated(_type, _is_class, _member_types, false, 0);
			}
			/// <summary>
			/// CGDK.buffer.Generator가 생성한 serializer의 멤버 목록과 컴파일 시간에 계산한 64 bits hash를 등록한다.
			/// </summary>
			public static void RegisterGenerated(Type _type, bool _is_class, Type[] _member_types, ulong _hash64)
			{
				ProcessRegisterGenerated(_type, _is_class, _member_types, true, _hash64);
			}

			// - per type cache (version == version_registration -> valid)
			private static class Cache<T>
			{
				public static ulong hash;
				public static int version;
			}
			private static ulong ProcessCacheMiss<T>()
			{
				lock (lockable)
				{
					var version = version_registration;
					var hash = Get64(typeof(T));
					Cache<T>.hash = hash;
					System.Threading.Volatile.Write(ref Cache<T>.version, version);
					return hash;
				}
			}
			private static void ProcessRegisterGenerated(Type _type, bool _is_class, Type[] _member_types, bool _has_hash, ulong _hash64)
			{
				// check)
				if (_type == null)
					throw new ArgumentNullException(nameof(_type));
				if (_member_types == null)
					throw new ArgumentNullException(nameof(_member_types));

				lock (lockable)
				{
					dictionary_layout[_type] = new LayoutInfo { is_class = _is_class, member_types = (Type[])_member_types.Clone(), has_hash = _has_hash, hash = _hash64 };
					ProcessInvalidate();
				}
			}
			private static void ProcessInvalidate()
			{
				dictionary_hash.Clear();
				System.Threading.Volatile.Write(ref version_registration, version_registration + 1);
			}

			// - FNV-1a (8 bytes, little endian)
			private static ulong Mix(ulong _hash, ulong _value)
			{
				for (int i = 0; i < 8; ++i)
				{
					_hash ^= (_value >> (i * 8)) & 0xff;
					_hash *= FNV_PRIME;
				}
				return _hash;
			}
			private static ulong Mix(ulong _hash, ulong _v1, ulong _v2) { return Mix(Mix(_hash, _v1), _v2); }
			private static ulong Mix(ulong _hash, ulong _v1, ulong _v2, ulong _v3) { return Mix(Mix(Mix(_hash, _v1), _v2), _v3); }

			// - murmur3 fmix64
			private static ulong Finalize(ulong _hash)
			{
				_hash ^= _hash >> 33;
				_hash *= 0xff51afd7ed558ccdUL;
				_hash ^= _hash >> 33;
				_hash *= 0xc4ceb9fe1a85ec53UL;
				_hash ^= _hash >> 33;
				return _hash;
			}

			// - hash of _type (_stack : types being hashed, for the recursive types)
			//   (CGDK.buffer.Generator의 TypeHashCalculator와 같은 규칙, 같은 순서여야 한다.)
			private static ulong ProcessGetHash(Type _type, List<Type> _stack, bool _use_generated_layout)
			{
				// 1) recursion (only struct/class, containers are hashed again with their elements)
				//    - class  : C++ T*, object_ptr<T>, std::shared_ptr<T> -> mix(NULLABLE, mix(RECURSION, index))
				//    - struct : C++ T in a container (std::vector<T>)  -> mix(RECURSION, index)
				var index = _stack.IndexOf(_type);
				if (index >= 0 && IsRecursionTarget(_type, _use_generated_layout))
				{
					var hash_recursion = Mix(FNV_OFFSET, KIND_RECURSION, (ulong)index);
					return (_type.IsValueType) ? hash_recursion : Mix(FNV_OFFSET, KIND_NULLABLE, hash_recursion);
				}

				// 2) push
				_stack.Add(_type);

				try
				{
					return ProcessGetHashRule(_type, _stack, _use_generated_layout);
				}
				finally
				{
					// 3) pop
					_stack.RemoveAt(_stack.Count - 1);
				}
			}
			private static ulong ProcessGetHashRule(Type _type, List<Type> _stack, bool _use_generated_layout)
			{
				// 1) registered
				ulong hash_custom;
				if (dictionary_custom.TryGetValue(_type, out hash_custom))
					return hash_custom;

				// 2) generated serializer (member list registered by CGDK.buffer.Generator)
				LayoutInfo layout;
				if (_use_generated_layout && dictionary_layout.TryGetValue(_type, out layout))
				{
					var hash = Mix(FNV_OFFSET, layout.is_class ? KIND_OBJECT : KIND_STRUCT);
					foreach (var iter in layout.member_types)
						hash = Mix(hash, ProcessGetHash(iter, _stack, _use_generated_layout));
					return Mix(hash, (ulong)layout.member_types.Length);
				}

				// 3) enum
				if (_type.IsEnum)
					return Mix(FNV_OFFSET, KIND_ENUM, ProcessGetHash(Enum.GetUnderlyingType(_type), _stack, _use_generated_layout));

				// 4) primitive
				if (_type == typeof(bool))		return Mix(FNV_OFFSET, KIND_BOOL);
				if (_type == typeof(char))		return Mix(FNV_OFFSET, KIND_CHAR, 2);
				if (_type == typeof(sbyte))		return Mix(FNV_OFFSET, KIND_INT, 1);
				if (_type == typeof(byte))		return Mix(FNV_OFFSET, KIND_UINT, 1);
				if (_type == typeof(short))		return Mix(FNV_OFFSET, KIND_INT, 2);
				if (_type == typeof(ushort))	return Mix(FNV_OFFSET, KIND_UINT, 2);
				if (_type == typeof(int))		return Mix(FNV_OFFSET, KIND_INT, 4);
				if (_type == typeof(uint))		return Mix(FNV_OFFSET, KIND_UINT, 4);
				if (_type == typeof(long))		return Mix(FNV_OFFSET, KIND_INT, 8);
				if (_type == typeof(ulong))		return Mix(FNV_OFFSET, KIND_UINT, 8);
				if (_type == typeof(float))		return Mix(FNV_OFFSET, KIND_FLOAT, 4);
				if (_type == typeof(double))	return Mix(FNV_OFFSET, KIND_FLOAT, 8);

				// 5) string (UTF-16 = std::u16string)
				if (_type == typeof(string))
					return Mix(FNV_OFFSET, KIND_STRING, 2);

				// 6) buffer
				if (_type == typeof(CGDK.buffer))
					return Mix(FNV_OFFSET, KIND_BUFFER);

				// 7) raw (memcpy-able) types
				var size_raw = GetRawSize(_type);
				if (size_raw != 0)
					return Mix(FNV_OFFSET, KIND_RAW, size_raw);

				// 8) array (COUNT + elements)
				if (_type.IsArray)
				{
					var type_element = _type.GetElementType();
					if (_type.GetArrayRank() != 1 || type_element == null)
						throw new NotSupportedException("[CGDK.buffer] TypeHash: multi-dimensional array is not supported (" + _type.FullName + ")");

					return Mix(FNV_OFFSET, KIND_SEQUENCE, ProcessGetHash(type_element, _stack, _use_generated_layout));
				}

				// 9) dictionary (COUNT + key/value)
				if (typeof(System.Collections.IDictionary).IsAssignableFrom(_type) || IsGenericInterfaceOf(_type, interfaces_map))
				{
					var args = GetGenericInterfaceArguments(_type, interfaces_map);
					if (args.Length == 0)
						throw new NotSupportedException("[CGDK.buffer] TypeHash: non generic dictionary is not supported (" + _type.FullName + ")");

					var hash_key = ProcessGetHash(args[0], _stack, _use_generated_layout);
					var hash_value = ProcessGetHash(args[1], _stack, _use_generated_layout);
					return Mix(FNV_OFFSET, KIND_MAP, hash_key, hash_value);
				}

				// 10) list, set (COUNT + elements)
				if (typeof(System.Collections.IList).IsAssignableFrom(_type) || IsGenericInterfaceOf(_type, interfaces_sequence) || GetGenericInterfaceArguments(_type, interfaces_set).Length != 0)
				{
					var args = GetGenericInterfaceArguments(_type, interfaces_sequence);
					if (args.Length == 0)
						throw new NotSupportedException("[CGDK.buffer] TypeHash: non generic list is not supported (" + _type.FullName + ")");

					return Mix(FNV_OFFSET, KIND_SEQUENCE, ProcessGetHash(args[0], _stack, _use_generated_layout));
				}

				// 11) struct (ENABLE_STRUCT_SERIALIZABLE) - same as the reflection struct serializer
				if (_type.IsValueType)
				{
					if (_type.IsPrimitive || Nullable.GetUnderlyingType(_type) != null)
						throw new NotSupportedException("[CGDK.buffer] TypeHash: not supported type (" + _type.FullName + ")");

					var hash = Mix(FNV_OFFSET, KIND_STRUCT);
					ulong count = 0;
					foreach (var iter in _type.GetFields(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public))
					{
						if (iter.GetCustomAttributes(typeof(CGDK.Attribute.Field), false).Where(x => ((CGDK.Attribute.Field)x).IsSerializable == false).Any())
							continue;
						if (iter.IsStatic || iter.IsPublic == false)
							continue;

						hash = Mix(hash, ProcessGetHash(iter.FieldType, _stack, _use_generated_layout));
						++count;
					}
					return Mix(hash, count);
				}

				// 12) class (Ibuffer_serializable + DEFINE_BUFFER_SERIALIZE) - same as the reflection class serializer
				if (_type.IsClass && _type.GetCustomAttributes(typeof(CGDK.Attribute.Serializable), true).Length != 0)
				{
					var hash = Mix(FNV_OFFSET, KIND_OBJECT);
					ulong count = 0;
					ProcessGetHashClassMembers(_type, _stack, _use_generated_layout, ref hash, ref count);
					return Mix(hash, count);
				}

				// 13) not supported
				throw new NotSupportedException("[CGDK.buffer] TypeHash: not supported type (" + _type.FullName + "). use TypeHash.Register<T>()");
			}
			private static void ProcessGetHashClassMembers(Type _type, List<Type> _stack, bool _use_generated_layout, ref ulong _hash, ref ulong _count)
			{
				// check) same as the class serializer
				if (_type.GetCustomAttributes(typeof(CGDK.Attribute.Serializable), true).Length == 0)
					throw new NotSupportedException("[CGDK.buffer] TypeHash: class is not CGDK.serializable (" + _type.FullName + ")");

				// 1) members of the base class first
				if (_type.BaseType != null && _type.BaseType.BaseType != null)
					ProcessGetHashClassMembers(_type.BaseType, _stack, _use_generated_layout, ref _hash, ref _count);

				// 2) [CGDK.Attribute.Field] members
				foreach (var iter in _type.GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
				{
					if (iter.GetCustomAttributes(typeof(CGDK.Attribute.Field), false).Where(x => ((CGDK.Attribute.Field)x).IsSerializable).Any() == false)
						continue;

					_hash = Mix(_hash, ProcessGetHash(iter.FieldType, _stack, _use_generated_layout));
					++_count;
				}
			}
			private static bool IsRecursionTarget(Type _type, bool _use_generated_layout)
			{
				if (dictionary_custom.ContainsKey(_type))
					return false;
				if (_use_generated_layout && dictionary_layout.ContainsKey(_type))
					return true;
				if (_type.IsArray
				 || typeof(System.Collections.IDictionary).IsAssignableFrom(_type) || IsGenericInterfaceOf(_type, interfaces_map)
				 || typeof(System.Collections.IList).IsAssignableFrom(_type) || IsGenericInterfaceOf(_type, interfaces_sequence) || GetGenericInterfaceArguments(_type, interfaces_set).Length != 0)
					return false;
				return true;
			}
			private static ulong GetRawSize(Type _type)
			{
				if (_type == typeof(DateTime))
					return 8;

				if (_type.Namespace != "System.Numerics")
					return 0;

				switch (_type.Name)
				{
				case "Vector2":		return 8;
				case "Vector3":		return 12;
				case "Vector4":		return 16;
				case "Plane":		return 16;
				case "Quaternion":	return 16;
				case "Matrix3x2":	return 24;
				case "Matrix4x4":	return 64;
				default:			return 0;
				}
			}
			private static bool IsGenericInterfaceOf(Type _type, Type[] _interfaces)
			{
				return _type.IsInterface && _type.IsGenericType && Array.IndexOf(_interfaces, _type.GetGenericTypeDefinition()) >= 0;
			}
			private static Type[] GetGenericInterfaceArguments(Type _type, Type[] _interfaces)
			{
				foreach (var iter_interface in _interfaces)
				{
					if (_type.IsGenericType && _type.GetGenericTypeDefinition() == iter_interface)
						return _type.GetGenericArguments();

					foreach (var iter in _type.GetInterfaces())
					{
						if (iter.IsGenericType && iter.GetGenericTypeDefinition() == iter_interface)
							return iter.GetGenericArguments();
					}
				}

				return Type.EmptyTypes;
			}

			private struct LayoutInfo
			{
				public bool		is_class;
				public Type[]	member_types;
				public bool		has_hash;
				public ulong	hash;
			}

			private const ulong FNV_OFFSET			 = 0xcbf29ce484222325UL;
			private const ulong FNV_PRIME			 = 0x00000100000001b3UL;
			private const ulong KIND_BOOL			 = 1;
			private const ulong KIND_CHAR			 = 2;
			private const ulong KIND_INT			 = 3;
			private const ulong KIND_UINT			 = 4;
			private const ulong KIND_FLOAT			 = 5;
			private const ulong KIND_ENUM			 = 6;
			private const ulong KIND_RAW			 = 7;
			private const ulong KIND_STRING			 = 8;
			private const ulong KIND_BUFFER			 = 10;
			private const ulong KIND_SEQUENCE		 = 13;
			private const ulong KIND_MAP			 = 14;
			private const ulong KIND_STRUCT			 = 15;
			private const ulong KIND_OBJECT			 = 16;
			private const ulong KIND_NULLABLE		 = 17;
			private const ulong KIND_RECURSION		 = 19;

			private static readonly Type[] interfaces_map = { typeof(IDictionary<,>), typeof(IReadOnlyDictionary<,>) };
			private static readonly Type[] interfaces_sequence = { typeof(IList<>), typeof(ICollection<>), typeof(IReadOnlyList<>), typeof(IReadOnlyCollection<>), typeof(ISet<>) };
			private static readonly Type[] interfaces_set = { typeof(ISet<>) };

			private static readonly object lockable = new object();
			private static int version_registration = 1;
			private static readonly Dictionary<Type, ulong> dictionary_hash = new Dictionary<Type, ulong>();
			private static readonly Dictionary<Type, ulong> dictionary_custom = new Dictionary<Type, ulong>();
			private static readonly Dictionary<Type, LayoutInfo> dictionary_layout = new Dictionary<Type, LayoutInfo>();
		}
	}
}
