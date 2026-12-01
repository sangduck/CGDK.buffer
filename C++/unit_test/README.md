# C++ unit test 빌드

C++20, CMake 3.20 이상과 GTest가 필요합니다. 비교 테스트에는 Protobuf와 FlatBuffers(각 코드 생성 도구 포함)가 필요하며, vcpkg 의존성은 이 폴더의 `vcpkg.json`에 정의되어 있습니다.

Visual Studio 2022 x64 예시(PowerShell, 저장소 루트에서 실행):

```powershell
cmake -S C++/unit_test -B D:/TEMP/cgdk-buffer-tests -G "Visual Studio 17 2022" -A x64 `
  -DCMAKE_TOOLCHAIN_FILE=<vcpkg>/scripts/buildsystems/vcpkg.cmake `
  -DCGDK_BUFFER_BENCHMARK_ITERATIONS=100
cmake --build D:/TEMP/cgdk-buffer-tests --config Debug --parallel 4
ctest --test-dir D:/TEMP/cgdk-buffer-tests -C Debug --output-on-failure
cmake --build D:/TEMP/cgdk-buffer-tests --config Release --parallel 4
ctest --test-dir D:/TEMP/cgdk-buffer-tests -C Release --output-on-failure
```

`<vcpkg>`는 실제 vcpkg 경로로 바꿉니다. 기존 설치를 재사용할 때는 toolchain 대신 `CMAKE_PREFIX_PATH`로 패키지 설치 경로를 지정할 수 있습니다. 동적 라이브러리를 사용하는 경우 실행 환경의 PATH에도 해당 구성의 bin 경로가 필요합니다.

- 기능 테스트만 빌드: `-DCGDK_BUFFER_BUILD_BENCHMARKS=OFF`
- CGDK 벤치마크만 빌드: `-DCGDK_BUFFER_COMPARE_SERIALIZERS=OFF`
- 벤치마크 반복 횟수 기본값: 1,000,000. 위의 100회는 동작 검증용이며 성능 측정 결과가 아닙니다.
- 생성된 Protobuf/FlatBuffers 파일과 실행 파일은 빌드 폴더에 생성됩니다. 7개 FlatBuffers 스키마를 모두 생성하며 basic/complex의 동일한 Protobuf 파일명은 별도 폴더에 둡니다.
- Linux에서는 Visual Studio 생성기와 `-A x64`를 생략하고 `-DCMAKE_BUILD_TYPE=Debug` 또는 `Release`를 지정합니다. 이번 검증은 Windows x64/MSVC에서 수행했습니다.

## 2026-10-27 동기화

원본: `D:/project_gruma2/server/CGDK10.Cpp/include/cgdk`의 `buffer`, `shared_buffer`, `buffers/` 전체(13개 파일).

동기화 후 독립 라이브러리에서 확인한 문제도 수정했습니다.

- `_buffer_traits.h`: `type_traits`를 직접 포함.
- `_buffer_common.h`: 단독 포함에 필요한 `cstdint`, `cstring`, `string`, `string_view`, `vector`를 직접 포함.
- `_basic_buffer.h`: `append_text`의 문자열 포인터 호출이 string/string_view 오버로드 사이에서 모호해지는 문제 수정. 리터럴, 포인터, string, string_view를 회귀 테스트로 확인.

원본에서 제거된 `prepend`/`prepend_string`을 호출하던 기능 테스트 52개를 제거했습니다. 문자열 포맷은 `std::format` 후 `append`/`append_text`로 전달하도록 변경했습니다. 기존 append/extract/front 및 컨테이너 테스트는 유지했습니다.

추가한 검증은 data offset 경계, front_text의 커서 보존, 참조 추출, 짧은 입력, 용량 초과, 공유/복제/이동 수명, 중첩 컨테이너, 고정 type hash 및 공개 헤더 단독 포함입니다. complex 벤치마크의 자리표시자 테스트는 실제 CGDK 중첩 컨테이너 및 Protobuf 구조체 왕복 테스트로 교체했습니다. 두 complex 데이터 모델은 서로 다르므로 공정한 직렬화 성능 비교로 해석하면 안 됩니다.

검증 결과: Windows x64, MSVC 19.44, Debug/Release 각각 기능 308개 + basic 21개 + complex 2개 = 331개 통과. 벤치마크는 100회 반복으로 검증했습니다. 튜토리얼 5개도 새 헤더로 Debug 빌드했습니다. 비교 패키지는 Protobuf 25.1 및 FlatBuffers 25.2.10을 사용했습니다. Protobuf 외부 헤더에서 C4715 경고가 발생합니다.

검증 빌드: `D:/TEMP/codex-buffer-sync-build`. 로그: `build-Debug.log`, `build-Release.log`, `test-Debug.log`, `test-Release.log`. 튜토리얼 빌드: `D:/TEMP/codex-buffer-tutorial-check`.

기존 vs17 프로젝트에는 새 기능 테스트 파일을 등록했습니다. 실제 빌드 검증은 위 CMake 경로로 수행했으며, 기존 NuGet 기반 sln 빌드는 별도로 검증하지 않았습니다. C# 코드는 이번 C++ 동기화 범위에 포함하지 않았습니다.

## 추가 회귀 테스트

잘린 길이 필드(0~3바이트), 비정상 vector 개수(-2/2/최댓값), 5개 문자 타입의 중간 NUL/빈 문자열, 누락된 문자열 종료 문자/잘린 문자열 본문, null 표시 뒤 다음 필드, 공유 조각의 수명과 독립 커서, 정확한 용량을 검증하는 34개 케이스를 추가했습니다.

새 테스트로 확인한 결함도 수정했습니다.

- `front<std::basic_string<T>>()`가 중간 NUL 뒤 내용을 잃지 않도록 저장된 길이로 문자열을 생성합니다.
- vector 계열 추출에서 빈 값(0)과 null 표시(-1)만 허용하고, 그 외 음수 개수는 기존 개수 검증으로 거부합니다.

최종 검증: Debug/Release 각각 기능 342개 + basic 21개 + complex 2개 = 365개 통과. 벤치마크 반복은 100회이며 성능 측정은 아닙니다. 최신 로그는 `D:/TEMP/codex-buffer-sync-build/extra-build-{Debug,Release}.log` 및 `extra-test-{Debug,Release}.log`, JUnit 결과는 `extra-{Debug,Release}.xml`입니다.

## C# 교차 검증 후 추가 수정

char16_t/char32_t 문자열 trait 누락을 수정하고, null 문자열 포인터는 int32(-1) 표시로 직렬화하도록 보완했습니다. 문자 타입별 테스트는 get_size_of와의 일치뿐 아니라 독립적인 wire 길이 공식으로 검증하며 null 포인터 케이스 5개를 추가했습니다.

최종 C++ 결과는 Debug/Release 각각 기능 347개 + basic 21개 + complex 2개 = 370개 통과입니다. 최신 로그는 D:/TEMP/codex-buffer-sync-build/final-test-{Debug,Release}.log입니다. 양방향 C# 상호 운용 범위와 재현 절차는 C#/unit_test/README.md를 참조합니다.

생성 헤더는 include 검색 경로로 선택하므로 소스 폴더에 남은 구버전 Protobuf/FlatBuffers 생성 파일보다 현재 CMake 빌드 폴더의 헤더를 사용합니다. 기존 생성 파일을 삭제할 필요가 없습니다.

## 줄 커버리지 검사 (2026-10-28, sd.gh)

Microsoft.CodeCoverage.Console의 Windows 네이티브 계측으로 CGDK include/cgdk 헤더의 실행 가능한 줄을 측정합니다. 기존 줄 커버리지 96.45%(1196/1240)에서, 누락된 예외/빈 값 경로 테스트 8개를 추가한 뒤 97.67%(1214/1243)가 됐습니다. 기능 355개 + basic 21개 + complex 2개 = 378개가 Debug/Release 각각 통과했습니다.

재현(PowerShell, 저장소 루트):

    & './C++/unit_test/run-coverage.ps1' -CoverageTool '<Microsoft.CodeCoverage.Console.exe 경로>' -PackagePrefix '<GTest 설치 prefix>' -CMake '<cmake.exe 경로>' -BuildRoot D:/TEMP/CGDK.buffer.cpp-coverage

기능 테스트의 Debug 바이너리를 계측하고 줄 80% 미만이면 실패합니다. 출력은 coverage.cobertura.xml, summary.json, 빌드/테스트 로그입니다. 외부 라이브러리와 테스트 코드만 source 경로로 분리하며 CGDK 내부 코드를 임의로 제외하지 않습니다. 수치는 빌드에서 인스턴스화되고 계측된 코드 기준이므로 미인스턴스화 템플릿, Unreal 전용 코드 등 빌드되지 않은 코드 전체의 보장을 뜻하지 않습니다. 이 도구의 네이티브 보고서에는 유효한 분기 분모가 없어 분기 100%로 해석하지 않습니다.

추가한 케이스는 범위를 넘는 커서 이동, 잘못된 문자열 길이/종료 문자, 고정 배열 크기 초과, 없는 텍스트 구분자, 빈 중첩 버퍼, null 컨테이너의 front, 기존 map을 빈 값으로 덮어쓰는 동작입니다. 각 케이스는 값이나 커서/크기 보존을 함께 검사합니다.

측정 결과: D:/TEMP/sdgh-cpp-coverage-final/summary.json. C# 줄 커버리지는 동일 작업에서 81.33%를 달성했으며 상세 내용은 C#/unit_test/README.md를 참조합니다. 아직 커밋하지 않았습니다.


## SVN 반영 검증 (2026-10-28)

sd.gh의 추가 회귀 테스트 8개와 커버리지 스크립트를 SVN에도 반영했습니다. 라이브러리 헤더 변경은 이미 r11653에 반영되어 있으며 sd.gh와 동일합니다. SVN에서 네이티브 Debug 줄 **97.67% (1214/1243)**를 재현했습니다. Debug/Release 각각 기능 355개 + basic 21개 + complex 2개 = **378개 통과**했습니다. 벤치마크 반복 횟수는 100으로 설정한 기능 검증이며 성능 측정 결과가 아닙니다.

측정: `D:/TEMP/svn-cpp-coverage-final/summary.json`. 전체 실행: `D:/TEMP/svn-buffer-full-test-Debug.log`, `D:/TEMP/svn-buffer-full-test-Release.log` 및 같은 접두사의 JUnit XML. C# 최신 SVN 수치는 줄 96.08%, 분기 90.29%이며 자세한 범위는 C#/unit_test/README.md를 참조합니다.

빌드는 성공했지만 외부 Protobuf 25.1 헤더 generated_message_tctable_decl.h의 C4715 경고가 남아 있으므로 경고 없는 빌드로 보고하지 않습니다.

## Google Benchmark 벤치마크 (2026-11-18)

`unit_test.benchmark.google`에 Google Benchmark 기반 CGDK::buffer 벤치마크 197개를 추가했습니다. Google Benchmark가 없으면 이 대상만 건너뜁니다. `-DCGDK_BUFFER_FETCH_GOOGLE_BENCHMARK=ON`이면 FetchContent로 받습니다. 빌드·실행 방법과 케이스 목록은 `unit_test.benchmark.google/ReadMe.md`를 참조합니다.
