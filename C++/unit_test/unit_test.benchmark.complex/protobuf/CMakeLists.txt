add_custom_command(
    OUTPUT "${CMAKE_CURRENT_BINARY_DIR}/messages_test.pb.cc" "${CMAKE_CURRENT_BINARY_DIR}/messages_test.pb.h"
    COMMAND protobuf::protoc --cpp_out=${CMAKE_CURRENT_BINARY_DIR}
        --proto_path=${CMAKE_CURRENT_SOURCE_DIR} "${CMAKE_CURRENT_SOURCE_DIR}/messages_test.proto"
    DEPENDS messages_test.proto protobuf::protoc VERBATIM)
target_sources(CGDK.buffer.unit_test.benchmark.complex PRIVATE "${CMAKE_CURRENT_BINARY_DIR}/messages_test.pb.cc")
target_include_directories(CGDK.buffer.unit_test.benchmark.complex PRIVATE "${CMAKE_CURRENT_BINARY_DIR}/..")
target_link_libraries(CGDK.buffer.unit_test.benchmark.complex PRIVATE protobuf::libprotobuf)
add_custom_target(cgdk_protobuf_complex DEPENDS "${CMAKE_CURRENT_BINARY_DIR}/messages_test.pb.cc" "${CMAKE_CURRENT_BINARY_DIR}/messages_test.pb.h")
add_dependencies(CGDK.buffer.unit_test.benchmark.complex cgdk_protobuf_complex)
