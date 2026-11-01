add_executable(CGDK.buffer.unit_test.benchmark.basic pch.cpp common_data.cpp test_cgdk.cpp)
cgdk_buffer_test(CGDK.buffer.unit_test.benchmark.basic)
target_compile_definitions(CGDK.buffer.unit_test.benchmark.basic PRIVATE
    CGDK_BUFFER_BENCHMARK_ITERATIONS=${CGDK_BUFFER_BENCHMARK_ITERATIONS})
if(CGDK_BUFFER_COMPARE_SERIALIZERS)
    add_subdirectory(protobuf)
    add_subdirectory(flatbuffers)
    target_sources(CGDK.buffer.unit_test.benchmark.basic PRIVATE test_protobuf.cpp test_flatbuffers.cpp)
endif()
