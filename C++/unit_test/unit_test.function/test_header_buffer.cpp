#include <cgdk/buffer>
#include <gtest/gtest.h>

TEST(CGDK_buffer_headers, buffer_is_self_contained)
{
    char data[16]{};
    CGDK::buffer buffer(data);
    buffer.append<int>(42);
    EXPECT_EQ(buffer.extract<int>(), 42);
}
