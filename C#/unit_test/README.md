# C# 회귀 및 C++ 교차 테스트

저장소 루트에서 PowerShell로 실행합니다. .NET 8 이상 SDK, Visual Studio 2022 C++ 도구, CMake가 필요합니다.

    & './C#/unit_test/run-validation.ps1' -BuildRoot D:/TEMP/CGDK.buffer.validation -CMake '<cmake.exe 경로>'

cmake가 PATH에 있다면 -CMake는 생략합니다. BuildRoot에 TRX, 로그, 바이너리 fixture, summary.json을 저장합니다. 기존 기능 테스트는 현재 라이브러리와 생성기를 ProjectReference로 빌드합니다. CGDKSkipPostBuildCopy=true는 검증 빌드에서 DLL 복사를 생략합니다.

## 수정과 회귀 테스트

세 C# 소스에서 생성자/SetBuffer의 음수 및 정수 덧셈 오버플로, 기본형 읽기·쓰기 경계, GetFront/SetFront의 논리 데이터 범위, GetFront(ref Offset)의 상대 커서, 중첩 버퍼의 source.Offset 복사와 64비트 길이 검증, _USE_BOUND_CHECK 컴파일 오류, .NET의 음수 skip 및 Core의 반대 범위 조건을 수정했습니다. 잘못된 입력은 Debug.Assert보다 먼저 예외를 발생시킵니다. Null은 정상적인 역직렬화 결과로 허용합니다.

회귀 테스트는 29개입니다. Append는 기록 전에 크기를 계산하므로 복합 데이터에서는 추가 순회 비용이 생길 수 있습니다. 이번 검증은 성능 측정이 아닙니다.

## 검증 범위

Windows x64 little endian에서 세 C# 구현 소스를 .NET 8 런타임으로 실행합니다. 원래 .NET Framework 4.8/.NET Core 3.1 런타임에서 실행한 결과는 아닙니다. Framework 소스에는 byte skip API가 없어 해당 1개만 제외합니다.

- 기존 기능 + 새 회귀: Debug/Release 각각 87개 통과.
- 세 소스 구현 × Debug/Release × 경계 옵션 on/off: NET/Core는 조합당 29개 통과, Framework는 28개 통과와 API 부재 1개 제외.
- C++ 교차 검증: 세 구현 × Debug/Release × 양방향 12회 성공. 각 조합의 203바이트 생성 파일이 동일합니다.
- C++ 전체 테스트도 문자열 trait 및 null 포인터 수정 후 Debug/Release에서 별도로 재실행합니다.

## 교차 직렬화 계약

| C++ | C# | 조건 |
|---|---|---|
| int8/uint8/16/32/64 | sbyte/byte/short/ushort/int/uint/long/ulong | 같은 폭의 little endian |
| float/double | float/double | 같은 부동소수 바이트 |
| char16_t | char | UTF-16 코드 단위 |
| std::u16string | string | int32 길이(종료 NUL 포함), UTF-16 본문, 종료 NUL |
| null char16_t 포인터 | null string | int32(-1); 빈 문자열과 구분 |
| vector<int32_t> | int[] | int32 개수 + 값들 |
| vector<u16string> | List<string> | int32 개수 + 문자열들 |
| map<int32_t,u16string> | Dictionary<int,string> | int32 개수 + key/value 쌍 |
| buffer/shared_buffer | CGDK.buffer | int64 바이트 길이 + 현재 view 데이터 |
| enum class : int32_t | enum : int | 32비트 열거형 |
| ENABLE_STRUCT_SERIALIZABLE 구조체 | CGDK.Attribute.Serializable 구조체 | 같은 멤버 타입·순서, 메모리 패딩 제외 |

한글, 서로게이트 쌍, 중간 NUL, 빈 문자열, null을 검증합니다. Dictionary의 열거 순서는 일반적으로 같은 바이트 순서를 보장하지 않으므로 fixture는 키 순서까지 맞추며, 읽기는 키/값으로 비교합니다.

호환성의 한계:

- C++ std::string의 8비트 문자는 C# string과 직접 호환되지 않습니다. std::wstring은 wchar_t 폭에 의존합니다. 이식 가능한 UTF-16 계약에는 std::u16string을 사용합니다.
- C++ char16_t/char32_t 문자열 trait 누락을 수정했습니다. 이전에 잘못 생성된 u16/u32 객체 메모리 덤프와의 호환은 제공하지 않습니다. Null 문자열 포인터는 -1 표시로 직렬화하도록 수정했습니다.
- C# bool 직접 serializer는 현재 없습니다. Fixture의 C++ bool은 C# byte 0/1로 명시적으로 매핑합니다.
- C++ 중첩 길이가 size_t 기반이므로 fixture는 64비트 빌드를 요구합니다. 32비트/big endian은 검증하지 않았습니다.
- 다른 폭의 enum, DateTime/chrono, 임의 클래스·상속·포인터 그래프의 자동 호환은 보장하지 않습니다.

2026-10-27 검증 로그: D:/TEMP/codex-buffer-csharp-final. C++ 로그: D:/TEMP/codex-buffer-sync-build/final-test-{Debug,Release}.log.

## 커버리지 확장 (2026-10-28, sd.gh)

이 절은 줄 80% 목표 달성 시점의 결과입니다. 최신 결과는 아래 90% 절을 참조하세요. 라이브러리 CGDK.buffer.dll의 실행 가능한 줄을 Coverlet으로 측정하며 테스트 어셈블리, 생성기(analyzer) 어셈블리는 지표에 포함하지 않습니다. 줄 커버리지를 80% 이상으로 검사하고 분기 커버리지는 별도 보고합니다. 이번에 작성한 110개 케이스로 기능 테스트는 90개에서 200개가 됐습니다.

| 지표 | 추가 전 | 추가 후 |
|---|---:|---:|
| C# 줄 | 48.98% (1013/2068) | 81.33% (1682/2068) |
| C# 분기 | 43.08% | 69.88% |

재현(PowerShell, 저장소 루트):

    & './C#/unit_test/run-coverage.ps1' -BuildRoot D:/TEMP/CGDK.buffer.csharp-coverage

Release를 기본값으로 사용하며 줄 커버리지 80% 미만이면 스크립트가 실패합니다. coverage.runsettings, Cobertura XML, TRX, summary.json으로 측정 범위와 결과를 확인할 수 있습니다. 검사 범위를 바꾸거나 라이브러리 코드를 제외해 수치를 높이지 않았습니다.

추가 검증은 Clone/공유 복사/초기화/슬라이스, 원시 바이트와 UTF-16 텍스트 추가, 실패 시 상태 보존, 빈 값과 null 컬렉션, 배열/리스트/Dictionary의 기본형 조합, 중첩 객체 및 수치 자료형의 서로 다른 값 왕복입니다. Reflection fallback은 실제 factory를 통해 serializer를 얻어 size/write/read 길이와 값을 검증합니다.

테스트가 발견한 Matrix4x4 마지막 요소의 바이트 오프셋, 배열 element type 조회와 고정 배열에 Add하던 오류, Dictionary의 값 타입/복원 타입 및 비공변 generic Dictionary를 Unsafe.As로 바꾸던 문제, boxed buffer의 반대로 된 Debug.Assert, AppendText의 문자 수/바이트 수 혼동도 수정했습니다. 해당 경로는 회귀 케이스로 남겼습니다.

확장 후 전체 검증:

- 기능: Debug/Release 각각 200개 통과.
- NET/Core 소스: 각 구성/경계 옵션 조합마다 139개 통과.
- Framework 소스: 각 조합마다 131개 통과, 미지원 byte skip 1개 제외. System.Numerics codec이 없는 구현에는 해당 자료형 케이스를 적용하지 않습니다.
- C++/C# 양방향 12회 읽기 성공, 203바이트 fixture 일치.

세 구현 소스의 회귀 실행 환경은 .NET 8이며, 원래 .NET Framework/.NET Core 3.1 런타임에 대한 커버리지 수치가 아닙니다. C# 분기 80%와 생성기 자체의 커버리지는 이번 줄 80% 목표와 별개입니다. 클래스 null은 첫 멤버의 null/-1 표시와 모호할 수 있는 기존 wire 문제가 있어 자동 null 클래스 왕복을 보장하지 않으며, wire 형식과 생성기 동작은 이번 작업에서 변경하지 않았습니다.

측정 결과: D:/TEMP/sdgh-csharp-coverage-final/summary.json. 전체 검증: D:/TEMP/sdgh-coverage-final-validation/summary.json. 변경은 sd.gh 작업본에만 있으며 아직 커밋하지 않았습니다.

## 분기 커버리지 80% 기준 추가 (2026-10-28, 이전 결과)

이 절은 분기 80% 목표 달성 시점의 측정값입니다. 기존 측정 범위와 동일하게 CGDK.buffer.dll을 대상으로 하고 테스트/생성기 어셈블리는 포함하지 않습니다. 보고서 필터를 변경하지 않았습니다.

| 지표 | 추가 전 | 추가 후 |
|---|---:|---:|
| C# 줄 (Release) | 81.33% | 90.96% (1882/2069) |
| C# 분기 (Release) | 69.88% | 81.98% (892/1088) |

155개 케이스를 추가해 기능 테스트는 200개에서 355개가 됐습니다. 기존 object fallback 테스트와 동일한 자료형을 실제 제네릭 Append<T>/Extract<T>/GetSizeOf 경로로도 검증하고, 중첩 List, 기본형 조합의 Dictionary, 사용자 정의 키를 포함합니다. 정상 왕복은 값·자료형·직렬화 크기·남은 데이터가 일치해야 통과합니다.

새 테스트가 재현한 제네릭 Dictionary의 불변 타입 캐스팅, 사용자 객체 배열의 element type 조회 및 고정 배열에 Add하던 동작, List<int[]>를 제네릭 List로 잘못 판정하던 경로도 세 소스에서 수정했습니다. 전송 형식은 변경하지 않았습니다.

이 시점에는 run-coverage.ps1의 기본 검사 기준이 줄과 분기 모두 80%였습니다. 현재 기준은 아래와 같이 90%입니다. 어느 한 지표라도 미달하면 실패합니다. 기존 실행 명령을 그대로 사용합니다.

    & './C#/unit_test/run-coverage.ps1' -BuildRoot D:/TEMP/CGDK.buffer.csharp-branch-coverage

최종 검증은 Debug/Release 기능 355개씩 통과, NET/Core 각 소스와 경계 옵션 조합마다 294개 통과, Framework는 조합마다 279개 통과와 미지원 API 1개 제외입니다. 세 소스의 실행 환경은 .NET 8입니다. 양방향 교차 검증 12회도 모두 통과했으며 203바이트 fixture가 동일합니다.

측정 보고서/요약: D:/TEMP/sdgh-csharp-branch-final/summary.json. 전체 검증: D:/TEMP/sdgh-branch-final-validation/summary.json. 변경은 sd.gh에만 반영했으며 아직 커밋하지 않았습니다.


## 줄·분기 커버리지 90% (2026-10-28, 최신 결과)

동일한 CGDK.buffer.dll 범위와 Coverlet 설정에서 Release 줄 **96.08% (1989/2070)**, 분기 **90.29% (986/1092)**를 측정했습니다. 테스트/생성기 어셈블리는 포함하지 않으며, 커버리지 필터나 코드 제외 설정을 변경하지 않았습니다.

164개 케이스를 추가해 기능 테스트는 519개입니다. 기본형 값 Dictionary, List<T>[]와 jagged array, 사용자 객체 및 중첩 컬렉션, null/빈 컬렉션과 빈 buffer를 typed/object 경로에서 왕복합니다. 값, 실제 자료형, 기록 크기와 소비한 바이트 수를 검증합니다. List<T>[]가 T[][]용 직렬화기를 선택하던 오류를 세 C# 소스에서 수정하고, jagged array는 일반 배열 직렬화기로 처리하도록 했습니다. 전송 형식은 변경하지 않았습니다.

`run-coverage.ps1`은 기본값으로 줄과 분기 **각각 90% 이상**을 검사하며 어느 하나라도 미달하면 실패합니다.

```powershell
& './C#/unit_test/run-coverage.ps1' -BuildRoot D:/TEMP/CGDK.buffer.csharp-90
```

Debug/Release 기능 테스트는 각각 519개 통과했습니다. 경계 검사 옵션 true/false의 세 구현 소스 검증에서는 NET/Core 조합마다 458개, Framework 조합마다 443개 통과(미지원 API 1개 제외)했습니다. 소스 변형은 .NET 8에서 실행했으며 원래 Framework/Core 런타임의 검증을 뜻하지 않습니다. C++↔C# 양방향 교차 검증 12회와 203바이트 fixture 6쌍 비교도 통과했습니다.

측정 요약: `D:/TEMP/sdgh-csharp-90-final/summary.json` 및 해당 경로의 Cobertura XML/TRX. 전체 검증: `D:/TEMP/sdgh-csharp-90-validation/summary.json`. 변경은 sd.gh 작업본에 있으며 아직 커밋하지 않았습니다.


## SVN 반영 검증 (2026-10-28)

위 sd.gh 변경을 SVN 작업본에도 반영했습니다. 기존 SVN 기능 테스트 87개는 유지했으므로 최신 기능 테스트 수는 sd.gh 519개와 달리 **516개**입니다. SVN Release 측정값도 줄 **96.08% (1989/2070)**, 분기 **90.29% (986/1092)**로 동일합니다. Debug/Release 기능 테스트 각 516개, NET/Core 소스 조합마다 458개, Framework 조합마다 443개 통과(미지원 API 1개 제외), 양방향 교차 검증 12회 및 fixture 6쌍 비교를 확인했습니다. 세 소스 변형의 실행 환경은 .NET 8입니다.

결과: `D:/TEMP/svn-csharp-90-final/summary.json`, `D:/TEMP/svn-csharp-90-validation/summary.json`. 이전 절의 미커밋 표기는 각 sd.gh 측정 시점의 상태입니다.
