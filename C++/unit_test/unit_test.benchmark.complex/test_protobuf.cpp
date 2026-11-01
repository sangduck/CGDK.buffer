#include "pch.h"
#include <protobuf/messages_test.pb.h>

#ifndef CGDK_BUFFER_BENCHMARK_ITERATIONS
#define CGDK_BUFFER_BENCHMARK_ITERATIONS 1000000
#endif

TEST(CGDK_buffer_benchmark_complex, protobuf_struct_round_trip)
{
    tutorial::protobuf_message_struct source;
    source.set_value_1(-42);
    source.set_value_2("payload");
    source.add_value_3(1);
    source.add_value_3(2);
    source.add_value_3(3);
    source.set_value_4(123456789);
    (*source.mutable_value_5())["first"] = 10;
    (*source.mutable_value_5())["second"] = 20;
    for (int i = 0; i < CGDK_BUFFER_BENCHMARK_ITERATIONS; ++i)
    {
        std::string wire;
        ASSERT_TRUE(source.SerializeToString(&wire));
        tutorial::protobuf_message_struct result;
        ASSERT_TRUE(result.ParseFromString(wire));
        EXPECT_EQ(result.value_1(), source.value_1());
        EXPECT_EQ(result.value_2(), source.value_2());
        ASSERT_EQ(result.value_3_size(), source.value_3_size());
        for (int j = 0; j < source.value_3_size(); ++j)
            EXPECT_EQ(result.value_3(j), source.value_3(j));
        EXPECT_EQ(result.value_4(), source.value_4());
        ASSERT_EQ(result.value_5_size(), source.value_5_size());
        for (const auto& item : source.value_5())
        {
            auto found = result.value_5().find(item.first);
            ASSERT_NE(found, result.value_5().end());
            EXPECT_EQ(found->second, item.second);
        }
    }
}
