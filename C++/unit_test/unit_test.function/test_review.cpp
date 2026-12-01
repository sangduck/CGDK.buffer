#include "pch.h"
#include <map>
#include <set>
#include <deque>
#include <limits>
#include <unordered_set>
#include <span>

//-----------------------------------------------------------------------------
// review tests (2026-11-15)
//  - one test (or more) per bug found by the review, plus coverage gaps
//  - the 'bug_' tests failed (or did not compile) before the fix
//-----------------------------------------------------------------------------
namespace
{
	// - writes a raw COUNT_T (and a few zero bytes) to an aligned local array
	struct raw_count_buffer
	{
		alignas(8) char memory[64]{};
		CGDK::buffer	buf{ memory };

		explicit raw_count_buffer(COUNT_T _count, std::size_t _zero_words = 2)
		{
			buf.append<COUNT_T>(_count);
			for (std::size_t i = 0; i < _zero_words; ++i)
				buf.append<uint32_t>(0);
		}
		CGDK::buffer_view view() const { return CGDK::buffer_view(buf.data(), buf.size()); }
	};

	template <class T> std::basic_string<T> make_text(const char* _ascii)
	{
		std::basic_string<T> result;
		for (; *_ascii != 0; ++_ascii)
			result.push_back(static_cast<T>(*_ascii));
		return result;
	}

	enum class eREVIEW : uint16_t { A = 1, B = 0x1234 };
}

//-----------------------------------------------------------------------------
// 1) shared_buffer::reserve()/resize() (standalone build allocated an empty Imemory)
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_reserve_on_empty_buffer_allocates_capacity)
{
	CGDK::shared_buffer buf;
	buf.reserve(64);
	EXPECT_GE(buf.capacity(), 64u);
	EXPECT_NO_THROW(buf.append<int>(42));
	EXPECT_EQ(buf.extract<int>(), 42);
}

TEST(CGDK_buffer_review, bug_reserve_keeps_existing_data)
{
	auto buf = alloc_shared_buffer(8);
	buf.append<int32_t>(7);
	buf.append<int32_t>(8);
	buf.reserve(128);
	EXPECT_GE(buf.capacity(), 128u);
	EXPECT_EQ(buf.size(), 8u);
	buf.append(std::string("tail"));
	EXPECT_EQ(buf.extract<int32_t>(), 7);
	EXPECT_EQ(buf.extract<int32_t>(), 8);
	EXPECT_EQ(buf.extract<std::string>(), "tail");
}

TEST(CGDK_buffer_review, bug_resize_on_empty_buffer)
{
	CGDK::shared_buffer buf;
	buf.resize(16);
	EXPECT_EQ(buf.size(), 16u);
	EXPECT_GE(buf.capacity(), 16u);
	EXPECT_NO_THROW(memset(buf.data(), 0x5a, buf.size()));
}

//-----------------------------------------------------------------------------
// 2) shared_buffer::operator=(const object_ptr_t&) / set_source(const object_ptr_t&) (did not compile)
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_assign_const_object_ptr)
{
	const CGDK::shared_buffer::object_ptr_t memory = std::make_shared<CGDK::memory_general>(32);

	CGDK::shared_buffer buf;
	buf = memory;

	EXPECT_EQ(buf.get_source(), memory);
	EXPECT_EQ(buf.size(), 0u);
	EXPECT_EQ(buf.capacity(), 32u);
	EXPECT_FALSE(buf.is_source_unique());	// - shared with 'memory'

	buf.append<uint64_t>(0x1122334455667788ull);
	EXPECT_EQ(buf.front<uint64_t>(), 0x1122334455667788ull);
}

TEST(CGDK_buffer_review, assign_moved_object_ptr)
{
	CGDK::shared_buffer::object_ptr_t memory = std::make_shared<CGDK::memory_general>(16);

	CGDK::shared_buffer buf;
	buf = std::move(memory);

	EXPECT_FALSE(memory);
	EXPECT_TRUE(buf.is_source_unique());
	EXPECT_EQ(buf.capacity(), 16u);
}

TEST(CGDK_buffer_review, bug_set_source_const_object_ptr)
{
	const CGDK::shared_buffer::object_ptr_t memory = std::make_shared<CGDK::memory_general>(24);

	CGDK::shared_buffer buf;
	buf.set_source(memory);

	EXPECT_EQ(buf.get_source(), memory);
	EXPECT_EQ(buf.get_lower_bound(), memory->get_lower_bound());
	EXPECT_EQ(buf.get_upper_bound(), memory->get_upper_bound());
}

//-----------------------------------------------------------------------------
// 3) text<T> comparison with std::basic_string_view<T> (did not compile)
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_text_compare_with_string_view)
{
	const CGDK::text<char> a("abc");
	EXPECT_TRUE(a == std::string_view("abc"));
	EXPECT_FALSE(a != std::string_view("abc"));
	EXPECT_TRUE(a < std::string_view("abd"));
	EXPECT_TRUE(a <= std::string_view("abc"));
	EXPECT_TRUE(a > std::string_view("abb"));
	EXPECT_TRUE(a >= std::string_view("abc"));

	const CGDK::text<wchar_t> w(L"xy");
	EXPECT_TRUE(w == std::wstring_view(L"xy"));
	EXPECT_TRUE(w != std::wstring_view(L"x"));
}

//-----------------------------------------------------------------------------
// 4) to_buffer_view(T(&)[N]) (did not compile: buffer_base is { size_, data_ })
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_to_buffer_view_from_array)
{
	char memory[8]{};
	auto whole = CGDK::to_buffer_view(memory);
	EXPECT_EQ(whole.data(), memory);
	EXPECT_EQ(whole.size(), 8u);

	auto part = CGDK::to_buffer_view(memory, 3);
	EXPECT_EQ(part.data(), memory);
	EXPECT_EQ(part.size(), 3u);
}

//-----------------------------------------------------------------------------
// 5) extract_text<T> for T != char (did not compile: T* assigned to char*)
//-----------------------------------------------------------------------------
template <class T>
static void review_extract_text_wide()
{
	const auto source = make_text<T>("ab|cd|");
	std::vector<T> memory(source.begin(), source.end());
	CGDK::buffer_view view(memory.data(), memory.size() * sizeof(T));

	auto first = view.extract_text<T>(static_cast<T>('|'));
	EXPECT_EQ(first, make_text<T>("ab"));
	EXPECT_EQ(view.size(), 3 * sizeof(T));
	EXPECT_EQ(reinterpret_cast<T*>(view.data()), memory.data() + 3);

	auto second = view.extract_text<T>(static_cast<T>('|'), static_cast<T>(0));	// - with modify
	EXPECT_EQ(second, make_text<T>("cd"));
	EXPECT_EQ(memory[5], static_cast<T>(0));
	EXPECT_TRUE(view.empty());
}
TEST(CGDK_buffer_review, bug_extract_text_wchar_t)	{ review_extract_text_wide<wchar_t>(); }
TEST(CGDK_buffer_review, bug_extract_text_char16_t)	{ review_extract_text_wide<char16_t>(); }
TEST(CGDK_buffer_review, bug_extract_text_char32_t)	{ review_extract_text_wide<char32_t>(); }

TEST(CGDK_buffer_review, bug_front_text_on_const_view)
{
	char memory[] = "ab|cd";
	const CGDK::buffer_view view(memory, 5);
	EXPECT_EQ(view.front_text('|'), "ab");
	EXPECT_EQ(view.front_text(CGDK::size{2}, 3), "cd");
	EXPECT_EQ(view.size(), 5u);
}

//-----------------------------------------------------------------------------
// 6) append_text<T>(integer)
//    - T != char wrote 1 byte per digit and added (digits * sizeof(T) * sizeof(T)) to size
//    - INT64_MIN printed garbage ('~v + 1' overflow)
//-----------------------------------------------------------------------------
template <class T, class V>
static std::basic_string<T> review_text_of(V _value)
{
	alignas(8) char memory[256]{};
	CGDK::buffer buf(memory);
	auto result = buf.append_text<T>(_value);
	EXPECT_EQ(result.data(), memory);
	EXPECT_EQ(result.size(), buf.size());
	EXPECT_EQ(buf.size() % sizeof(T), 0u);
	return std::basic_string<T>(reinterpret_cast<const T*>(memory), buf.size() / sizeof(T));
}
template <class T>
static void review_append_text_integer()
{
	EXPECT_EQ(review_text_of<T>(0), make_text<T>("0"));
	EXPECT_EQ(review_text_of<T>(7), make_text<T>("7"));
	EXPECT_EQ(review_text_of<T>(123), make_text<T>("123"));
	EXPECT_EQ(review_text_of<T>(-45), make_text<T>("-45"));
	EXPECT_EQ(review_text_of<T>(static_cast<int8_t>(-128)), make_text<T>("-128"));
	EXPECT_EQ(review_text_of<T>(static_cast<uint16_t>(65535)), make_text<T>("65535"));
	EXPECT_EQ(review_text_of<T>(std::numeric_limits<int32_t>::min()), make_text<T>("-2147483648"));
	EXPECT_EQ(review_text_of<T>(std::numeric_limits<int64_t>::max()), make_text<T>("9223372036854775807"));
	EXPECT_EQ(review_text_of<T>(std::numeric_limits<int64_t>::min()), make_text<T>("-9223372036854775808"));
	EXPECT_EQ(review_text_of<T>(std::numeric_limits<uint64_t>::max()), make_text<T>("18446744073709551615"));
}
TEST(CGDK_buffer_review, bug_append_text_integer_char)		{ review_append_text_integer<char>(); }
TEST(CGDK_buffer_review, bug_append_text_integer_wchar_t)	{ review_append_text_integer<wchar_t>(); }
TEST(CGDK_buffer_review, bug_append_text_integer_char16_t)	{ review_append_text_integer<char16_t>(); }
TEST(CGDK_buffer_review, bug_append_text_integer_char32_t)	{ review_append_text_integer<char32_t>(); }

TEST(CGDK_buffer_review, append_text_integer_exact_capacity_and_overflow)
{
	char memory[3]{};
	CGDK::buffer buf(memory);
	EXPECT_NO_THROW(buf.append_text(123));
	EXPECT_EQ(buf.size(), 3u);
	EXPECT_THROW(buf.append_text(4), std::overflow_error);
	EXPECT_EQ(buf.size(), 3u);
	EXPECT_EQ(std::string_view(memory, 3), "123");
}

//-----------------------------------------------------------------------------
// 7) append_text_hex() returned a view starting at the end of the appended text
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_append_text_hex_returns_appended_range)
{
	char memory[32]{};
	CGDK::buffer buf(memory);
	buf.append<char>('#');
	const char source[3]{ 0x12, static_cast<char>(0xab), 0x00 };
	auto result = buf.append_text_hex(source, 3);
	EXPECT_EQ(result.data(), memory + 1);
	EXPECT_EQ(result.size(), 6u);
	EXPECT_EQ(std::string_view(result.data(), result.size()), "12ab00");
	EXPECT_EQ(buf.size(), 7u);
}

//-----------------------------------------------------------------------------
// 8) buffer_view::split_head() returned/kept overlapping ranges
//    - split_tail(n) keeps the first n bytes and returns the rest; split_head(n) keeps the last n bytes and returns the rest
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_split_head_partitions_view)
{
	char memory[10]{ 0,1,2,3,4,5,6,7,8,9 };
	CGDK::buffer_view view(memory, 10);
	auto head = view.split_head(3);
	EXPECT_EQ(head.data(), memory);
	EXPECT_EQ(head.size(), 7u);
	EXPECT_EQ(view.data(), memory + 7);
	EXPECT_EQ(view.size(), 3u);
	EXPECT_EQ(head.get_back_ptr(), view.get_front_ptr());
}

TEST(CGDK_buffer_review, split_tail_partitions_view)
{
	char memory[10]{};
	CGDK::buffer_view view(memory, 10);
	auto tail = view.split_tail(3);
	EXPECT_EQ(view.data(), memory);
	EXPECT_EQ(view.size(), 3u);
	EXPECT_EQ(tail.data(), memory + 3);
	EXPECT_EQ(tail.size(), 7u);
}

TEST(CGDK_buffer_review, split_amount_larger_than_size)
{
	char memory[4]{};
	CGDK::buffer_view a(memory, 4);
	auto head = a.split_head(10);
	EXPECT_EQ(head.size(), 0u);
	EXPECT_EQ(a.data(), memory);
	EXPECT_EQ(a.size(), 4u);

	CGDK::buffer_view b(memory, 4);
	auto tail = b.split_tail(10);
	EXPECT_EQ(tail.size(), 0u);
	EXPECT_EQ(b.size(), 4u);
}

//-----------------------------------------------------------------------------
// 9) front<T[N]> for character arrays (did not compile: offset was not passed)
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_front_char_array)
{
	char memory[64];
	CGDK::buffer buf(memory);
	buf.append("abc");
	buf.append<int>(9);
	CGDK::buffer_view view = buf;
	auto text = view.front<char[4]>();
	EXPECT_EQ(text, "abc");
	EXPECT_EQ(view.size(), buf.size());
	EXPECT_EQ(view.extract<const char*>(), "abc");
	EXPECT_EQ(view.extract<int>(), 9);
}

//-----------------------------------------------------------------------------
// 10) std::multimap / std::unordered_multimap (did not compile: emplace returns an iterator)
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_multimap_round_trip)
{
	const std::multimap<int, std::string> source{ {1, "a"}, {1, "b"}, {2, "c"} };
	auto buf = make_shared_buffer(source);
	EXPECT_EQ(buf.size(), CGDK::get_size_of(source));

	auto peeked = buf.front<std::multimap<int, std::string>>();
	EXPECT_EQ(peeked, source);

	auto extracted = buf.extract<std::multimap<int, std::string>>();
	EXPECT_EQ(extracted, source);
	EXPECT_TRUE(buf.empty());
}

TEST(CGDK_buffer_review, bug_unordered_multimap_round_trip)
{
	const std::unordered_multimap<int, int> source{ {5, 1}, {5, 2}, {6, 3} };
	auto buf = make_shared_buffer(source);
	auto extracted = buf.extract<std::unordered_multimap<int, int>>();
	EXPECT_EQ(extracted.size(), 3u);
	EXPECT_EQ(extracted.count(5), 2u);
	EXPECT_EQ(extracted.count(6), 1u);
	EXPECT_TRUE(buf.empty());
}

TEST(CGDK_buffer_review, map_with_duplicate_key_on_wire_keeps_last_value)
{
	const std::multimap<int, int> source{ {1, 10}, {1, 20} };
	auto buf = make_shared_buffer(source);
	auto extracted = buf.extract<std::map<int, int>>();
	ASSERT_EQ(extracted.size(), 1u);
	EXPECT_EQ(extracted[1], 20);
	EXPECT_TRUE(buf.empty());
}

//-----------------------------------------------------------------------------
// 11) struct serializable: members were read from wrong offsets when a smaller member
//     was followed by a larger one inside the struct alignment (ex: char, short, int)
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_struct_serializable_member_alignment_char_short_int)
{
	struct sTEST
	{
		char		a = 0;
		int16_t		b = 0;
		int32_t		c = 0;
		ENABLE_STRUCT_SERIALIZABLE
	};

	const sTEST source{ 1, 0x2233, 0x44556677 };
	char memory[64];
	CGDK::buffer buf(memory);
	buf.append(source);
	EXPECT_EQ(buf.size(), 7u);
	EXPECT_EQ(buf.size(), CGDK::get_size_of(source));

	CGDK::buffer_view view = buf;
	auto result = view.extract<sTEST>();
	EXPECT_EQ(result.a, 1);
	EXPECT_EQ(result.b, 0x2233);
	EXPECT_EQ(result.c, 0x44556677);
	EXPECT_TRUE(view.empty());
}

TEST(CGDK_buffer_review, bug_struct_serializable_member_alignment_mixed)
{
	struct sTEST
	{
		char			a = 0;
		int32_t			b = 0;
		char			c = 0;
		double			d = 0;
		std::string		e;
		uint8_t			f = 0;
		std::vector<int> g;
		ENABLE_STRUCT_SERIALIZABLE
	};

	const sTEST source{ 'x', -5, 'y', 2.5, "text", 200, {1, 2, 3} };
	auto buf = alloc_shared_buffer(256);
	buf.append(source);
	EXPECT_EQ(buf.size(), CGDK::get_size_of(source));

	auto result = buf.extract<sTEST>();
	EXPECT_EQ(result.a, 'x');
	EXPECT_EQ(result.b, -5);
	EXPECT_EQ(result.c, 'y');
	EXPECT_EQ(result.d, 2.5);
	EXPECT_EQ(result.e, "text");
	EXPECT_EQ(result.f, 200);
	EXPECT_EQ(result.g, (std::vector<int>{1, 2, 3}));
	EXPECT_TRUE(buf.empty());
}

//-----------------------------------------------------------------------------
// 12) negative string lengths (other than the null marker -1) wrapped around the size checks
//     - extract<basic_string_view<T>> returned a view of ~2^64 elements
//     - front<...> read memory before the buffer
//-----------------------------------------------------------------------------
template <class T>
static void review_negative_string_length()
{
	for (COUNT_T count : { COUNT_T(-2), COUNT_T(-3), COUNT_T(-4), COUNT_T(-5), COUNT_T(-1024), std::numeric_limits<COUNT_T>::min() })
	{
		raw_count_buffer raw(count);
		auto view = raw.view();
		const auto size_before = view.size();

		EXPECT_ANY_THROW((void)view.extract<std::basic_string_view<T>>()) << "count=" << count;
		EXPECT_EQ(view.size(), size_before);
		EXPECT_ANY_THROW((void)view.extract<std::basic_string<T>>()) << "count=" << count;
		EXPECT_EQ(view.size(), size_before);
		EXPECT_ANY_THROW((void)view.front<std::basic_string_view<T>>()) << "count=" << count;
		EXPECT_ANY_THROW((void)view.front<std::basic_string<T>>()) << "count=" << count;
		EXPECT_ANY_THROW((void)view.front<const T*>()) << "count=" << count;
		EXPECT_EQ(view.size(), size_before);
	}
}
TEST(CGDK_buffer_review, bug_negative_string_length_char)		{ review_negative_string_length<char>(); }
TEST(CGDK_buffer_review, bug_negative_string_length_wchar_t)	{ review_negative_string_length<wchar_t>(); }
TEST(CGDK_buffer_review, bug_negative_string_length_char8_t)	{ review_negative_string_length<char8_t>(); }
TEST(CGDK_buffer_review, bug_negative_string_length_char16_t)	{ review_negative_string_length<char16_t>(); }
TEST(CGDK_buffer_review, bug_negative_string_length_char32_t)	{ review_negative_string_length<char32_t>(); }

template <class T>
static void review_null_and_huge_string_length()
{
	// - null marker: extract gives an empty string and consumes the marker
	{
		raw_count_buffer raw(COUNT_T(-1), 1);
		auto view = raw.view();
		EXPECT_TRUE(view.extract<std::basic_string<T>>().empty());
		EXPECT_EQ(view.size(), sizeof(uint32_t));
	}
	// - null marker: front does not read before the buffer (throws)
	{
		raw_count_buffer raw(COUNT_T(-1), 1);
		auto view = raw.view();
		EXPECT_ANY_THROW((void)view.front<std::basic_string_view<T>>());
		EXPECT_ANY_THROW((void)view.front<std::basic_string<T>>());
	}
	// - length larger than the buffer
	// - one more T than the 4 bytes after the count
	for (COUNT_T count : { static_cast<COUNT_T>(sizeof(uint32_t) / sizeof(T) + 1), COUNT_T(1000), std::numeric_limits<COUNT_T>::max() })
	{
		raw_count_buffer raw(count, 1);
		auto view = raw.view();
		EXPECT_ANY_THROW((void)view.extract<std::basic_string_view<T>>()) << "count=" << count;
		EXPECT_ANY_THROW((void)view.front<std::basic_string<T>>()) << "count=" << count;
		EXPECT_EQ(view.size(), sizeof(COUNT_T) + sizeof(uint32_t));
	}
}
TEST(CGDK_buffer_review, null_and_huge_string_length_char)		{ review_null_and_huge_string_length<char>(); }
TEST(CGDK_buffer_review, null_and_huge_string_length_wchar_t)	{ review_null_and_huge_string_length<wchar_t>(); }
TEST(CGDK_buffer_review, null_and_huge_string_length_char16_t)	{ review_null_and_huge_string_length<char16_t>(); }
TEST(CGDK_buffer_review, null_and_huge_string_length_char32_t)	{ review_null_and_huge_string_length<char32_t>(); }

//-----------------------------------------------------------------------------
// 13) extract_string(T*, length_in_words) compared bytes with words and rejected an exact fit
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_extract_string_copy_exact_fit_char)
{
	auto buf = make_shared_buffer(std::string("abc"));
	CGDK::buffer_view view = buf;
	char dest[4];
	EXPECT_EQ(view.extract_string(dest, 4), 4);
	EXPECT_STREQ(dest, "abc");
	EXPECT_TRUE(view.empty());
}

TEST(CGDK_buffer_review, bug_extract_string_copy_exact_fit_wchar_t)
{
	auto buf = make_shared_buffer(std::wstring(L"ab"));
	CGDK::buffer_view view = buf;
	wchar_t dest[3];
	EXPECT_EQ(view.extract_string(dest, 3), 3);
	EXPECT_EQ(std::wstring(dest), L"ab");
	EXPECT_TRUE(view.empty());
}

TEST(CGDK_buffer_review, extract_string_copy_too_small)
{
	auto buf = make_shared_buffer(std::u16string(u"abc"));
	CGDK::buffer_view view = buf;
	char16_t dest[3];
	EXPECT_THROW((void)view.extract_string(dest, 3), std::length_error);
	EXPECT_EQ(view.size(), buf.size());
}

//-----------------------------------------------------------------------------
// 14) _front_web(offset) scanned 'offset' bytes past the end of the view
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_front_web_stays_in_view)
{
	char memory[] = "XXab\r\nZZ";

	CGDK::buffer_view small(memory, 4);	// - "XXab" : CRLF is outside
	int64_t offset = 2;
	EXPECT_TRUE(small._front_web(offset).empty());
	EXPECT_EQ(offset, 2);

	CGDK::buffer_view whole(memory, 8);
	offset = 2;
	EXPECT_EQ(whole._front_web(offset), "ab");
	EXPECT_EQ(offset, 6);
}

//-----------------------------------------------------------------------------
// 15) nested buffer with a forged length
//     - buffer_view source: extract<shared_buffer> copied 'length' bytes without a bound check (crash)
//     - 'length + sizeof(size_t)' could wrap around the bound check
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_nested_buffer_forged_length)
{
	for (std::size_t length : { std::size_t(100), std::numeric_limits<std::size_t>::max() - 3, std::numeric_limits<std::size_t>::max() })
	{
		alignas(8) char memory[64]{};
		CGDK::buffer buf(memory);
		buf.append<std::size_t>(length);
		buf.append<uint32_t>(1);

		CGDK::buffer_view view = buf;
		EXPECT_ANY_THROW((void)view.extract<CGDK::buffer_view>()) << length;
		EXPECT_EQ(view.size(), buf.size());
		EXPECT_ANY_THROW((void)view.extract<CGDK::buffer>()) << length;
		EXPECT_EQ(view.size(), buf.size());
		EXPECT_ANY_THROW((void)view.extract<CGDK::shared_buffer>()) << length;

		auto shared = alloc_shared_buffer(64);
		shared.append(buf.size(), buf.data());
		EXPECT_ANY_THROW((void)shared.extract<CGDK::shared_buffer>()) << length;
	}
}

TEST(CGDK_buffer_review, nested_shared_buffer_round_trip)
{
	auto inner = make_shared_buffer(std::string("inner"));
	auto outer = alloc_shared_buffer(128);
	outer.append(inner);
	outer.append<int>(77);

	auto copy = outer.extract<CGDK::shared_buffer>();
	EXPECT_EQ(copy.size(), inner.size());
	EXPECT_EQ(memcmp(copy.data(), inner.data(), inner.size()), 0);
	EXPECT_EQ(copy.extract<std::string>(), "inner");
	EXPECT_EQ(outer.extract<int>(), 77);
	EXPECT_TRUE(outer.empty());
}

TEST(CGDK_buffer_review, nested_buffer_from_view_is_copied)
{
	auto inner = make_shared_buffer(std::u16string(u"abc"));
	auto outer = alloc_shared_buffer(128);
	outer.append(inner);
	CGDK::buffer_view view = outer;

	auto copy = view.extract<CGDK::shared_buffer>();
	EXPECT_NE(copy.data(), outer.data() + sizeof(std::size_t));
	EXPECT_EQ(copy.extract<std::u16string>(), u"abc");
	EXPECT_TRUE(view.empty());
}

//-----------------------------------------------------------------------------
// 16) _basic_buffer(view, buffer_bound&&) compared the view with its own back pointer
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_basic_buffer_ctor_checks_rvalue_bound)
{
	char memory[16]{};
	CGDK::buffer_view view(memory, 8);
	EXPECT_THROW((CGDK::buffer(view, CGDK::buffer_bound{ memory, memory + 4 })), std::overflow_error);
	EXPECT_NO_THROW((CGDK::buffer(view, CGDK::buffer_bound{ memory, memory + 8 })));

	const CGDK::buffer_bound bound{ memory, memory + 4 };
	EXPECT_THROW((CGDK::buffer(view, bound)), std::overflow_error);
}

//-----------------------------------------------------------------------------
// 17) _basic_buffer::_is_buffer_overflow() never reported an overflow when data_ > lower bound
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_is_buffer_overflow)
{
	char memory[16]{};
	CGDK::buffer buf(memory);
	buf.add_size(4);
	EXPECT_FALSE(buf._is_buffer_overflow());

	buf.add_data(1);
	EXPECT_FALSE(buf._is_buffer_overflow());

	static_cast<CGDK::buffer_view&>(buf).set_size(40);	// - unsafe: past the upper bound
	EXPECT_TRUE(buf._is_buffer_overflow());
}

//-----------------------------------------------------------------------------
// 18) append(first, last) with pointers (did not compile: I::value_type)
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_append_pointer_range)
{
	const int source[3]{ 1, 2, 3 };
	auto buf = alloc_shared_buffer(64);
	buf.append(source + 0, source + 3);
	EXPECT_EQ(buf.extract<std::vector<int>>(), (std::vector<int>{1, 2, 3}));
	EXPECT_TRUE(buf.empty());

	const std::list<std::string> strings{ "a", "bc" };
	buf.append(strings.begin(), strings.end());
	EXPECT_EQ(buf.extract<std::list<std::string>>(), strings);
}

//-----------------------------------------------------------------------------
// 19) std::array<std::string, N> / T[N] of non-memcopyable T into an exactly sized buffer
//     (append pre-checked 'sizeof(T) * N', the in-memory size, instead of the serialized size)
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, bug_array_of_strings_fits_exact_buffer)
{
	const std::array<std::string, 2> source{ "p", "q" };
	auto buf = alloc_shared_buffer(CGDK::get_size_of(source));
	EXPECT_NO_THROW(buf.append(source));
	EXPECT_EQ(buf.remained_size(), 0u);
	EXPECT_EQ((buf.extract<std::array<std::string, 2>>()), source);

	const std::string raw[2]{ "a", "b" };
	auto buf_raw = alloc_shared_buffer(CGDK::get_size_of(raw));
	EXPECT_NO_THROW(buf_raw.append(raw));
	EXPECT_EQ(buf_raw.remained_size(), 0u);
}

//-----------------------------------------------------------------------------
// coverage) empty buffer / exact capacity / overflow detection
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, empty_buffer_extract_and_front_throw)
{
	CGDK::buffer_view empty;
	EXPECT_THROW((void)empty.extract<int>(), std::overflow_error);
	EXPECT_ANY_THROW((void)empty.extract<std::string>());
	EXPECT_ANY_THROW((void)empty.extract<std::vector<int>>());
	EXPECT_ANY_THROW((void)empty.front<std::wstring>());
	EXPECT_TRUE(empty.empty());
	EXPECT_EQ(empty.data(), nullptr);

	CGDK::shared_buffer none;
	EXPECT_EQ(none.capacity(), 0u);
	EXPECT_THROW(none.append<int>(1), std::overflow_error);
	EXPECT_EQ(none.size(), 0u);
}

TEST(CGDK_buffer_review, exact_capacity_append_then_overflow)
{
	auto buf = alloc_shared_buffer(CGDK::get_size_of(std::string("abc")) + sizeof(uint64_t));
	EXPECT_NO_THROW(buf.append(std::string("abc")));
	EXPECT_NO_THROW(buf.append<uint64_t>(1));
	EXPECT_EQ(buf.remained_size(), 0u);

	const auto size_full = buf.size();
	EXPECT_THROW(buf.append<char>('x'), std::overflow_error);
	EXPECT_THROW(buf.append(std::string()), std::overflow_error);
	EXPECT_THROW(buf.append(std::vector<int>{}), std::overflow_error);
	EXPECT_THROW(buf.append_text("x"), std::overflow_error);
	EXPECT_EQ(buf.size(), size_full);

	EXPECT_EQ(buf.extract<std::string>(), "abc");
	EXPECT_EQ(buf.extract<uint64_t>(), 1u);
}

TEST(CGDK_buffer_review, string_longer_than_capacity_is_rejected_atomically)
{
	auto buf = alloc_shared_buffer(16);
	buf.append<int>(1);
	EXPECT_THROW(buf.append(std::wstring(L"this is too long")), std::overflow_error);
	EXPECT_EQ(buf.size(), sizeof(int));
	EXPECT_EQ(buf.extract<int>(), 1);
}

//-----------------------------------------------------------------------------
// coverage) every string type: empty, embedded NUL, round trip and size_of
//-----------------------------------------------------------------------------
template <class T>
static void review_string_round_trip()
{
	std::basic_string<T> with_nul = make_text<T>("ab");
	with_nul.push_back(static_cast<T>(0));
	with_nul += make_text<T>("cd");

	const std::vector<std::basic_string<T>> sources{ std::basic_string<T>(), make_text<T>("x"), make_text<T>("hello world"), with_nul };

	for (const auto& source : sources)
	{
		auto buf = make_shared_buffer(source);
		EXPECT_EQ(buf.size(), CGDK::get_size_of(source));
		EXPECT_EQ(buf.size(), sizeof(COUNT_T) + (source.size() + 1) * sizeof(T));
		EXPECT_EQ(buf.template front<COUNT_T>(), static_cast<COUNT_T>(source.size() + 1));

		EXPECT_TRUE(buf.template front<std::basic_string<T>>() == source);
		EXPECT_TRUE(buf.template front<std::basic_string_view<T>>() == std::basic_string_view<T>(source));

		CGDK::buffer_view view = buf;
		EXPECT_TRUE(view.template extract<std::basic_string_view<T>>() == std::basic_string_view<T>(source));
		EXPECT_TRUE(view.empty());

		EXPECT_TRUE(buf.template extract<std::basic_string<T>>() == source);
		EXPECT_TRUE(buf.empty());
	}

	// - string_view source and const T* source give the same wire format
	auto a = make_shared_buffer(std::basic_string_view<T>(sources[2]));
	auto b = make_shared_buffer(sources[2].c_str());
	ASSERT_EQ(a.size(), b.size());
	EXPECT_EQ(memcmp(a.data(), b.data(), a.size()), 0);
}
TEST(CGDK_buffer_review, string_round_trip_char)		{ review_string_round_trip<char>(); }
TEST(CGDK_buffer_review, string_round_trip_wchar_t)		{ review_string_round_trip<wchar_t>(); }
TEST(CGDK_buffer_review, string_round_trip_char8_t)		{ review_string_round_trip<char8_t>(); }
TEST(CGDK_buffer_review, string_round_trip_char16_t)	{ review_string_round_trip<char16_t>(); }
TEST(CGDK_buffer_review, string_round_trip_char32_t)	{ review_string_round_trip<char32_t>(); }

//-----------------------------------------------------------------------------
// coverage) arithmetic/enum types round trip (extract, front, operator<< / >>)
//-----------------------------------------------------------------------------
template <class T>
static void review_basic_round_trip(T _value)
{
	auto buf = alloc_shared_buffer(64);
	buf << _value;
	buf.append<T>(_value);
	EXPECT_EQ(buf.size(), 2 * sizeof(T));
	EXPECT_EQ(CGDK::get_size_of(_value), sizeof(T));
	EXPECT_EQ(buf.template front<T>(), _value);
	EXPECT_EQ(buf.template front<T>(sizeof(T)), _value);

	T a{};
	buf >> a;
	EXPECT_EQ(a, _value);
	EXPECT_EQ(buf.template extract<T>(), _value);
	EXPECT_TRUE(buf.empty());
}
TEST(CGDK_buffer_review, basic_type_round_trip)
{
	review_basic_round_trip<bool>(true);
	review_basic_round_trip<char>('z');
	review_basic_round_trip<int8_t>(std::numeric_limits<int8_t>::min());
	review_basic_round_trip<uint8_t>(std::numeric_limits<uint8_t>::max());
	review_basic_round_trip<int16_t>(std::numeric_limits<int16_t>::min());
	review_basic_round_trip<uint16_t>(std::numeric_limits<uint16_t>::max());
	review_basic_round_trip<int32_t>(std::numeric_limits<int32_t>::min());
	review_basic_round_trip<uint32_t>(std::numeric_limits<uint32_t>::max());
	review_basic_round_trip<int64_t>(std::numeric_limits<int64_t>::min());
	review_basic_round_trip<uint64_t>(std::numeric_limits<uint64_t>::max());
	review_basic_round_trip<float>(-1.25f);
	review_basic_round_trip<double>(std::numeric_limits<double>::max());
	review_basic_round_trip<char16_t>(u'\xac00');
	review_basic_round_trip<char32_t>(U'\x1F600');
	review_basic_round_trip<eREVIEW>(eREVIEW::B);
}

TEST(CGDK_buffer_review, little_endian_wire_format)
{
	auto buf = alloc_shared_buffer(16);
	buf.append<uint32_t>(0x11223344u);
	const auto* p = reinterpret_cast<const uint8_t*>(buf.data());
	EXPECT_EQ(p[0], 0x44);
	EXPECT_EQ(p[1], 0x33);
	EXPECT_EQ(p[2], 0x22);
	EXPECT_EQ(p[3], 0x11);
}

//-----------------------------------------------------------------------------
// coverage) containers and nested containers
//-----------------------------------------------------------------------------
template <class T>
static void review_container_round_trip(const T& _source)
{
	auto buf = alloc_shared_buffer(CGDK::get_size_of(_source) + sizeof(int));
	buf.append(_source);
	buf.template append<int>(-7);
	EXPECT_EQ(buf.size(), CGDK::get_size_of(_source) + sizeof(int));

	EXPECT_TRUE(buf.template front<T>() == _source);

	T dest;
	buf.template extract_to<T>(dest);
	EXPECT_TRUE(dest == _source);
	EXPECT_EQ(buf.template extract<int>(), -7);
	EXPECT_TRUE(buf.empty());
}
TEST(CGDK_buffer_review, container_round_trip)
{
	review_container_round_trip(std::vector<int>{});
	review_container_round_trip(std::vector<int>{1, 2, 3});
	review_container_round_trip(std::vector<std::string>{"", "a", "bc"});
	review_container_round_trip(std::list<std::wstring>{L"x", L""});
	review_container_round_trip(std::deque<uint16_t>{1, 2});
	review_container_round_trip(std::set<std::string>{"b", "a"});
	review_container_round_trip(std::multiset<int>{1, 1, 2});
	review_container_round_trip(std::map<int, std::string>{{1, "a"}, {2, ""}});
	review_container_round_trip(std::unordered_map<std::string, int>{{"k", 1}});
	review_container_round_trip(std::array<int, 3>{4, 5, 6});
	review_container_round_trip(std::array<std::string, 2>{"p", "q"});
	review_container_round_trip(std::tuple<int, std::string, double>{1, "t", 0.5});
}

TEST(CGDK_buffer_review, nested_container_round_trip)
{
	review_container_round_trip(std::vector<std::vector<int>>{{}, {1}, {2, 3}});
	review_container_round_trip(std::map<std::string, std::vector<std::u16string>>{{"a", {u"x", u""}}, {"b", {}}});
	review_container_round_trip(std::vector<std::map<int, std::list<std::string>>>{{{1, {"a", "b"}}}, {}});
	review_container_round_trip(std::list<std::set<int>>{{1, 2}, {}});
	review_container_round_trip(std::tuple<std::vector<int>, std::map<int, int>, std::string>{{1, 2}, {{3, 4}}, "s"});
	review_container_round_trip(std::array<std::vector<int>, 2>{std::vector<int>{1}, std::vector<int>{}});
}

TEST(CGDK_buffer_review, span_extract_references_buffer)
{
	auto buf = make_shared_buffer(std::vector<int>{7, 8, 9});
	auto span = buf.extract<std::span<int>>();
	ASSERT_EQ(span.size(), 3u);
	EXPECT_EQ(span[0], 7);
	EXPECT_EQ(span[2], 9);
	EXPECT_TRUE(buf.empty());
}

//-----------------------------------------------------------------------------
// coverage) shared_buffer reference counting / copy / move / clear / swap
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_review, shared_buffer_reference_count)
{
	auto a = alloc_shared_buffer(32);
	EXPECT_TRUE(a.is_source_unique());
	{
		auto b = a;
		EXPECT_FALSE(a.is_source_unique());
		EXPECT_FALSE(b.is_source_unique());
		EXPECT_EQ(a.get_source(), b.get_source());
	}
	EXPECT_TRUE(a.is_source_unique());

	auto c = std::move(a);
	EXPECT_TRUE(c.is_source_unique());
	EXPECT_FALSE(a.get_source());
	EXPECT_EQ(a.size(), 0u);

	auto part = c + CGDK::size{8};
	EXPECT_FALSE(c.is_source_unique());
	part.clear();
	EXPECT_FALSE(part.get_source());
	EXPECT_TRUE(c.is_source_unique());
}

TEST(CGDK_buffer_review, shared_buffer_swap_and_self_copy)
{
	auto a = make_shared_buffer(1);
	auto b = make_shared_buffer(std::string("b"));
	const auto source_a = a.get_source();
	const auto source_b = b.get_source();
	a.swap(b);
	EXPECT_EQ(a.get_source(), source_b);
	EXPECT_EQ(b.get_source(), source_a);
	EXPECT_EQ(a.front<std::string>(), "b");
	EXPECT_EQ(b.front<int>(), 1);

	auto& self = a;
	a = self;
	EXPECT_EQ(a.front<std::string>(), "b");
	EXPECT_EQ(a.get_source(), source_b);
}

TEST(CGDK_buffer_review, shared_buffer_shrink_to_fit_and_clone)
{
	auto a = alloc_shared_buffer(256);
	a.append<int>(1);
	a.append<int>(2);
	a.shrink_to_fit();
	EXPECT_EQ(a.capacity(), 8u);
	EXPECT_EQ(a.size(), 8u);
	EXPECT_EQ(a.front<int>(4), 2);

	auto b = a.clone(64);
	EXPECT_NE(b.get_source(), a.get_source());
	EXPECT_EQ(b.size(), 8u);
	EXPECT_GE(b.capacity(), 64u);
	EXPECT_EQ(memcmp(a.data(), b.data(), 8), 0);
}

TEST(CGDK_buffer_review, operator_overloads)
{
	auto a = alloc_shared_buffer(64);
	char raw[] = "xyz";
	a += CGDK::buffer_view(raw, 3);
	EXPECT_EQ(a.size(), 3u);

	auto b = alloc_shared_buffer(64);
	b.append<int>(5);
	a += b;
	EXPECT_EQ(a.size(), 7u);
	EXPECT_EQ(a.front<int>(3), 5);

	auto c = a ^ 3;
	EXPECT_EQ(c.size(), 3u);
	EXPECT_EQ(c.data(), a.data());
	EXPECT_EQ(std::string_view(c.data(), c.size()), "xyz");

	auto d = a + CGDK::offset{3};
	EXPECT_EQ(d.size(), 4u);
	EXPECT_EQ(d.front<int>(), 5);
	EXPECT_THROW((void)(a + CGDK::offset{8}), std::length_error);

	auto e = a;
	EXPECT_TRUE(e == a);
	EXPECT_FALSE(e != a);
	EXPECT_FALSE(e == d);
}
