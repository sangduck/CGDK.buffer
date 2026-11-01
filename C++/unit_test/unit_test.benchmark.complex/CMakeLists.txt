add_executable(CGDK.buffer.unit_test.benchmark.complex pch.cpp test_cgdk.cpp)
cgdk_buffer_test(CGDK.buffer.unit_test.benchmark.complex)
target_compile_definitions(CGDK.buffer.unit_test.benchmark.complex PRIVATE
    CGDK_BUFFER_BENCHMARK_ITERATIONS=${CGDK_BUFFER_BENCHMARK_ITERATIONS})
if(CGDK_BUFFER_COMPARE_SERIALIZERS)
    add_subdirectory(protobuf)
    target_sources(CGDK.buffer.unit_test.benchmark.complex PRIVATE test_protobuf.cpp)
endif()
