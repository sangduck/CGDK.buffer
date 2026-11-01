#include "pch.h"
#include <set>

TEST(CGDK_buffer_coverage, advancing_past_end_rejects_and_preserves_view)
{
    char data[4]{}; CGDK::buffer_view view(data,4);
    EXPECT_THROW((void)(view + CGDK::offset{5}), std::length_error);
    EXPECT_THROW(view += CGDK::offset{5}, std::length_error);
    EXPECT_EQ(view.data(),data); EXPECT_EQ(view.size(),4u);
}
TEST(CGDK_buffer_coverage, zero_string_length_is_invalid)
{
    COUNT_T length=0; CGDK::buffer_view view(&length,sizeof(length));
    EXPECT_THROW((void)view.extract<std::string>(), std::length_error);
    EXPECT_EQ(view.size(),sizeof(length));
}
TEST(CGDK_buffer_coverage, front_rejects_missing_string_terminator)
{
    auto b=alloc_shared_buffer(32); b.append(std::string("abc")); b.data()[b.size()-1]='x';
    CGDK::buffer_view view=b;
    EXPECT_THROW((void)view.front<std::string>(), std::out_of_range);
    EXPECT_EQ(view.data(),b.data()); EXPECT_EQ(view.size(),b.size());
}
TEST(CGDK_buffer_coverage, fixed_array_rejects_larger_wire_count)
{
    auto b=make_shared_buffer(std::vector<int>{1,2,3});
    EXPECT_THROW((void)(b.extract<std::array<int,2>>()),std::length_error);
}
TEST(CGDK_buffer_coverage, missing_text_delimiter_preserves_view)
{
    char data[]="abc"; CGDK::buffer_view view(data,3);
    EXPECT_TRUE(view.extract_text('|').empty());
    EXPECT_EQ(view.data(),data); EXPECT_EQ(view.size(),3u);
}
TEST(CGDK_buffer_coverage, empty_nested_view_preserves_trailing_field)
{
    auto b=alloc_shared_buffer(32); b.append(CGDK::buffer_view{}); b.append<uint32_t>(73);
    auto view=b.extract<CGDK::buffer_view>(); EXPECT_TRUE(view.empty());
    EXPECT_EQ(b.extract<uint32_t>(),73u); EXPECT_TRUE(b.empty());
}
TEST(CGDK_buffer_coverage, null_container_front_does_not_consume_data)
{
    auto b=alloc_shared_buffer(32); b.append<COUNT_T>(-1); b.append<uint32_t>(73);
    CGDK::buffer_view view=b;
    EXPECT_TRUE(view.front<std::vector<int>>().empty());
    EXPECT_TRUE(view.front<std::list<int>>().empty());
    EXPECT_EQ(view.size(),b.size()); EXPECT_EQ(view.data(),b.data());
}
TEST(CGDK_buffer_coverage, empty_map_extract_clears_destination)
{
    auto b=make_shared_buffer(std::map<int,int>{}); std::map<int,int> destination{{1,2}};
    b.extract_to(destination); EXPECT_TRUE(destination.empty()); EXPECT_TRUE(b.empty());
}
