#include "pch.h"
#include <array>
#include <cmath>
#include <cstdio>
#include <deque>
#include <limits>
#include <list>
#include <set>
#include <string>
#include <vector>

//-----------------------------------------------------------------------------
// performance changes on r12160
//  1) fixed size struct serialization (fixed_wire_info<T>)
//  2) append_text(double/float) : std::to_chars
//  3) append_text(integer) : std::to_chars
//  4) containers of fixed size elements : one bound check
//  5) misaligned buffers : memcpy instead of typed loads/stores
//
//  - the wire format must be the same as the member-by-member serialization
//    (the reference bytes are made by appending each member one by one)
//-----------------------------------------------------------------------------
namespace perf_r12160
{
	// - no padding, no bool -> 'flat' (whole memcpy)
	struct S_NOPAD
	{
		ENABLE_STRUCT_SERIALIZABLE

		int32_t		a;
		int32_t		b;
		int64_t		c;
	};

	// - padding after 'kind' and 'enable'
	struct S_PAD
	{
		ENABLE_STRUCT_SERIALIZABLE

		int32_t		id;
		char		kind;
		int64_t		time;
		bool		enable;
		double		value;
	};

	// - no padding, but bool
	struct S_BOOL
	{
		ENABLE_STRUCT_SERIALIZABLE

		bool		a;
		bool		b;
		uint16_t	c;
	};

	enum class E8 : uint8_t { A = 1, B = 2, C = 200 };
	enum E32 : int32_t { E32_X = 7, E32_Y = -3 };

	struct S_ENUM
	{
		ENABLE_STRUCT_SERIALIZABLE

		E8			e;
		E32			f;
	};

	struct S_FLOAT
	{
		ENABLE_STRUCT_SERIALIZABLE

		float		f;
		int32_t		i;
	};

	struct S_NESTED
	{
		ENABLE_STRUCT_SERIALIZABLE

		S_NOPAD		inner;
		S_PAD		pad;
		uint8_t		tail;
	};

	struct S_STDARRAY
	{
		ENABLE_STRUCT_SERIALIZABLE

		std::array<int32_t, 3>	a;
		std::array<S_BOOL, 2>	b;
		uint8_t					z;
	};

	// - trivially copyable, not struct serializable -> raw bytes (sizeof)
	struct RAW
	{
		int32_t		x;
		char		y;
	};

	struct S_RAW
	{
		ENABLE_STRUCT_SERIALIZABLE

		RAW			r;
		int8_t		q;
	};

	// - not fixed (string, vector) -> member-by-member
	struct S_MIXED
	{
		ENABLE_STRUCT_SERIALIZABLE

		int32_t				a;
		std::string			s;
		std::vector<int>	v;
		double				d;
	};

	struct alignas(16) V16
	{
		float		x[4];
	};

	static_assert(CGDK::is_fixed_wire_v<S_NOPAD> && CGDK::fixed_wire_info_v<S_NOPAD>.flat && CGDK::fixed_wire_size_v<S_NOPAD> == 16);
	static_assert(CGDK::is_fixed_wire_v<S_PAD> && !CGDK::fixed_wire_info_v<S_PAD>.flat && CGDK::fixed_wire_size_v<S_PAD> == 4 + 1 + 8 + 1 + 8);
	static_assert(CGDK::is_fixed_wire_v<S_BOOL> && !CGDK::fixed_wire_info_v<S_BOOL>.flat && CGDK::fixed_wire_size_v<S_BOOL> == 4);
	static_assert(CGDK::is_fixed_wire_v<S_ENUM> && !CGDK::fixed_wire_info_v<S_ENUM>.flat && CGDK::fixed_wire_size_v<S_ENUM> == 5);
	static_assert(CGDK::is_fixed_wire_v<S_FLOAT> && CGDK::fixed_wire_info_v<S_FLOAT>.flat && CGDK::fixed_wire_size_v<S_FLOAT> == 8);
	static_assert(CGDK::is_fixed_wire_v<S_NESTED> && !CGDK::fixed_wire_info_v<S_NESTED>.flat && CGDK::fixed_wire_size_v<S_NESTED> == 16 + 22 + 1);
	static_assert(CGDK::is_fixed_wire_v<S_STDARRAY> && !CGDK::fixed_wire_info_v<S_STDARRAY>.flat && CGDK::fixed_wire_size_v<S_STDARRAY> == (4 + 12) + (4 + 8) + 1);
	static_assert(CGDK::is_fixed_wire_v<S_RAW> && CGDK::fixed_wire_size_v<S_RAW> == sizeof(RAW) + 1);
	static_assert(!CGDK::is_fixed_wire_v<S_MIXED>);
	static_assert(!CGDK::is_fixed_wire_v<std::string> && !CGDK::is_fixed_wire_v<std::vector<int>> && !CGDK::is_fixed_wire_v<const char*>);
	static_assert(CGDK::is_fixed_wire_v<int> && CGDK::is_fixed_wire_v<bool> && CGDK::is_fixed_wire_v<E8> && CGDK::is_fixed_wire_v<RAW>);

	//-------------------------------------------------------------------------
	// helpers
	//-------------------------------------------------------------------------
	using bytes = std::vector<char>;

	// - bytes of the values appended one by one (the reference wire format)
	template <class... V>
	bytes wire_of(const V&... _values)
	{
		static char memory[8192];
		CGDK::buffer buf{ memory };
		(buf.append<V>(_values), ...);
		return bytes(buf.data(), buf.data() + buf.size());
	}

	template <class T>
	bytes wire_append(const T& _value, std::size_t _misalign = 0)
	{
		static char memory[8192];
		CGDK::buffer buf{ memory };
		for (std::size_t i = 0; i < _misalign; ++i)
			buf.append<uint8_t>(0xcc);
		buf.append<T>(_value);
		return bytes(buf.data() + _misalign, buf.data() + buf.size());
	}

	// - buffer whose upper bound is exactly '_capacity' bytes
	struct bounded
	{
		std::vector<char>	memory;
		CGDK::buffer		buf;

		explicit bounded(std::size_t _capacity) : memory(_capacity + 16)
		{
			buf = CGDK::buffer(CGDK::buffer_view(memory.data(), 0), CGDK::buffer_bound{ memory.data(), memory.data() + _capacity });
		}
	};

	S_PAD make_pad(int _i)
	{
		S_PAD v{};
		v.id = _i * 7 - 3;
		v.kind = static_cast<char>('a' + (_i % 26));
		v.time = static_cast<int64_t>(_i) * 1000000007ll;
		v.enable = (_i & 1) != 0;
		v.value = _i * 0.25 - 1.0;
		return v;
	}
	bool operator==(const S_NOPAD& _l, const S_NOPAD& _r) { return _l.a == _r.a && _l.b == _r.b && _l.c == _r.c; }
	bool operator==(const S_PAD& _l, const S_PAD& _r) { return _l.id == _r.id && _l.kind == _r.kind && _l.time == _r.time && _l.enable == _r.enable && _l.value == _r.value; }
	bool operator<(const S_PAD& _l, const S_PAD& _r) { return _l.id < _r.id; }
	bool operator==(const S_BOOL& _l, const S_BOOL& _r) { return _l.a == _r.a && _l.b == _r.b && _l.c == _r.c; }
	bool operator==(const S_ENUM& _l, const S_ENUM& _r) { return _l.e == _r.e && _l.f == _r.f; }
	bool operator==(const S_FLOAT& _l, const S_FLOAT& _r) { return _l.f == _r.f && _l.i == _r.i; }
	bool operator==(const S_NESTED& _l, const S_NESTED& _r) { return _l.inner == _r.inner && _l.pad == _r.pad && _l.tail == _r.tail; }
	bool operator==(const S_STDARRAY& _l, const S_STDARRAY& _r) { return _l.a == _r.a && _l.b == _r.b && _l.z == _r.z; }
	bool operator==(const RAW& _l, const RAW& _r) { return _l.x == _r.x && _l.y == _r.y; }
	bool operator==(const S_RAW& _l, const S_RAW& _r) { return _l.r == _r.r && _l.q == _r.q; }
	bool operator==(const S_MIXED& _l, const S_MIXED& _r) { return _l.a == _r.a && _l.s == _r.s && _l.v == _r.v && _l.d == _r.d; }

	// - append at every misalignment 0..15, then extract / extract_to / front / front_to
	template <class T>
	void round_trip(const T& _value)
	{
		for (std::size_t misalign = 0; misalign < 16; ++misalign)
		{
			alignas(64) char memory[4096];
			CGDK::buffer buf{ memory };

			for (std::size_t i = 0; i < misalign; ++i)
				buf.append<uint8_t>(0xcc);

			buf.append<T>(_value);
			buf.append<uint32_t>(0xdeadbeef);	// - (guard: the consumed size must be exact)

			// - extract
			{
				CGDK::buffer_view view = buf;
				view += CGDK::offset(static_cast<int64_t>(misalign));
				T dest = view.extract<T>();
				EXPECT_TRUE(dest == _value) << "misalign " << misalign;
				EXPECT_EQ(view.extract<uint32_t>(), 0xdeadbeefu);
				EXPECT_EQ(view.size(), 0u);
			}
			// - extract_to
			{
				CGDK::buffer_view view = buf;
				view += CGDK::offset(static_cast<int64_t>(misalign));
				T dest{};
				view.extract_to<T>(dest);
				EXPECT_TRUE(dest == _value) << "misalign " << misalign;
				EXPECT_EQ(view.extract<uint32_t>(), 0xdeadbeefu);
			}
			// - front (peek)
			{
				CGDK::buffer_view view = buf;
				CGDK::offset pos(static_cast<int64_t>(misalign));
				T dest = view.front<T>(pos);
				EXPECT_TRUE(dest == _value) << "misalign " << misalign;
				EXPECT_EQ(view.front<uint32_t>(pos), 0xdeadbeefu);
				EXPECT_EQ(static_cast<std::size_t>(pos.amount), buf.size());
			}
			// - front_to (peek)
			{
				CGDK::buffer_view view = buf;
				CGDK::offset pos(static_cast<int64_t>(misalign));
				T dest{};
				view.front_to<T>(dest, pos);
				EXPECT_TRUE(dest == _value) << "misalign " << misalign;
				EXPECT_EQ(view.front<uint32_t>(pos), 0xdeadbeefu);
			}
		}
	}
}

using namespace perf_r12160;

//-----------------------------------------------------------------------------
// 1) fixed size struct : wire format
//-----------------------------------------------------------------------------
TEST(CGDK_perf_r12160, struct_wire_no_padding)
{
	S_NOPAD v{ 1, -2, 0x0102030405060708ll };
	EXPECT_EQ(wire_append(v), wire_of(v.a, v.b, v.c));
	EXPECT_EQ(CGDK::get_size_of(v), wire_of(v.a, v.b, v.c).size());
}

TEST(CGDK_perf_r12160, struct_wire_padding)
{
	S_PAD v = make_pad(5);
	EXPECT_EQ(wire_append(v), wire_of(v.id, v.kind, v.time, v.enable, v.value));
	EXPECT_EQ(wire_append(v).size(), 22u);
	EXPECT_EQ(CGDK::get_size_of(v), 22u);
}

TEST(CGDK_perf_r12160, struct_wire_bool)
{
	S_BOOL v{ true, false, 0xbeef };
	EXPECT_EQ(wire_append(v), wire_of(v.a, v.b, v.c));
}

TEST(CGDK_perf_r12160, struct_wire_enum_float)
{
	S_ENUM e{ E8::C, E32_Y };
	EXPECT_EQ(wire_append(e), wire_of(e.e, e.f));

	S_FLOAT f{ -1.5f, 42 };
	EXPECT_EQ(wire_append(f), wire_of(f.f, f.i));
}

TEST(CGDK_perf_r12160, struct_wire_nested)
{
	S_NESTED v{ S_NOPAD{ 3, 4, 5 }, make_pad(9), 0x7f };
	EXPECT_EQ(wire_append(v), wire_of(v.inner.a, v.inner.b, v.inner.c, v.pad.id, v.pad.kind, v.pad.time, v.pad.enable, v.pad.value, v.tail));
}

TEST(CGDK_perf_r12160, struct_wire_std_array)
{
	S_STDARRAY v{ { 10, 20, 30 }, { S_BOOL{ true, false, 1 }, S_BOOL{ false, true, 2 } }, 9 };
	EXPECT_EQ(wire_append(v), wire_of(v.a, v.b, v.z));
	EXPECT_EQ(wire_append(v), wire_of(COUNT_T(3), v.a[0], v.a[1], v.a[2], COUNT_T(2), v.b[0].a, v.b[0].b, v.b[0].c, v.b[1].a, v.b[1].b, v.b[1].c, v.z));
}

TEST(CGDK_perf_r12160, struct_wire_raw_member)
{
	RAW r{};
	memset(&r, 0, sizeof(r));
	r.x = 77;
	r.y = 'q';
	S_RAW v{ r, -5 };
	EXPECT_EQ(wire_append(v), wire_of(v.r, v.q));
}

TEST(CGDK_perf_r12160, struct_wire_mixed_fallback)
{
	S_MIXED v{ 1, "abc", { 1, 2, 3 }, 2.5 };
	EXPECT_EQ(wire_append(v), wire_of(v.a, v.s, v.v, v.d));
	round_trip(v);
}

TEST(CGDK_perf_r12160, struct_wire_misaligned_destination)
{
	S_PAD v = make_pad(11);
	for (std::size_t m = 0; m < 16; ++m)
		EXPECT_EQ(wire_append(v, m), wire_of(v.id, v.kind, v.time, v.enable, v.value)) << m;
}

//-----------------------------------------------------------------------------
// 1) fixed size struct : round trip (misaligned)
//-----------------------------------------------------------------------------
TEST(CGDK_perf_r12160, struct_round_trip_unaligned)
{
	round_trip(S_NOPAD{ 1, 2, -3 });
	round_trip(make_pad(1));
	round_trip(make_pad(2));
	round_trip(S_BOOL{ true, true, 65535 });
	round_trip(S_ENUM{ E8::B, E32_X });
	round_trip(S_FLOAT{ 3.25f, -9 });
	round_trip(S_NESTED{ S_NOPAD{ -1, -2, -3 }, make_pad(3), 200 });
	round_trip(S_STDARRAY{ { 1, 2, 3 }, { S_BOOL{ true, false, 7 }, S_BOOL{ true, true, 8 } }, 4 });
	RAW r{};
	memset(&r, 0, sizeof(r));
	r.x = -1;
	r.y = 'z';
	round_trip(S_RAW{ r, 3 });
}

TEST(CGDK_perf_r12160, struct_bool_byte_is_normalized)
{
	// - a bool byte other than 0/1 is read as true (not copied into the bool)
	auto wire = wire_of(uint8_t(2), uint8_t(0), uint16_t(5));
	CGDK::buffer_view view(wire.data(), wire.size());
	auto v = view.extract<S_BOOL>();
	EXPECT_TRUE(v.a);
	EXPECT_FALSE(v.b);
	EXPECT_EQ(v.c, 5);
}

TEST(CGDK_perf_r12160, struct_std_array_short_count_falls_back)
{
	// - std::array with COUNT < N : read by the member-by-member path (rest is default)
	auto wire = wire_of(COUNT_T(2), int32_t(11), int32_t(22), COUNT_T(2), S_BOOL{ true, false, 1 }, S_BOOL{ false, true, 2 }, uint8_t(6), uint32_t(0xabcdef01));
	CGDK::buffer_view view(wire.data(), wire.size());
	auto v = view.extract<S_STDARRAY>();
	EXPECT_EQ(v.a[0], 11);
	EXPECT_EQ(v.a[1], 22);
	EXPECT_EQ(v.a[2], 0);
	EXPECT_EQ(v.z, 6);
	EXPECT_EQ(view.extract<uint32_t>(), 0xabcdef01u);

	// - COUNT > N : throws (as before)
	auto wire_over = wire_of(COUNT_T(4), int32_t(1), int32_t(2), int32_t(3), int32_t(4), COUNT_T(2), S_BOOL{}, S_BOOL{}, uint8_t(0));
	CGDK::buffer_view view_over(wire_over.data(), wire_over.size());
	EXPECT_ANY_THROW(view_over.extract<S_STDARRAY>());
}

TEST(CGDK_perf_r12160, struct_bound_check_exact)
{
	const std::size_t size = CGDK::fixed_wire_size_v<S_PAD>;

	// - append : capacity size-1 throws, size succeeds
	{
		bounded b(size - 1);
		EXPECT_ANY_THROW(b.buf.append(make_pad(1)));
		EXPECT_EQ(b.buf.size(), 0u);
	}
	{
		bounded b(size);
		EXPECT_NO_THROW(b.buf.append(make_pad(1)));
		EXPECT_EQ(b.buf.size(), size);
	}
	// - extract/front : size-1 bytes throws, nothing consumed
	{
		auto wire = wire_append(make_pad(1));
		CGDK::buffer_view view(wire.data(), size - 1);
		EXPECT_ANY_THROW(view.extract<S_PAD>());
		EXPECT_EQ(view.size(), size - 1);
		EXPECT_ANY_THROW(view.front<S_PAD>());

		CGDK::buffer_view view_ok(wire.data(), size);
		EXPECT_TRUE(view_ok.extract<S_PAD>() == make_pad(1));
		EXPECT_EQ(view_ok.size(), 0u);
	}
}

//-----------------------------------------------------------------------------
// 5) unaligned primitives
//-----------------------------------------------------------------------------
template <class T>
static void primitive_round_trip(T _value)
{
	for (std::size_t misalign = 0; misalign < 16; ++misalign)
	{
		alignas(64) char memory[256];
		CGDK::buffer buf{ memory };
		for (std::size_t i = 0; i < misalign; ++i)
			buf.append<uint8_t>(0xcc);
		buf.append<T>(_value);

		CGDK::buffer_view view = buf;
		view += CGDK::offset(static_cast<int64_t>(misalign));

		T dest{};
		view.extract_to<T>(dest);
		EXPECT_TRUE(memcmp(&dest, &_value, sizeof(T)) == 0) << misalign;
		EXPECT_EQ(view.size(), 0u);

		T peek{};
		buf.front_to<T>(peek, static_cast<int64_t>(misalign));
		EXPECT_TRUE(memcmp(&peek, &_value, sizeof(T)) == 0) << misalign;

		EXPECT_TRUE(memcmp(memory + misalign, &_value, sizeof(T)) == 0) << misalign;
	}
}

TEST(CGDK_perf_r12160, primitive_unaligned)
{
	primitive_round_trip<int8_t>(-5);
	primitive_round_trip<uint8_t>(250);
	primitive_round_trip<int16_t>(-12345);
	primitive_round_trip<uint16_t>(54321);
	primitive_round_trip<int32_t>(std::numeric_limits<int32_t>::min());
	primitive_round_trip<uint32_t>(0xfedcba98u);
	primitive_round_trip<int64_t>(std::numeric_limits<int64_t>::min());
	primitive_round_trip<uint64_t>(std::numeric_limits<uint64_t>::max());
	primitive_round_trip<float>(-0.1f);
	primitive_round_trip<double>(1e300);
	primitive_round_trip<bool>(true);
	primitive_round_trip<char>('x');
	primitive_round_trip<wchar_t>(L'\x1234');
	primitive_round_trip<char16_t>(u'\xabcd');
	primitive_round_trip<char32_t>(U'\x10ffff');
	primitive_round_trip<E8>(E8::C);
	primitive_round_trip<E32>(E32_Y);
	primitive_round_trip<V16>(V16{ { 1.0f, 2.0f, 3.0f, 4.0f } });
}

TEST(CGDK_perf_r12160, string_unaligned)
{
	for (std::size_t misalign = 0; misalign < 8; ++misalign)
	{
		alignas(64) char memory[256];
		CGDK::buffer buf{ memory };
		for (std::size_t i = 0; i < misalign; ++i)
			buf.append<uint8_t>(0);
		buf.append<std::string_view>("hello");
		buf.append<std::wstring>(L"wide");

		CGDK::buffer_view view = buf;
		view += CGDK::offset(static_cast<int64_t>(misalign));
		EXPECT_EQ(view.extract<std::string_view>(), "hello");
		EXPECT_EQ(view.extract<std::wstring>(), L"wide");
		EXPECT_EQ(view.size(), 0u);
	}
}

TEST(CGDK_perf_r12160, vector_memcopyable_unaligned)
{
	std::vector<int64_t> v64{ 1, -2, 3, std::numeric_limits<int64_t>::min(), std::numeric_limits<int64_t>::max() };
	std::vector<V16> v16{ V16{ { 1, 2, 3, 4 } }, V16{ { 5, 6, 7, 8 } }, V16{ { 9, 10, 11, 12 } } };

	for (std::size_t misalign = 0; misalign < 16; ++misalign)
	{
		alignas(64) char memory[1024];
		CGDK::buffer buf{ memory };
		for (std::size_t i = 0; i < misalign; ++i)
			buf.append<uint8_t>(0);
		buf.append(v64);
		buf.append(v16);

		CGDK::buffer_view view = buf;
		view += CGDK::offset(static_cast<int64_t>(misalign));
		EXPECT_EQ(view.extract<std::vector<int64_t>>(), v64);
		auto r16 = view.extract<std::vector<V16>>();
		ASSERT_EQ(r16.size(), v16.size());
		for (std::size_t i = 0; i < r16.size(); ++i)
			EXPECT_EQ(memcmp(&r16[i], &v16[i], sizeof(V16)), 0);
		EXPECT_EQ(view.size(), 0u);

		// - front (peek)
		CGDK::offset pos(static_cast<int64_t>(misalign));
		EXPECT_EQ(buf.front<std::vector<int64_t>>(pos), v64);
		auto p16 = buf.front<std::vector<V16>>(pos);
		ASSERT_EQ(p16.size(), v16.size());
		EXPECT_EQ(memcmp(p16.data(), v16.data(), sizeof(V16) * v16.size()), 0);
	}
}

//-----------------------------------------------------------------------------
// 4) containers of fixed size elements
//-----------------------------------------------------------------------------
template <class C>
static bytes container_reference_wire(const C& _container)
{
	static char memory[16384];
	CGDK::buffer buf{ memory };
	buf.append<COUNT_T>(static_cast<COUNT_T>(_container.size()));
	for (const auto& iter : _container)
		buf.append<typename C::value_type>(iter);
	return bytes(buf.data(), buf.data() + buf.size());
}

template <class C>
static void container_round_trip(const C& _container)
{
	EXPECT_EQ(wire_append(_container), container_reference_wire(_container));
	EXPECT_EQ(CGDK::get_size_of(_container), container_reference_wire(_container).size());

	for (std::size_t misalign = 0; misalign < 8; ++misalign)
	{
		static char memory[16384];
		CGDK::buffer buf{ memory };
		for (std::size_t i = 0; i < misalign; ++i)
			buf.append<uint8_t>(0);
		buf.append(_container);
		buf.append<uint32_t>(0x12345678);

		CGDK::buffer_view view = buf;
		view += CGDK::offset(static_cast<int64_t>(misalign));
		C dest = view.extract<C>();
		EXPECT_TRUE(dest == _container) << misalign;
		EXPECT_EQ(view.extract<uint32_t>(), 0x12345678u);

		CGDK::offset pos(static_cast<int64_t>(misalign));
		C peek = buf.front<C>(pos);
		EXPECT_TRUE(peek == _container) << misalign;
		EXPECT_EQ(buf.front<uint32_t>(pos), 0x12345678u);
	}
}

template <class C>
static C make_pads(int _count)
{
	C c;
	for (int i = 0; i < _count; ++i)
		c.insert(c.end(), make_pad(i));
	return c;
}

TEST(CGDK_perf_r12160, container_fixed_struct)
{
	for (int n : { 0, 1, 2, 17, 100 })
	{
		container_round_trip(make_pads<std::vector<S_PAD>>(n));
		container_round_trip(make_pads<std::list<S_PAD>>(n));
		container_round_trip(make_pads<std::deque<S_PAD>>(n));
		container_round_trip(make_pads<std::set<S_PAD>>(n));
	}
}

TEST(CGDK_perf_r12160, container_fixed_primitive)
{
	container_round_trip(std::list<int>{});
	container_round_trip(std::list<int>{ 7 });
	container_round_trip(std::list<int>{ 1, -2, 3, 4, 5, 6, 7, 8, 9 });
	container_round_trip(std::deque<int64_t>{ 1, 2, std::numeric_limits<int64_t>::min() });
	container_round_trip(std::set<uint16_t>{ 3, 1, 2, 65535 });
	container_round_trip(std::list<bool>{ true, false, true });
	container_round_trip(std::vector<S_NESTED>{ S_NESTED{ S_NOPAD{ 1, 2, 3 }, make_pad(1), 1 }, S_NESTED{ S_NOPAD{ 4, 5, 6 }, make_pad(2), 2 } });
	container_round_trip(std::vector<S_STDARRAY>{ S_STDARRAY{ { 1, 2, 3 }, { S_BOOL{ true, false, 7 }, S_BOOL{ true, true, 8 } }, 4 } });
}

TEST(CGDK_perf_r12160, array_of_fixed_struct)
{
	std::array<S_PAD, 3> a{ make_pad(1), make_pad(2), make_pad(3) };
	EXPECT_EQ(wire_append(a), wire_of(COUNT_T(3), a[0], a[1], a[2]));

	char memory[512];
	CGDK::buffer buf{ memory };
	buf.append(a);
	auto r = buf.extract<std::array<S_PAD, 3>>();
	EXPECT_TRUE(r == a);
}

TEST(CGDK_perf_r12160, container_bound_check_exact)
{
	auto v = make_pads<std::vector<S_PAD>>(3);
	auto l = make_pads<std::list<S_PAD>>(3);
	const std::size_t size = sizeof(COUNT_T) + 3 * CGDK::fixed_wire_size_v<S_PAD>;

	{
		bounded b(size - 1);
		EXPECT_ANY_THROW(b.buf.append(v));
		EXPECT_EQ(b.buf.size(), 0u);
		EXPECT_ANY_THROW(b.buf.append(l));
		EXPECT_EQ(b.buf.size(), 0u);
	}
	{
		bounded b(size);
		EXPECT_NO_THROW(b.buf.append(v));
		EXPECT_EQ(b.buf.size(), size);
	}
	{
		bounded b(size);
		EXPECT_NO_THROW(b.buf.append(l));
		EXPECT_EQ(b.buf.size(), size);
	}

	auto wire = wire_append(v);
	{
		CGDK::buffer_view view(wire.data(), size - 1);
		EXPECT_ANY_THROW(view.extract<std::vector<S_PAD>>());
		CGDK::buffer_view view2(wire.data(), size - 1);
		EXPECT_ANY_THROW(view2.extract<std::list<S_PAD>>());
		CGDK::buffer_view view3(wire.data(), size - 1);
		EXPECT_ANY_THROW(view3.front<std::vector<S_PAD>>());
		EXPECT_ANY_THROW(view3.front<std::list<S_PAD>>());
	}
	{
		CGDK::buffer_view view(wire.data(), size);
		EXPECT_TRUE(view.extract<std::vector<S_PAD>>() == v);
		EXPECT_EQ(view.size(), 0u);
	}
}

TEST(CGDK_perf_r12160, container_forged_count)
{
	// - huge count : throws, no huge allocation
	{
		auto wire = wire_of(COUNT_T(0x7ffffff0), make_pad(1), make_pad(2));
		CGDK::buffer_view v1(wire.data(), wire.size());
		EXPECT_ANY_THROW(v1.extract<std::vector<S_PAD>>());
		CGDK::buffer_view v2(wire.data(), wire.size());
		EXPECT_ANY_THROW(v2.extract<std::list<S_PAD>>());
		CGDK::buffer_view v3(wire.data(), wire.size());
		EXPECT_ANY_THROW(v3.extract<std::set<S_PAD>>());
		CGDK::buffer_view v4(wire.data(), wire.size());
		EXPECT_ANY_THROW(v4.extract<std::list<int>>());
		EXPECT_ANY_THROW(v4.front<std::list<S_PAD>>());
		EXPECT_ANY_THROW(v4.front<std::vector<S_PAD>>());
	}
	// - count > elements by one
	{
		auto wire = wire_of(COUNT_T(3), make_pad(1), make_pad(2));
		CGDK::buffer_view v1(wire.data(), wire.size());
		EXPECT_ANY_THROW(v1.extract<std::vector<S_PAD>>());
		CGDK::buffer_view v2(wire.data(), wire.size());
		EXPECT_ANY_THROW(v2.extract<std::deque<S_PAD>>());
	}
	// - negative count (not -1) : list/set read as empty (as before), vector throws (as before)
	{
		auto wire = wire_of(COUNT_T(-5), uint32_t(0x11111111));
		CGDK::buffer_view v1(wire.data(), wire.size());
		EXPECT_TRUE(v1.extract<std::list<S_PAD>>().empty());
		EXPECT_EQ(v1.extract<uint32_t>(), 0x11111111u);
		CGDK::buffer_view v2(wire.data(), wire.size());
		EXPECT_TRUE(v2.extract<std::list<int>>().empty());
		CGDK::buffer_view v3(wire.data(), wire.size());
		EXPECT_ANY_THROW(v3.extract<std::vector<S_PAD>>());
	}
	// - -1 (null) : empty
	{
		auto wire = wire_of(COUNT_T(-1));
		CGDK::buffer_view v1(wire.data(), wire.size());
		EXPECT_TRUE(v1.extract<std::vector<S_PAD>>().empty());
		EXPECT_EQ(v1.size(), 0u);
		CGDK::buffer_view v2(wire.data(), wire.size());
		EXPECT_TRUE(v2.extract<std::list<S_PAD>>().empty());
		EXPECT_EQ(v2.size(), 0u);
	}
}

TEST(CGDK_perf_r12160, container_mixed_struct_fallback)
{
	std::vector<S_MIXED> v{ S_MIXED{ 1, "a", { 1 }, 1.0 }, S_MIXED{ 2, "bb", {}, 2.0 } };
	std::list<S_MIXED> l(v.begin(), v.end());
	container_round_trip(v);
	container_round_trip(l);
}

//-----------------------------------------------------------------------------
// 2) append_text(double/float)
//-----------------------------------------------------------------------------
static std::string printf_f(double _value)
{
	char temp[512];
	std::snprintf(temp, sizeof(temp), "%f", _value);
	return temp;
}

template <class T>
static std::basic_string<T> text_of_number(double _value)
{
	char memory[2048];
	CGDK::buffer buf{ memory };
	auto r = buf.append_text<T>(_value);
	EXPECT_EQ(r.size(), buf.size());
	return std::basic_string<T>(reinterpret_cast<const T*>(buf.data()), buf.size() / sizeof(T));
}

TEST(CGDK_perf_r12160, append_text_double_same_as_printf)
{
	const double values[] = {
		0.0, -0.0, 1.0, -1.0, 0.5, 0.1, -0.1, 1.0 / 3.0, 2.0 / 3.0, 3.14159265358979, -2.718281828,
		0.0000005, 0.0000004999, 0.0000015, 0.0000025, 1e-7, -1e-7, 123456.789, -987654321.123456789,
		1e15, 1e16, 1e17, 9007199254740993.0, 1e22, 1e100, 1e300, -1e300,
		std::numeric_limits<double>::max(), std::numeric_limits<double>::lowest(),
		std::numeric_limits<double>::min(), std::numeric_limits<double>::denorm_min(), std::numeric_limits<double>::epsilon(),
		0.125, 0.0625, 2.5, 3.5, 0.0000125, 1234.5678905, 1234.5678915 };

	for (double v : values)
	{
		EXPECT_EQ(text_of_number<char>(v), printf_f(v)) << v;

		auto expected = printf_f(v);
		EXPECT_EQ(text_of_number<wchar_t>(v), std::wstring(expected.begin(), expected.end())) << v;
	}

	// - float : converted to double (as before)
	for (float f : { 0.1f, -0.5f, 1.17549435e-38f, 3.40282347e+38f, 16777217.0f })
		EXPECT_EQ(text_of_number<char>(f), printf_f(static_cast<double>(f))) << f;

	// - pseudo random values
	uint64_t seed = 0x9e3779b97f4a7c15ull;
	for (int i = 0; i < 20000; ++i)
	{
		seed ^= seed << 13; seed ^= seed >> 7; seed ^= seed << 17;
		double v;
		memcpy(&v, &seed, sizeof(v));
		if (!std::isfinite(v) || std::fabs(v) > 1e30)
			v = static_cast<double>(static_cast<int64_t>(seed)) / 1048576.0;
		EXPECT_EQ(text_of_number<char>(v), printf_f(v)) << v;
	}
}

TEST(CGDK_perf_r12160, append_text_double_inf_nan_as_before)
{
	const double values[] = { std::numeric_limits<double>::infinity(), -std::numeric_limits<double>::infinity(), std::numeric_limits<double>::quiet_NaN(), -std::numeric_limits<double>::quiet_NaN() };
	for (double v : values)
	{
		EXPECT_EQ(text_of_number<char>(v), std::to_string(v));
		EXPECT_EQ(text_of_number<wchar_t>(v), std::to_wstring(v));
	}
}

TEST(CGDK_perf_r12160, append_text_double_bound_check)
{
	// - "-1.500000" : 9 chars
	{
		bounded b(8);
		EXPECT_ANY_THROW(b.buf.append_text(-1.5));
		EXPECT_EQ(b.buf.size(), 0u);
	}
	{
		bounded b(9);
		EXPECT_NO_THROW(b.buf.append_text(-1.5));
		EXPECT_EQ(std::string(b.buf.data(), b.buf.size()), "-1.500000");
	}
}

//-----------------------------------------------------------------------------
// 3) append_text(integer)
//-----------------------------------------------------------------------------
template <class T, class N>
static std::basic_string<T> text_of_integer(N _value)
{
	char memory[256];
	CGDK::buffer buf{ memory };
	auto r = buf.append_text<T>(_value);
	EXPECT_EQ(r.size(), buf.size());
	EXPECT_EQ(buf.size() % sizeof(T), 0u);
	return std::basic_string<T>(reinterpret_cast<const T*>(buf.data()), buf.size() / sizeof(T));
}

template <class N>
static void check_integer(N _value)
{
	const auto expected = std::to_string(_value);
	EXPECT_EQ(text_of_integer<char>(_value), expected);
	EXPECT_EQ(text_of_integer<wchar_t>(_value), std::to_wstring(_value));
	EXPECT_EQ(text_of_integer<char16_t>(_value), std::u16string(expected.begin(), expected.end()));
	EXPECT_EQ(text_of_integer<char32_t>(_value), std::u32string(expected.begin(), expected.end()));
}

TEST(CGDK_perf_r12160, append_text_integer)
{
	check_integer<int8_t>(std::numeric_limits<int8_t>::min());
	check_integer<int8_t>(std::numeric_limits<int8_t>::max());
	check_integer<uint8_t>(255);
	check_integer<int16_t>(std::numeric_limits<int16_t>::min());
	check_integer<uint16_t>(65535);
	check_integer<int32_t>(std::numeric_limits<int32_t>::min());
	check_integer<int32_t>(std::numeric_limits<int32_t>::max());
	check_integer<int32_t>(0);
	check_integer<int32_t>(-1);
	check_integer<uint32_t>(std::numeric_limits<uint32_t>::max());
	check_integer<int64_t>(std::numeric_limits<int64_t>::min());
	check_integer<int64_t>(std::numeric_limits<int64_t>::max());
	check_integer<uint64_t>(std::numeric_limits<uint64_t>::max());
	check_integer<uint64_t>(0);
	check_integer<long>(-1234567L);
	check_integer<unsigned long>(1234567UL);
	check_integer<long long>(std::numeric_limits<long long>::min());
	check_integer<unsigned long long>(std::numeric_limits<unsigned long long>::max());

	for (int64_t v = 1; v > 0 && v < std::numeric_limits<int64_t>::max() / 10; v = v * 10 + 7)
	{
		check_integer<int64_t>(v);
		check_integer<int64_t>(-v);
	}

	// - wchar_t : size is length * sizeof(wchar_t)
	char memory[256];
	CGDK::buffer buf{ memory };
	buf.append_text<wchar_t>(std::numeric_limits<int64_t>::min());
	EXPECT_EQ(buf.size(), 20 * sizeof(wchar_t));
}

TEST(CGDK_perf_r12160, append_text_integer_bound_check)
{
	{
		bounded b(5);
		EXPECT_ANY_THROW(b.buf.append_text(-12345));
		EXPECT_EQ(b.buf.size(), 0u);
	}
	{
		bounded b(6);
		EXPECT_NO_THROW(b.buf.append_text(-12345));
		EXPECT_EQ(std::string(b.buf.data(), b.buf.size()), "-12345");
	}
	{
		bounded b(6 * sizeof(wchar_t) - 1);
		EXPECT_ANY_THROW(b.buf.append_text<wchar_t>(-12345));
	}
}

TEST(CGDK_perf_r12160, append_text_number_misaligned)
{
	alignas(16) char memory[256];
	CGDK::buffer buf{ memory };
	buf.append<uint8_t>(0);
	buf.append_text<wchar_t>(-42);
	buf.append_text<char32_t>(1.5);
	EXPECT_EQ(buf.size(), 1 + 3 * sizeof(wchar_t) + 8 * sizeof(char32_t));
	std::wstring w(3, L'\0');
	memcpy(w.data(), memory + 1, 3 * sizeof(wchar_t));
	EXPECT_EQ(w, L"-42");
	std::u32string u(8, U'\0');
	memcpy(u.data(), memory + 1 + 3 * sizeof(wchar_t), 8 * sizeof(char32_t));
	EXPECT_EQ(u, U"1.500000");
}
