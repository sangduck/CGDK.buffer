set(generated_headers)
foreach(index RANGE 1 7)
    set(schema "${CMAKE_CURRENT_SOURCE_DIR}/messages_test_${index}.fbs")
    set(header "${CMAKE_CURRENT_BINARY_DIR}/messages_test_${index}_generated.h")
    add_custom_command(OUTPUT "${header}"
        COMMAND flatbuffers::flatc --cpp -o "${CMAKE_CURRENT_BINARY_DIR}" "${schema}"
        DEPENDS "${schema}" flatbuffers::flatc VERBATIM)
    list(APPEND generated_headers "${header}")
endforeach()
target_sources(CGDK.buffer.unit_test.benchmark.basic PRIVATE ${generated_headers})
target_include_directories(CGDK.buffer.unit_test.benchmark.basic PRIVATE "${CMAKE_CURRENT_BINARY_DIR}/..")
target_link_libraries(CGDK.buffer.unit_test.benchmark.basic PRIVATE flatbuffers::flatbuffers)
add_custom_target(cgdk_flatbuffers_basic DEPENDS ${generated_headers})
add_dependencies(CGDK.buffer.unit_test.benchmark.basic cgdk_flatbuffers_basic)
