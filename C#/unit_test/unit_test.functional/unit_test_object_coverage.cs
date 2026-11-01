using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CGDBuffer_CSharp_UnitTest
{
    [TestClass]
    public class ObjectSerializerCoverageTests
    {
        public static IEnumerable<object[]> Cases()
        {
            object[] values = { (sbyte)-7,(byte)250,(short)-1234,(ushort)60000,-123456,4000000000u,-1234567890123L,123456789012345UL,1.25f,-0.125,'한',"A\0Z",new DateTime(638000000001234567),
                new Vector2(1,2),new Vector3(1,2,3),new Vector4(1,2,3,4),new Quaternion(1,2,3,4),new Plane(1,2,3,4),new Matrix3x2(1,2,3,4,5,6),new Matrix4x4(1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16),
                new int[]{1,-2,3},new string[]{"","A\0Z","한"},new List<int>{1,-2,3},new List<string>{"","A\0Z","한"},
                new Dictionary<int,int>{{1,2},{3,4}},new Dictionary<int,string>{{1,"one"},{2,"한"}},new Dictionary<string,int>{{"one",1},{"한",2}},
                new Dictionary<string,string>{{"one","A\0Z"}},new Dictionary<int,List<int>>{{1,new List<int>{2,3}}},
                new Dictionary<string,List<string>>{{"a",new List<string>{"A","한"}}},new Dictionary<int,Dictionary<int,string>>{{1,new Dictionary<int,string>{{2,"two"}}}},
                new SortedDictionary<int,string>{{1,"one"}},new List<List<int>>{new List<int>{1,2},new List<int>()},new List<int[]>{new[]{1,2},new int[0]},
                new Child[]{new Child{Id=7,Name="child"}},new List<Child>{new Child{Id=7,Name="child"}},new Dictionary<int,Child>{{1,new Child{Id=7,Name="child"}}}
            };
#if BUFFER_FRAMEWORK
            values=values.Where(v => v.GetType().Namespace != "System.Numerics").ToArray();
#endif
            foreach(var value in values) yield return new object[]{value.GetType(),value};
            foreach(var value in values.Take(11))
            {
                var type=value.GetType();
                var array=Array.CreateInstance(type,2);array.SetValue(value,0);array.SetValue(value,1);yield return new object[]{array.GetType(),array};
                var list=(IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(type));list.Add(value);list.Add(value);yield return new object[]{list.GetType(),list};
                var nested=(IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(list.GetType()));nested.Add(list);yield return new object[]{nested.GetType(),nested};
                var listMap=(IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(int),list.GetType()));listMap.Add(1,list);yield return new object[]{listMap.GetType(),listMap};
                var keys=(IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(type,typeof(int)));keys.Add(value,7);yield return new object[]{keys.GetType(),keys};
                var items=(IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string),type));items.Add("key",value);yield return new object[]{items.GetType(),items};
            }

            foreach(var type in new[]{typeof(string),typeof(int[]),typeof(string[]),typeof(List<int>),typeof(List<string>),typeof(Dictionary<int,int>),typeof(Dictionary<int,string>),typeof(Dictionary<string,string>)})
                yield return new object[]{type,null};
            foreach(var value in values.Take(11))
            {
                var map=(IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(Child),value.GetType()));
                map.Add(new Child{Id=7,Name="key"},value);yield return new object[]{map.GetType(),map};
            }
            // Exercise nested collection selection and null/empty contracts for every shape.
            foreach(var value in values.Take(12))
            {
                var type=value.GetType();
                var map=(IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(int),type));
                map.Add(3,value);yield return new object[]{map.GetType(),map};
                var list=(IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(type));list.Add(value);
                var array=Array.CreateInstance(list.GetType(),1);array.SetValue(list,0);yield return new object[]{array.GetType(),array};
            }
            object[] nestedValues={new Child{Id=8,Name="nested"},new List<Child>{new Child{Id=9,Name="item"}},new Dictionary<string,int>{{"x",5}},new List<string>{"x"}};
            foreach(var value in nestedValues)
            {
                var array=Array.CreateInstance(value.GetType(),1);array.SetValue(value,0);yield return new object[]{array.GetType(),array};
                var list=(IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(value.GetType()));list.Add(value);yield return new object[]{list.GetType(),list};
                foreach(var keyType in new[]{typeof(int),typeof(string),typeof(Child)})
                {
                    var map=(IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(keyType,value.GetType()));
                    object key=keyType==typeof(int)?(object)3:keyType==typeof(string)?"key":new Child{Id=3,Name="key"};
                    map.Add(key,value);yield return new object[]{map.GetType(),map};
                }
            }
            foreach(var value in values.Where(v=>v is ICollection))
            {
                var type=value.GetType();yield return new object[]{type,null};
                yield return new object[]{type,type.IsArray?Array.CreateInstance(type.GetElementType(),0):Activator.CreateInstance(type)};
            }
            // Jagged arrays take the general array codec; list arrays use List<T> codecs.
            yield return new object[]{typeof(int[][]),new[]{new[]{1,-2},Array.Empty<int>()}};
            yield return new object[]{typeof(List<int>[]),null};
            yield return new object[]{typeof(List<int>[]),Array.Empty<List<int>>()};
            yield return new object[]{typeof(CGDK.buffer),new CGDK.buffer(0)};
            yield return new object[]{typeof(CGDK.buffer),default(CGDK.buffer)};
            var inner=new CGDK.buffer(16);inner.Append(11);inner.Append(73);inner.Extract<int>();yield return new object[]{typeof(CGDK.buffer),inner};
        }

        [CGDK.Attribute.Serializable]
        public class Child
        {
            [CGDK.Attribute.Field] public int Id;
            [CGDK.Attribute.Field] public string Name = "";
            public override bool Equals(object other) { var child=other as Child;return child!=null && child.Id==Id && child.Name==Name; }
            public override int GetHashCode() { return unchecked(Id*397 ^ (Name==null?0:Name.GetHashCode())); }
        }

        [DataTestMethod]
        [DynamicData(nameof(Cases), DynamicDataSourceType.Method)]
        public unsafe void ReflectionObjectSerializerRoundTrip(Type type, object value)
        {
            // The reflection fallback uses this factory for annotated class fields.
            // Resolve the real factory, then verify its size/write/read contract with distinct values.
            var builder=typeof(CGDK.buffer).Assembly.GetType("CGDK.BufferSerializer.Builder");
            var factory=builder.GetMethod("ProcessGetSerializer_object",BindingFlags.Static|BindingFlags.NonPublic);
            var codec=(CGDK.BufferSerializer.IBase<object>)factory.Invoke(null,new object[]{type});
            int size=codec.ProcessGetSizeOf(value);Assert.IsTrue(size>=0);
            var bytes=new byte[size];object actual;
            fixed(byte* pointer=bytes)
            {
                long start=(long)pointer,write=start;
                codec.ProcessAppend(ref write,start+size,value);Assert.AreEqual((long)size,write-start,"write size");
                long read=start;int remaining=size;actual=codec.ProcessExtract(ref read,ref remaining);
                Assert.AreEqual(0,remaining,"read remaining");Assert.AreEqual((long)size,read-start,"read size");
            }
            EqualValue(value,actual);
        }

        public static IEnumerable<object[]> TypedCases()
        {
            foreach(var item in Cases())
            {
                var type=(Type)item[0];
                if(type.IsGenericType && type.GetGenericTypeDefinition()==typeof(SortedDictionary<,>)) continue;
                yield return item;
            }
        }

        [DataTestMethod]
        [DynamicData(nameof(TypedCases), DynamicDataSourceType.Method)]
        public void TypedSerializerRoundTrip(Type type,object value)
        {
            var method=typeof(ObjectSerializerCoverageTests).GetMethod(nameof(TypedRoundTrip),BindingFlags.Static|BindingFlags.NonPublic);
            method.MakeGenericMethod(type).Invoke(null,new object[]{value});
        }

        private static void TypedRoundTrip<T>(object value)
        {
            var source=(T)value;
            int size=CGDK.buffer.GetSizeOf(source);
            var buffer=new CGDK.buffer(size);
            buffer.Append<T>(source);
            Assert.AreEqual(size,buffer.Count);
            var actual=buffer.Extract<T>();
            Assert.AreEqual(0,buffer.Count);
            EqualValue(value,actual);
        }

        private static void EqualValue(object expected,object actual)
        {
            if(expected==null){Assert.IsNull(actual);return;}
            Assert.IsNotNull(actual);Assert.AreEqual(expected.GetType(),actual.GetType());
            if(expected is CGDK.buffer)
            {
                var a=(CGDK.buffer)expected;var b=(CGDK.buffer)actual;
                CollectionAssert.AreEqual((a.Data??Array.Empty<byte>()).Skip(a.Offset).Take(a.Count).ToArray(),(b.Data??Array.Empty<byte>()).Skip(b.Offset).Take(b.Count).ToArray());return;
            }
            if(expected is Child){var a=(Child)expected;var b=(Child)actual;Assert.AreEqual(a.Id,b.Id);Assert.AreEqual(a.Name,b.Name);return;}
            if(expected is IDictionary)
            {
                var a=(IDictionary)expected;var b=(IDictionary)actual;Assert.AreEqual(a.Count,b.Count);
                foreach(DictionaryEntry entry in a){Assert.IsTrue(b.Contains(entry.Key));EqualValue(entry.Value,b[entry.Key]);}return;
            }
            if(expected is IEnumerable && !(expected is string))
            {
                var a=((IEnumerable)expected).Cast<object>().ToArray();var b=((IEnumerable)actual).Cast<object>().ToArray();Assert.AreEqual(a.Length,b.Length);
                for(int i=0;i<a.Length;++i)EqualValue(a[i],b[i]);return;
            }
            Assert.AreEqual(expected,actual);
        }
    }
}
