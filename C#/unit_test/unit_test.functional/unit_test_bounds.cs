using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CGDBuffer_CSharp_UnitTest
{
    public enum BoundKind : int { A = 7 }

    public struct BoundPlain { public int I; public string S; public int[] A; public double D; public BoundKind K; }

    [CGDK.Attribute.Serializable]
    public struct BoundGeneratedStruct { public int I; public string S; public List<int> L; public ulong U; public Dictionary<string, int> M; public long T; }

    [CGDK.Attribute.Serializable]
    public class BoundGeneratedClass
    {
        [CGDK.Attribute.Field] public int Id;
        [CGDK.Attribute.Field] public string Name = "";
        [CGDK.Attribute.Field] public List<string> Tags = new List<string>();
        [CGDK.Attribute.Field] public Dictionary<int, string> Pairs = new Dictionary<int, string>();
        [CGDK.Attribute.Field] public BoundGeneratedStruct Inner;
        [CGDK.Attribute.Field] public byte[] Raw = new byte[0];
        [CGDK.Attribute.Field] public double D;
    }

    // - '[CGDK.Attribute.Serializable()]' : not picked by the source generator -> reflection class serializer (object serializers of the members)
    [CGDK.Attribute.Serializable()]
    public class BoundReflectionClass
    {
        [CGDK.Attribute.Field] public int I;
        [CGDK.Attribute.Field] public string S = "";
        [CGDK.Attribute.Field] public int[] A = new int[0];
        [CGDK.Attribute.Field] public double[] D = new double[0];
        [CGDK.Attribute.Field] public string[] SA = new string[0];
        [CGDK.Attribute.Field] public List<int> L = new List<int>();
        [CGDK.Attribute.Field] public List<string> LS = new List<string>();
        [CGDK.Attribute.Field] public List<List<int>> LL = new List<List<int>>();
        [CGDK.Attribute.Field] public Dictionary<int, int> DI = new Dictionary<int, int>();
        [CGDK.Attribute.Field] public Dictionary<string, string> DS = new Dictionary<string, string>();
        [CGDK.Attribute.Field] public Dictionary<string, List<int>> DL = new Dictionary<string, List<int>>();
        [CGDK.Attribute.Field] public DateTime T;
        [CGDK.Attribute.Field] public BoundKind K;
        [CGDK.Attribute.Field] public BoundPlain P;
    }

    // - enums of all 8 underlying types (C++ : enum class : int8_t ... uint64_t)
    public enum BoundE8 : sbyte { v = -5 } public enum BoundEU8 : byte { v = 250 } public enum BoundE16 : short { v = -1234 } public enum BoundEU16 : ushort { v = 60000 }
    public enum BoundE32 : int { v = -123456 } public enum BoundEU32 : uint { v = 4000000000u } public enum BoundE64 : long { v = -1234567890123L } public enum BoundEU64 : ulong { v = 123456789012345UL }
    public struct BoundEnumStruct { public BoundE8 a; public BoundEU8 b; public BoundE16 c; public BoundEU16 d; public BoundE32 e; public BoundEU32 f; public BoundE64 g; public BoundEU64 h; }
    [CGDK.Attribute.Serializable]
    public class BoundEnumGenerated
    {
        [CGDK.Attribute.Field] public BoundE8 a; [CGDK.Attribute.Field] public BoundEU8 b; [CGDK.Attribute.Field] public BoundE16 c; [CGDK.Attribute.Field] public BoundEU16 d;
        [CGDK.Attribute.Field] public BoundE32 e; [CGDK.Attribute.Field] public BoundEU32 f; [CGDK.Attribute.Field] public BoundE64 g; [CGDK.Attribute.Field] public BoundEU64 h;
    }
    [CGDK.Attribute.Serializable()]
    public class BoundEnumReflection
    {
        [CGDK.Attribute.Field] public BoundE8 a; [CGDK.Attribute.Field] public BoundEU8 b; [CGDK.Attribute.Field] public BoundE16 c; [CGDK.Attribute.Field] public BoundEU16 d;
        [CGDK.Attribute.Field] public BoundE32 e; [CGDK.Attribute.Field] public BoundEU32 f; [CGDK.Attribute.Field] public BoundE64 g; [CGDK.Attribute.Field] public BoundEU64 h;
        [CGDK.Attribute.Field] public List<BoundEU8> list = new List<BoundEU8>();
        [CGDK.Attribute.Field] public Dictionary<BoundEU16, BoundE64> map = new Dictionary<BoundEU16, BoundE64>();
    }

    public class BoundCustom { public int Value; }

    // - a custom serializer that writes without checking the bound (relies on the size pre-calculation)
    public class BoundCustomSerializer : CGDK.BufferSerializer.IBase<BoundCustom>
    {
        public unsafe void ProcessAppend(ref long _ptr, long _ptr_bound, BoundCustom _object) { for (int i = 0; i < 4; ++i) { *(int*)_ptr = _object.Value; _ptr += sizeof(int); } }
        public unsafe BoundCustom ProcessExtract(ref long _ptr, ref int _count) { var v = *(int*)_ptr; _ptr += 16; _count -= 16; return new BoundCustom { Value = v }; }
        public int ProcessGetSizeOf(BoundCustom _object) { return 16; }
    }
    public class BoundCustomObjectSerializer : CGDK.BufferSerializer.IBase<object>
    {
        private readonly BoundCustomSerializer serializer = new BoundCustomSerializer();
        public void ProcessAppend(ref long _ptr, long _ptr_bound, object _object) { serializer.ProcessAppend(ref _ptr, _ptr_bound, (BoundCustom)_object); }
        public object ProcessExtract(ref long _ptr, ref int _count) { return serializer.ProcessExtract(ref _ptr, ref _count); }
        public int ProcessGetSizeOf(object _object) { return 16; }
    }

    [TestClass]
    public class BufferBoundTests
    {
        private static void InitializeGenerator()
        {
            var type_generator = typeof(BufferBoundTests).Assembly.GetType("CGDK.BufferSerializer.Generator");
            var method = type_generator?.GetMethod("Initialize", BindingFlags.Public | BindingFlags.Static);
            if (method != null) method.Invoke(null, null);
        }

        private static byte[] Serialize<T>(T _value)
        {
            var buffer = new CGDK.buffer(1 << 16);
            buffer.Append(_value);
            return buffer.Data.Skip(buffer.Offset).Take(buffer.Count).ToArray();
        }

        // - appends _value into every buffer smaller than its size : must throw and leave the buffer unchanged
        private static int CheckOverflow<T>(string _name, T _value)
        {
            var expected = Serialize(_value);
            Assert.AreEqual(CGDK.buffer.GetSizeOf(_value), expected.Length, $"{_name} : size");

            for (int capacity = 0; capacity < expected.Length; ++capacity)
            {
                foreach (var offset in new[] { 0, 3 })
                {
                    var data = new byte[offset + capacity];
                    var buffer = new CGDK.buffer(data, offset, 0);
                    var exception = Assert.ThrowsException<OverflowException>(() => buffer.Append(_value), $"{_name} : capacity {capacity}, offset {offset}");
                    Assert.AreEqual(0, buffer.Count, $"{_name} : count changed (capacity {capacity})");
                    Assert.AreEqual(offset, buffer.Offset, $"{_name} : offset changed (capacity {capacity})");
                }
            }

            // - exact size : succeeds with the same bytes
            {
                var data = new byte[1 + expected.Length];
                var buffer = new CGDK.buffer(data, 1, 0);
                buffer.Append(_value);
                Assert.AreEqual(expected.Length, buffer.Count, $"{_name} : exact size");
                CollectionAssert.AreEqual(expected, data.Skip(1).ToArray(), $"{_name} : bytes");
            }
            return expected.Length;
        }

        [TestMethod]
        public void AppendOverflowThrowsAndKeepsState()
        {
            InitializeGenerator();

            var plain = new BoundPlain { I = 7, S = "record", A = new[] { -3, 0, 42 }, D = 2.5, K = BoundKind.A };
            var generated_struct = new BoundGeneratedStruct { I = 1, S = "s", L = new List<int> { 1, 2, 3 }, U = 99, M = new Dictionary<string, int> { { "a", 1 } }, T = 5 };
            var inner_buffer = new CGDK.buffer(16); inner_buffer.Append(100); inner_buffer.Append(200);

            Func<int> run = () =>
            {
                int bytes = 0;
                bytes += CheckOverflow("int", -123456);
                bytes += CheckOverflow("long", -1234567890123L);
                bytes += CheckOverflow("double", -0.125);
                bytes += CheckOverflow("char", '한');
                bytes += CheckOverflow("string", "A\0한\U0001F600");
                bytes += CheckOverflow("string_empty", "");
                bytes += CheckOverflow<string>("string_null", null);
                bytes += CheckOverflow("int[]", new[] { -3, 0, 42 });
                bytes += CheckOverflow("double[]", new[] { 1.5, -2.25 });
                bytes += CheckOverflow("byte[]", new byte[] { 1, 2, 3 });
                bytes += CheckOverflow("string[]", new[] { "a", "", "bc" });
                bytes += CheckOverflow<int[]>("int[]_null", null);
                bytes += CheckOverflow("List<int>", new List<int> { 3, 2, 9, 10 });
                bytes += CheckOverflow("List<long>", new List<long> { long.MinValue, 0, long.MaxValue });
                bytes += CheckOverflow("List<char>", new List<char> { 'a', '한' });
                bytes += CheckOverflow("List<string>", new List<string> { "x", "", "yz" });
                bytes += CheckOverflow("List<List<int>>", new List<List<int>> { new List<int> { 1, 2 }, new List<int>() });
                bytes += CheckOverflow("List<int[]>", new List<int[]> { new[] { 1 }, new int[0] });
                bytes += CheckOverflow<List<int>>("List<int>_null", null);
                bytes += CheckOverflow("Dictionary<int,int>", new Dictionary<int, int> { { 1, 2 }, { 3, 4 } });
                bytes += CheckOverflow("Dictionary<int,string>", new Dictionary<int, string> { { 1, "one" }, { 2, "" } });
                bytes += CheckOverflow("Dictionary<string,string>", new Dictionary<string, string> { { "a", "b" }, { "c", "" } });
                bytes += CheckOverflow("Dictionary<string,List<int>>", new Dictionary<string, List<int>> { { "x", new List<int> { 1, 2 } } });
                bytes += CheckOverflow("Dictionary<int,Dictionary<int,string>>", new Dictionary<int, Dictionary<int, string>> { { 1, new Dictionary<int, string> { { 2, "z" } } } });
                bytes += CheckOverflow("buffer", inner_buffer);
                bytes += CheckOverflow("enum", BoundKind.A);
                bytes += CheckOverflow("DateTime", new DateTime(2026, 11, 18, 1, 2, 3, DateTimeKind.Utc));
                bytes += CheckOverflow("Vector2", new Vector2(1, 2));
                bytes += CheckOverflow("Vector3", new Vector3(1, 2, 3));
                bytes += CheckOverflow("Vector4", new Vector4(1, 2, 3, 4));
                bytes += CheckOverflow("Quaternion", new Quaternion(1, 2, 3, 4));
                bytes += CheckOverflow("Plane", new Plane(1, 2, 3, 4));
                bytes += CheckOverflow("Matrix3x2", new Matrix3x2(1, 2, 3, 4, 5, 6));
                bytes += CheckOverflow("Matrix4x4", new Matrix4x4(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16));
                bytes += CheckOverflow("struct (reflection)", plain);
                bytes += CheckOverflow("struct[]", new[] { plain, plain });
                bytes += CheckOverflow("Dictionary<int,struct>", new Dictionary<int, BoundPlain> { { 1, plain } });
                bytes += CheckOverflow("struct (generated)", generated_struct);
                bytes += CheckOverflow("class (generated)", new BoundGeneratedClass { Id = 1, Name = "n", Tags = new List<string> { "t" }, Pairs = new Dictionary<int, string> { { 1, "p" } }, Inner = generated_struct, Raw = new byte[] { 1, 2 }, D = 1.5 });
                bytes += CheckOverflow("List<class (generated)>", new List<BoundGeneratedClass> { new BoundGeneratedClass { Id = 2, Inner = generated_struct } });
                bytes += CheckOverflow("class (reflection)", new BoundReflectionClass
                {
                    I = 1, S = "s", A = new[] { 1, 2 }, D = new[] { 0.5 }, SA = new[] { "a" }, L = new List<int> { 3 }, LS = new List<string> { "b", "" },
                    LL = new List<List<int>> { new List<int> { 4 } }, DI = new Dictionary<int, int> { { 5, 6 } }, DS = new Dictionary<string, string> { { "k", "v" } },
                    DL = new Dictionary<string, List<int>> { { "l", new List<int> { 7 } } }, T = new DateTime(2020, 1, 1), K = BoundKind.A, P = plain
                });
                return bytes;
            };
            int total = run();
            Assert.IsTrue(total > 1000);
        }

        // - malformed item count : must throw (no huge allocation, no read beyond the data)
        private static void CheckMalformedCount<T>(string _name, int _item_count, int _trailing_bytes)
        {
            var bytes = new byte[sizeof(int) + _trailing_bytes];
            BitConverter.GetBytes(_item_count).CopyTo(bytes, 0);
            var buffer = new CGDK.buffer(bytes, 0, bytes.Length);
            var exception = Assert.ThrowsException<OverflowException>(() => buffer.Extract<T>(), $"{_name} : count {_item_count}");
            Assert.IsNotNull(exception);
        }

        [TestMethod]
        public void ExtractRejectsMalformedItemCount()
        {
            InitializeGenerator();

            foreach (var count in new[] { int.MaxValue, 1 << 28, 1000, -2, int.MinValue })
            {
                CheckMalformedCount<List<int>>("List<int>", count, 8);
                CheckMalformedCount<List<long>>("List<long>", count, 8);
                CheckMalformedCount<List<string>>("List<string>", count, 8);
                CheckMalformedCount<int[]>("int[]", count, 8);
                CheckMalformedCount<double[]>("double[]", count, 8);
                CheckMalformedCount<string[]>("string[]", count, 8);
                CheckMalformedCount<Dictionary<int, int>>("Dictionary<int,int>", count, 8);
            }

            // - negative count of the generic containers
            CheckMalformedCount<Dictionary<string, string>>("Dictionary<string,string>", -2, 8);
            CheckMalformedCount<List<List<int>>>("List<List<int>>", -2, 8);

            // - huge count of the generic containers : no huge pre-allocation, fails when the data runs out
            foreach (var count in new[] { int.MaxValue, 1 << 28 })
            {
                var bytes = new byte[sizeof(int) + 8];
                BitConverter.GetBytes(count).CopyTo(bytes, 0);
                Assert.ThrowsException<OverflowException>(() => new CGDK.buffer(bytes, 0, bytes.Length).Extract<List<List<int>>>(), $"List<List<int>> : {count}");
                var exception = AssertThrowsAny(() => new CGDK.buffer(bytes, 0, bytes.Length).Extract<Dictionary<string, string>>());
                Assert.IsNotInstanceOfType(exception, typeof(OutOfMemoryException), $"Dictionary<string,string> : {count}");
            }

            // - truncated data of a valid count
            var valid = Serialize(new List<int> { 1, 2, 3, 4 });
            for (int length = 1; length < valid.Length; ++length)
                Assert.ThrowsException<OverflowException>(() => new CGDK.buffer(valid.Take(length).ToArray(), 0, length).Extract<List<int>>(), $"List<int> truncated {length}");
        }

        private static System.Exception AssertThrowsAny(Action _action)
        {
            try { _action(); }
            catch (System.Exception ex) { return ex; }
            Assert.Fail("no exception");
            return null;
        }

        // - bulk copy of List<V> (V : padding-free primitives) at unaligned offsets == the element-wise layout (count + little endian elements)
        private static void CheckUnaligned<V>(V[] _values) where V : unmanaged
        {
            var expected = new byte[sizeof(int) + _values.Length * System.Runtime.CompilerServices.Unsafe.SizeOf<V>()];
            BitConverter.GetBytes(_values.Length).CopyTo(expected, 0);
            MemoryMarshal.AsBytes(_values.AsSpan()).CopyTo(expected.AsSpan(sizeof(int)));

            for (int offset = 0; offset < 8; ++offset)
            {
                var data = new byte[offset + expected.Length + 5];
                var buffer = new CGDK.buffer(data, offset, 0);
                buffer.Append(new List<V>(_values));
                Assert.AreEqual(expected.Length, buffer.Count, $"{typeof(V).Name} offset {offset} : size");
                CollectionAssert.AreEqual(expected, data.Skip(offset).Take(expected.Length).ToArray(), $"{typeof(V).Name} offset {offset} : bytes");

                // - same bytes as the array serializer (element-wise copy of the same layout)
                var buffer_array = new CGDK.buffer(new byte[offset + expected.Length], offset, 0);
                buffer_array.Append(_values);
                CollectionAssert.AreEqual(expected, buffer_array.Data.Skip(offset).Take(expected.Length).ToArray(), $"{typeof(V).Name} offset {offset} : array bytes");

                // - read back from the unaligned position
                var reader = new CGDK.buffer(data, offset, expected.Length);
                var result = reader.Extract<List<V>>();
                CollectionAssert.AreEqual(_values, result, $"{typeof(V).Name} offset {offset} : values");
                Assert.AreEqual(0, reader.Count);
            }
        }

        [TestMethod]
        public void BulkCopyUnalignedOffsets()
        {
            CheckUnaligned(new sbyte[] { -1, 2, sbyte.MinValue, sbyte.MaxValue, 0 });
            CheckUnaligned(new byte[] { 1, 2, 255, 0 });
            CheckUnaligned(new short[] { -1, 2, short.MinValue, short.MaxValue });
            CheckUnaligned(new ushort[] { 1, 2, ushort.MaxValue });
            CheckUnaligned(new int[] { -1, 2, int.MinValue, int.MaxValue, 0x01020304 });
            CheckUnaligned(new uint[] { 1, 2, uint.MaxValue });
            CheckUnaligned(new long[] { -1, 2, long.MinValue, long.MaxValue, 0x0102030405060708 });
            CheckUnaligned(new ulong[] { 1, 2, ulong.MaxValue });
            CheckUnaligned(new float[] { -1.5f, 2.25f, float.MaxValue, float.Epsilon });
            CheckUnaligned(new double[] { -1.5, 2.25, double.MaxValue, double.Epsilon });
            CheckUnaligned(new char[] { 'a', '한', '￿', '\0' });
            CheckUnaligned(Enumerable.Range(0, 1000).ToArray());
            CheckUnaligned(new int[0]);
        }

        // - the bytes of the 8 enums printed by C++ (append<E8>(-5), ..., append<EU64>(123456789012345))
        private static readonly byte[] cpp_enum_bytes = {
            0xFB,
            0xFA,
            0x2E, 0xFB,
            0x60, 0xEA,
            0xC0, 0x1D, 0xFE, 0xFF,
            0x00, 0x28, 0x6B, 0xEE,
            0x35, 0xFB, 0x04, 0x8E, 0xE0, 0xFE, 0xFF, 0xFF,
            0x79, 0xDF, 0x0D, 0x86, 0x48, 0x70, 0x00, 0x00 };

        [TestMethod]
        public void EnumUsesUnderlyingSize()
        {
            InitializeGenerator();

            // 1) each enum : the size of the underlying type (same bytes as C++)
            var buffer = new CGDK.buffer(256);
            buffer.Append(BoundE8.v); buffer.Append(BoundEU8.v); buffer.Append(BoundE16.v); buffer.Append(BoundEU16.v);
            buffer.Append(BoundE32.v); buffer.Append(BoundEU32.v); buffer.Append(BoundE64.v); buffer.Append(BoundEU64.v);
            CollectionAssert.AreEqual(cpp_enum_bytes, buffer.Data.Skip(buffer.Offset).Take(buffer.Count).ToArray());
            Assert.AreEqual(1, CGDK.buffer.GetSizeOf(BoundEU8.v));
            Assert.AreEqual(8, CGDK.buffer.GetSizeOf(BoundEU64.v));

            Assert.AreEqual(BoundE8.v, buffer.Extract<BoundE8>()); Assert.AreEqual(BoundEU8.v, buffer.Extract<BoundEU8>());
            Assert.AreEqual(BoundE16.v, buffer.Extract<BoundE16>()); Assert.AreEqual(BoundEU16.v, buffer.Extract<BoundEU16>());
            Assert.AreEqual(BoundE32.v, buffer.Extract<BoundE32>()); Assert.AreEqual(BoundEU32.v, buffer.Extract<BoundEU32>());
            Assert.AreEqual(BoundE64.v, buffer.Extract<BoundE64>()); Assert.AreEqual(BoundEU64.v, buffer.Extract<BoundEU64>());
            Assert.AreEqual(0, buffer.Count);

            // 2) struct (reflection), class (generated or reflection) : the same bytes as the 8 enums
            var s = new BoundEnumStruct { a = BoundE8.v, b = BoundEU8.v, c = BoundE16.v, d = BoundEU16.v, e = BoundE32.v, f = BoundEU32.v, g = BoundE64.v, h = BoundEU64.v };
            CollectionAssert.AreEqual(cpp_enum_bytes, Serialize(s), "struct");
            Assert.AreEqual(s, new CGDK.buffer(cpp_enum_bytes, 0, cpp_enum_bytes.Length).Extract<BoundEnumStruct>());

            var g = new BoundEnumGenerated { a = BoundE8.v, b = BoundEU8.v, c = BoundE16.v, d = BoundEU16.v, e = BoundE32.v, f = BoundEU32.v, g = BoundE64.v, h = BoundEU64.v };
            CollectionAssert.AreEqual(cpp_enum_bytes, Serialize(g), "generated class");
            var g2 = new CGDK.buffer(cpp_enum_bytes, 0, cpp_enum_bytes.Length).Extract<BoundEnumGenerated>();
            Assert.IsTrue(g2.a == BoundE8.v && g2.b == BoundEU8.v && g2.c == BoundE16.v && g2.d == BoundEU16.v && g2.e == BoundE32.v && g2.f == BoundEU32.v && g2.g == BoundE64.v && g2.h == BoundEU64.v);

            // 3) reflection class : object serializers of the enum members (InvalidCastException before for non-int enums)
            var r = new BoundEnumReflection { a = BoundE8.v, b = BoundEU8.v, c = BoundE16.v, d = BoundEU16.v, e = BoundE32.v, f = BoundEU32.v, g = BoundE64.v, h = BoundEU64.v,
                list = new List<BoundEU8> { BoundEU8.v, 0 }, map = new Dictionary<BoundEU16, BoundE64> { { BoundEU16.v, BoundE64.v } } };
            var bytes_r = Serialize(r);
            CollectionAssert.AreEqual(cpp_enum_bytes, bytes_r.Take(cpp_enum_bytes.Length).ToArray(), "reflection class");
            Assert.AreEqual(cpp_enum_bytes.Length + 4 + 2 + 4 + 2 + 8, bytes_r.Length);
            var r2 = new CGDK.buffer(bytes_r, 0, bytes_r.Length).Extract<BoundEnumReflection>();
            Assert.IsTrue(r2.a == BoundE8.v && r2.b == BoundEU8.v && r2.c == BoundE16.v && r2.d == BoundEU16.v && r2.e == BoundE32.v && r2.f == BoundEU32.v && r2.g == BoundE64.v && r2.h == BoundEU64.v);
            CollectionAssert.AreEqual(r.list, r2.list);
            Assert.AreEqual(BoundE64.v, r2.map[BoundEU16.v]);
        }

        // - truncated data : must throw and leave the buffer unchanged (generated deserialize checks the remaining size)
        private static void CheckTruncated<T>(string _name, T _value)
        {
            var bytes = Serialize(_value);
            for (int length = 1; length < bytes.Length; ++length)
            {
                var data = new byte[length + 2];
                Array.Copy(bytes, 0, data, 1, length);
                var buffer = new CGDK.buffer(data, 1, length);
                var exception = AssertThrowsAny(() => buffer.Extract<T>());
                Assert.IsNotInstanceOfType(exception, typeof(AssertFailedException), $"{_name} : {length}");
                Assert.AreEqual(1, buffer.Offset, $"{_name} : offset changed ({length})");
                Assert.AreEqual(length, buffer.Count, $"{_name} : count changed ({length})");
            }
        }

        [TestMethod]
        public void ExtractTruncatedThrowsAndKeepsState()
        {
            InitializeGenerator();

            var generated_struct = new BoundGeneratedStruct { I = 1, S = "s", L = new List<int> { 1, 2, 3 }, U = 99, M = new Dictionary<string, int> { { "a", 1 } }, T = 5 };
            CheckTruncated("class (generated)", new BoundGeneratedClass { Id = 1, Name = "n", Tags = new List<string> { "t" }, Pairs = new Dictionary<int, string> { { 1, "p" } }, Inner = generated_struct, Raw = new byte[] { 1, 2 }, D = 1.5 });
            CheckTruncated("struct (generated)", generated_struct);
            CheckTruncated("enums (generated)", new BoundEnumGenerated { a = BoundE8.v, b = BoundEU8.v, c = BoundE16.v, d = BoundEU16.v, e = BoundE32.v, f = BoundEU32.v, g = BoundE64.v, h = BoundEU64.v });
            CheckTruncated("List<string>", new List<string> { "abc", "" });
            CheckTruncated("Dictionary<string,List<int>>", new Dictionary<string, List<int>> { { "x", new List<int> { 1, 2 } } });
            CheckTruncated("int[]", new[] { 1, 2, 3 });
        }
        [TestMethod]
        public void CustomSerializerIsSizeChecked()
        {
            // - a custom serializer that writes without checking the bound : wrapped by a size check (its ProcessGetSizeOf) when registered
            CGDK.BufferSerializer.Custom.RegisterSerializer<BoundCustom>(new BoundCustomSerializer());
            CGDK.BufferSerializer.Custom.RegisterSerializer<BoundCustom>(new BoundCustomObjectSerializer());

            var buffer = new CGDK.buffer(new byte[8], 0, 0);
            Assert.ThrowsException<OverflowException>(() => buffer.Append(new BoundCustom { Value = 1 }));
            Assert.AreEqual(0, buffer.Count);

            // - nested in a container
            var buffer_list = new CGDK.buffer(new byte[4 + 16 + 8], 0, 0);
            Assert.ThrowsException<OverflowException>(() => buffer_list.Append(new List<BoundCustom> { new BoundCustom { Value = 1 }, new BoundCustom { Value = 2 } }));
            Assert.AreEqual(0, buffer_list.Count);

            var buffer_ok = new CGDK.buffer(new byte[16], 0, 0);
            buffer_ok.Append(new BoundCustom { Value = 5 });
            Assert.AreEqual(16, buffer_ok.Count);
            Assert.AreEqual(5, buffer_ok.Extract<BoundCustom>().Value);
        }
    }
}
