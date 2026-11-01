#include "pch.h"
#include <map>
#include <vector>
#include <string>
#include <cgdk/shared_buffer>

#ifndef CGDK_BUFFER_BENCHMARK_ITERATIONS
#define CGDK_BUFFER_BENCHMARK_ITERATIONS 1000000
#endif

TEST(CGDK_buffer_benchmark_complex, nested_container_round_trip)
{
    using message = std::map<std::string, std::vector<int>>;
    const message source{{"first", {1, 2, 3, 4}}, {"second", {10, 20}}, {"empty", {}}};
    auto buffer = alloc_shared_buffer(CGDK::get_size_of(source));
    for (int i = 0; i < CGDK_BUFFER_BENCHMARK_ITERATIONS; ++i)
    {
        auto write = buffer;
        write.append(source);
        EXPECT_EQ(write.size(), CGDK::get_size_of(source));
        auto result = write.extract<message>();
        EXPECT_EQ(result, source);
        EXPECT_EQ(write.size(), 0u);
    }
}
