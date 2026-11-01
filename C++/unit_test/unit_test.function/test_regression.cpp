#include "pch.h"
#include <map>
#include <limits>

TEST(CGDK_buffer_regression, data_offset_near_capacity)
{
    auto buffer = alloc_shared_buffer(256);
    buffer.add_size(buffer.get_remained_size() - 2);
    ASSERT_EQ(buffer.get_remained_size(), 2u);
    EXPECT_EQ(reinterpret_cast<char*>(buffer.data<uint16_t>(16)), buffer.data() + 16);
    EXPECT_NO_THROW((void)buffer.data<const uint32_t>(buffer.size() - 4));
    EXPECT_EQ(buffer.data<char>(100), buffer.data(100));
}

TEST(CGDK_buffer_regression, front_text_preserves_cursor)
{
    char data[] = "first|second";
    CGDK::buffer_view view(data, sizeof(data) - 1);
    EXPECT_EQ(view.front_text('|'), "first");
    EXPECT_EQ(view.front_text(CGDK::size{6}, 6), "second");
    EXPECT_EQ(view.data(), data);
    EXPECT_EQ(view.size(), sizeof(data) - 1);
}

TEST(CGDK_buffer_regression, reference_extract_updates_storage)
{
    auto buffer = alloc_shared_buffer(64);
    buffer.append<int>(42);
    CGDK::buffer_view view = buffer;
    auto& value = view.extract<int&>();
    value = 73;
    EXPECT_EQ(buffer.front<int>(), 73);
    EXPECT_EQ(view.size(), 0u);
}

TEST(CGDK_buffer_regression, truncated_extract_preserves_cursor)
{
    char data[1]{};
    CGDK::buffer_view view(data, sizeof(data));
    EXPECT_THROW((void)view.extract<uint32_t>(), std::overflow_error);
    EXPECT_EQ(view.data(), data);
    EXPECT_EQ(view.size(), sizeof(data));
}

TEST(CGDK_buffer_regression, append_over_capacity_preserves_size)
{
    char data[4]{};
    CGDK::buffer buffer(data);
    buffer.append<uint32_t>(42);
    EXPECT_THROW(buffer.append<uint32_t>(43), std::overflow_error);
    EXPECT_EQ(buffer.size(), 4u);
    EXPECT_EQ(buffer.front<uint32_t>(), 42u);
}

TEST(CGDK_buffer_regression, shared_copy_and_clone_lifetime)
{
    auto buffer = alloc_shared_buffer(64);
    buffer.append<int>(42);
    auto copy = buffer;
    auto clone = buffer.clone();
    copy.front<int&>() = 73;
    EXPECT_EQ(buffer.front<int>(), 73);
    EXPECT_EQ(clone.front<int>(), 42);
    buffer = decltype(buffer){};
    EXPECT_EQ(copy.extract<int>(), 73);
}

TEST(CGDK_buffer_regression, move_transfers_ownership)
{
    auto buffer = alloc_shared_buffer(64);
    buffer.append(std::string("payload"));
    auto moved = std::move(buffer);
    EXPECT_EQ(buffer.size(), 0u);
    EXPECT_EQ(moved.extract<std::string>(), "payload");
    EXPECT_EQ(moved.size(), 0u);
}

TEST(CGDK_buffer_regression, nested_container_round_trip)
{
    const std::map<std::string, std::vector<int>> source{{"first", {1, 2, 3}}, {"empty", {}}};
    auto buffer = make_shared_buffer(source);
    EXPECT_EQ(buffer.size(), CGDK::get_size_of(source));
    auto decoded = buffer.extract<std::map<std::string, std::vector<int>>>();
    EXPECT_EQ(decoded, source);
    EXPECT_EQ(buffer.size(), 0u);
}

TEST(CGDK_buffer_regression, type_hash_wire_compatibility)
{
    using namespace CGDK;
    constexpr auto hash = get_type_hash_of<int32_t, uint64_t>();
    static_assert(std::is_same_v<std::remove_cv_t<decltype(get_type_hash_of<int32_t>())>, uint32_t>);
    EXPECT_EQ(hash, 0xd0a96afdc3c1fa61ull);
    EXPECT_EQ((get_type_hash_of<std::string, uint64_t>()), 0x22e8e1fa9d35bb46ull);
    EXPECT_EQ((get_type_hash_of<std::vector<int32_t>, uint64_t>()), 0xc570a55150940ac8ull);
    EXPECT_EQ(get_type_hash_of<int32_t>(), static_cast<uint32_t>(hash ^ (hash >> 32)));
    EXPECT_EQ(get_type_hash_of<const int32_t&>(), get_type_hash_of<int32_t>());
    EXPECT_NE(get_type_hash_of<int32_t>(), get_type_hash_of<uint32_t>());
    EXPECT_EQ(get_type_hash_of<std::string>(), get_type_hash_of<std::string_view>());
    EXPECT_EQ(get_type_hash_of<CGDK::shared_buffer>(), get_type_hash_of<CGDK::buffer_view>());
}

TEST(CGDK_buffer_regression, append_text_string_pointer_and_array)
{
    char data[128]{};
    CGDK::buffer buffer(data);
    const char* pointer = "pointer";
    buffer.append_text(pointer);
    buffer.append_text("literal");
    buffer.append_text(std::string("string"));
    buffer.append_text(std::string_view("view"));
    EXPECT_EQ(buffer.front_text(CGDK::size{24}), "pointerliteralstringview");
}

namespace
{
template<class T>
class CGDK_buffer_string_edges : public ::testing::Test {};
using BufferCharacterTypes = ::testing::Types<char, wchar_t, char8_t, char16_t, char32_t>;
TYPED_TEST_SUITE(CGDK_buffer_string_edges, BufferCharacterTypes);

TYPED_TEST(CGDK_buffer_string_edges, embedded_null_round_trip)
{
    using string_type = std::basic_string<TypeParam>;
    const string_type source{TypeParam('A'), TypeParam(0), TypeParam('Z')};
    auto buffer = make_shared_buffer(source);
    EXPECT_EQ(buffer.size(), sizeof(COUNT_T) + (source.size() + 1) * sizeof(TypeParam));
    CGDK::const_buffer_view view = buffer;
    const auto decoded = view.template extract<string_type>();
    EXPECT_EQ(decoded.size(), source.size());
    EXPECT_TRUE(decoded == source);
    EXPECT_TRUE(view.empty());
    EXPECT_TRUE(buffer.template front<string_type>() == source);
}

TYPED_TEST(CGDK_buffer_string_edges, null_pointer_uses_explicit_wire_marker)
{
    const TypeParam* source = nullptr;
    EXPECT_EQ(CGDK::get_size_of(source), sizeof(COUNT_T));
    auto buffer = alloc_shared_buffer(64);
    buffer.append(source);
    buffer.append<uint32_t>(73);
    EXPECT_EQ(buffer.front<COUNT_T>(), -1);
    auto decoded = buffer.template extract<std::basic_string_view<TypeParam>>();
    EXPECT_EQ(decoded.data(), nullptr);
    EXPECT_EQ(buffer.extract<uint32_t>(), 73u);
    EXPECT_TRUE(buffer.empty());
}

TYPED_TEST(CGDK_buffer_string_edges, empty_string_preserves_next_field)
{
    using string_type = std::basic_string<TypeParam>;
    auto buffer = alloc_shared_buffer(64);
    buffer.append(string_type{});
    buffer.append<uint32_t>(0x12345678u);
    EXPECT_TRUE(buffer.template extract<string_type>().empty());
    EXPECT_EQ(buffer.extract<uint32_t>(), 0x12345678u);
    EXPECT_TRUE(buffer.empty());
}

class CGDK_buffer_truncated_prefix : public ::testing::TestWithParam<int> {};

TEST_P(CGDK_buffer_truncated_prefix, string_rejects_incomplete_length)
{
    COUNT_T count = 1;
    CGDK::buffer_view view(&count, static_cast<std::size_t>(GetParam()));
    const auto original = view;
    EXPECT_THROW((void)view.extract<std::string>(), std::length_error);
    EXPECT_EQ(view.data(), original.data());
    EXPECT_EQ(view.size(), original.size());
}

TEST_P(CGDK_buffer_truncated_prefix, vector_rejects_incomplete_count)
{
    COUNT_T count = 1;
    CGDK::buffer_view view(&count, static_cast<std::size_t>(GetParam()));
    const auto original = view;
    EXPECT_THROW((void)view.extract<std::vector<int>>(), std::overflow_error);
    EXPECT_EQ(view.data(), original.data());
    EXPECT_EQ(view.size(), original.size());
}

INSTANTIATE_TEST_SUITE_P(ByteLengths, CGDK_buffer_truncated_prefix,
    ::testing::Range(0, static_cast<int>(sizeof(COUNT_T))));

class CGDK_buffer_invalid_count : public ::testing::TestWithParam<COUNT_T> {};

TEST_P(CGDK_buffer_invalid_count, vector_extract_rejects_count_without_payload)
{
    auto count = GetParam();
    CGDK::buffer_view view(&count, sizeof(count));
    EXPECT_THROW((void)view.extract<std::vector<int>>(), std::length_error);
}

TEST_P(CGDK_buffer_invalid_count, vector_front_rejects_count_without_moving_cursor)
{
    auto count = GetParam();
    CGDK::buffer_view view(&count, sizeof(count));
    EXPECT_THROW((void)view.front<std::vector<int>>(), std::length_error);
    EXPECT_EQ(view.data(), reinterpret_cast<char*>(&count));
    EXPECT_EQ(view.size(), sizeof(count));
}

TEST_P(CGDK_buffer_invalid_count, string_vector_rejects_count_before_allocation)
{
    auto count = GetParam();
    CGDK::buffer_view view(&count, sizeof(count));
    EXPECT_THROW((void)view.extract<std::vector<std::string>>(), std::length_error);
}

INSTANTIATE_TEST_SUITE_P(ForgedCounts, CGDK_buffer_invalid_count,
    ::testing::Values(COUNT_T(-2), COUNT_T(2),
        (std::numeric_limits<COUNT_T>::max)()));
}

TEST(CGDK_buffer_regression, string_rejects_missing_terminator)
{
    auto buffer = alloc_shared_buffer(64);
    buffer.append(std::string("abc"));
    buffer.data()[buffer.size() - 1] = 'x';
    CGDK::buffer_view view = buffer;
    EXPECT_THROW((void)view.extract<std::string>(), std::length_error);
    EXPECT_EQ(view.data(), buffer.data());
    EXPECT_EQ(view.size(), buffer.size());
}

TEST(CGDK_buffer_regression, string_rejects_truncated_payload)
{
    auto buffer = alloc_shared_buffer(64);
    buffer.append(std::string("abc"));
    CGDK::buffer_view view(buffer.data(), buffer.size() - 1);
    const auto original = view;
    EXPECT_THROW((void)view.extract<std::string>(), std::overflow_error);
    EXPECT_EQ(view.data(), original.data());
    EXPECT_EQ(view.size(), original.size());
}

TEST(CGDK_buffer_regression, null_string_marker_preserves_next_field)
{
    auto buffer = alloc_shared_buffer(64);
    buffer.append<COUNT_T>(-1);
    buffer.append<uint32_t>(73);
    EXPECT_TRUE(buffer.extract<std::string>().empty());
    EXPECT_EQ(buffer.extract<uint32_t>(), 73u);
    EXPECT_TRUE(buffer.empty());
}

TEST(CGDK_buffer_regression, empty_and_null_vector_markers_preserve_next_field)
{
    for (COUNT_T count : {COUNT_T(0), COUNT_T(-1)})
    {
        auto buffer = alloc_shared_buffer(64);
        buffer.append(count);
        buffer.append<uint32_t>(73);
        EXPECT_TRUE(buffer.extract<std::vector<int>>().empty());
        EXPECT_EQ(buffer.extract<uint32_t>(), 73u);
        EXPECT_TRUE(buffer.empty());
    }
}

TEST(CGDK_buffer_regression, extracted_slice_keeps_source_alive)
{
    auto buffer = alloc_shared_buffer(64);
    buffer.append<uint32_t>(42);
    buffer.append<uint32_t>(73);
    auto slice = buffer.extract(CGDK::size{sizeof(uint32_t)});
    EXPECT_EQ(buffer.extract<uint32_t>(), 73u);
    buffer = decltype(buffer){};
    EXPECT_EQ(slice.extract<uint32_t>(), 42u);
    EXPECT_TRUE(slice.empty());
}

TEST(CGDK_buffer_regression, shared_copies_have_independent_cursors)
{
    auto buffer = alloc_shared_buffer(64);
    buffer.append<uint32_t>(42);
    buffer.append<uint32_t>(73);
    auto copy = buffer;
    EXPECT_EQ(copy.extract<uint32_t>(), 42u);
    EXPECT_EQ(copy.size(), sizeof(uint32_t));
    EXPECT_EQ(buffer.size(), 2 * sizeof(uint32_t));
    EXPECT_EQ(buffer.front<uint32_t>(), 42u);
    EXPECT_EQ(copy.extract<uint32_t>(), 73u);
}

TEST(CGDK_buffer_regression, exact_capacity_round_trip)
{
    const std::string source = "exact capacity";
    auto buffer = alloc_shared_buffer(CGDK::get_size_of(source));
    buffer.append(source);
    EXPECT_EQ(buffer.get_remained_size(), 0u);
    EXPECT_EQ(buffer.extract<std::string>(), source);
    EXPECT_TRUE(buffer.empty());
}
