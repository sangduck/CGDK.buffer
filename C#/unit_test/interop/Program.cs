using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
enum WireKind : int { Value=7 }
[CGDK.Attribute.Serializable]
public struct WireRecord { public int Id; public string Name; public int[] Values; }
class Program
{
    static void Check(bool value) { if (!value) throw new Exception("cross-language value mismatch"); }
    static readonly string Text = "A\0\uD55C\U0001F600";
    static readonly int[] Numbers = {-3,0,42};
    static readonly List<string> Strings = new List<string>{"", "\uD55C", "A\0Z"};
    static readonly Dictionary<int,string> Pairs = new Dictionary<int,string>{{1,"one"},{2,"\uB458"}};
    static int Main(string[] args)
    {
        try {
            if (args.Length != 2) throw new Exception("usage: emit|read file");
            if (!BitConverter.IsLittleEndian) throw new Exception("fixture requires little endian");
            if (args[0] == "emit") {
                var b = new CGDK.buffer(4096);
                b.Append<sbyte>(-8); b.Append<byte>(250); b.Append<short>(-1234); b.Append<ushort>(60000);
                b.Append(-123456); b.Append(4000000000u); b.Append(-1234567890123L); b.Append(123456789012345UL);
                b.Append(1.25f); b.Append(-0.125); b.Append<byte>(1); b.Append('\uD55C');
                b.Append(Text); b.Append(""); b.Append<string>((string)null); b.Append(Numbers); b.Append(Strings); b.Append(Pairs);
                var inner = new CGDK.buffer(16); inner.Append(100); inner.Append(200); inner.Extract<int>(); b.Append(inner); b.Append(WireKind.Value); b.Append(new WireRecord{Id=7,Name="record",Values=Numbers});
                File.WriteAllBytes(args[1], b.Data.Take(b.Count).ToArray()); Console.WriteLine("emitted " + b.Count + " bytes");
            } else {
                var bytes=File.ReadAllBytes(args[1]); var b=new CGDK.buffer(bytes,0,bytes.Length);
                Check(b.Extract<sbyte>() == -8); Check(b.Extract<byte>() == 250);
                Check(b.Extract<short>() == -1234); Check(b.Extract<ushort>() == 60000);
                Check(b.Extract<int>() == -123456); Check(b.Extract<uint>() == 4000000000u);
                Check(b.Extract<long>() == -1234567890123L); Check(b.Extract<ulong>() == 123456789012345UL);
                Check(b.Extract<float>() == 1.25f); Check(b.Extract<double>() == -0.125);
                Check(b.Extract<byte>() == 1); Check(b.Extract<char>() == '\uD55C');
                Check(b.Extract<string>() == Text); Check(b.Extract<string>() == ""); Check(b.Extract<string>() == null);
                Check(b.Extract<int[]>().SequenceEqual(Numbers)); Check(b.Extract<List<string>>().SequenceEqual(Strings));
                var pairs=b.Extract<Dictionary<int,string>>(); Check(pairs.Count==Pairs.Count && Pairs.All(p => pairs[p.Key]==p.Value));
                var inner=b.Extract<CGDK.buffer>(); Check(inner.Extract<int>()==200); Check(inner.Count==0); Check(b.Extract<WireKind>()==WireKind.Value);
                var record=b.Extract<WireRecord>(); Check(record.Id==7 && record.Name=="record" && record.Values.SequenceEqual(Numbers)); Check(b.Count==0);
                Console.WriteLine("C# decoded all fields");
            }
            return 0;
        } catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
