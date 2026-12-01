# CGDK.buffer C# 벤치마크 (BenchmarkDotNet)

CGDK.buffer와 MemoryPack 1.22.0을 같은 데이터로 비교합니다. BenchmarkDotNet 0.15.8, 대상 런타임은 .NET 8과 .NET 10입니다.

기존 `unit_test.performance.*` MSTest 프로젝트(반복 루프 측정)는 그대로 두었습니다. 한 프로세스에서 여러 케이스를 순서대로 돌리면 JIT 상태가 케이스 순서에 따라 달라지므로, 라이브러리 간 비교는 이 프로젝트를 기준으로 합니다. BenchmarkDotNet은 기본적으로 케이스마다 별도 프로세스에서 워밍업 후 측정합니다.

## 실행

이 폴더에서 실행합니다 (.NET 10 SDK와 .NET 8 런타임 필요).

```powershell
dotnet run -c Release -f net8.0 -- --filter *                 # 전체, .NET 8 + .NET 10 ShortRun
dotnet run -c Release -f net8.0 -- --filter *Collection*      # 클래스 하나
dotnet run -c Release -f net8.0 -- --filter *Text* --job default --runtimes net8.0 net10.0   # 정밀 측정
dotnet run -c Release -f net8.0 -- --list flat                # 케이스 목록
dotnet run -c Release -f net8.0 -- --filter * --job Dry --inProcess   # 동작 확인만 (측정 아님)
```

- 옵션이 없으면 .NET 8, .NET 10 두 런타임의 ShortRun(3회 측정)으로 실행합니다. `--job`, `--runtimes`, `--inProcess`를 지정하면 그 설정을 사용합니다.
- 결과는 `BenchmarkDotNet.Artifacts/results/`에 저장됩니다 (`--artifacts <경로>`로 변경 가능).
- 각 클래스의 GlobalSetup에서 CGDK 직렬화 결과를 한 번 역직렬화해 값을 비교합니다. 실패하면 해당 클래스는 실행되지 않습니다.
- 전체를 ShortRun으로 실행하면 277개 케이스 × 2 런타임이라 오래 걸립니다(수십 분). 필요한 클래스만 `--filter`로 고르는 것을 권장합니다.

## 빌드 출력 분리

`projects/buffer.NET/CGDKbuffer.NET.cs`를 이 어셈블리에 직접 컴파일하고, 생성기는 `generator/` 프로젝트가 `projects/CGDK.buffer.Generator/*.cs`를 링크해 별도로 빌드합니다. 그래서 빌드와 실행은 이 폴더의 `bin/`, `obj/`, `generator/bin`, `generator/obj`, `BenchmarkDotNet.Artifacts/`에만 씁니다. `dll\`이나 `projects\*\bin|obj`는 건드리지 않으므로 다른 빌드와 동시에 실행해도 출력이 겹치지 않습니다. 라이브러리 소스는 현재 작업본 그대로 사용합니다.

## 케이스

모든 비교 케이스는 카테고리별로 CGDK가 Baseline(Ratio 1.00)입니다. `ser`는 미리 할당한 버퍼에 직렬화(CGDK: 0 오프셋 버퍼 복사본에 Append, MemoryPack: 재사용 `ArrayBufferWriter`), `de`는 미리 직렬화한 바이트에서 역직렬화합니다.

| 클래스 | 파라미터 | 내용 |
|---|---|---|
| Primitive | - | int, double, 기본형 10개 struct, 중첩 struct, 클래스 복합(int, string, ulong, List<int>, Dictionary<string,int>) |
| Text | Length 8/64/1024/16384, Charset ascii/hangul | string |
| Collection | N 8/1000/100000 | List<int>, int[], List<double>, List<string>, Dictionary<int,int>, Dictionary<string,string>, List<struct> |
| Nested | N 8/256 (내부 16개) | List<List<int>>, int[][], Dictionary<string,List<int>>, Dictionary<string,List<string>>, Dictionary<int,struct>, List<클래스> |
| Large | Bytes 1KB/64KB/1MB/16MB | byte[], List<byte>, 긴 string(Bytes/2 문자) |
| Sequential | N 16/256/4096 | N회 Append/Extract(int, string, byte·int·long·double 혼합), GetFront(ref Offset), 메시지 1개를 필드별 Append vs 객체(CGDK 생성기) vs MemoryPack, buffer 생성/Clone (CGDK 전용) |

비교 시 유의할 점:

- MemoryPack의 struct x10 비교 대상은 기존 하네스와 같이 `[MemoryPackable]` 클래스입니다. MemoryPack은 unmanaged struct를 메모리 그대로 복사하므로, struct끼리 비교하면 서식이 다른 비교가 됩니다.
- wire 형식이 다릅니다. CGDK의 string은 UTF-16과 종료 NUL, 개수는 int32입니다. 바이트 수 차이가 결과에 포함됩니다.
- Sequential의 필드별 Append와 객체 직렬화는 같은 바이트를 만드는지 GlobalSetup에서 확인합니다.
- 공통 helper(`CgdkWrite/MemPkWrite/CgdkRead/MemPkRead`)는 `NoInlining`입니다. 처음에는 .NET 10에서 int/struct 역직렬화가 BenchmarkDotNet의 unroll 루프에 inline된 뒤 같은 읽기가 공통식으로 제거되어 0.01 ns로 측정됐습니다. 두 라이브러리가 같은 호출 비용을 내고, BenchmarkDotNet이 빈 메서드 호출 비용을 빼므로 int/double 단일 값은 1 ns 미만의 측정 하한 근처 값입니다. 이 구간은 상대 비교로만 봅니다.
