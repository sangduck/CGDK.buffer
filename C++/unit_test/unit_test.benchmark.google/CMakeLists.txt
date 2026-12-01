# ----------------------------------------------------------------------------
# Google Benchmark based benchmarks for CGDK::buffer
#
#   - find_package(benchmark) first (vcpkg : "benchmark" in ../vcpkg.json).
#   - not found : -DCGDK_BUFFER_FETCH_GOOGLE_BENCHMARK=ON downloads it with FetchContent,
#                 otherwise this target is skipped (the other tests still build).
# ----------------------------------------------------------------------------
find_package(benchmark CONFIG QUIET)

if(NOT benchmark_FOUND)
    if(CGDK_BUFFER_FETCH_GOOGLE_BENCHMARK)
        include(FetchContent)
        set(BENCHMARK_ENABLE_TESTING OFF CACHE BOOL "" FORCE)
        set(BENCHMARK_ENABLE_GTEST_TESTS OFF CACHE BOOL "" FORCE)
        set(BENCHMARK_ENABLE_INSTALL OFF CACHE BOOL "" FORCE)
        set(BENCHMARK_INSTALL_DOCS OFF CACHE BOOL "" FORCE)
        set(BENCHMARK_ENABLE_WERROR OFF CACHE BOOL "" FORCE)
        FetchContent_Declare(googlebenchmark
            GIT_REPOSITORY https://github.com/google/benchmark.git
            GIT_TAG v1.9.4
            GIT_SHALLOW TRUE)
        FetchContent_MakeAvailable(googlebenchmark)
    else()
        message(STATUS "CGDK.buffer: Google Benchmark not found - unit_test.benchmark.google skipped "
                       "(install 'benchmark' or set -DCGDK_BUFFER_FETCH_GOOGLE_BENCHMARK=ON)")
        return()
    endif()
endif()

set(target CGDK.buffer.unit_test.benchmark.google)
add_executable(${target} bench_serialize.cpp bench_sequential.cpp)
target_compile_features(${target} PRIVATE cxx_std_20)
target_include_directories(${target} PRIVATE "${CMAKE_CURRENT_SOURCE_DIR}/../../include")
target_link_libraries(${target} PRIVATE benchmark::benchmark benchmark::benchmark_main)
if(MSVC)
    target_compile_options(${target} PRIVATE /utf-8 /EHsc /bigobj)
endif()

# smoke test : every case runs once (checks the round-trip of the benchmark data, not a measurement)
add_test(NAME ${target} COMMAND ${target} --benchmark_min_time=1x)
