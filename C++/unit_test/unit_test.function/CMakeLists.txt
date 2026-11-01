add_executable(CGDK.buffer.unit_test.function
    pch.cpp test_data.cpp test_buffer_view.cpp test_shared_buffer.cpp test_regression.cpp test_coverage.cpp
    test_header_buffer.cpp test_header_shared_buffer.cpp)
cgdk_buffer_test(CGDK.buffer.unit_test.function)
