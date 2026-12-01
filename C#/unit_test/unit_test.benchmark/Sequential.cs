using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using MemoryPack;

namespace CGDK.Benchmark
{
	[MemoryPackable]
	public partial class MMessage
	{
		public ushort     type;
		public int        sequence;
		public long       timestamp;
		public string?    sender;
		public string?    body;
		public List<int>? items;
	}

	[CGDK.Attribute.Serializable]
	public class CMessage
	{
		[CGDK.Attribute.Field] public ushort     type;
		[CGDK.Attribute.Field] public int        sequence;
		[CGDK.Attribute.Field] public long       timestamp;
		[CGDK.Attribute.Field] public string?    sender;
		[CGDK.Attribute.Field] public string?    body;
		[CGDK.Attribute.Field] public List<int>? items;
	}

	// ============================================================================
	// 6. repeated Append / Extract on one buffer (packet build / parse pattern)
	//    - N values appended one by one, then extracted one by one.
	//    - 'message' : the same fields written field by field (CGDK Append chain) vs. one object (CGDK / MemoryPack).
	// ============================================================================
	[MemoryDiagnoser, CategoriesColumn, GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory, BenchmarkLogicalGroupRule.ByParams)]
	public class Sequential : SerializerBenchBase
	{
		[Params(16, 256, 4096)] public int N;

		private int[] ints = [];
		private string[] strings = [];
		private byte[] c_ints = [], c_strings = [], c_mixed = [];

		private readonly List<int> items = Enumerable.Range(0, 16).ToList();
		private CMessage c_message = new();
		private MMessage m_message = new();
		private byte[] c_msg_fields = [], c_msg_object = [], m_msg_object = [];

		[GlobalSetup]
		public void Setup()
		{
			ints = Enumerable.Range(0, N).Select(i => i * 31).ToArray();
			strings = Enumerable.Range(0, N).Select(i => TestData.sample_strings[i % TestData.sample_strings.Length]).ToArray();
			c_message = new CMessage { type = 7, sequence = 1234, timestamp = 638_000_000_000_000_000L, sender = "player_0001", body = "안녕하세요 hello message body", items = items };
			m_message = new MMessage { type = 7, sequence = 1234, timestamp = 638_000_000_000_000_000L, sender = "player_0001", body = "안녕하세요 hello message body", items = items };

			PrepareWriters(N * 128 + 4096);

			c_ints = Snapshot(AppendInts);
			c_strings = Snapshot(AppendStrings);
			c_mixed = Snapshot(AppendMixed);
			c_msg_fields = Snapshot(AppendMessageFields);
			c_msg_object = Wire.Cgdk(c_message);
			m_msg_object = Wire.MemPk(m_message);

			Wire.Check(c_msg_fields.AsSpan().SequenceEqual(c_msg_object), "message : field by field == object wire");
			Wire.Check(CGDK_extract_ints() == ints.Sum(x => (long)x), "extract ints");
			Wire.Check(CGDK_extract_strings() == strings.Sum(x => x.Length), "extract strings");
		}

		private byte[] Snapshot(Func<int> _append)
		{
			// - every Append* writes into a copy of this.write_buffer and leaves that copy in last_written
			_append();
			return this.last_written.Data!.AsSpan(this.last_written.Offset, this.last_written.Count).ToArray();
		}

		private CGDK.buffer last_written;

		private int AppendInts()
		{
			var b = this.write_buffer;
			foreach (var v in ints)
				b.Append(v);
			this.last_written = b;
			return b.Count;
		}

		private int AppendStrings()
		{
			var b = this.write_buffer;
			foreach (var v in strings)
				b.Append(v);
			this.last_written = b;
			return b.Count;
		}

		private int AppendMixed()
		{
			var b = this.write_buffer;
			for (int i = 0; i < ints.Length; ++i)
			{
				b.Append((byte)i);
				b.Append(ints[i]);
				b.Append((long)ints[i] << 8);
				b.Append((double)ints[i]);
			}
			this.last_written = b;
			return b.Count;
		}

		private int AppendMessageFields()
		{
			var b = this.write_buffer;
			b.Append(c_message.type);
			b.Append(c_message.sequence);
			b.Append(c_message.timestamp);
			b.Append(c_message.sender);
			b.Append(c_message.body);
			b.Append(c_message.items);
			this.last_written = b;
			return b.Count;
		}

		// - N x Append<int> / Extract<int>
		[BenchmarkCategory("append N ints"), Benchmark] public int CGDK_append_ints() => AppendInts();
		[BenchmarkCategory("extract N ints"), Benchmark]
		public long CGDK_extract_ints()
		{
			var r = new CGDK.buffer(c_ints, 0, c_ints.Length);
			long sum = 0;
			for (int i = 0; i < N; ++i)
				sum += r.Extract<int>();
			return sum;
		}

		// - N x Append<string> / Extract<string>
		[BenchmarkCategory("append N strings"), Benchmark] public int CGDK_append_strings() => AppendStrings();
		[BenchmarkCategory("extract N strings"), Benchmark]
		public int CGDK_extract_strings()
		{
			var r = new CGDK.buffer(c_strings, 0, c_strings.Length);
			int total = 0;
			for (int i = 0; i < N; ++i)
				total += r.Extract<string>()!.Length;
			return total;
		}

		// - N x (byte, int, long, double)
		[BenchmarkCategory("append N mixed(byte,int,long,double)"), Benchmark] public int CGDK_append_mixed() => AppendMixed();
		[BenchmarkCategory("extract N mixed(byte,int,long,double)"), Benchmark]
		public double CGDK_extract_mixed()
		{
			var r = new CGDK.buffer(c_mixed, 0, c_mixed.Length);
			double total = 0;
			for (int i = 0; i < N; ++i)
			{
				total += r.Extract<byte>();
				total += r.Extract<int>();
				total += r.Extract<long>();
				total += r.Extract<double>();
			}
			return total;
		}

		// - non-consuming read with GetFront<T>(ref Offset)
		[BenchmarkCategory("GetFront N ints"), Benchmark]
		public long CGDK_getfront_ints()
		{
			var r = new CGDK.buffer(c_ints, 0, c_ints.Length);
			var offset = new CGDK.Offset(0);
			long sum = 0;
			for (int i = 0; i < N; ++i)
				sum += r.GetFront<int>(ref offset);
			return sum;
		}

		// - one message : field-by-field Append vs object (CGDK generator) vs MemoryPack object (same wire for CGDK)
		[BenchmarkCategory("ser message"), Benchmark(Baseline = true)] public int CGDK_ser_message_fields() => AppendMessageFields();
		[BenchmarkCategory("ser message"), Benchmark] public int CGDK_ser_message_object() => CgdkWrite(c_message);
		[BenchmarkCategory("ser message"), Benchmark] public int MemPk_ser_message_object() => MemPkWrite(m_message);

		[BenchmarkCategory("de message"), Benchmark(Baseline = true)]
		public int CGDK_de_message_fields()
		{
			var r = new CGDK.buffer(c_msg_fields, 0, c_msg_fields.Length);
			var m = new CMessage
			{
				type = r.Extract<ushort>(),
				sequence = r.Extract<int>(),
				timestamp = r.Extract<long>(),
				sender = r.Extract<string>(),
				body = r.Extract<string>(),
				items = r.Extract<List<int>>()
			};
			return m.sequence;
		}
		[BenchmarkCategory("de message"), Benchmark] public int CGDK_de_message_object() => CgdkRead<CMessage>(c_msg_object).sequence;
		[BenchmarkCategory("de message"), Benchmark] public int MemPk_de_message_object() => MemPkRead<MMessage>(m_msg_object).sequence;

		// - buffer allocation / copy
		[BenchmarkCategory("buffer new(N*16)"), Benchmark] public int CGDK_new_buffer() => new CGDK.buffer(N * 16).Capacity;
		[BenchmarkCategory("buffer Clone (N ints)"), Benchmark] public int CGDK_clone_buffer() => new CGDK.buffer(c_ints, 0, c_ints.Length).Clone().Count;
	}
}
