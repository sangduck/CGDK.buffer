using System.Buffers;
using System.Runtime.CompilerServices;
using MemoryPack;

namespace CGDK.Benchmark
{
	// ----------------------------------------------------------------------------
	// CGDK.buffer types (source generator : CGDK.Attribute.Serializable)
	// ----------------------------------------------------------------------------
	[CGDK.Attribute.Serializable]
	public struct CPrimitive10
	{
		public sbyte  v0;
		public byte   v1;
		public short  v2;
		public ushort v3;
		public int    v4;
		public uint   v5;
		public long   v6;
		public ulong  v7;
		public float  v8;
		public double v9;
	}

	[CGDK.Attribute.Serializable]
	public struct CNested
	{
		public CPrimitive10 a;
		public CPrimitive10 b;
		public int          tag;
	}

	[CGDK.Attribute.Serializable]
	public class CComposite
	{
		[CGDK.Attribute.Field] public int                      id;
		[CGDK.Attribute.Field] public string?                  name;
		[CGDK.Attribute.Field] public ulong                    flags;
		[CGDK.Attribute.Field] public List<int>?               values;
		[CGDK.Attribute.Field] public Dictionary<string, int>? attributes;
	}

	// ----------------------------------------------------------------------------
	// MemoryPack types (same members / same order)
	// ----------------------------------------------------------------------------
	[MemoryPackable]
	public partial class MPrimitive10
	{
		public sbyte  v0;
		public byte   v1;
		public short  v2;
		public ushort v3;
		public int    v4;
		public uint   v5;
		public long   v6;
		public ulong  v7;
		public float  v8;
		public double v9;
	}

	[MemoryPackable]
	public partial class MNested
	{
		public MPrimitive10? a;
		public MPrimitive10? b;
		public int           tag;
	}

	[MemoryPackable]
	public partial class MComposite
	{
		public int                      id;
		public string?                  name;
		public ulong                    flags;
		public List<int>?               values;
		public Dictionary<string, int>? attributes;
	}

	// ----------------------------------------------------------------------------
	// test data / helpers
	// ----------------------------------------------------------------------------
	public static class TestData
	{
		public static readonly string[] sample_strings =
		{
			"Please Let test this",
			"이것 좀 테스트하게 해주세요.",
			"这件事 试验",
			"これを試ためさせてください",
			"1234567!@#$%%^&}¢‡¥”w¯¥„ÈÉÞ´µ½²ÂÄÂÁ¾¿ÀÁÂ",
			"Please 这件事 試ためさせてください 합시다.",
			"Test What ever",
			"1234"
		};

		public static CPrimitive10 CPrimitive(int _seed) => new()
		{
			v0 = (sbyte)(3 + _seed), v1 = (byte)(4 + _seed), v2 = (short)(4100 + _seed), v3 = (ushort)(32210 + _seed),
			v4 = 123310 + _seed, v5 = (uint)(121234 + _seed), v6 = -1000443L - _seed, v7 = 12233094310UL + (ulong)_seed,
			v8 = 1.0f + _seed, v9 = 2.0 + _seed
		};

		public static MPrimitive10 MPrimitive(int _seed) => new()
		{
			v0 = (sbyte)(3 + _seed), v1 = (byte)(4 + _seed), v2 = (short)(4100 + _seed), v3 = (ushort)(32210 + _seed),
			v4 = 123310 + _seed, v5 = (uint)(121234 + _seed), v6 = -1000443L - _seed, v7 = 12233094310UL + (ulong)_seed,
			v8 = 1.0f + _seed, v9 = 2.0 + _seed
		};

		public static CComposite CComposite(int _seed) => new()
		{
			id = 100 + _seed,
			name = "composite_" + _seed.ToString(),
			flags = 10000UL + (ulong)_seed,
			values = Enumerable.Range(_seed, 8).ToList(),
			attributes = new Dictionary<string, int> { { "a", 1 + _seed }, { "b", 2 + _seed }, { "c", 3 + _seed } }
		};

		public static MComposite MComposite(int _seed) => new()
		{
			id = 100 + _seed,
			name = "composite_" + _seed.ToString(),
			flags = 10000UL + (ulong)_seed,
			values = Enumerable.Range(_seed, 8).ToList(),
			attributes = new Dictionary<string, int> { { "a", 1 + _seed }, { "b", 2 + _seed }, { "c", 3 + _seed } }
		};

		// - ascii / hangul(UTF-16 BMP) / mixed text of the given length (in chars)
		public static string MakeString(int _length, string _charset)
		{
			var source = _charset switch
			{
				"ascii"  => "The quick brown fox jumps over the lazy dog 0123456789. ",
				"hangul" => "다람쥐 헌 쳇바퀴에 타고파 가나다라마바사아자차카타파하 ",
				_        => "Mixed 텍스트 测试 テスト ¢‡¥ 0123 ",
			};

			var sb = new System.Text.StringBuilder(_length);
			while (sb.Length < _length)
				sb.Append(source, 0, Math.Min(source.Length, _length - sb.Length));
			return sb.ToString();
		}

		public static string Key(int _i) => "key_" + _i.ToString("D6");
	}

	public static class Wire
	{
		// - serializes with CGDK.buffer and returns the exact bytes
		public static byte[] Cgdk<T>(T _value)
		{
			var size = CGDK.buffer.GetSizeOf(_value);
			var buf = new CGDK.buffer(size + 64);
			buf.Append(_value);
			return buf.Data!.AsSpan(buf.Offset, buf.Count).ToArray();
		}

		public static byte[] MemPk<T>(T _value) => MemoryPackSerializer.Serialize(_value);

		// - capacity for a reusable write buffer (both serializers fit)
		public static int Capacity(params byte[][] _wires) => Math.Max(256, _wires.Max(x => x.Length) * 2 + 64);

		public static void Check(bool _condition, string _what)
		{
			if (!_condition)
				throw new InvalidOperationException("benchmark data round-trip check failed: " + _what);
		}
	}

	// ----------------------------------------------------------------------------
	// base : reusable CGDK write buffer + MemoryPack writer
	// ----------------------------------------------------------------------------
	//   - helpers are NoInlining : otherwise the JIT can inline a tiny read/write into BenchmarkDotNet's unrolled loop and
	//     hoist/CSE the identical loads (seen on .NET 10 : 'de int' 0.01 ns). Both libraries pay the same call cost.
	public abstract class SerializerBenchBase
	{
		// - CGDK.buffer is a struct : 'var b = write_buffer;' starts every append at offset 0 without clearing anything.
		protected CGDK.buffer              write_buffer;
		protected ArrayBufferWriter<byte> writer = new(256);

		protected void PrepareWriters(int _capacity)
		{
			CGDK.BufferSerializer.Generator.Initialize();
			this.write_buffer = new CGDK.buffer(_capacity);
			this.writer = new ArrayBufferWriter<byte>(_capacity);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		protected int CgdkWrite<T>(T _value)
		{
			var b = this.write_buffer;
			b.Append(_value);
			return b.Count;
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		protected int MemPkWrite<T>(T _value)
		{
			this.writer.ResetWrittenCount();
			MemoryPackSerializer.Serialize(this.writer, _value);
			return this.writer.WrittenCount;
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		protected static T CgdkRead<T>(byte[] _wire)
		{
			var r = new CGDK.buffer(_wire, 0, _wire.Length);
			return r.Extract<T>()!;
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		protected static T MemPkRead<T>(byte[] _wire) => MemoryPackSerializer.Deserialize<T>(_wire)!;
	}
}
