## CGDK 3.23 (2026.12.1)
   3.22 이후 변경(SVN r11653 이후)을 정리했습니다.

   #### (C++)
   * 버그 수정
     - ``validate_message``: 메시지가 중간 버퍼 끝에서 딱 끝나면 다음 버퍼로 넘어가지 않던 문제, 빈 버퍼/``_count`` 0/헤더 부족 처리 수정.
     - ``extract(std::tuple)`` 컴파일 오류 수정(``std::tie``의 lvalue/rvalue/const, 값 tuple 지원). ``extract_to<shared_buffer>`` 컴파일 오류 수정.
     - ``front<buffer>``/``front<buffer_view>``/``front<shared_buffer>``의 모호한 특수화 제거.
     - ``shared_buffer``에서 ``extract<shared_buffer>()``는 복사 대신 원본 source를 공유(bound는 중첩 영역으로 제한).
     - GCC에서 ``<span>``을 cgdk 뒤에 include하면 ``std::span``이 포인터째 직렬화되던 문제 수정(``<version>`` include).
     - ``char16_t``/``char32_t`` 문자열 trait 누락 수정, null 문자열 포인터는 int32(-1)로 직렬화.
     - ``front<std::basic_string<T>>()``가 중간 NUL 뒤 내용을 잃던 문제, vector 계열의 비정상 음수 개수 수정.
     - 경계 검사의 음수·부호 비교 수정(``operator-``/``operator+`` 등의 ``_CGD_BUFFER_BOUND_CHECK``).
     - ``ENABLE_STRUCT_SERIALIZABLE`` struct의 멤버 위치를 struct 전체 정렬이 아니라 멤버 자신의 ``alignof``로 계산(예: ``{uint8; uint16; uint64}``의 잘못된 위치 수정).
     - ``#pragma pack``/``alignas`` 멤버처럼 멤버별 위치를 계산할 수 없는 struct는 잘못된 값을 쓰는 대신 컴파일 오류(``static_assert``)로 막습니다.
     - ``extract<T&>()``/``front<T&>()``/``front_to<T&>()``/``subtract<T>()``(버퍼 바이트를 참조로 반환)는 wire와 메모리 표현이 같은 타입만 허용합니다. 패딩이 있는 ``{uint8; uint32}`` 같은 struct는 값으로(``extract<T>()``) 읽어야 합니다.
   * 기능 추가
     - C++23 ``std::flat_map``/``flat_multimap``/``flat_set``/``flat_multiset`` 직렬화 지원(``std::map``/``std::set``과 같은 wire 형식).
   * 이식성
     - Linux(g++) 빌드 오류 수정(``is_source_unique``, 멤버 템플릿 호출의 ``template`` 키워드).
     - Unreal 빌드에서 ``shared_buffer``가 ``TSharedPtr<Imemory>``를 사용(``_UNREAL``). 기존 ``_CGDK``/standalone 경로는 변경 없음.
   * 성능
     - ``ENABLE_STRUCT_SERIALIZABLE`` 고정 크기 struct: 범위 검사 1회 + ``memcpy``(wire 형식 동일).
     - 고정 크기 원소 컨테이너(vector/array/list/deque/set)는 범위 검사 1회. memcpy 가능한 vector 역직렬화는 ``assign()``, map은 ``emplace_hint``.
     - ``extract_text``는 ``memchr``/``char_traits::find``, ``append_text_hex``는 SSE2/AVX2(``CGDK_BUFFER_NO_SIMD``로 끔), ``append_text``의 숫자는 ``std::to_chars``.
   * 테스트
     - 기능 테스트 491개(MSVC Debug/Release, struct 레이아웃·flat 컨테이너 테스트 포함), 줄 커버리지 97.5%(gcov, 458개 기준). C#과의 양방향 교차 검증 fixture 추가.
     - Google Benchmark 벤치마크 197개 추가(``unit_test/unit_test.benchmark.google``). Google Benchmark가 없으면 이 대상만 건너뛰고, ``-DCGDK_BUFFER_FETCH_GOOGLE_BENCHMARK=ON``이면 FetchContent로 받습니다.

   #### (C#)
   * 버그 수정
     - 세 구현(.NET/.NET core/.NET framework)의 범위 검사, 상대 커서, 중첩 버퍼 Offset·길이 검증 수정.
     - ``Matrix4x4`` 마지막 요소 오프셋, UTF-16 용량 검사, 컬렉션 codec 선택, 배열 추출, Dictionary 형 변환 수정.
   * 쓰기·읽기 경계 확인
     - ``Append``가 미리 ``GetSizeOf``로 크기를 계산하지 않고 모든 쓰기에서 경계를 확인합니다(생성기 코드 포함). 버퍼가 부족하면 ``OverflowException``이며 버퍼 상태는 바뀌지 않습니다.
     - 역직렬화 전 남은 크기와 요소 개수를 확인합니다. ``Dictionary`` 개수 검사의 int 곱셈 오버플로 수정.
   * 성능
     - 기본형 ``List<T>``는 바이트 단위 일괄 복사(.NET 8+ ``CollectionsMarshal.SetCount``), 기본형 배열은 ``GC.AllocateUninitializedArray``.
     - ``buffer.NET``은 net6.0/net8.0/net10.0 multi-target(``dll\``에는 기존처럼 net6.0).
   * type hash
     - C++ ``get_type_hash_of``와 같은 값을 내는 ``GetTypeHashOf<T>()``/``GetTypeHashOf64<T>()`` 추가. 생성기가 컴파일 시간에 계산합니다.
   * __wire 형식 변경: enum__
     - 기반 형의 크기만큼 기록합니다(C++ ``enum class : intN_t``와 동일). int/uint 기반 enum은 그대로이며, 그 외 기반 형의 enum은 이전 C# 버전과 호환되지 않습니다.
   * 비교 패키지 갱신: MemoryPack 1.22.0, MessagePack 3.1.12, protobuf-net 3.4.40.
   * 테스트
     - 기능 테스트 531개, 줄 96% / 분기 90% 이상 커버리지 검사.
     - BenchmarkDotNet 벤치마크 277개 추가(``unit_test/unit_test.benchmark``, .NET 8/.NET 10, MemoryPack 1.22.0 비교).

   #### 벤치마크 결과 (2026.12.1, Windows 11 x64)
   C#은 BenchmarkDotNet ShortRun(케이스별 별도 프로세스), C++은 Google Benchmark(MSVC Release, 0.5초 × 3회 중앙값, r12162)입니다. 값은 평균 시간이며 짧은 측정이라 ±10% 정도의 오차를 감안해야 합니다.

   * C# vs MemoryPack (.NET 10, ×는 MemoryPack 시간 / CGDK 시간, 1보다 크면 CGDK가 빠름)

     | 케이스 | CGDK | MemoryPack | × |
     |---|---:|---:|---:|
     | ser struct x10 | 4.2 ns | 13.7 ns | 3.3 |
     | de struct x10 | 1.3 ns | 13.8 ns | 10.8 |
     | ser class composite | 15.6 ns | 53.9 ns | 3.5 |
     | de class composite | 52.9 ns | 76.4 ns | 1.4 |
     | ser string 1024 (한글) | 14.8 ns | 466.4 ns | 31.5 |
     | de string 1024 (한글) | 64.5 ns | 635.4 ns | 9.9 |
     | ser List<int> 1000 | 21.5 ns | 32.3 ns | 1.5 |
     | de List<int> 1000 | 127.6 ns | 131.7 ns | 1.0 |
     | ser List<string> 1000 | 1.8 µs | 9.2 µs | 5.0 |
     | de List<string> 1000 | 5.3 µs | 13.0 µs | 2.4 |
     | ser Dictionary<string,string> 1000 | 4.1 µs | 17.2 µs | 4.2 |
     | de Dictionary<string,string> 1000 | 17.9 µs | 27.9 µs | 1.6 |
     | ser byte[] 1MB | 13.8 µs | 12.7 µs | 0.9 |
     | ser List<struct x10> 1000 | 65.4 µs | 5.5 µs | 0.08 |
     | de List<struct x10> 1000 | 74.3 µs | 7.1 µs | 0.10 |
     | de List<class composite> 256 | 24.2 µs | 17.5 µs | 0.72 |

     - CGDK의 string은 UTF-16을 그대로 복사하고 MemoryPack은 UTF-8로 변환하므로, 한글·긴 문자열에서 차이가 큽니다(대신 CGDK의 wire가 큼).
     - __``List<struct>``/``Dictionary<int,struct>``는 MemoryPack보다 10배 이상 느립니다.__ struct 하나는 4 ns인데 컬렉션 원소는 원소당 약 65 ns(.NET 10)~190 ns(.NET 8)로, 컬렉션 원소에 생성기 serializer가 쓰이지 않는 것으로 보입니다. 다음 개선 대상입니다.
     - 대용량 byte[]·List<byte>와 큰 기본형 배열은 두 라이브러리가 같은 수준입니다(메모리 복사 한계).

   * C++ (r12162)

     | 케이스 | ser | de |
     |---|---:|---:|
     | int32 | 0.73 ns | 0.64 ns |
     | struct x10 (ENABLE_STRUCT_SERIALIZABLE) | 1.7 ns | 4.6 ns |
     | 복합 struct (string, vector, map 포함) | 46.6 ns | 170.2 ns |
     | std::string 1024 | 8.6 ns | 40.1 ns |
     | std::u16string 1024 | 15.6 ns | 48.2 ns |
     | vector<int32> 1000 | 39.4 ns | 62.3 ns |
     | map<string,string> 1000 | 6.8 µs | 78.1 µs |
     | vector<struct x10> 1000 | 1.6 µs | 2.3 µs |
     | vector<uint8> 1MB | 18.3 µs | 225.1 µs |
     | 메시지 1개 (164바이트) | 13.4 ns | 95.2 ns |

     - 역직렬화는 메모리 할당이 대부분입니다. ``std::string_view``로 추출하면 길이와 상관없이 1.8 ns입니다.

   측정 재현 방법과 전체 케이스는 ``C#/unit_test/unit_test.benchmark/ReadMe.md``, ``C++/unit_test/unit_test.benchmark.google/ReadMe.md``를 참조하세요.

## CGDK 3.22 (2024.3.22)
   #### (C++)
   * buffer를 std::move했을 때 data_와 size_값을 nullptr와 0으로 reset 되도록 수정.
   * gcc-13 컴파일 나는 error 수정.
     
## CGDK 3.21 (2023.12.4)
   #### (C#)
   * No Unsafe
   * ``Roslyn``을 이용해 ``Source Generaion``하는 과정
   * Unit_test를 추가했습니다.(``static``, ``const`` 멤버 테스트) 
   * 배열의 ``Append``,``Extract``시 중대 버그 수정
   * ``class``/``struct``의 크기 계산 중대 버그 수정
     
## CGDK 3.20 (2023.12.1)
   #### (C#)
   * 성능 최적화 
     - ``Boxing/Unboxing``의 최소화 (``Enumerator``를 최대한 ``Boxing/Unboxing``이 발생하지 않는 것으로 선택)
     - ``List<T>``, ``Dictionary<T>``에서 ``Capacity``를 미리 확보하는 처리 추가
   * Nuget에 대응
     - Nuget에 대응해 Project 설정 변경
   * ``Roslyn``을 이용해 ``Source Generaion``하는 과정에서 오류 메시지 추가
     - ``Source Ganeration`` 하는 과정에서 오류가 발생하면 Error 메시지가 제대로 출력하도록 처리했습니다.

## CGDK 3.10 (2023.11.26)
   #### (C#)
   * ``Roslyn``을 사용해 ``Source generator``를 추가
     - ``Serializer``를 ``struct`` & ``class`` 전용 ``Serializer``를 ``Source generator``를 사용해 생성<br>
     - ``struct`` & ``class``의 성능 대폭 향상
   * Documentation Comment 
     - C#에서 제공하는 xml을 사용한 Documentation Comment에 맞춰 주요 클래스와 주요 함수의 주석화 처리를 했습니다.

## CGDK 3.03.(5) (2023.11.23)
   #### (C#)
   * 8년만에 완전 구조 변경
     - 실시간 ``Reflection``를 사용하지 않고 ``Serializer``를 생성해 직렬화/역직렬화 수행<br>
       (즉, 매번 직렬화/역직렬화할 때마다 ``Reflection``을 사용하지 않고 한번만 ``Reflection``으로 ``Serializer``를 생성해 직렬화/역직렬화를 함) <br>
     - 성능의 비약성 향상(``struct`` & ``class``를 제외하고는 ``MemoryPack``에 비해서도 앞도적 성능을 제공)<br>
       (``struct`` & ``class`` 직렬화/역직렬화 성능은 향상되지 않음.) <br>
     - ``Roslyn``과 ``Souce Ganetratation``을 이용한 버전은 이번 업데이트에서 제외 <br>
      <br>
   * 명명 방식을 C# 표준안에 따르게 수정 <br>
     - 전부 소문자 + '_' 명명 방식을 첫글자 대문자 방식으로 변경 <br>
       따라서 이름이 아래와 같은 방식으로 변경되었다. <br>
       <br>
         ``append`` => __``Append``__ <br>
         ``extract`` => __``Extract``__ <br>
         ``get_size_of`` => __``GetSizeOf``__ <br>
         ``get_front`` => __``GetFront``__ <br>
         ``set_front`` => __``SetFront``__ <br>
         ... <br>
         <br>
   * 파일 분리 <br>
     - ``.NET``, ``.NET core``, ``.NET framework``의 소스파일을 분리 <br>
       (``nullable``, ``Unsafe``, ``Linq`` 등 문법이 너무 상이해 더이상 코드의 공용이 힘들다고 판단) <br>

   * unit test 업데이트. <br>

## CGDK 3.03.(4) (2023.11.13) <br>
   #### (C#)  <br>
   * 성능 향상 작업  <br>
     - unsafe를 사용해 일부 기능 성능 향상 <br>
   * Warning 수정 <br>
     - ``.NET``과 ``.NET core`` 컴파일 시 발생하던 Warning 수정 <br>
   * 디렉토리 재조정 <br>
     - unit_test는 디렉토리를 따로 만들어 분리 <br>
   * CGDK.buffer의 직렬화/역직렬화시 size 저장 변수를 4Byte->8Byte (C++버전과의 호환을 위해) <br>
 <br>

## CGDK 3.03.(3) (2023.11.10) <br>
   #### (C#) <br>
   * ``size`` 형이 ``short`` -> ``Int32`` 로 변경되었습니다. <br>
     - C++버전은 ``size``의 기본형(``COUNT_T``)가 ``int32_t``로 되어 있으므로 그에 맞춰 변경. <br>
     <br>

## CGDK 3.03.(2) (2023.11.8, bug fix) <br>
   #### (C++) <br>
   * common <br>
     - unit_test update(버그 수정, 빠진 파일 추가) <br>
     - ``flatbuffers`` unit_test 관련 빠진 파일 업데이트 <br>
     - 빠진 tutorial file 추가(add mission tutorial) <br>
     - 문서 업데이트(document update) <br>
 <br>

## CGDK 3.03 (2023.10.28) <br>
   #### (C++) <br>
   * common <br>
     - unit_test update <br>
     - document update <br>
      <br>

## CGDK 3.02 (2023.10.24) <br>
   #### (C++) <br>
   * common <br>
     - ``add_size``, ``sub_size``, ``set_size`` 같은 함수에 경계정보 검증과정을 추가. <br>
     - 오류와 오타를 수정. <br>
 <br>

## CGDK 3.01 (2022.07.10) <br>
   #### (C++) <br>
   * common <br>
     - buffer의 overflow시 ``assert``, ``exception``, 혹은 무반응을 사용자가 설정할 수 있도록 변경<br>
        ``` C++
         #define CGDK_NO_BOUND_CHECK // bound 검사를 하지 않음(assert나 exception 던지지 않음)<br>
         #define CGD_DISABLE_ASSERT // bound 범위 밖 조작의 경우에도 assert 발생를 발생하지 않고 (Debug 모드일 때만 해당) 그냥 예외를 바로 짐.<br>
        ```
     - 구조체 직렬화(structure serialzation)시 stack overflow 발생 상황 줄임.<br>
      구조체 직렬화는 지역 변수를 활용하기 때문에 지나치 큰 변수의 직렬화시 stack overflow가 날 수 있었다.<br>
      최대한 지역 변수의 사용을 최소화함으로 인해 stack에 의한 제한을 많이 완화 했음.<br>
     - unreal 3d를 지원하기 위한 기능. <br>

   * buffer(``_basic_buffer``) <br>
     - ``_basic_buffer``(``buffer``) 배열로 초기화 기능 추가<br>
     - ``remained()``함수 추가 - 원본 버퍼의 남은 영역을 ``buffer``로 만들어 리턴해 주는 함수<br>
     - ``append``시 return값이 모두 reference형에서 오는 오류 수정 (기본형일 경우만 reference 리턴값 가짐)<br>
     - 중복 코드 제거 <br>
     - ``buffer_view``의 ``extract``시 오류 수정<br>
     - ``extract_multi`` 시 ``own_ptr<T>`` 동작 오류 수정(``CGDK10``에서 사용할 경우에만 해당)<br>
   * ``_shared_buffer`` <br>
     - ``remained()``함수 추가. 원본 버퍼의 남은 버퍼를 ``shared_buffer``로 만들어 리턴해주는 함수<br>
 <br>
   * toturial 정리 <br>
    - tutorial 내용과 설명을 일부 변경<br>
 <br>

## CGDK 3.0 (2022.07.10) <br>
   ``CGD.buffer``에서 ``CGDK.buffer``로 명칭 변경<br>
   #### (C++) <br>
   - ``CGDK::buffer_view``, ``CGDK::buffer``, ``CGDK::shared_buffer``로 ``buffer`` 세분화<br>
     ``CGDK::buffer_view``는 ``extract<T>``와 ``front<T>`` 기능만 가지며 ``append<T>``는 사용 불가능함.<br>
     ``CGDK::buffer``는 ``CGDK::buffer_view``를 상속받아 ``append<T>`` 기능이 추가됨. <br>
     ``CGDK::shared_bufer``는 스마트 포인터를 사용한 버퍼가 구현되어 메모리의 해제를 자동 관리함.<br>
   - 복합형 멤버를 가진 구조체 직렬화 지원<br>
     ``std:string``, ``std::vector<T>`` 등등을 멤버로 가진 구조체(``struct`` 혹은 ``class``)도 ``append<T>``, ``extract<T>``로 바로 직렬화 가능<br>
   - ``get_size_of<T>()`` 직렬화될 크기 업는 함수 추가.<br>
   - C++17 지원 => ``std::string_view`` 등등 ...<br>
   - C++20 지원 => ``std::span<T>`` 등등...<br>
   - unreal 자료구조 지원 추가 (``FString``, ``FStringView``, ``TAraay<T>``, ``TLinkedListBase<T>``. ``TMapBase<K,V>`` ... 등등<br>
   - 형식 문자열을 기존 ``sprintf``에서 ``fmt::format`` 혹은 ``std::format`` 으로 변경<br>
   - ``std::tuple<T...>``, ``std::tie<T...>`` 지원<br>
   - ``CGDK::buffer``의 ``append``, ``extract`` 지원<br>
   - 문자열 변환 기능을 가진 ``appened_text<T>`` 추가<br>
 <br>

   #### (C#)  <br>
   - ``get_size_of<T>`` 지원<br>
   - ``.NET``, ``.NET.core``, ``.NET.framework`` 등등 다양한 플랫폼 지원.<br>

------------------------------------------------------------------------------------- <br>
## 2.0.3pre (2015.7.3)
   #### (C++)
   - ``CGD::buffer::extract(SKIP)`` 함수 추가.<br>
   - ``CGD::buffer::operator>>(SKIP)`` 추가.<br>
   - ``CGD::buffer::_prepend_tuple`` 함수 오타 수정<br>
   - gcc용 C++11버전 지원<br>
     gcc에서도 C++11지원을 위해 config 수정<br>
     gcc warning disable 추가.<br>
     gcc일 경우 _aligned_malloc(msvc용) 대신 ``malloc``(standard c++)으로 사용<br>
     ``is_memcopy_able`` gcc 지원용으로 수정<br>
   - ``CGD::TIME`` 관련 오류 수정<br>
   - ``std::tuple<T...>`` 지원 오류 수정<br>
   - ``_Xappend_string_format()``함수 리펙토링<br>

## 2.0.2pre (2015.6.26)
   #### (C++)
   - Linux 지원. (``Linux GCC``, ``cygwin``, ``MinGW``, ``Solaris``,  C++11이상 지원 필요)<br>
 <br>

   - 버그 수정<br>
     - ``CGD::buffer::_append_array`` 함수: ``_Count``가 0개일 경우 _Data가 ``nullptr``라도 허용하도록 수정.<br>
     - ``CGD::buffer::_append_array`` 함수: ``_Count``가 0개일 경우 _Data가 ``nullptr``라도 허용하도록 수정.<br>
     - ``CGD::buffer::_extract_string_copy``: ``_LengthInWords`` 변수명 오류 수정<br>
     - ``string`` 처리 과정 중 ``NULL``이 ``char``형으로 캐티팅되지 않아 뜨는 warning 수정.<br>
     - ``struct CGD::text<T>: operator`` 정의 오류 수정<br>
     - ``CGD::_Xextract_container_CGPTR_list`` 함수 오류 수정<br>
     - ``CGD::append_string(const const_string<T,N>& _String)``: 컴파일 오류 수정<br>
     - ``CGD::ptr::_prepend_string_format()`` 함수 오타로 인한 컴파일 오류 수정.<br>
     - ``CGD::ptr::_append_string_format`` 스트링 길이 계산 오류 수정<br>
     - ``CGD::ptr::_extract_string_copy()``함수 파라미터 이름 오류 수정.<br>
 <br>

## 2.0.1pre (2015.2.26)
   - visual studio 2010용 Project 추가<br>
   - C++용 ``CGD::buffer`` ``Example01`` 내용 보강<br>
   - C++용 ``CGD::ptr`` 오타로 인한 오류 수정<br>
   - C++용 vs2013 컴파일시 Warning 수정<br>
 <br>

## 2.0pre (2015.1.5) 
   - ``CGCII`` 프로젝트에서 독립 프로젝트로 분리<br>
   - ``CGDK 8.0``부터 포함되는 ``CCGBuffer``의 기반<br>
   - 클래스명 변경<br>
     ``CGBUF``     -> ``CGD::buffer`` <br>
     ``CCGMemPtr`` -> ``CGD::ptr``<br>
 <br>
   - 함수명이 전부 소문자로 바뀌었습니다.(예, ``Append`` -> ``append``, ``Extract`` -> ``extract``)<br>
   - 함수명이 대폭 변경<br>
  
       ``Append<T>``      -> ``append<T>``<br>
       ``ExtractHead<T>`` -> ``extract<T>``<br>
       ``ExtractTail<T>`` -> ``subtract<T>``<br>
       ``Head<T>``        -> ``front<T>``<br>
       ``Tail<T>``        -> ``back<T>``<br>
 <br>
   - C++11 기준 ``template meta programming``이 적용<br>
   - ``meta programming``이 적용되어 ``vector``/``list`` 등의 복합형을 동일이름으로 동작가능<br>
   - ``meta programming``이 적용되어 ``array``, ``vector<T>``와 같은 복합형은 Block copy를 지원해 성능을 향상<br>
   - ``std::string``/``std::wstring``뿐만 아니라 ``char16_t``, ``char32_t`` 등 다양한 문자열을 지원합니다<br>
   - ``literal``로 작성된 문자열은 실시간으로 문자열을 길이를 계산하는 것이 아니라 컴파일 타임에 계산되어 적용(``constexpr`` 일부 지원)<br>
   - ``vector``/``array``/``string`` 등의 복합형 객체의 다계층을 지원<br>
   - C#은 ``struct``를 통해 Heterogenous형을 지원<br>
   - C++버전은 ``std::tuple``을 통해 Heterogenous 복합형을 지원<br>
   - ``std::initializer_list``를 지원<br>
   - C++버전은 ``prepend`` 기능이 추가<br>
   - C++버전은 배열형 ``extract`` 기능도 추가<br>
   - 웹서버 통신에 필요한 형식 추가(``'\r\n'``을 사용하는 문자열 처리 추가)<br>
   - ``r-value`` 관련 오류 가능성 수정<br>
 <br>

## 1.0   CGDK 7.0까지 포함되어 있던 CCGBuffer     <br>
