# CGDK::buffer C++ 벤치마크 (Google Benchmark)

기존 `unit_test.benchmark.basic/complex`(gtest 안에서 고정 횟수 반복)와 별도로, Google Benchmark로 케이스별 반복 횟수와 통계를 자동으로 정하는 벤치마크입니다. CGDK::buffer만 측정합니다 (Protobuf/FlatBuffers 비교는 기존 basic/complex에 있습니다).

## 빌드

`C++/unit_test` CMake 프로젝트에 포함되어 있습니다. Google Benchmark는 `find_package(benchmark CONFIG)`로 찾습니다.

- vcpkg toolchain 사용 시: `vcpkg.json`에 `benchmark`를 추가했으므로 자동 설치됩니다.
- 설치되어 있지 않으면 `-DCGDK_BUFFER_FETCH_GOOGLE_BENCHMARK=ON`으로 FetchContent(v1.9.4)를 사용합니다.
- 둘 다 아니면 이 대상만 건너뛰고(STATUS 메시지) 나머지 테스트는 그대로 빌드됩니다. `-DCGDK_BUFFER_BUILD_GOOGLE_BENCHMARK=OFF`로 끌 수 있습니다.

```powershell
cmake -S C++/unit_test -B <빌드 폴더> -G "Visual Studio 17 2022" -A x64 `
  -DCMAKE_PREFIX_PATH=<gtest 설치 경로> -DCGDK_BUFFER_COMPARE_SERIALIZERS=OFF -DCGDK_BUFFER_FETCH_GOOGLE_BENCHMARK=ON
cmake --build <빌드 폴더> --config Release --target CGDK.buffer.unit_test.benchmark.google
```

측정은 반드시 Release로 합니다. ctest에는 `--benchmark_min_time=1x`(모든 케이스 1회 실행, 데이터 왕복 확인용이며 측정 아님)로 등록됩니다.

## 실행

```powershell
<빌드 폴더>/unit_test.benchmark.google/Release/CGDK.buffer.unit_test.benchmark.google.exe
  --benchmark_filter="^de/map"                 # 정규식으로 선택
  --benchmark_min_time=0.5s --benchmark_repetitions=5 --benchmark_report_aggregates_only=true
  --benchmark_out=result.json --benchmark_out_format=json
```

## 케이스 (197개)

- `ser/<case>/<arg>`: 미리 할당한 버퍼(0 오프셋 복사본)에 append. `de/<case>/<arg>`: 미리 직렬화한 바이트에서 extract. `de`는 측정 전에 한 번 extract해 원본과 같은지, 모든 바이트를 소비했는지 확인하며 실패하면 abort합니다. `wire_bytes` 카운터와 bytes_per_second를 함께 출력합니다.
- 기본형/struct: int32, double, struct x10 (raw copy: 일반 trivially copyable struct), struct x10 (member-wise: ENABLE_STRUCT_SERIALIZABLE), 중첩 struct, 복합 struct(int, string, uint64, vector<int>, map<string,int>).
- 문자열 len 8/64/1024/16384: std::string ascii/UTF-8 한글, std::u16string ascii/한글(C# string과 같은 wire), std::wstring 한글, string_view로 복사 없는 extract.
- 컨테이너 n 8/1000/100000: vector<int32>, vector<double>, list<int32>, set<int32>, vector<string>, map/unordered_map<int32,int32>, map/unordered_map<string,string>, vector<struct x10> 두 종류.
- 중첩 n 8/256(내부 16개): vector<vector<int32>>, map<string,vector<int32>>, map<string,vector<string>>, map<int32,struct x10>, vector<복합 struct>.
- 대용량 bytes 1KB/64KB/1MB/16MB: vector<uint8>, std::string, std::u16string.
- 반복 append/extract n 16/256/4096: int32, string_view, (u8,i32,i64,f64) 혼합, front(offset&) 비소비 읽기, alloc_shared_buffer, make_shared_buffer(vector).
- 메시지 1개: 필드별 append/extract와 ENABLE_STRUCT_SERIALIZABLE struct 비교 (같은 wire인지 확인).
