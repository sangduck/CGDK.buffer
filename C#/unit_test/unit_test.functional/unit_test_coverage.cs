using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CGDBuffer_CSharp_UnitTest
{
    [TestClass]
    public class BufferCoverageTests
    {
        [TestMethod]
        public void CloneCopiesOnlyIndependentStorageAndPreservesView()
        {
            var b = new CGDK.buffer(64); b.Append(11); b.Append(22); b.Extract<int>();
            var clone = b.Clone();
            Assert.AreEqual(b.Offset, clone.Offset); Assert.AreEqual(b.Count, clone.Count);
            Assert.AreEqual(b.Capacity, clone.Capacity); Assert.AreNotSame(b.Data, clone.Data);
            b.SetFront(33); Assert.AreEqual(22, clone.Extract<int>()); Assert.AreEqual(33,b.Extract<int>());
        }
        [TestMethod]
        public void EmptyCloneAndClearHaveConsistentState()
        {
            var empty = new CGDK.buffer(); var clone = empty.Clone();
            Assert.IsNull(clone.Data); Assert.AreEqual(0,clone.Capacity); Assert.AreEqual(0,clone.RemainedSize);
            Assert.IsNull(empty.Clear());
            var b = new CGDK.buffer(16); var original = b.Data; b.Append(42);
            Assert.AreSame(original,b.Clear()); Assert.IsNull(b.Data); Assert.AreEqual(0,b.Offset); Assert.AreEqual(0,b.Count);
            Assert.IsTrue(b.IsEmpty());
        }
        [TestMethod]
        public void CopyConstructorSharesStorageButNotCursor()
        {
            var b = new CGDK.buffer(32); b.Append(11); b.Append(22);
            var copy = new CGDK.buffer(b); Assert.AreSame(b.Data,copy.Data);
            Assert.AreEqual(11,copy.Extract<int>()); Assert.AreEqual(8,b.Count);
            copy.SetFront(33); Assert.AreEqual(33,b.GetFront<int>(4));
        }
        [TestMethod]
        public void SetBufferOverloadsPreserveSliceAndCapacity()
        {
            var bytes = new byte[32]; BitConverter.GetBytes(73).CopyTo(bytes,8);
            var b = new CGDK.buffer(); b.SetBuffer(bytes,8,4);
            Assert.AreEqual(20,b.RemainedSize); Assert.AreEqual(73,b.Extract<int>());
            b.SetBuffer(bytes,8); Assert.AreEqual(24,b.Count); Assert.AreEqual(73,b.GetFront<int>());
            Assert.ThrowsException<IndexOutOfRangeException>(()=>b.SetBuffer(bytes,-1));
            Assert.ThrowsException<IndexOutOfRangeException>(()=>b.SetBuffer(bytes,33));
        }
        [TestMethod]
        public void ArraySegmentConversionPreservesExactView()
        {
            var bytes=new byte[32]; var b=new CGDK.buffer(bytes,4,8);
            ArraySegment<byte> segment=b; Assert.AreSame(bytes,segment.Array); Assert.AreEqual(4,segment.Offset); Assert.AreEqual(8,segment.Count);
            var restored=(CGDK.buffer)segment; Assert.AreSame(bytes,restored.Data); Assert.AreEqual(4,restored.Offset); Assert.AreEqual(8,restored.Count);
        }
        [TestMethod]
        public void ReassigningArrayOffsetAndCountCreatesValidView()
        {
            var bytes=new byte[16];BitConverter.GetBytes(42).CopyTo(bytes,4);
            var b=new CGDK.buffer();b.Array=bytes;b.Offset=4;b.Count=4;
            Assert.AreEqual(42,b.Extract<int>()); Assert.AreEqual(8,b.RemainedSize);
        }
        [TestMethod]
        public void IntegerOffsetOperatorsRoundTripWithoutMutatingOriginal()
        {
            var b=new CGDK.buffer(32);b.Append(11);b.Append(22);
            var tail=b+4;Assert.AreEqual(22,tail.GetFront<int>());
            var restored=tail-4;Assert.AreEqual(11,restored.GetFront<int>());Assert.AreEqual(8,b.Count);Assert.AreEqual(0,b.Offset);
        }
        [TestMethod]
        public void AppendSkipReservesHeaderForSetFront()
        {
            var b=new CGDK.buffer(8);b.AppendSkip(4);b.Append(73);b.SetFront(8);
            Assert.AreEqual(8,b.Extract<int>());Assert.AreEqual(73,b.Extract<int>());
        }
        [TestMethod]
        public void AppendSkipRejectsCapacityOverflowWithoutChangingState()
        {
            var b=new CGDK.buffer(4);b.AppendSkip(4);
            Assert.ThrowsException<IndexOutOfRangeException>(()=>b.AppendSkip(1));Assert.AreEqual(4,b.Count);
            var empty=new CGDK.buffer();Assert.ThrowsException<NullReferenceException>(()=>empty.AppendSkip(1));
        }
        [TestMethod]
        public void RawBytesAppendUsesSourceSliceWithoutLengthPrefix()
        {
            var b=new CGDK.buffer(8);b.Append(new byte[]{9,1,2,3,8},1,3);
            Assert.AreEqual(3,b.Count);CollectionAssert.AreEqual(new byte[]{1,2,3},b.Data.Take(3).ToArray());
            b.Append(new byte[0],0,0);Assert.AreEqual(3,b.Count);
        }
        [TestMethod]
        public void RawBytesAppendFailurePreservesWrittenBytes()
        {
            var b=new CGDK.buffer(4);b.Append(73);
            Assert.ThrowsException<IndexOutOfRangeException>(()=>b.Append(new byte[]{1},0,1));Assert.AreEqual(73,b.GetFront<int>());
            var empty=new CGDK.buffer();Assert.ThrowsException<NullReferenceException>(()=>empty.Append(new byte[]{1},0,1));
        }
        [TestMethod]
        public void AppendTextOverloadsConcatenateUtf16WithoutPrefix()
        {
            var b=new CGDK.buffer(128);b.AppendText("한");b.AppendText((ICollection<string>)new List<string>{"A",""});b.AppendText("B","\0Z");
            var expected=Encoding.Unicode.GetBytes("한AB\0Z");Assert.AreEqual(expected.Length,b.Count);CollectionAssert.AreEqual(expected,b.Data.Take(b.Count).ToArray());
        }
        [TestMethod]
        public void AppendTextRejectsOverflowWithoutChangingState()
        {
            var b=new CGDK.buffer(2);b.AppendText("A");
            Assert.ThrowsException<IndexOutOfRangeException>(()=>b.AppendText("B"));Assert.AreEqual(2,b.Count);
            var empty=new CGDK.buffer();Assert.ThrowsException<NullReferenceException>(()=>empty.AppendText("A"));
        }
        [TestMethod]
        public void AppendTextChecksBytesWhenOnlyOneByteRemains()
        {
            var b=new CGDK.buffer(3);b.AppendText("A");
            Assert.ThrowsException<IndexOutOfRangeException>(()=>b.AppendText("B"));
            Assert.AreEqual(2,b.Count);
        }
        [TestMethod]
        public void EmptyCollectionsPreserveTrailingField()
        {
            var b=new CGDK.buffer(128);b.Append(new int[0]);b.Append(new List<string>());b.Append(new Dictionary<int,string>());b.Append(73);
            Assert.AreEqual(0,b.Extract<int[]>().Length);Assert.AreEqual(0,b.Extract<List<string>>().Count);Assert.AreEqual(0,b.Extract<Dictionary<int,string>>().Count);Assert.AreEqual(73,b.Extract<int>());
        }
        [TestMethod]
        public void NullCollectionsPreserveTrailingField()
        {
            var b=new CGDK.buffer(128);b.Append<int[]>((int[])null);b.Append<List<int>>((List<int>)null);b.Append<int,string>((Dictionary<int,string>)null);b.Append(73);
            Assert.IsNull(b.Extract<int[]>());Assert.IsNull(b.Extract<List<int>>());Assert.IsNull(b.Extract<Dictionary<int,string>>());Assert.AreEqual(73,b.Extract<int>());
        }
        [TestMethod]
        public void VariableLengthSetFrontLeavesTrailingFieldIntact()
        {
            var b=new CGDK.buffer(128);b.Append("abc");b.Append(73);var count=b.Count;
            b.SetFront("xyz");Assert.AreEqual(count,b.Count);Assert.AreEqual("xyz",b.Extract<string>());Assert.AreEqual(73,b.Extract<int>());
        }
        [TestMethod]
        public void FrontStringUsesRelativeOffsetWithoutConsumingData()
        {
            var b=new CGDK.buffer(128);b.Append(11);b.Append("A\0Z");b.Append(73);b.Extract<int>();
            var cursor=new CGDK.Offset(0);Assert.AreEqual("A\0Z",b.GetFront<string>(ref cursor));Assert.AreEqual(73,b.GetFront<int>(ref cursor));Assert.AreEqual(b.Count,cursor.amount);Assert.AreEqual(4,b.Offset);
        }
        [TestMethod]
        public void DateTimeTicksAndKindContractRoundTrip()
        {
            var source=new DateTime(638000000001234567L,DateTimeKind.Utc);var b=new CGDK.buffer(32);b.Append(source);
            Assert.AreEqual(8,b.Count);var value=b.Extract<DateTime>();Assert.AreEqual(source.Ticks,value.Ticks);Assert.AreEqual(DateTimeKind.Unspecified,value.Kind);
        }
        [CGDK.Attribute.Serializable]
        public class CollectionMessage
        {
            [CGDK.Attribute.Field] public int[] Array;
            [CGDK.Attribute.Field] public List<string> Names;
            [CGDK.Attribute.Field] public Dictionary<int,string> Lookup;
            [CGDK.Attribute.Field] public CGDK.buffer Payload;
        }
        [TestMethod]
        public void SerializableCollectionFieldsRoundTripWithNestedSlice()
        {
            var inner=new CGDK.buffer(16);inner.Append(11);inner.Append(73);inner.Extract<int>();
            var source=new CollectionMessage{Array=new[]{1,2,3},Names=new List<string>{"","A\0Z"},Lookup=new Dictionary<int,string>{{1,"one"}},Payload=inner};
            var b=new CGDK.buffer(CGDK.buffer.GetSizeOf(source));b.Append(source);Assert.AreEqual(0,b.RemainedSize);
            var result=b.Extract<CollectionMessage>();CollectionAssert.AreEqual(source.Array,result.Array,"Array");CollectionAssert.AreEqual(source.Names,result.Names,"Names");Assert.AreEqual("one",result.Lookup[1]);Assert.AreEqual(73,result.Payload.Extract<int>());Assert.AreEqual(0,b.Count);
        }
    }
}
