using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CGDBuffer_CSharp_UnitTest
{
    [TestClass]
    public class BufferRegressionTests
    {
        [DataTestMethod]
        [DataRow(-1, 1)] [DataRow(0, -1)] [DataRow(int.MaxValue, 1)] [DataRow(1, int.MaxValue)] [DataRow(33, 0)]
        public void ConstructorRejectsInvalidRange(int offset, int count)
        {
            Assert.ThrowsException<IndexOutOfRangeException>(() => new CGDK.buffer(new byte[32], offset, count));
        }

        [TestMethod]
        public void ConstructorAllowsEmptyViewAtEnd()
        {
            var b = new CGDK.buffer(new byte[32], 32, 0);
            Assert.AreEqual(0, b.Count);
        }

        [DataTestMethod]
        [DataRow(0)] [DataRow(1)] [DataRow(2)] [DataRow(3)]
        public void TruncatedPrimitiveDoesNotConsumeData(int count)
        {
            var b = new CGDK.buffer(new byte[32], 0, count);
            Assert.ThrowsException<OverflowException>(() => b.Extract<int>());
            Assert.AreEqual(count, b.Count);
            Assert.AreEqual(0, b.Offset);
        }

        [DataTestMethod]
        [DataRow(0)] [DataRow(1)] [DataRow(2)] [DataRow(3)]
        [DataRow(4)] [DataRow(5)] [DataRow(6)] [DataRow(7)]
        public void TruncatedNestedBufferDoesNotConsumeData(int count)
        {
            var b = new CGDK.buffer(new byte[32], 0, count);
            Assert.ThrowsException<OverflowException>(() => b.Extract<CGDK.buffer>());
            Assert.AreEqual(count, b.Count); Assert.AreEqual(0, b.Offset);
        }

        [DataTestMethod]
        [DataRow(-1L)] [DataRow(4294967296L)]
        public void NestedBufferRejectsInvalid64BitLength(long length)
        {
            var bytes = new byte[32]; BitConverter.GetBytes(length).CopyTo(bytes, 0);
            var b = new CGDK.buffer(bytes, 0, 8);
            Assert.ThrowsException<OverflowException>(() => b.Extract<CGDK.buffer>());
            Assert.AreEqual(8, b.Count); Assert.AreEqual(0, b.Offset);
        }

        [TestMethod]
        public void AppendRejectsInsufficientCapacity()
        {
            var bytes = new byte[8];
            var b = new CGDK.buffer(bytes, 5, 0);
            Assert.ThrowsException<OverflowException>(() => b.Append(42));
            Assert.AreEqual(0, b.Count);
            CollectionAssert.AreEqual(new byte[8], bytes);
        }

        [TestMethod]
        public void FrontRejectsReadAcrossLogicalEnd()
        {
            var b = new CGDK.buffer(new byte[32], 0, 4);
            Assert.ThrowsException<OverflowException>(() => b.GetFront<int>(2));
            Assert.ThrowsException<OverflowException>(() => b.GetFront<int>(8));
            Assert.ThrowsException<OverflowException>(() => b.GetFront<int>(-1));
        }

        [TestMethod]
        public void SetFrontRejectsWriteOutsideLogicalRange()
        {
            var bytes = new byte[32];
            var b = new CGDK.buffer(bytes, 0, 4);
            Assert.ThrowsException<OverflowException>(() => b.SetFront(73, 2));
            Assert.ThrowsException<OverflowException>(() => b.SetFront(73, 8));
            CollectionAssert.AreEqual(new byte[32], bytes);
        }

        [TestMethod]
        public void RelativeFrontCursorAfterConsumedHeader()
        {
            var b = new CGDK.buffer(64); b.Append(100); b.Append(200); b.Append(300); b.Extract<int>();
            var cursor = new CGDK.Offset(0);
            Assert.AreEqual(200, b.GetFront<int>(ref cursor));
            Assert.AreEqual(4, cursor.amount);
            Assert.AreEqual(300, b.GetFront<int>(ref cursor));
            Assert.AreEqual(8, cursor.amount);
            Assert.AreEqual(4, b.Offset); Assert.AreEqual(8, b.Count);
            Assert.ThrowsException<OverflowException>(() => b.GetFront<int>(ref cursor));
            Assert.AreEqual(8, cursor.amount);
        }

        [TestMethod]
        public void NestedBufferPreservesViewOffsetAndWireLength()
        {
            var inner = new CGDK.buffer(64); inner.Append(100); inner.Append(200); inner.Extract<int>();
            var outer = new CGDK.buffer(64); outer.Append(inner);
            Assert.AreEqual(12, outer.Count);
            Assert.AreEqual(4L, BitConverter.ToInt64(outer.Data, 0));
            var decoded = outer.Extract<CGDK.buffer>();
            Assert.AreEqual(200, decoded.Extract<int>());
            Assert.AreEqual(0, outer.Count); Assert.AreEqual(4, inner.Offset);
        }

        [TestMethod]
        public void EmptyNestedBufferPreservesNextField()
        {
            var outer = new CGDK.buffer(64); outer.Append(new CGDK.buffer()); outer.Append(73);
            Assert.AreEqual(0, outer.Extract<CGDK.buffer>().Count);
            Assert.AreEqual(73, outer.Extract<int>());
        }

        [TestMethod]
        public void NullAndEmbeddedNullStringsRoundTrip()
        {
            var b = new CGDK.buffer(128);
            b.Append<string>((string)null); b.Append("A\0Z"); b.Append(73);
            Assert.IsNull(b.Extract<string>()); Assert.AreEqual("A\0Z", b.Extract<string>());
            Assert.AreEqual(73, b.Extract<int>()); Assert.AreEqual(0, b.Count);
        }

        [TestMethod]
        public void SetBufferRejectsInvalidRangeWithoutChangingState()
        {
            var b = new CGDK.buffer(32); b.Append(73);
            Assert.ThrowsException<IndexOutOfRangeException>(() => b.SetBuffer(new byte[32], -1, 1));
            Assert.ThrowsException<IndexOutOfRangeException>(() => b.SetBuffer(new byte[32], int.MaxValue, 1));
            Assert.AreEqual(73, b.Extract<int>());
        }

        [TestMethod]
        public void SkipBytesRejectsInvalidAmounts()
        {
            var method = typeof(CGDK.buffer).GetMethods().SingleOrDefault(m => m.Name == "Extract" && !m.IsGenericMethod && m.GetParameters().Length == 1);
            if (method == null) { Assert.Inconclusive("This implementation has no byte-skip API."); return; }
            foreach (int amount in new[] {-1, 8})
            {
                object boxed = new CGDK.buffer(new byte[32], 8, 4);
                Assert.ThrowsException<TargetInvocationException>(() => method.Invoke(boxed, new object[] {amount}));
                var unchanged = (CGDK.buffer)boxed; Assert.AreEqual(8, unchanged.Offset); Assert.AreEqual(4, unchanged.Count);
            }
            object value = new CGDK.buffer(new byte[32], 8, 4);
            method.Invoke(value, new object[] {2});
            var b = (CGDK.buffer)value; Assert.AreEqual(10, b.Offset); Assert.AreEqual(2, b.Count);
        }
    }
}
