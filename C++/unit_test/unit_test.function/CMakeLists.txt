add_executable(CGDK.buffer.unit_test.function
    pch.cpp test_data.cpp test_buffer_view.cpp test_shared_buffer.cpp test_regression.cpp test_coverage.cpp test_coverage_extra.cpp test_review.cpp test_perf_r12160.cpp test_flat_containers.cpp test_struct_layout.cpp
    test_header_buffer.cpp test_header_shared_buffer.cpp)
cgdk_buffer_test(CGDK.buffer.unit_test.function)
