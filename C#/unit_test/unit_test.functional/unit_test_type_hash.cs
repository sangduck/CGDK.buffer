using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CGDBuffer_CSharp_UnitTest
{
    // C++ counterparts : see the comment of each reference value below
    public enum TypeHashWireKind : int { Value = 7 }
    public enum TypeHashSmallKind : byte { A = 1 }
    public enum TypeHashLongKind : long { A = 1 }
    public enum TypeHashSByteKind : sbyte { A = 1 }
    public enum TypeHashUShortKind : ushort { A = 1 }
    public enum TypeHashUIntKind : uint { A = 1 }
    public enum TypeHashULongKind : ulong { A = 1 }
    public enum TypeHashShortKind : short { A = 1 }

    // - structs without [Serializable] : the reflection struct serializer (public fields)
    public struct TypeHashWireRecord { public int Id; public string Name; public int[] Values; }
    public struct TypeHashOuter { public TypeHashWireRecord Rec; public double D; public TypeHashWireKind Kind; }

    [CGDK.Attribute.Serializable]
    public class TypeHashMessage
    {
        [CGDK.Attribute.Field] public int Id;
        [CGDK.Attribute.Field] public string Name = "";
        [CGDK.Attribute.Field] public List<string> Tags = new List<string>();
        [CGDK.Attribute.Field] public Dictionary<int, string> Pairs = new Dictionary<int, string>();
        public int NotSerialized;
    }

    [CGDK.Attribute.Serializable]
    public class TypeHashBase
    {
        [CGDK.Attribute.Field] public int BaseValue;
        [CGDK.Attribute.Field] public string BaseName = "";
    }
    [CGDK.Attribute.Serializable]
    public class TypeHashDerived : TypeHashBase
    {
        [CGDK.Attribute.Field] public double Own;
    }

    [CGDK.Attribute.Serializable]
    public class TypeHashHolder
    {
        [CGDK.Attribute.Field] public TypeHashMessage Msg = new TypeHashMessage();
        [CGDK.Attribute.Field] public TypeHashWireRecord Rec;
        [CGDK.Attribute.Field] public CGDK.buffer Buf;
    }

    // - recursive types
    [CGDK.Attribute.Serializable]
    public class TypeHashNode
    {
        [CGDK.Attribute.Field] public int Value;
        [CGDK.Attribute.Field] public TypeHashNode Next;
        [CGDK.Attribute.Field] public List<TypeHashNode> Children = new List<TypeHashNode>();
    }
    [CGDK.Attribute.Serializable]
    public class TypeHashTreeA
    {
        [CGDK.Attribute.Field] public TypeHashTreeB B = new TypeHashTreeB();
    }
    [CGDK.Attribute.Serializable]
    public class TypeHashTreeB
    {
        [CGDK.Attribute.Field] public int X;
        [CGDK.Attribute.Field] public TypeHashTreeA A;
    }

    // - the generated serializer and the reflection serializer write different members
    [CGDK.Attribute.Serializable]
    public class TypeHashPropertyClass
    {
        [CGDK.Attribute.Field] public int Id { get; set; }
        [CGDK.Attribute.Field] public string Name = "";
    }
    [CGDK.Attribute.Serializable]
    public struct TypeHashPropertyStruct
    {
        public int A;
        public string B { get; set; }
    }

    // - all kinds of members (generated serializer == reflection serializer)
    [CGDK.Attribute.Serializable]
    public struct TypeHashAllStruct
    {
        public int I; public string S; public double[] D; public Dictionary<short, ulong> M; public TypeHashOuter O;
        public Vector2 V2; public Quaternion Q; public TypeHashSmallKind K; public CGDK.buffer Buf;
    }
    [CGDK.Attribute.Serializable]
    public class TypeHashAllKinds
    {
        [CGDK.Attribute.Field] public sbyte A1; [CGDK.Attribute.Field] public byte A2; [CGDK.Attribute.Field] public short A3; [CGDK.Attribute.Field] public ushort A4;
        [CGDK.Attribute.Field] public int A5; [CGDK.Attribute.Field] public uint A6; [CGDK.Attribute.Field] public long A7; [CGDK.Attribute.Field] public ulong A8;
        [CGDK.Attribute.Field] public float A9; [CGDK.Attribute.Field] public double A10; [CGDK.Attribute.Field] public char A11; [CGDK.Attribute.Field] public string A12 = "";
        [CGDK.Attribute.Field] public int[] B1 = new int[0];
        [CGDK.Attribute.Field] public List<string> B2 = new List<string>();
        [CGDK.Attribute.Field] public List<int[]> B3 = new List<int[]>();
        [CGDK.Attribute.Field] public Dictionary<int, string> B4 = new Dictionary<int, string>();
        [CGDK.Attribute.Field] public Dictionary<string, List<string>> B5 = new Dictionary<string, List<string>>();
        [CGDK.Attribute.Field] public CGDK.buffer B6;
        [CGDK.Attribute.Field] public TypeHashWireKind B7;
        [CGDK.Attribute.Field] public TypeHashSmallKind B8;
        [CGDK.Attribute.Field] public TypeHashWireRecord B9;
        [CGDK.Attribute.Field] public DateTime B10;
        [CGDK.Attribute.Field] public Vector3 B11;
        [CGDK.Attribute.Field] public Matrix4x4 B12;
        [CGDK.Attribute.Field] public TypeHashMessage B13 = new TypeHashMessage();
        [CGDK.Attribute.Field] public List<TypeHashMessage> B14 = new List<TypeHashMessage>();
        [CGDK.Attribute.Field] public byte[] B15 = new byte[0];
        [CGDK.Attribute.Field] public char[] B16 = new char[0];
        [CGDK.Attribute.Field] public Dictionary<int, TypeHashMessage> B17 = new Dictionary<int, TypeHashMessage>();
        [CGDK.Attribute.Field] public TypeHashLongKind B18;
        [CGDK.Attribute.Field] public TypeHashAllStruct B19;
    }

    public class TypeHashCustom { public int Value; }
    public class TypeHashCustomUnregistered { public int Value; }

    [TestClass]
    public class TypeHashTests
    {
        // reference values : printed by CGDK::get_type_hash_of<T, uint64_t>() / get_type_hash_of<T>()
        //                    of the C++ headers (MSVC 2022 x64, /std:c++20)
        private static readonly (Type type, ulong hash64, uint hash32, string cpp)[] references =
        {
            // - primitive
            (typeof(sbyte),     0x4bf535dc02ea86ceUL, 0x491fb312U, "int8_t"),
            (typeof(byte),      0x76cbc2517d658e7eUL, 0x0bae4c2fU, "uint8_t"),
            (typeof(short),     0x211bb312eda445daUL, 0xccbff6c8U, "int16_t"),
            (typeof(ushort),    0xc26ee5419280fc9fUL, 0x50ee19deU, "uint16_t"),
            (typeof(int),       0xd0a96afdc3c1fa61UL, 0x1368909cU, "int32_t"),
            (typeof(uint),      0x7e9fb75136b2d7f3UL, 0x482d60a2U, "uint32_t"),
            (typeof(long),      0x080ccb18883c1357UL, 0x8030d84fU, "int64_t"),
            (typeof(ulong),     0x67e18abe9409b1b5UL, 0xf3e83b0bU, "uint64_t"),
            (typeof(float),     0x165879488b1945baUL, 0x9d413cf2U, "float"),
            (typeof(double),    0x33778ca72318d923UL, 0x106f5584U, "double"),
            (typeof(bool),      0x4a3a3a4ba6523826UL, 0xec68026dU, "bool"),
            (typeof(char),      0xb0cf5f457c66a13eUL, 0xcca9fe7bU, "char16_t"),
            // - string (= std::u16string, std::u16string_view, const char16_t*)
            (typeof(string),    0x15e18a4d6db245e7UL, 0x7853cfaaU, "std::u16string"),
            // - sequence (= std::vector, std::list, std::deque, std::set)
            (typeof(int[]),                0xc570a55150940ac8UL, 0x95e4af99U, "std::vector<int32_t>"),
            (typeof(List<int>),            0xc570a55150940ac8UL, 0x95e4af99U, "std::vector<int32_t>"),
            (typeof(IList<int>),           0xc570a55150940ac8UL, 0x95e4af99U, "std::list<int32_t>"),
            (typeof(ICollection<int>),     0xc570a55150940ac8UL, 0x95e4af99U, "std::deque<int32_t>"),
            (typeof(IReadOnlyList<int>),   0xc570a55150940ac8UL, 0x95e4af99U, "std::vector<int32_t>"),
            (typeof(IReadOnlyCollection<int>), 0xc570a55150940ac8UL, 0x95e4af99U, "std::vector<int32_t>"),
            (typeof(HashSet<int>),         0xc570a55150940ac8UL, 0x95e4af99U, "std::set<int32_t>"),
            (typeof(SortedSet<int>),       0xc570a55150940ac8UL, 0x95e4af99U, "std::set<int32_t>"),
            (typeof(ISet<int>),            0xc570a55150940ac8UL, 0x95e4af99U, "std::set<int32_t>"),
            (typeof(byte[]),               0xd952fac7ab8761feUL, 0x72d59b39U, "std::vector<uint8_t>"),
            (typeof(List<byte>),           0xd952fac7ab8761feUL, 0x72d59b39U, "std::vector<uint8_t>"),
            (typeof(char[]),               0x02f6a8263cc693bbUL, 0x3e303b9dU, "std::vector<char16_t>"),
            (typeof(List<char>),           0x02f6a8263cc693bbUL, 0x3e303b9dU, "std::vector<char16_t>"),
            (typeof(double[]),             0xb83239f6b528be6dUL, 0x0d1a879bU, "std::vector<double>"),
            (typeof(List<string>),         0x30b9edadae2d92f2UL, 0x9e947f5fU, "std::vector<std::u16string>"),
            (typeof(string[]),             0x30b9edadae2d92f2UL, 0x9e947f5fU, "std::vector<std::u16string>"),
            (typeof(IList<string>),        0x30b9edadae2d92f2UL, 0x9e947f5fU, "std::vector<std::u16string>"),
            (typeof(List<int[]>),          0x3fbca01c0370158cUL, 0x3cccb590U, "std::vector<std::vector<int32_t>>"),
            (typeof(int[][]),              0x3fbca01c0370158cUL, 0x3cccb590U, "std::vector<std::vector<int32_t>>"),
            (typeof(List<List<int>>),      0x3fbca01c0370158cUL, 0x3cccb590U, "std::vector<std::vector<int32_t>>"),
            (typeof(List<string>[]),       0xf1469a93a4ce34ebUL, 0x5588ae78U, "std::vector<std::vector<std::u16string>>"),
            (typeof(List<CGDK.buffer>),    0xe6488aef1c33b638UL, 0xfa7b3cd7U, "std::vector<shared_buffer>"),
            (typeof(TypeHashWireRecord[]), 0x9f9622e7ff71cf90UL, 0x60e7ed77U, "std::vector<WireRecord>"),
            // - map (= std::map, std::unordered_map)
            (typeof(Dictionary<int, string>),          0xda906051e68734a3UL, 0x3c1754f2U, "std::map<int32_t, std::u16string>"),
            (typeof(IDictionary<int, string>),         0xda906051e68734a3UL, 0x3c1754f2U, "std::unordered_map<int32_t, std::u16string>"),
            (typeof(IReadOnlyDictionary<int, string>), 0xda906051e68734a3UL, 0x3c1754f2U, "std::map<int32_t, std::u16string>"),
            (typeof(SortedDictionary<int, string>),    0xda906051e68734a3UL, 0x3c1754f2U, "std::map<int32_t, std::u16string>"),
            (typeof(SortedList<int, string>),          0xda906051e68734a3UL, 0x3c1754f2U, "std::map<int32_t, std::u16string>"),
            (typeof(Dictionary<string, List<string>>), 0xb505c83429f47b3bUL, 0x9cf1b30fU, "std::map<std::u16string, std::vector<std::u16string>>"),
            (typeof(Dictionary<string, int>),          0x21ca4ff4af1011c3UL, 0x8eda5e37U, "std::map<std::u16string, int32_t>"),
            (typeof(Dictionary<int, Dictionary<int, string>>), 0x6fb30560954ddba5UL, 0xfafedec5U, "std::map<int32_t, std::map<int32_t, std::u16string>>"),
            (typeof(Dictionary<int, List<string>>),    0x589717676f1abf9dUL, 0x378da8faU, "std::map<int32_t, std::vector<std::u16string>>"),
            // - buffer
            (typeof(CGDK.buffer),        0x043981e6ba3c99b4UL, 0xbe051852U, "CGDK::shared_buffer"),
            // - enum
            (typeof(TypeHashWireKind),   0xf5a783b7cb21c27cUL, 0x3e8641cbU, "enum class WireKind : int32_t"),
            (typeof(TypeHashSmallKind),  0x4b72c3719c76bbe5UL, 0xd7047894U, "enum class SmallKind : uint8_t"),
            (typeof(TypeHashLongKind),   0xce4c12a0b98582fcUL, 0x77c9905cU, "enum class LongKind : int64_t"),
            (typeof(TypeHashSByteKind),  0x874dea2ff05f5da0UL, 0x7712b78fU, "enum class SByteKind : int8_t"),
            (typeof(TypeHashUShortKind), 0x2b930536ccd0ec64UL, 0xe743e952U, "enum class UShortKind : uint16_t"),
            (typeof(TypeHashUIntKind),   0x27721d1d9bebb61eUL, 0xbc99ab03U, "enum class UIntKind : uint32_t"),
            (typeof(TypeHashULongKind),  0x10387bb65492c705UL, 0x44aabcb3U, "enum class ULongKind : uint64_t"),
            (typeof(TypeHashShortKind),  0x5b4b1b03b16bc25fUL, 0xea20d95cU, "enum class ShortKind : int16_t"),
            // - struct (ENABLE_STRUCT_SERIALIZABLE)
            (typeof(TypeHashWireRecord), 0x2355cf066ffa3e23UL, 0x4caff125U, "struct WireRecord { int32_t; std::u16string; std::vector<int32_t>; }"),
            (typeof(TypeHashOuter),      0xddc7fbf6d1dfbaacUL, 0x0c18415aU, "struct Outer { WireRecord; double; WireKind; }"),
            (typeof(TypeHashAllStruct),  0x1229262be7f8f7cdUL, 0xf5d1d1e6U, "struct AllStruct { int32_t; u16string; vector<double>; map<int16_t,uint64_t>; Outer; vec2; vec4; SmallKind; shared_buffer; }"),
            // - raw (memcpy-able)
            (typeof(DateTime),           0x952d75994ce81c44UL, 0xd9c569ddU, "std::chrono::system_clock::time_point"),
            (typeof(Vector2),            0x952d75994ce81c44UL, 0xd9c569ddU, "struct { float x, y; }"),
            (typeof(Vector3),            0x6a3f5afadc916a6cUL, 0xb6ae3096U, "struct { float x, y, z; }"),
            (typeof(Vector4),            0x29fac4e93591d81eUL, 0x1c6b1cf7U, "struct { float x, y, z, w; }"),
            (typeof(Quaternion),         0x29fac4e93591d81eUL, 0x1c6b1cf7U, "struct { float x, y, z, w; }"),
            (typeof(Plane),              0x29fac4e93591d81eUL, 0x1c6b1cf7U, "struct { float x, y, z, w; }"),
            (typeof(Matrix3x2),          0xdc54d820334f37c1UL, 0xef1befe1U, "struct { float m[6]; }"),
            (typeof(Matrix4x4),          0xc4839e50a4f7af2dUL, 0x6074317dU, "struct { float m[16]; }"),
            // - class (Ibuffer_serializable + DEFINE_BUFFER_SERIALIZE)
            (typeof(TypeHashMessage),    0xe0496124022046e6UL, 0xe26927c2U, "Message (int32_t, std::u16string, std::vector<std::u16string>, std::map<int32_t, std::u16string>)"),
            (typeof(TypeHashHolder),     0x6982448663b9481eUL, 0x0a3b0c98U, "Holder (Message, WireRecord, shared_buffer)"),
            (typeof(TypeHashAllKinds),   0x51e5b81c854d2be6UL, 0xd4a893faU, "AllKinds (31 members)"),
            (typeof(List<TypeHashMessage>), 0xafc4dfe0585ca4d3UL, 0xf7987b33U, "std::vector<Message>"),
            // - recursion (pointer to a class being hashed)
            (typeof(TypeHashNode),       0x2ea664c3bb599c84UL, 0x95fff847U, "Node (int32_t, std::shared_ptr<Node>, std::vector<std::shared_ptr<Node>>)"),
            (typeof(TypeHashTreeA),      0x85031162dd6740c5UL, 0x586451a7U, "TreeA (TreeB{int32_t, std::shared_ptr<TreeA>})"),
            (typeof(List<TypeHashNode>), 0x754d994bf86bee9aUL, 0x8d2677d1U, "std::vector<Node>"),
            (typeof(Dictionary<int, TypeHashNode>), 0x2d209dcf28967610UL, 0x05b6ebdfU, "std::map<int32_t, Node>"),
        };

        // - the generated serializer and the reflection serializer write different members.
        //   the hash follows the serializer in use (generated : after CGDK.BufferSerializer.Generator.Initialize())
        private static readonly (Type type, ulong generated64, uint generated32, string cpp_generated, ulong reflection64, uint reflection32, string cpp_reflection)[] references_divergent =
        {
            (typeof(TypeHashDerived), 0xa3a0cd159480c095UL, 0x37200d80U, "DEFINE_BUFFER_SERIALIZE(double) - own members only",
                                      0x0d844326259cf8d3UL, 0x2818bbf5U, "DEFINE_BUFFER_SERIALIZE(int32_t, std::u16string, double) - base members first"),
            (typeof(TypeHashPropertyClass), 0x0cba27e45663a2cdUL, 0x5ad98529U, "DEFINE_BUFFER_SERIALIZE(int32_t, std::u16string) - [Field] property included",
                                      0x686189746d0ac216UL, 0x056b4b62U, "DEFINE_BUFFER_SERIALIZE(std::u16string) - fields only"),
            (typeof(TypeHashPropertyStruct), 0x6e5e1cbd5423d1bcUL, 0x3a7dcd01U, "struct { int32_t; std::u16string; } - property included",
                                      0xcc570a36c3fc6d2eUL, 0x0fab6718U, "struct { int32_t; } - fields only"),
        };

        // - CGDK.BufferSerializer.Generator.Initialize() (only when the source generator is used)
        private static bool InitializeGenerator()
        {
            var type_generator = typeof(TypeHashTests).Assembly.GetType("CGDK.BufferSerializer.Generator");
            if (type_generator == null)
                return false;

            var method = type_generator.GetMethod("Initialize", BindingFlags.Public | BindingFlags.Static);
            if (method == null)
                return false;

            method.Invoke(null, null);
            return true;
        }

        private static ulong Fold(ulong _hash) { return (uint)(_hash ^ (_hash >> 32)); }

        [TestMethod]
        public void TypeHashMatchesCpp()
        {
            InitializeGenerator();

            foreach (var (type, hash64, hash32, cpp) in references)
            {
                Assert.AreEqual(hash64, CGDK.BufferSerializer.TypeHash.Get64(type), $"64 bits : {type} <-> {cpp}");
                Assert.AreEqual(hash32, CGDK.BufferSerializer.TypeHash.Get(type), $"32 bits : {type} <-> {cpp}");
                Assert.AreEqual(hash64, CGDK.BufferSerializer.TypeHash.Calculate64(type, true), $"runtime (generated layout) : {type} <-> {cpp}");
                Assert.AreEqual(hash64, CGDK.BufferSerializer.TypeHash.Calculate64(type, false), $"runtime (reflection) : {type} <-> {cpp}");
                Assert.AreEqual((ulong)hash32, Fold(hash64), $"fold : {type}");
            }
        }

        [TestMethod]
        public void TypeHashFollowsSerializerInUse()
        {
            var generated = InitializeGenerator();

            foreach (var (type, generated64, generated32, cpp_generated, reflection64, reflection32, cpp_reflection) in references_divergent)
            {
                Assert.AreEqual(reflection64, CGDK.BufferSerializer.TypeHash.Calculate64(type, false), $"reflection : {type} <-> {cpp_reflection}");
                Assert.AreEqual(generated ? generated64 : reflection64, CGDK.BufferSerializer.TypeHash.Get64(type), $"in use : {type}");
                Assert.AreEqual(generated ? generated32 : reflection32, CGDK.BufferSerializer.TypeHash.Get(type), $"in use (32) : {type}");
                Assert.AreEqual(generated ? generated64 : reflection64, CGDK.BufferSerializer.TypeHash.Calculate64(type, true), $"runtime (generated layout) : {type} <-> {cpp_generated}");
            }
        }

        [TestMethod]
        public void TypeHashGeneratedConstantsMatchRuntime()
        {
            if (InitializeGenerator() == false)
            {
                Assert.Inconclusive("CGDK.buffer.Generator is not used by this project.");
                return;
            }

            // - generated serializers : '<name>_serializer : IBase<T>' with 'TYPE_HASH64'/'TYPE_HASH' constants
            int count = 0;
            var types_checked = new HashSet<Type>();
            foreach (var iter in typeof(TypeHashTests).Assembly.GetTypes())
            {
                var field64 = iter.GetField("TYPE_HASH64", BindingFlags.Public | BindingFlags.Static);
                var field32 = iter.GetField("TYPE_HASH", BindingFlags.Public | BindingFlags.Static);
                if (field64 == null || field32 == null || field64.IsLiteral == false)
                    continue;

                var type_target = iter.GetInterfaces().Where(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(CGDK.BufferSerializer.IBase<>)).Select(x => x.GetGenericArguments()[0]).Single();
                var hash64 = (ulong)field64.GetRawConstantValue();
                var hash32 = (uint)field32.GetRawConstantValue();

                // check) compile time (Roslyn) == runtime (generated member list) == runtime cache
                Assert.AreEqual(CGDK.BufferSerializer.TypeHash.Calculate64(type_target, true), hash64, $"generator vs runtime : {type_target}");
                Assert.AreEqual(CGDK.BufferSerializer.TypeHash.Get64(type_target), hash64, $"generator vs Get64 : {type_target}");
                Assert.AreEqual((ulong)hash32, Fold(hash64), $"32 bits : {type_target}");
                types_checked.Add(type_target);
                ++count;
            }

            // check) every [Serializable] type of this file has a compile time constant
            foreach (var iter in new[] { typeof(TypeHashMessage), typeof(TypeHashBase), typeof(TypeHashDerived), typeof(TypeHashHolder), typeof(TypeHashNode), typeof(TypeHashTreeA), typeof(TypeHashTreeB),
                                         typeof(TypeHashPropertyClass), typeof(TypeHashPropertyStruct), typeof(TypeHashAllStruct), typeof(TypeHashAllKinds) })
                Assert.IsTrue(types_checked.Contains(iter), $"no generated constant : {iter}");

            // check) generic api
            Assert.AreEqual(CGDK.BufferSerializer.TypeHash.Get64(typeof(TypeHashAllKinds)), CGDK.buffer.GetTypeHashOf64<TypeHashAllKinds>());
            Assert.IsTrue(count >= 11);
        }

        [TestMethod]
        public void TypeHashGeneratedEqualsReflectionWhenSameMembers()
        {
            InitializeGenerator();

            // - the generated serializer writes the same members as the reflection serializer -> same hash
            foreach (var iter in new[] { typeof(TypeHashMessage), typeof(TypeHashBase), typeof(TypeHashHolder), typeof(TypeHashNode), typeof(TypeHashTreeA), typeof(TypeHashTreeB), typeof(TypeHashAllStruct), typeof(TypeHashAllKinds) })
            {
                Assert.AreEqual(CGDK.BufferSerializer.TypeHash.Calculate64(iter, false), CGDK.BufferSerializer.TypeHash.Get64(iter), $"{iter}");
                Assert.AreEqual(CGDK.BufferSerializer.TypeHash.Calculate64(iter, false), CGDK.BufferSerializer.TypeHash.Calculate64(iter, true), $"{iter}");
            }
        }

        [TestMethod]
        public void TypeHashEquivalentSpellings()
        {
            InitializeGenerator();

            var groups = new[]
            {
                new[] { typeof(int[]), typeof(List<int>), typeof(IList<int>), typeof(ICollection<int>), typeof(IReadOnlyList<int>), typeof(IReadOnlyCollection<int>), typeof(HashSet<int>), typeof(SortedSet<int>), typeof(ISet<int>) },
                new[] { typeof(string[]), typeof(List<string>), typeof(IList<string>), typeof(IReadOnlyList<string>) },
                new[] { typeof(int[][]), typeof(List<int[]>), typeof(List<List<int>>), typeof(IList<int>[]), typeof(List<IReadOnlyList<int>>) },
                new[] { typeof(Dictionary<int, string>), typeof(IDictionary<int, string>), typeof(IReadOnlyDictionary<int, string>), typeof(SortedDictionary<int, string>), typeof(SortedList<int, string>) },
                new[] { typeof(Dictionary<string, List<string>>), typeof(Dictionary<string, string[]>), typeof(IDictionary<string, IList<string>>) },
                new[] { typeof(Vector4), typeof(Quaternion), typeof(Plane) },
                new[] { typeof(DateTime), typeof(Vector2) },
                new[] { typeof(List<TypeHashMessage>), typeof(TypeHashMessage[]) },
            };

            foreach (var group in groups)
            {
                var hash = CGDK.BufferSerializer.TypeHash.Get64(group[0]);
                foreach (var iter in group)
                    Assert.AreEqual(hash, CGDK.BufferSerializer.TypeHash.Get64(iter), $"{iter} <-> {group[0]}");
            }

            // - different formats
            Assert.AreNotEqual(CGDK.buffer.GetTypeHashOf<int>(), CGDK.buffer.GetTypeHashOf<uint>());
            Assert.AreNotEqual(CGDK.buffer.GetTypeHashOf<int>(), CGDK.buffer.GetTypeHashOf<TypeHashWireKind>());
            Assert.AreNotEqual(CGDK.buffer.GetTypeHashOf<int[]>(), CGDK.buffer.GetTypeHashOf<Dictionary<int, int>>());
            Assert.AreNotEqual(CGDK.buffer.GetTypeHashOf<TypeHashWireRecord>(), CGDK.buffer.GetTypeHashOf<TypeHashOuter>());
        }

        [TestMethod]
        public void TypeHashGenericApi()
        {
            InitializeGenerator();

            for (int i = 0; i < 3; ++i)
            {
                Assert.AreEqual(0xd0a96afdc3c1fa61UL, CGDK.buffer.GetTypeHashOf64<int>());
                Assert.AreEqual(0x1368909cU, CGDK.buffer.GetTypeHashOf<int>());
                Assert.AreEqual(0xe0496124022046e6UL, CGDK.buffer.GetTypeHashOf64<TypeHashMessage>());
                Assert.AreEqual(0xe26927c2U, CGDK.buffer.GetTypeHashOf<TypeHashMessage>());
                Assert.AreEqual(0x754d994bf86bee9aUL, CGDK.BufferSerializer.TypeHash.Get64<List<TypeHashNode>>());
                Assert.AreEqual(CGDK.BufferSerializer.TypeHash.Get64(typeof(TypeHashNode)), CGDK.BufferSerializer.TypeHash.Get64<TypeHashNode>());
            }
        }

        [TestMethod]
        public void TypeHashRejectsUnsupportedTypes()
        {
            Assert.ThrowsException<NotSupportedException>(() => CGDK.BufferSerializer.TypeHash.Get64(typeof(object)));
            Assert.ThrowsException<NotSupportedException>(() => CGDK.BufferSerializer.TypeHash.Get64(typeof(int[,])));
            Assert.ThrowsException<NotSupportedException>(() => CGDK.BufferSerializer.TypeHash.Get64(typeof(int?)));
            Assert.ThrowsException<NotSupportedException>(() => CGDK.BufferSerializer.TypeHash.Get64(typeof(IntPtr)));
            Assert.ThrowsException<NotSupportedException>(() => CGDK.BufferSerializer.TypeHash.Get64(typeof(System.Collections.ArrayList)));
            Assert.ThrowsException<NotSupportedException>(() => CGDK.BufferSerializer.TypeHash.Get64<TypeHashCustomUnregistered>());
            Assert.ThrowsException<ArgumentNullException>(() => CGDK.BufferSerializer.TypeHash.Get64((Type)null));
        }

        [TestMethod]
        public void TypeHashRegisterCustom()
        {
            var hash_int = CGDK.buffer.GetTypeHashOf64<int>();

            // - C++ : template<> class CGDK::serializer_hash<custom_type> { public: template<class... V> static constexpr uint64_t _get_hash() noexcept { return 0x1234; } };
            CGDK.BufferSerializer.TypeHash.Register<TypeHashCustom>(0x1234UL);
            Assert.AreEqual(0xa61c2e50be6be66eUL, CGDK.BufferSerializer.TypeHash.Get64<TypeHashCustom>());
            Assert.AreEqual(0x1877c83eU, CGDK.BufferSerializer.TypeHash.Get<TypeHashCustom>());
            Assert.AreEqual(0xb6793d626c4817e6UL, CGDK.BufferSerializer.TypeHash.Get64<List<TypeHashCustom>>()); // std::vector<custom_type>
            Assert.AreEqual(0xda312a84U, CGDK.BufferSerializer.TypeHash.Get<TypeHashCustom[]>());

            // check) the registration invalidates the caches, but the other values are not changed
            Assert.AreEqual(hash_int, CGDK.buffer.GetTypeHashOf64<int>());
        }

        [TestMethod]
        public void RecursiveTypeThroughGenerator()
        {
            // - the reflection serializer builder recurses endlessly on recursive classes (not changed),
            //   the generated serializer gets the member serializers lazily, so recursive classes work.
            if (InitializeGenerator() == false)
            {
                Assert.Inconclusive("CGDK.buffer.Generator is not used by this project.");
                return;
            }

            var node = new TypeHashNode { Value = 1, Next = new TypeHashNode { Value = 2, Next = new TypeHashNode { Value = 3 } } };
            var size = CGDK.buffer.GetSizeOf(node);

            // - [Value + [Value + [Value + null(-1) + Children] + Children] + Children] : 7 x int32
            Assert.AreEqual(7 * sizeof(int), size);

            var buffer = new CGDK.buffer(256);
            buffer.Append(node);
            Assert.AreEqual(size, buffer.Count);
        }
    }
}
