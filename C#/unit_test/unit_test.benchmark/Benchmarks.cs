using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;

namespace CGDK.Benchmark
{
	// ============================================================================
	// 1. scalar / struct / nested struct / class
	//    ser = serialize into a reused buffer, de = deserialize from prepared bytes
	// ============================================================================
	[MemoryDiagnoser, CategoriesColumn, GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
	public class Primitive : SerializerBenchBase
	{
		private readonly CPrimitive10 c_struct = TestData.CPrimitive(0);
		private readonly MPrimitive10 m_struct = TestData.MPrimitive(0);
		private CNested c_nested;
		private MNested m_nested = new();
		private readonly CComposite c_class = TestData.CComposite(0);
		private readonly MComposite m_class = TestData.MComposite(0);

		private byte[] c_int = [], m_int = [], c_double = [], m_double = [], c_s = [], m_s = [], c_n = [], m_n = [], c_c = [], m_c = [];

		[GlobalSetup]
		public void Setup()
		{
			PrepareWriters(4096);
			this.c_nested = new CNested { a = TestData.CPrimitive(1), b = TestData.CPrimitive(2), tag = 7 };
			this.m_nested = new MNested { a = TestData.MPrimitive(1), b = TestData.MPrimitive(2), tag = 7 };

			c_int = Wire.Cgdk(123456789); m_int = Wire.MemPk(123456789);
			c_double = Wire.Cgdk(3.141592); m_double = Wire.MemPk(3.141592);
			c_s = Wire.Cgdk(c_struct); m_s = Wire.MemPk(m_struct);
			c_n = Wire.Cgdk(c_nested); m_n = Wire.MemPk(m_nested);
			c_c = Wire.Cgdk(c_class); m_c = Wire.MemPk(m_class);

			Wire.Check(CgdkRead<CPrimitive10>(c_s).Equals(c_struct), "struct");
			Wire.Check(CgdkRead<CNested>(c_n).b.v6 == c_nested.b.v6, "nested struct");
			var cc = CgdkRead<CComposite>(c_c);
			Wire.Check(cc.name == c_class.name && cc.values!.SequenceEqual(c_class.values!) && cc.attributes!.Count == 3, "composite class");
		}

		[BenchmarkCategory("ser int"), Benchmark(Baseline = true)] public int CGDK_ser_int() => CgdkWrite(123456789);
		[BenchmarkCategory("ser int"), Benchmark] public int MemPk_ser_int() => MemPkWrite(123456789);
		[BenchmarkCategory("de int"), Benchmark(Baseline = true)] public int CGDK_de_int() => CgdkRead<int>(c_int);
		[BenchmarkCategory("de int"), Benchmark] public int MemPk_de_int() => MemPkRead<int>(m_int);

		[BenchmarkCategory("ser double"), Benchmark(Baseline = true)] public int CGDK_ser_double() => CgdkWrite(3.141592);
		[BenchmarkCategory("ser double"), Benchmark] public int MemPk_ser_double() => MemPkWrite(3.141592);
		[BenchmarkCategory("de double"), Benchmark(Baseline = true)] public double CGDK_de_double() => CgdkRead<double>(c_double);
		[BenchmarkCategory("de double"), Benchmark] public double MemPk_de_double() => MemPkRead<double>(m_double);

		[BenchmarkCategory("ser struct x10"), Benchmark(Baseline = true)] public int CGDK_ser_struct() => CgdkWrite(c_struct);
		[BenchmarkCategory("ser struct x10"), Benchmark] public int MemPk_ser_struct() => MemPkWrite(m_struct);
		[BenchmarkCategory("de struct x10"), Benchmark(Baseline = true)] public int CGDK_de_struct() => CgdkRead<CPrimitive10>(c_s).v4;
		[BenchmarkCategory("de struct x10"), Benchmark] public int MemPk_de_struct() => MemPkRead<MPrimitive10>(m_s).v4;

		[BenchmarkCategory("ser nested struct"), Benchmark(Baseline = true)] public int CGDK_ser_nested() => CgdkWrite(c_nested);
		[BenchmarkCategory("ser nested struct"), Benchmark] public int MemPk_ser_nested() => MemPkWrite(m_nested);
		[BenchmarkCategory("de nested struct"), Benchmark(Baseline = true)] public int CGDK_de_nested() => CgdkRead<CNested>(c_n).tag;
		[BenchmarkCategory("de nested struct"), Benchmark] public int MemPk_de_nested() => MemPkRead<MNested>(m_n).tag;

		[BenchmarkCategory("ser class composite"), Benchmark(Baseline = true)] public int CGDK_ser_class() => CgdkWrite(c_class);
		[BenchmarkCategory("ser class composite"), Benchmark] public int MemPk_ser_class() => MemPkWrite(m_class);
		[BenchmarkCategory("de class composite"), Benchmark(Baseline = true)] public int CGDK_de_class() => CgdkRead<CComposite>(c_c).id;
		[BenchmarkCategory("de class composite"), Benchmark] public int MemPk_de_class() => MemPkRead<MComposite>(m_c).id;
	}

	// ============================================================================
	// 2. string : length x charset
	// ============================================================================
	[MemoryDiagnoser, CategoriesColumn, GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory, BenchmarkLogicalGroupRule.ByParams)]
	public class Text : SerializerBenchBase
	{
		[Params(8, 64, 1024, 16384)] public int Length;
		[Params("ascii", "hangul")] public string Charset = "ascii";

		private string value = "";
		private byte[] c_wire = [], m_wire = [];

		[GlobalSetup]
		public void Setup()
		{
			this.value = TestData.MakeString(Length, Charset);
			c_wire = Wire.Cgdk(value); m_wire = Wire.MemPk(value);
			PrepareWriters(Wire.Capacity(c_wire, m_wire));
			Wire.Check(CgdkRead<string>(c_wire) == value, "string");
		}

		[BenchmarkCategory("ser string"), Benchmark(Baseline = true)] public int CGDK_ser() => CgdkWrite(value);
		[BenchmarkCategory("ser string"), Benchmark] public int MemPk_ser() => MemPkWrite(value);
		[BenchmarkCategory("de string"), Benchmark(Baseline = true)] public int CGDK_de() => CgdkRead<string>(c_wire).Length;
		[BenchmarkCategory("de string"), Benchmark] public int MemPk_de() => MemPkRead<string>(m_wire).Length;
	}

	// ============================================================================
	// 3. collections : element count
	// ============================================================================
	[MemoryDiagnoser, CategoriesColumn, GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory, BenchmarkLogicalGroupRule.ByParams)]
	public class Collection : SerializerBenchBase
	{
		[Params(8, 1000, 100000)] public int N;

		private List<int> list_int = [];
		private int[] array_int = [];
		private List<double> list_double = [];
		private List<string> list_string = [];
		private Dictionary<int, int> dict_int_int = [];
		private Dictionary<string, string> dict_string_string = [];
		private List<CPrimitive10> c_list_struct = [];
		private List<MPrimitive10> m_list_struct = [];

		private byte[] c_li = [], m_li = [], c_ai = [], m_ai = [], c_ld = [], m_ld = [], c_ls = [], m_ls = [];
		private byte[] c_dii = [], m_dii = [], c_dss = [], m_dss = [], c_lst = [], m_lst = [];

		[GlobalSetup]
		public void Setup()
		{
			var rnd = new Random(1234);
			list_int = Enumerable.Range(0, N).Select(_ => rnd.Next()).ToList();
			array_int = list_int.ToArray();
			list_double = Enumerable.Range(0, N).Select(_ => rnd.NextDouble()).ToList();
			list_string = Enumerable.Range(0, N).Select(i => TestData.sample_strings[i % TestData.sample_strings.Length]).ToList();
			dict_int_int = Enumerable.Range(0, N).ToDictionary(i => i, i => i * 7);
			dict_string_string = Enumerable.Range(0, N).ToDictionary(TestData.Key, i => TestData.sample_strings[i % TestData.sample_strings.Length]);
			c_list_struct = Enumerable.Range(0, N).Select(TestData.CPrimitive).ToList();
			m_list_struct = Enumerable.Range(0, N).Select(TestData.MPrimitive).ToList();

			c_li = Wire.Cgdk(list_int); m_li = Wire.MemPk(list_int);
			c_ai = Wire.Cgdk(array_int); m_ai = Wire.MemPk(array_int);
			c_ld = Wire.Cgdk(list_double); m_ld = Wire.MemPk(list_double);
			c_ls = Wire.Cgdk(list_string); m_ls = Wire.MemPk(list_string);
			c_dii = Wire.Cgdk(dict_int_int); m_dii = Wire.MemPk(dict_int_int);
			c_dss = Wire.Cgdk(dict_string_string); m_dss = Wire.MemPk(dict_string_string);
			c_lst = Wire.Cgdk(c_list_struct); m_lst = Wire.MemPk(m_list_struct);

			PrepareWriters(Wire.Capacity(c_li, m_li, c_ai, m_ai, c_ld, m_ld, c_ls, m_ls, c_dii, m_dii, c_dss, m_dss, c_lst, m_lst));

			Wire.Check(CgdkRead<List<int>>(c_li).SequenceEqual(list_int), "List<int>");
			Wire.Check(CgdkRead<int[]>(c_ai).SequenceEqual(array_int), "int[]");
			Wire.Check(CgdkRead<List<double>>(c_ld).SequenceEqual(list_double), "List<double>");
			Wire.Check(CgdkRead<List<string>>(c_ls).SequenceEqual(list_string), "List<string>");
			Wire.Check(CgdkRead<Dictionary<int, int>>(c_dii)[N - 1] == dict_int_int[N - 1], "Dictionary<int,int>");
			Wire.Check(CgdkRead<Dictionary<string, string>>(c_dss)[TestData.Key(N - 1)] == dict_string_string[TestData.Key(N - 1)], "Dictionary<string,string>");
			Wire.Check(CgdkRead<List<CPrimitive10>>(c_lst).SequenceEqual(c_list_struct), "List<struct>");
		}

		[BenchmarkCategory("ser List<int>"), Benchmark(Baseline = true)] public int CGDK_ser_list_int() => CgdkWrite(list_int);
		[BenchmarkCategory("ser List<int>"), Benchmark] public int MemPk_ser_list_int() => MemPkWrite(list_int);
		[BenchmarkCategory("de List<int>"), Benchmark(Baseline = true)] public int CGDK_de_list_int() => CgdkRead<List<int>>(c_li).Count;
		[BenchmarkCategory("de List<int>"), Benchmark] public int MemPk_de_list_int() => MemPkRead<List<int>>(m_li).Count;

		[BenchmarkCategory("ser int[]"), Benchmark(Baseline = true)] public int CGDK_ser_array_int() => CgdkWrite(array_int);
		[BenchmarkCategory("ser int[]"), Benchmark] public int MemPk_ser_array_int() => MemPkWrite(array_int);
		[BenchmarkCategory("de int[]"), Benchmark(Baseline = true)] public int CGDK_de_array_int() => CgdkRead<int[]>(c_ai).Length;
		[BenchmarkCategory("de int[]"), Benchmark] public int MemPk_de_array_int() => MemPkRead<int[]>(m_ai).Length;

		[BenchmarkCategory("ser List<double>"), Benchmark(Baseline = true)] public int CGDK_ser_list_double() => CgdkWrite(list_double);
		[BenchmarkCategory("ser List<double>"), Benchmark] public int MemPk_ser_list_double() => MemPkWrite(list_double);
		[BenchmarkCategory("de List<double>"), Benchmark(Baseline = true)] public int CGDK_de_list_double() => CgdkRead<List<double>>(c_ld).Count;
		[BenchmarkCategory("de List<double>"), Benchmark] public int MemPk_de_list_double() => MemPkRead<List<double>>(m_ld).Count;

		[BenchmarkCategory("ser List<string>"), Benchmark(Baseline = true)] public int CGDK_ser_list_string() => CgdkWrite(list_string);
		[BenchmarkCategory("ser List<string>"), Benchmark] public int MemPk_ser_list_string() => MemPkWrite(list_string);
		[BenchmarkCategory("de List<string>"), Benchmark(Baseline = true)] public int CGDK_de_list_string() => CgdkRead<List<string>>(c_ls).Count;
		[BenchmarkCategory("de List<string>"), Benchmark] public int MemPk_de_list_string() => MemPkRead<List<string>>(m_ls).Count;

		[BenchmarkCategory("ser Dictionary<int,int>"), Benchmark(Baseline = true)] public int CGDK_ser_dict_int_int() => CgdkWrite(dict_int_int);
		[BenchmarkCategory("ser Dictionary<int,int>"), Benchmark] public int MemPk_ser_dict_int_int() => MemPkWrite(dict_int_int);
		[BenchmarkCategory("de Dictionary<int,int>"), Benchmark(Baseline = true)] public int CGDK_de_dict_int_int() => CgdkRead<Dictionary<int, int>>(c_dii).Count;
		[BenchmarkCategory("de Dictionary<int,int>"), Benchmark] public int MemPk_de_dict_int_int() => MemPkRead<Dictionary<int, int>>(m_dii).Count;

		[BenchmarkCategory("ser Dictionary<string,string>"), Benchmark(Baseline = true)] public int CGDK_ser_dict_string_string() => CgdkWrite(dict_string_string);
		[BenchmarkCategory("ser Dictionary<string,string>"), Benchmark] public int MemPk_ser_dict_string_string() => MemPkWrite(dict_string_string);
		[BenchmarkCategory("de Dictionary<string,string>"), Benchmark(Baseline = true)] public int CGDK_de_dict_string_string() => CgdkRead<Dictionary<string, string>>(c_dss).Count;
		[BenchmarkCategory("de Dictionary<string,string>"), Benchmark] public int MemPk_de_dict_string_string() => MemPkRead<Dictionary<string, string>>(m_dss).Count;

		[BenchmarkCategory("ser List<struct x10>"), Benchmark(Baseline = true)] public int CGDK_ser_list_struct() => CgdkWrite(c_list_struct);
		[BenchmarkCategory("ser List<struct x10>"), Benchmark] public int MemPk_ser_list_struct() => MemPkWrite(m_list_struct);
		[BenchmarkCategory("de List<struct x10>"), Benchmark(Baseline = true)] public int CGDK_de_list_struct() => CgdkRead<List<CPrimitive10>>(c_lst).Count;
		[BenchmarkCategory("de List<struct x10>"), Benchmark] public int MemPk_de_list_struct() => MemPkRead<List<MPrimitive10>>(m_lst).Count;
	}

	// ============================================================================
	// 4. nested containers : N outer x M inner elements
	// ============================================================================
	[MemoryDiagnoser, CategoriesColumn, GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory, BenchmarkLogicalGroupRule.ByParams)]
	public class Nested : SerializerBenchBase
	{
		[Params(8, 256)] public int N;
		private const int M = 16;

		private List<List<int>> list_list_int = [];
		private int[][] jagged_int = [];
		private Dictionary<string, List<int>> dict_string_list_int = [];
		private Dictionary<string, List<string>> dict_string_list_string = [];
		private Dictionary<int, CPrimitive10> c_dict_struct = [];
		private Dictionary<int, MPrimitive10> m_dict_struct = [];
		private List<CComposite> c_list_class = [];
		private List<MComposite> m_list_class = [];

		private byte[] c_lli = [], m_lli = [], c_ji = [], m_ji = [], c_dsli = [], m_dsli = [], c_dsls = [], m_dsls = [];
		private byte[] c_ds = [], m_ds = [], c_lc = [], m_lc = [];

		[GlobalSetup]
		public void Setup()
		{
			list_list_int = Enumerable.Range(0, N).Select(i => Enumerable.Range(i, M).ToList()).ToList();
			jagged_int = list_list_int.Select(x => x.ToArray()).ToArray();
			dict_string_list_int = Enumerable.Range(0, N).ToDictionary(TestData.Key, i => Enumerable.Range(i, M).ToList());
			dict_string_list_string = Enumerable.Range(0, N).ToDictionary(TestData.Key, i => Enumerable.Range(i, M).Select(j => TestData.sample_strings[j % TestData.sample_strings.Length]).ToList());
			c_dict_struct = Enumerable.Range(0, N).ToDictionary(i => i, TestData.CPrimitive);
			m_dict_struct = Enumerable.Range(0, N).ToDictionary(i => i, TestData.MPrimitive);
			c_list_class = Enumerable.Range(0, N).Select(TestData.CComposite).ToList();
			m_list_class = Enumerable.Range(0, N).Select(TestData.MComposite).ToList();

			c_lli = Wire.Cgdk(list_list_int); m_lli = Wire.MemPk(list_list_int);
			c_ji = Wire.Cgdk(jagged_int); m_ji = Wire.MemPk(jagged_int);
			c_dsli = Wire.Cgdk(dict_string_list_int); m_dsli = Wire.MemPk(dict_string_list_int);
			c_dsls = Wire.Cgdk(dict_string_list_string); m_dsls = Wire.MemPk(dict_string_list_string);
			c_ds = Wire.Cgdk(c_dict_struct); m_ds = Wire.MemPk(m_dict_struct);
			c_lc = Wire.Cgdk(c_list_class); m_lc = Wire.MemPk(m_list_class);

			PrepareWriters(Wire.Capacity(c_lli, m_lli, c_ji, m_ji, c_dsli, m_dsli, c_dsls, m_dsls, c_ds, m_ds, c_lc, m_lc));

			Wire.Check(CgdkRead<List<List<int>>>(c_lli)[N - 1].SequenceEqual(list_list_int[N - 1]), "List<List<int>>");
			Wire.Check(CgdkRead<int[][]>(c_ji)[N - 1].SequenceEqual(jagged_int[N - 1]), "int[][]");
			Wire.Check(CgdkRead<Dictionary<string, List<int>>>(c_dsli)[TestData.Key(N - 1)].SequenceEqual(dict_string_list_int[TestData.Key(N - 1)]), "Dictionary<string,List<int>>");
			Wire.Check(CgdkRead<Dictionary<string, List<string>>>(c_dsls)[TestData.Key(N - 1)].SequenceEqual(dict_string_list_string[TestData.Key(N - 1)]), "Dictionary<string,List<string>>");
			Wire.Check(CgdkRead<Dictionary<int, CPrimitive10>>(c_ds)[N - 1].Equals(c_dict_struct[N - 1]), "Dictionary<int,struct>");
			Wire.Check(CgdkRead<List<CComposite>>(c_lc)[N - 1].name == c_list_class[N - 1].name, "List<class>");
		}

		[BenchmarkCategory("ser List<List<int>>"), Benchmark(Baseline = true)] public int CGDK_ser_list_list_int() => CgdkWrite(list_list_int);
		[BenchmarkCategory("ser List<List<int>>"), Benchmark] public int MemPk_ser_list_list_int() => MemPkWrite(list_list_int);
		[BenchmarkCategory("de List<List<int>>"), Benchmark(Baseline = true)] public int CGDK_de_list_list_int() => CgdkRead<List<List<int>>>(c_lli).Count;
		[BenchmarkCategory("de List<List<int>>"), Benchmark] public int MemPk_de_list_list_int() => MemPkRead<List<List<int>>>(m_lli).Count;

		[BenchmarkCategory("ser int[][]"), Benchmark(Baseline = true)] public int CGDK_ser_jagged_int() => CgdkWrite(jagged_int);
		[BenchmarkCategory("ser int[][]"), Benchmark] public int MemPk_ser_jagged_int() => MemPkWrite(jagged_int);
		[BenchmarkCategory("de int[][]"), Benchmark(Baseline = true)] public int CGDK_de_jagged_int() => CgdkRead<int[][]>(c_ji).Length;
		[BenchmarkCategory("de int[][]"), Benchmark] public int MemPk_de_jagged_int() => MemPkRead<int[][]>(m_ji).Length;

		[BenchmarkCategory("ser Dictionary<string,List<int>>"), Benchmark(Baseline = true)] public int CGDK_ser_dict_string_list_int() => CgdkWrite(dict_string_list_int);
		[BenchmarkCategory("ser Dictionary<string,List<int>>"), Benchmark] public int MemPk_ser_dict_string_list_int() => MemPkWrite(dict_string_list_int);
		[BenchmarkCategory("de Dictionary<string,List<int>>"), Benchmark(Baseline = true)] public int CGDK_de_dict_string_list_int() => CgdkRead<Dictionary<string, List<int>>>(c_dsli).Count;
		[BenchmarkCategory("de Dictionary<string,List<int>>"), Benchmark] public int MemPk_de_dict_string_list_int() => MemPkRead<Dictionary<string, List<int>>>(m_dsli).Count;

		[BenchmarkCategory("ser Dictionary<string,List<string>>"), Benchmark(Baseline = true)] public int CGDK_ser_dict_string_list_string() => CgdkWrite(dict_string_list_string);
		[BenchmarkCategory("ser Dictionary<string,List<string>>"), Benchmark] public int MemPk_ser_dict_string_list_string() => MemPkWrite(dict_string_list_string);
		[BenchmarkCategory("de Dictionary<string,List<string>>"), Benchmark(Baseline = true)] public int CGDK_de_dict_string_list_string() => CgdkRead<Dictionary<string, List<string>>>(c_dsls).Count;
		[BenchmarkCategory("de Dictionary<string,List<string>>"), Benchmark] public int MemPk_de_dict_string_list_string() => MemPkRead<Dictionary<string, List<string>>>(m_dsls).Count;

		[BenchmarkCategory("ser Dictionary<int,struct x10>"), Benchmark(Baseline = true)] public int CGDK_ser_dict_struct() => CgdkWrite(c_dict_struct);
		[BenchmarkCategory("ser Dictionary<int,struct x10>"), Benchmark] public int MemPk_ser_dict_struct() => MemPkWrite(m_dict_struct);
		[BenchmarkCategory("de Dictionary<int,struct x10>"), Benchmark(Baseline = true)] public int CGDK_de_dict_struct() => CgdkRead<Dictionary<int, CPrimitive10>>(c_ds).Count;
		[BenchmarkCategory("de Dictionary<int,struct x10>"), Benchmark] public int MemPk_de_dict_struct() => MemPkRead<Dictionary<int, MPrimitive10>>(m_ds).Count;

		[BenchmarkCategory("ser List<class composite>"), Benchmark(Baseline = true)] public int CGDK_ser_list_class() => CgdkWrite(c_list_class);
		[BenchmarkCategory("ser List<class composite>"), Benchmark] public int MemPk_ser_list_class() => MemPkWrite(m_list_class);
		[BenchmarkCategory("de List<class composite>"), Benchmark(Baseline = true)] public int CGDK_de_list_class() => CgdkRead<List<CComposite>>(c_lc).Count;
		[BenchmarkCategory("de List<class composite>"), Benchmark] public int MemPk_de_list_class() => MemPkRead<List<MComposite>>(m_lc).Count;
	}

	// ============================================================================
	// 5. large payload : byte[] / List<byte> / long string
	// ============================================================================
	[MemoryDiagnoser, CategoriesColumn, GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory, BenchmarkLogicalGroupRule.ByParams)]
	public class Large : SerializerBenchBase
	{
		[Params(1024, 65536, 1048576, 16777216)] public int Bytes;

		private byte[] array_byte = [];
		private List<byte> list_byte = [];
		private string text = "";
		private byte[] c_ab = [], m_ab = [], c_lb = [], m_lb = [], c_t = [], m_t = [];

		[GlobalSetup]
		public void Setup()
		{
			array_byte = new byte[Bytes];
			new Random(1234).NextBytes(array_byte);
			list_byte = [.. array_byte];
			text = TestData.MakeString(Bytes / 2, "mixed");   // UTF-16 : Bytes / 2 chars

			c_ab = Wire.Cgdk(array_byte); m_ab = Wire.MemPk(array_byte);
			c_lb = Wire.Cgdk(list_byte); m_lb = Wire.MemPk(list_byte);
			c_t = Wire.Cgdk(text); m_t = Wire.MemPk(text);
			PrepareWriters(Wire.Capacity(c_ab, m_ab, c_lb, m_lb, c_t, m_t));

			Wire.Check(CgdkRead<byte[]>(c_ab).AsSpan().SequenceEqual(array_byte), "byte[]");
			Wire.Check(CgdkRead<List<byte>>(c_lb).Count == Bytes, "List<byte>");
			Wire.Check(CgdkRead<string>(c_t) == text, "string");
		}

		[BenchmarkCategory("ser byte[]"), Benchmark(Baseline = true)] public int CGDK_ser_array_byte() => CgdkWrite(array_byte);
		[BenchmarkCategory("ser byte[]"), Benchmark] public int MemPk_ser_array_byte() => MemPkWrite(array_byte);
		[BenchmarkCategory("de byte[]"), Benchmark(Baseline = true)] public int CGDK_de_array_byte() => CgdkRead<byte[]>(c_ab).Length;
		[BenchmarkCategory("de byte[]"), Benchmark] public int MemPk_de_array_byte() => MemPkRead<byte[]>(m_ab).Length;

		[BenchmarkCategory("ser List<byte>"), Benchmark(Baseline = true)] public int CGDK_ser_list_byte() => CgdkWrite(list_byte);
		[BenchmarkCategory("ser List<byte>"), Benchmark] public int MemPk_ser_list_byte() => MemPkWrite(list_byte);
		[BenchmarkCategory("de List<byte>"), Benchmark(Baseline = true)] public int CGDK_de_list_byte() => CgdkRead<List<byte>>(c_lb).Count;
		[BenchmarkCategory("de List<byte>"), Benchmark] public int MemPk_de_list_byte() => MemPkRead<List<byte>>(m_lb).Count;

		[BenchmarkCategory("ser long string"), Benchmark(Baseline = true)] public int CGDK_ser_string() => CgdkWrite(text);
		[BenchmarkCategory("ser long string"), Benchmark] public int MemPk_ser_string() => MemPkWrite(text);
		[BenchmarkCategory("de long string"), Benchmark(Baseline = true)] public int CGDK_de_string() => CgdkRead<string>(c_t).Length;
		[BenchmarkCategory("de long string"), Benchmark] public int MemPk_de_string() => MemPkRead<string>(m_t).Length;
	}
}
