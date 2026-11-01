#include <cgdk/shared_buffer>
#include <gtest/gtest.h>

TEST(CGDK_buffer_headers, shared_buffer_is_self_contained)
{
    auto buffer = alloc_shared_buffer(16);
    buffer.append<int>(42);
    EXPECT_EQ(buffer.extract<int>(), 42);
}
