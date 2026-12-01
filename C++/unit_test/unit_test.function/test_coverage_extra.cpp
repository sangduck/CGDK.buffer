#include "pch.h"
#include <set>
#include <span>

//-----------------------------------------------------------------------------
// 1) nested buffer / shared_buffer serialization
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_coverage_extra, nested_basic_buffer_extract)
{
	char payload[] = "abc";
	auto b = alloc_shared_buffer(64);
	b.append(CGDK::buffer_view{ payload, 3 });
	b.append<uint32_t>(77);
	EXPECT_EQ(b.size(), sizeof(std::size_t) + 3 + sizeof(uint32_t));

	auto nested = b.extract<CGDK::buffer>();
	EXPECT_EQ(nested.size(), 3u);
	EXPECT_EQ(memcmp(nested.data(), "abc", 3), 0);
	EXPECT_EQ(nested.get_lower_bound(), nested.data());
	EXPECT_EQ(nested.get_upper_bound(), nested.data() + 3);
	EXPECT_EQ(b.extract<uint32_t>(), 77u);
	EXPECT_TRUE(b.empty());
}

TEST(CGDK_buffer_coverage_extra, nested_basic_buffer_extract_to_and_empty)
{
	char memory[64];
	CGDK::buffer source(memory);
	source.append(CGDK::buffer_view{});
	source.append<uint16_t>(5);

	CGDK::buffer_view view = source;
	CGDK::buffer dest;
	view.extract_to(dest);
	EXPECT_TRUE(dest.empty());
	EXPECT_EQ(view.extract<uint16_t>(), 5u);
	EXPECT_TRUE(view.empty());
}

TEST(CGDK_buffer_coverage_extra, nested_basic_buffer_rejects_oversized_length)
{
	auto b = alloc_shared_buffer(64);
	b.append<std::size_t>(1000);
	b.append<uint32_t>(1);
	CGDK::buffer_view view = b;
	EXPECT_THROW((void)view.extract<CGDK::buffer>(), std::overflow_error);
	EXPECT_EQ(view.size(), b.size());

	CGDK::buffer_view tiny{ b.data(), 2 };
	EXPECT_THROW((void)tiny.extract<CGDK::buffer>(), std::overflow_error);
}

TEST(CGDK_buffer_coverage_extra, nested_shared_buffer_extract_shares_source)
{
	char payload[] = "hello";
	auto b = alloc_shared_buffer(64);
	b.append(CGDK::buffer_view{ payload, 5 });
	b.append<int32_t>(-3);
	const auto base = b.data();

	auto nested = b.extract<CGDK::shared_buffer>();
	EXPECT_EQ(nested.size(), 5u);
	EXPECT_EQ(memcmp(nested.data(), "hello", 5), 0);
	EXPECT_EQ(nested.data(), base + sizeof(std::size_t));
	EXPECT_EQ(nested.get_source(), b.get_source());
	EXPECT_EQ(nested.get_lower_bound(), nested.data());
	EXPECT_EQ(nested.get_upper_bound(), nested.data() + 5);
	EXPECT_THROW((void)nested.append<uint8_t>(1), std::overflow_error);
	EXPECT_EQ(b.extract<int32_t>(), -3);
	EXPECT_TRUE(b.empty());
}

TEST(CGDK_buffer_coverage_extra, nested_shared_buffer_extract_empty_and_overflow)
{
	auto b = alloc_shared_buffer(64);
	b.append(CGDK::buffer_view{});
	b.append<uint8_t>(9);
	auto nested = b.extract<CGDK::shared_buffer>();
	EXPECT_TRUE(nested.empty());
	EXPECT_EQ(b.extract<uint8_t>(), 9);

	auto c = alloc_shared_buffer(64);
	c.append<std::size_t>(100);
	EXPECT_THROW((void)c.extract<CGDK::shared_buffer>(), std::overflow_error);

	auto d = alloc_shared_buffer(64);
	d.append<uint16_t>(1);
	EXPECT_THROW((void)d.extract<CGDK::shared_buffer>(), std::overflow_error);
}

TEST(CGDK_buffer_coverage_extra, nested_shared_buffer_extract_from_view_copies)
{
	char payload[] = "wxyz";
	char memory[64];
	CGDK::buffer source(memory);
	source.append(CGDK::buffer_view{ payload, 4 });
	source.append<uint32_t>(11);

	CGDK::buffer_view view = source;
	auto copied = view.extract<CGDK::shared_buffer>();
	EXPECT_EQ(copied.size(), 4u);
	EXPECT_EQ(memcmp(copied.data(), "wxyz", 4), 0);
	EXPECT_NE(copied.data(), memory + sizeof(std::size_t));
	EXPECT_EQ(view.extract<uint32_t>(), 11u);

	CGDK::buffer source_empty(memory);
	source_empty.append(CGDK::buffer_view{});
	CGDK::buffer_view view_empty = source_empty;
	EXPECT_TRUE(view_empty.extract<CGDK::shared_buffer>().empty());
	EXPECT_TRUE(view_empty.empty());
}

TEST(CGDK_buffer_coverage_extra, size_of_nested_buffers)
{
	char memory[16]{};
	CGDK::buffer b(memory);
	b.append<uint32_t>(1);
	EXPECT_EQ(CGDK::get_size_of(b), sizeof(std::size_t) + 4);

	CGDK::buffer_view v{ memory, 7 };
	EXPECT_EQ(CGDK::get_size_of(v), sizeof(std::size_t) + 7);
}

//-----------------------------------------------------------------------------
// 2) shared_buffer / buffer operators
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_coverage_extra, shared_buffer_caret_operators)
{
	auto b = alloc_shared_buffer(64);
	b.append<uint32_t>(0x11223344);
	b.append<uint32_t>(0x55667788);

	auto x = b ^ 4;
	EXPECT_EQ(x.data(), b.data());
	EXPECT_EQ(x.size(), 4u);
	EXPECT_EQ(b.size(), 8u);
	EXPECT_EQ(x.get_source(), b.get_source());

	auto y = b ^ CGDK::buffer_view{ b.data() + 4, 4 };
	EXPECT_EQ(y.data(), b.data() + 4);
	EXPECT_EQ(y.size(), 4u);
	EXPECT_EQ(y.get_source(), b.get_source());

	auto c = b;
	auto z = std::move(c) ^ 2;
	EXPECT_EQ(z.size(), 2u);
	EXPECT_EQ(z.data(), b.data());
}

TEST(CGDK_buffer_coverage_extra, shared_buffer_split_head_and_tail)
{
	char head[] = "HH";
	char tail[] = "TTT";
	auto b = alloc_shared_buffer(16);
	b.set_size(10);
	memset(b.data(), '.', 10);
	auto base = b.data();

	auto h = b.split_head(CGDK::buffer_view{ head, 2 });
	EXPECT_EQ(h.data(), base);
	EXPECT_EQ(h.size(), 2u);
	EXPECT_EQ(memcmp(h.data(), "HH", 2), 0);
	EXPECT_EQ(b.data(), base + 2);
	EXPECT_EQ(b.size(), 8u);

	auto t = b.split_tail(CGDK::buffer_view{ tail, 3 });
	EXPECT_EQ(t.data(), base + 7);
	EXPECT_EQ(t.size(), 3u);
	EXPECT_EQ(memcmp(t.data(), "TTT", 3), 0);
	EXPECT_EQ(b.size(), 5u);

	char big[32]{};
	EXPECT_THROW((void)b.split_head(CGDK::buffer_view{ big, 32 }), std::overflow_error);
	EXPECT_THROW((void)b.split_tail(CGDK::buffer_view{ big, 32 }), std::overflow_error);
}

TEST(CGDK_buffer_coverage_extra, basic_buffer_split_head_and_tail)
{
	char memory[16];
	memset(memory, '.', sizeof(memory));
	CGDK::buffer b(memory);
	b.set_size(10);
	char head[] = "ab";
	char tail[] = "xyz";

	auto h = b.split_head(CGDK::buffer_view{ head, 2 });
	EXPECT_EQ(h.data(), memory);
	EXPECT_EQ(h.size(), 2u);
	EXPECT_EQ(memcmp(memory, "ab", 2), 0);
	EXPECT_EQ(b.data(), memory + 2);
	EXPECT_EQ(b.size(), 8u);

	auto t = b.split_tail(CGDK::buffer_view{ tail, 3 });
	EXPECT_EQ(t.data(), memory + 7);
	EXPECT_EQ(memcmp(memory + 7, "xyz", 3), 0);
	EXPECT_EQ(b.size(), 5u);

	char big[32]{};
	EXPECT_THROW((void)b.split_head(CGDK::buffer_view{ big, 32 }), std::overflow_error);
	EXPECT_THROW((void)b.split_tail(CGDK::buffer_view{ big, 32 }), std::overflow_error);
}

TEST(CGDK_buffer_coverage_extra, buffer_view_concat_operator)
{
	char a[] = "ab";
	char c[] = "cde";
	auto joined = CGDK::buffer_view{ a, 2 } + CGDK::buffer_view{ c, 3 };
	EXPECT_EQ(joined.size(), 5u);
	EXPECT_EQ(memcmp(joined.data(), "abcde", 5), 0);
}

TEST(CGDK_buffer_coverage_extra, buffer_view_size_operators)
{
	char memory[8]{};
	CGDK::buffer_view v{ memory, 8 };
	auto shorter = v - CGDK::size{ 3 };
	EXPECT_EQ(shorter.data(), memory);
	EXPECT_EQ(shorter.size(), 5u);
	EXPECT_THROW((void)(v - CGDK::size{ 9 }), std::length_error);

	v -= CGDK::size{ 2 };
	EXPECT_EQ(v.size(), 6u);
	EXPECT_THROW(v -= CGDK::size{ 7 }, std::length_error);
	EXPECT_EQ(v.size(), 6u);
}

TEST(CGDK_buffer_coverage_extra, basic_buffer_offset_minus_operators)
{
	char memory[16]{};
	CGDK::buffer b(memory);
	b.set_size(8);
	b += CGDK::offset{ 4 };
	EXPECT_EQ(b.data(), memory + 4);

	auto back = b - CGDK::offset{ 3 };
	EXPECT_EQ(back.data(), memory + 1);
	EXPECT_EQ(back.size(), 7u);
	EXPECT_THROW((void)(b - CGDK::offset{ 5 }), std::overflow_error);

	b -= CGDK::offset{ 4 };
	EXPECT_EQ(b.data(), memory);
	EXPECT_EQ(b.size(), 8u);
	EXPECT_THROW(b -= CGDK::offset{ 1 }, std::overflow_error);
}

TEST(CGDK_buffer_coverage_extra, basic_buffer_overflow_check)
{
	char memory[16]{};
	CGDK::buffer b(memory);
	b.set_size(4);
	EXPECT_FALSE(b._is_buffer_overflow());
	static_cast<CGDK::buffer_view&>(b).set_size(17);
	EXPECT_TRUE(b._is_buffer_overflow());
	static_cast<CGDK::buffer_view&>(b).set_size(4);
	static_cast<CGDK::buffer_view&>(b).set_data(memory - 1);
	EXPECT_TRUE(b._is_buffer_overflow());
	static_cast<CGDK::buffer_view&>(b).set_data(memory + 2);
	EXPECT_FALSE(b._is_buffer_overflow());

	CGDK::buffer unbound;
	EXPECT_FALSE(unbound._is_buffer_overflow());
}

//-----------------------------------------------------------------------------
// 3) validate_message
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_coverage_extra, validate_message_single_and_split)
{
	alignas(int32_t) char memory[32]{};
	*reinterpret_cast<int32_t*>(memory) = 8;
	*reinterpret_cast<int32_t*>(memory + 8) = 12;

	CGDK::buffer_view one[1] = { CGDK::buffer_view{ memory, 20 } };
	EXPECT_TRUE(CGDK::validate_message(one, 1));

	CGDK::buffer_view crossing[2] = { CGDK::buffer_view{ memory, 12 }, CGDK::buffer_view{ memory + 12, 8 } };
	EXPECT_TRUE(CGDK::validate_message(crossing, 2));
}

TEST(CGDK_buffer_coverage_extra, validate_message_ends_at_buffer_boundary)
{
	alignas(int32_t) char memory[32]{};
	*reinterpret_cast<int32_t*>(memory) = 8;
	*reinterpret_cast<int32_t*>(memory + 8) = 12;

	CGDK::buffer_view split[2] = { CGDK::buffer_view{ memory, 8 }, CGDK::buffer_view{ memory + 8, 12 } };
	EXPECT_TRUE(CGDK::validate_message(split, 2));

	CGDK::buffer_view with_empty[3] = { CGDK::buffer_view{ memory, 8 }, CGDK::buffer_view{}, CGDK::buffer_view{ memory + 8, 12 } };
	EXPECT_TRUE(CGDK::validate_message(with_empty, 3));

	CGDK::buffer_view spanning[3] = { CGDK::buffer_view{ memory, 8 }, CGDK::buffer_view{ memory + 8, 6 }, CGDK::buffer_view{ memory + 14, 6 } };
	EXPECT_TRUE(CGDK::validate_message(spanning, 3));

	EXPECT_TRUE(CGDK::validate_message(split, 0));
}

//-----------------------------------------------------------------------------
// 4) buffer_view extract helpers
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_coverage_extra, extract_string_copy)
{
	auto b = alloc_shared_buffer(64);
	b.append(std::string("hello"));
	b.append<uint8_t>(1);
	CGDK::buffer_view view = b;

	char dest[16]{};
	EXPECT_EQ(view.extract_string(dest, 16), 6);
	EXPECT_STREQ(dest, "hello");
	EXPECT_EQ(view.extract<uint8_t>(), 1);

	CGDK::buffer_view again = b;
	char small[3]{};
	EXPECT_THROW((void)again.extract_string(small, 3), std::length_error);
	EXPECT_EQ(again.size(), b.size());

	auto n = alloc_shared_buffer(16);
	n.append<COUNT_T>(-1);
	CGDK::buffer_view null_view = n;
	EXPECT_EQ(null_view.extract_string(dest, 16), COUNT_T(-1));
	EXPECT_TRUE(null_view.empty());
}

TEST(CGDK_buffer_coverage_extra, extract_web_variants)
{
	char text[] = "GET /\r\nHost: x\r\nrest";
	CGDK::buffer_view view{ text, sizeof(text) - 1 };

	auto line = view.extract_web_modify();
	EXPECT_EQ(line, "GET /");
	EXPECT_EQ(text[5], '\0');

	auto host = view._extract_web();
	EXPECT_EQ(host, "Host: x");
	EXPECT_EQ(std::string_view(view.data(), view.size()), "rest");

	std::string_view none = view._extract_web();
	EXPECT_TRUE(none.empty());

	char text2[] = "abcdef\r\nz";
	CGDK::buffer_view view2{ text2, sizeof(text2) - 1 };
	char copy[4]{};
	auto clipped = view2._extract_web(copy, sizeof(copy));
	EXPECT_EQ(clipped, "abc");
	EXPECT_EQ(std::string_view(view2.data(), view2.size()), "z");
	auto empty = view2._extract_web(copy, sizeof(copy));
	EXPECT_TRUE(empty.empty());

	char text3[] = "no terminator";
	CGDK::buffer_view view3{ text3, sizeof(text3) - 1 };
	EXPECT_TRUE(view3.extract_web_modify().empty());
	EXPECT_EQ(view3.size(), sizeof(text3) - 1);
}

TEST(CGDK_buffer_coverage_extra, extract_text_modify_and_length)
{
	char text[] = "key=value;next";
	CGDK::buffer_view view{ text, sizeof(text) - 1 };
	auto key = view.extract_text<char>('=', '\0');
	EXPECT_EQ(key, "key");
	EXPECT_EQ(text[3], '\0');
	auto value = view.extract_text<char>(CGDK::size{ 5 });
	EXPECT_EQ(value, "value");
	EXPECT_TRUE(view.extract_text<char>('#', '\0').empty());
}

TEST(CGDK_buffer_coverage_extra, extract_bytes_into_memory)
{
	char text[] = "0123456789";
	CGDK::buffer_view view{ text, 10 };
	char dest[8]{};
	auto part = view.extract(4, dest);
	EXPECT_EQ(part.size(), 4u);
	EXPECT_EQ(memcmp(dest, "0123", 4), 0);
	EXPECT_EQ(view.size(), 6u);

	auto none = view.extract(0, dest);
	EXPECT_TRUE(none.empty());
	EXPECT_EQ(view.size(), 6u);
	EXPECT_THROW((void)view.extract(7, dest), std::overflow_error);
}

TEST(CGDK_buffer_coverage_extra, subtract_from_tail)
{
	auto b = alloc_shared_buffer(32);
	b.append<uint32_t>(1);
	b.append<uint16_t>(2);
	CGDK::buffer_view view = b;
	EXPECT_EQ(view.subtract<uint16_t>(), 2u);
	EXPECT_EQ(view.size(), 4u);
	auto bytes = view.subtract(4);
	EXPECT_EQ(bytes.data(), b.data());
	EXPECT_EQ(bytes.size(), 4u);
	EXPECT_TRUE(view.empty());
	EXPECT_THROW((void)view.subtract<uint32_t>(), std::length_error);
	EXPECT_THROW((void)view.subtract(1), std::length_error);
}

TEST(CGDK_buffer_coverage_extra, back_peek)
{
	auto b = alloc_shared_buffer(32);
	b.append<uint32_t>(10);
	b.append<uint32_t>(20);
	CGDK::buffer_view view = b;
	EXPECT_EQ(view.back<uint32_t>(-4), 20u);
	EXPECT_EQ(view.back<uint32_t>(-8), 10u);
	CGDK::offset pos{ -8 };
	EXPECT_EQ(view.back<uint32_t>(pos), 10u);
	EXPECT_EQ(view.back(-4), b.data() + 4);
	EXPECT_EQ(view.size(), 8u);
	EXPECT_THROW((void)view.back(16), std::overflow_error);
}

TEST(CGDK_buffer_coverage_extra, begin_end_views)
{
	char memory[8]{};
	CGDK::buffer_view view{ memory, 8 };
	auto b = view._begin(3);
	EXPECT_EQ(b.data(), memory + 3);
	EXPECT_EQ(b.size(), 5u);
	auto b_end = view._begin(8);
	EXPECT_EQ(b_end.size(), 0u);
	auto e = view._end(-2);
	EXPECT_EQ(e.data(), memory + 6);
	EXPECT_EQ(e.size(), 2u);
	EXPECT_THROW((void)view._begin(9), std::overflow_error);
}

TEST(CGDK_buffer_coverage_extra, front_string_pointer_and_text)
{
	auto b = alloc_shared_buffer(64);
	b.append<uint16_t>(3);
	b.append(std::string("abc"));
	CGDK::buffer_view view = b;

	CGDK::offset pos{ 2 };
	auto p = view.front<const char*>(pos);
	EXPECT_EQ(p, "abc");
	EXPECT_EQ(pos.amount, static_cast<int64_t>(b.size()));

	auto s = view.front<std::string>(2);
	EXPECT_EQ(s, "abc");

	char text[] = "abc;def";
	CGDK::buffer_view tv{ text, 7 };
	EXPECT_EQ(tv.front_text<char>(';'), "abc");
	EXPECT_EQ(tv.front_text<char>(';', 4), "");
	EXPECT_EQ(tv.front_text<char>(CGDK::size{ 3 }, 4), "def");
	EXPECT_EQ(tv.size(), 7u);
}

TEST(CGDK_buffer_coverage_extra, front_string_pointer_rejects_bad_input)
{
	auto b = alloc_shared_buffer(64);
	b.append<COUNT_T>(0);
	b.append<uint32_t>(0);
	CGDK::buffer_view view = b;
	EXPECT_ANY_THROW((void)view.front<const char*>(0));

	auto c = alloc_shared_buffer(64);
	c.append<COUNT_T>(100);
	c.append<uint32_t>(0);
	CGDK::buffer_view v2 = c;
	EXPECT_ANY_THROW((void)v2.front<const char*>(0));

	auto d = alloc_shared_buffer(64);
	d.append<COUNT_T>(4);
	d.append<uint32_t>(0x78787878);
	CGDK::buffer_view v3 = d;
	EXPECT_ANY_THROW((void)v3.front<const char*>(0));
}

TEST(CGDK_buffer_coverage_extra, front_web_line)
{
	char text[] = "line1\r\nline2\r\n";
	CGDK::buffer_view view{ text, sizeof(text) - 1 };
	int64_t offset = 0;
	auto l1 = view._front_web(offset);
	EXPECT_EQ(l1, "line1");
	EXPECT_EQ(offset, 7);
	auto l2 = view._front_web(offset);
	EXPECT_EQ(l2, "line2");
	EXPECT_EQ(view.size(), sizeof(text) - 1);

	char text2[] = "abc";
	CGDK::buffer_view v2{ text2, 3 };
	int64_t off2 = 0;
	EXPECT_TRUE(v2._front_web(off2).empty());
	int64_t off3 = 10;
	EXPECT_THROW((void)v2._front_web(off3), std::out_of_range);
}

//-----------------------------------------------------------------------------
// 5) basic_buffer append helpers
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_coverage_extra, append_array_of_values)
{
	auto b = alloc_shared_buffer(64);
	const int32_t values[3] = { 7, 8, 9 };
	b.append(values, 3);
	EXPECT_EQ(b.size(), sizeof(COUNT_T) + 3 * sizeof(int32_t));
	auto result = b.extract<std::vector<int32_t>>();
	EXPECT_EQ(result, (std::vector<int32_t>{ 7, 8, 9 }));

	const std::string strings[2] = { "a", "bc" };
	auto c = alloc_shared_buffer(64);
	c.append(strings, 2);
	auto r2 = c.extract<std::vector<std::string>>();
	EXPECT_EQ(r2, (std::vector<std::string>{ "a", "bc" }));
}

TEST(CGDK_buffer_coverage_extra, append_c_string_and_text)
{
	auto b = alloc_shared_buffer(128);
	const char* cstr = "hey";
	b.append(cstr);
	EXPECT_EQ(b.extract<std::string>(), "hey");

	auto t = alloc_shared_buffer(128);
	t.append_text("ab");
	t.append_text(std::string_view("cd"));
	t.append_text(std::string("ef"));
	t.append_text(L"gh");
	EXPECT_EQ(std::string_view(t.data(), 6), "abcdef");
	EXPECT_EQ(t.size(), 6 + 2 * sizeof(wchar_t));

	char small_memory[4];
	CGDK::buffer small(small_memory);
	EXPECT_THROW((void)small.append_text("toolong"), std::overflow_error);
	EXPECT_THROW((void)small.append_text(std::string_view("toolong")), std::overflow_error);
}

TEST(CGDK_buffer_coverage_extra, append_text_numbers)
{
	auto b = alloc_shared_buffer(128);
	b.append_text(0);
	b.append_text(" ");
	b.append_text(-12345);
	b.append_text(" ");
	b.append_text(static_cast<uint64_t>(18446744073709551615ull));
	b.append_text(" ");
	b.append_text(std::numeric_limits<int64_t>::min());
	b.append_text(" ");
	b.append_text(1.5);
	std::string_view s(b.data(), b.size());
	EXPECT_EQ(s.substr(0, 26), "0 -12345 18446744073709551");
	EXPECT_NE(s.find("-9223372036854775808"), std::string_view::npos);
	EXPECT_NE(s.find("1.5"), std::string_view::npos);

	auto w = alloc_shared_buffer(128);
	w.append_text<wchar_t>(-42);
	EXPECT_EQ(std::wstring_view(w.data<wchar_t>(), w.size() / sizeof(wchar_t)), L"-42");

	char tiny_memory[2];
	CGDK::buffer tiny(tiny_memory);
	EXPECT_THROW((void)tiny.append_text(123456), std::overflow_error);
}

TEST(CGDK_buffer_coverage_extra, append_text_hex)
{
	auto b = alloc_shared_buffer(64);
	const char bytes[] = { '\x01', '\xab', '\xff' };
	b.append_text_hex(bytes, 3);
	EXPECT_EQ(std::string_view(b.data(), b.size()), "01abff");

	auto e = alloc_shared_buffer(16);
	auto r = e.append_text_hex(nullptr, 0);
	EXPECT_EQ(r.size(), 0u);
	EXPECT_TRUE(e.empty());

	char tiny_memory[3];
	CGDK::buffer tiny(tiny_memory);
	EXPECT_THROW((void)tiny.append_text_hex(bytes, 3), std::overflow_error);
}

TEST(CGDK_buffer_coverage_extra, assign_view_checks_bound)
{
	char memory[16]{};
	CGDK::buffer b(memory);
	CGDK::buffer_view inside{ memory + 2, 4 };
	b = inside;
	EXPECT_EQ(b.data(), memory + 2);
	EXPECT_EQ(b.size(), 4u);
	b = CGDK::buffer_view{};
	EXPECT_TRUE(b.empty());
}

TEST(CGDK_buffer_coverage_extra, struct_serializable_front)
{
	struct sTEST
	{
		int32_t		a = 0;
		std::string	b;
		uint16_t	c = 0;
		ENABLE_STRUCT_SERIALIZABLE
	};

	auto buf = alloc_shared_buffer(128);
	buf.append<uint8_t>(0xee);
	buf.append(sTEST{ 7, "xy", 3 });
	CGDK::buffer_view view = buf;

	CGDK::offset pos{ 1 };
	auto r = view.front<sTEST>(pos);
	EXPECT_EQ(r.a, 7);
	EXPECT_EQ(r.b, "xy");
	EXPECT_EQ(r.c, 3);
	EXPECT_EQ(pos.amount, static_cast<int64_t>(buf.size()));

	sTEST d;
	view.front_to(d, 1);
	EXPECT_EQ(d.a, 7);
	EXPECT_EQ(d.b, "xy");
	EXPECT_EQ(view.size(), buf.size());
}

TEST(CGDK_buffer_coverage_extra, to_buffer_view_helpers)
{
	char memory[8]{};
	auto v1 = CGDK::to_buffer_view(memory);
	EXPECT_EQ(v1.data(), memory);
	EXPECT_EQ(v1.size(), 8u);
	auto v2 = CGDK::to_buffer_view(memory, 3);
	EXPECT_EQ(v2.size(), 3u);
	std::string_view sv("abc");
	auto v3 = CGDK::to_buffer_view(sv);
	EXPECT_EQ(v3.size(), 3u);

	auto b = CGDK::to_basic_buffer<char>(memory);
	EXPECT_EQ(b.data(), memory);
	EXPECT_EQ(b.size(), 0u);
	EXPECT_EQ(b.capacity(), 8u);
}

//-----------------------------------------------------------------------------
// 6) Ibuffer_serializable members (multi extract)
//-----------------------------------------------------------------------------
namespace
{
	struct sINNER : public CGDK::Ibuffer_serializable
	{
		int32_t		x = 0;
		std::string	y;
		DEFINE_BUFFER_SERIALIZE(x, y)
	};
	struct sOUTER : public CGDK::Ibuffer_serializable
	{
		sINNER		first;
		int16_t		middle = 0;
		sINNER		last;
		DEFINE_BUFFER_SERIALIZE(first, middle, last)
	};
}

TEST(CGDK_buffer_coverage_extra, serializable_members_round_trip)
{
	sOUTER source;
	source.first.x = 1; source.first.y = "one";
	source.middle = -2;
	source.last.x = 3; source.last.y = "three";

	auto buf = alloc_shared_buffer(256);
	buf.append(source);
	EXPECT_EQ(buf.size(), CGDK::get_size_of(source));

	auto result = buf.extract<sOUTER>();
	EXPECT_EQ(result.first.x, 1);
	EXPECT_EQ(result.first.y, "one");
	EXPECT_EQ(result.middle, -2);
	EXPECT_EQ(result.last.x, 3);
	EXPECT_EQ(result.last.y, "three");
	EXPECT_TRUE(buf.empty());
}

//-----------------------------------------------------------------------------
// 7) regression) fixed bugs
//-----------------------------------------------------------------------------
TEST(CGDK_buffer_coverage_extra, tuple_extract_by_tie_and_value)
{
	sINNER a; a.x = 10; a.y = "a";
	auto buf = alloc_shared_buffer(256);
	buf.append(a);
	buf.append<int32_t>(20);
	buf.append(std::string("s"));
	buf.append<uint8_t>(5);
	buf.append<int16_t>(-6);
	CGDK::buffer_view view = buf;

	sINNER ra;
	int32_t rb = 0;
	std::string rc;
	auto consumed = view.extract(std::tie(ra, rb, rc));
	EXPECT_EQ(ra.x, 10);
	EXPECT_EQ(ra.y, "a");
	EXPECT_EQ(rb, 20);
	EXPECT_EQ(rc, "s");
	EXPECT_EQ(consumed.data(), buf.data());

	uint8_t rd = 0;
	const auto tied = std::tie(rd);
	view.extract(tied);
	EXPECT_EQ(rd, 5);

	std::tuple<int16_t> values;
	view.extract(values);
	EXPECT_EQ(std::get<0>(values), -6);
	EXPECT_TRUE(view.empty());
}

TEST(CGDK_buffer_coverage_extra, tuple_member_round_trip)
{
	const std::tuple<int32_t, std::string, uint16_t> source{ -1, "abc", 9 };
	auto buf = alloc_shared_buffer(64);
	buf.append(source);
	CGDK::buffer_view view = buf;
	EXPECT_TRUE((view.front<std::tuple<int32_t, std::string, uint16_t>>() == source));
	EXPECT_TRUE((buf.extract<std::tuple<int32_t, std::string, uint16_t>>() == source));
	EXPECT_TRUE(buf.empty());
}

TEST(CGDK_buffer_coverage_extra, nested_shared_buffer_extract_to)
{
	char payload[] = "abcd";
	auto b = alloc_shared_buffer(64);
	b.append(CGDK::buffer_view{ payload, 4 });
	b.append(CGDK::buffer_view{ payload, 2 });

	CGDK::shared_buffer dest;
	b.extract_to(dest);
	EXPECT_EQ(dest.size(), 4u);
	EXPECT_EQ(dest.get_source(), b.get_source());

	CGDK::buffer_view view = b;
	CGDK::shared_buffer copied;
	view.extract_to(copied);
	EXPECT_EQ(copied.size(), 2u);
	EXPECT_EQ(memcmp(copied.data(), "ab", 2), 0);
	EXPECT_TRUE(view.empty());
}

TEST(CGDK_buffer_coverage_extra, front_nested_buffers)
{
	char payload[] = "xyz";
	auto b = alloc_shared_buffer(64);
	b.append<uint8_t>(1);
	b.append(CGDK::buffer_view{ payload, 3 });
	b.append<uint8_t>(2);
	CGDK::buffer_view view = b;

	CGDK::offset pos{ 1 };
	auto v = view.front<CGDK::buffer_view>(pos);
	EXPECT_EQ(v.size(), 3u);
	EXPECT_EQ(v.data(), b.data() + 1 + sizeof(std::size_t));
	EXPECT_EQ(pos.amount, static_cast<int64_t>(1 + sizeof(std::size_t) + 3));
	EXPECT_EQ(view.front<uint8_t>(pos), 2);

	auto bb = view.front<CGDK::buffer>(1);
	EXPECT_EQ(bb.size(), 3u);
	EXPECT_EQ(memcmp(bb.data(), "xyz", 3), 0);

	CGDK::buffer_view dv;
	view.front_to(dv, 1);
	EXPECT_EQ(dv.size(), 3u);
	CGDK::buffer db;
	view.front_to(db, 1);
	EXPECT_EQ(db.size(), 3u);

	auto sb = view.front<CGDK::shared_buffer>(1);
	EXPECT_EQ(sb.size(), 3u);
	EXPECT_EQ(memcmp(sb.data(), "xyz", 3), 0);
	EXPECT_EQ(view.size(), b.size());
}
TEST(CGDK_buffer_coverage_extra, span_serialized_as_sequence)
{
	// - <span> is included after the cgdk headers here (pch.h)
	int32_t values[3] = { 4, 5, 6 };
	std::span<int32_t> source(values, 3);
	EXPECT_EQ(CGDK::get_size_of(source), sizeof(COUNT_T) + 3 * sizeof(int32_t));

	auto b = alloc_shared_buffer(64);
	b.append(source);
	b.append<uint8_t>(2);
	EXPECT_EQ(b.size(), sizeof(COUNT_T) + 3 * sizeof(int32_t) + 1);
	EXPECT_EQ(*b.data<COUNT_T>(), 3);

	CGDK::buffer_view view = b;
	auto s = view.extract<std::span<int32_t>>();
	ASSERT_EQ(s.size(), 3u);
	EXPECT_NE(s.data(), values);
	EXPECT_EQ(reinterpret_cast<char*>(s.data()), b.data() + sizeof(COUNT_T));
	EXPECT_EQ(s[0], 4);
	EXPECT_EQ(s[2], 6);
	EXPECT_EQ(view.extract<uint8_t>(), 2);

	auto c = alloc_shared_buffer(64);
	c.append<COUNT_T>(50);
	c.append<int32_t>(1);
	CGDK::buffer_view v2 = c;
	EXPECT_ANY_THROW((void)v2.extract<std::span<int32_t>>());
}
