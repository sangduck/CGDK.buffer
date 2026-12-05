#include "pch.h"
#include <array>
#include <cstddef>
#include <list>
#include <memory>
#include <string>
#include <vector>

//-----------------------------------------------------------------------------
// struct serializable : member layout (2026-12-01)
//  1) { uint8_t a; uint32_t b; } is serialized packed (a then b, 5 bytes) in every path
//  2) extract<T&>()/front<T&>() (a reference to the bytes in the buffer) is a compile error
//     for T whose serialized bytes are not its object representation
//     (it read sizeof(T) = 8 raw bytes, b from offset 4, and consumed 8 bytes instead of 5)
//  3) '#pragma pack'/'alignas' members : the member offsets can't be found (computed from the
//     member types), struct serialization of such a struct is a compile error
//     (it read the members from the natural offsets and wrote garbage)
//
//  - the compile errors can't be tested here (static_assert in a function body is not SFINAE).
//    the traits behind them are tested instead:
//      is_reference_extractable_v<T>  -> extract<T&>(), front<T&>(), front_to<T&>(), subtract<T>()
//      is_struct_natural_layout_v<T>  -> append/extract/front/get_size_of of a struct serializable
//-----------------------------------------------------------------------------
namespace struct_layout
{
	struct S_U8_U32 { ENABLE_STRUCT_SERIALIZABLE; uint8_t a; uint32_t b; };
	struct S_U32_U8 { ENABLE_STRUCT_SERIALIZABLE; uint32_t b; uint8_t a; };
	struct S_U8_U16_U64 { ENABLE_STRUCT_SERIALIZABLE; uint8_t a; uint16_t b; uint64_t c; };
	enum class E16 : uint16_t { X = 0x5566 };
	struct S_BOOL_ENUM { ENABLE_STRUCT_SERIALIZABLE; bool f; E16 e; uint32_t b; };
	struct S_NESTED { ENABLE_STRUCT_SERIALIZABLE; uint16_t x; S_U8_U32 s; uint8_t y; };
	struct S_FLAT { ENABLE_STRUCT_SERIALIZABLE; uint32_t a; uint32_t b; };
	struct RAW { uint8_t a; uint32_t b; };	// - (not struct serializable : raw bytes, sizeof)

#pragma pack(push, 1)
	struct S_PACKED { ENABLE_STRUCT_SERIALIZABLE; uint8_t a; uint32_t b; };
#pragma pack(pop)
	struct S_ALIGNAS { ENABLE_STRUCT_SERIALIZABLE; uint8_t a; alignas(8) uint32_t b; };

	bool operator==(const S_U8_U32& _l, const S_U8_U32& _r) { return _l.a == _r.a && _l.b == _r.b; }
	bool operator==(const S_U32_U8& _l, const S_U32_U8& _r) { return _l.a == _r.a && _l.b == _r.b; }
	bool operator==(const S_U8_U16_U64& _l, const S_U8_U16_U64& _r) { return _l.a == _r.a && _l.b == _r.b && _l.c == _r.c; }
	bool operator==(const S_BOOL_ENUM& _l, const S_BOOL_ENUM& _r) { return _l.f == _r.f && _l.e == _r.e && _l.b == _r.b; }
	bool operator==(const S_NESTED& _l, const S_NESTED& _r) { return _l.x == _r.x && _l.s == _r.s && _l.y == _r.y; }

	using bytes = std::vector<unsigned char>;

	template <class T>
	bytes wire_of(const T& _value)
	{
		alignas(16) char memory[1024];
		CGDK::buffer buf{ memory };
		buf.append(_value);
		return bytes(reinterpret_cast<unsigned char*>(buf.data()), reinterpret_cast<unsigned char*>(buf.data()) + buf.size());
	}

	// - every extract/peek path at misalignment 0..7, then the guard after it
	template <class T>
	void round_trip(const T& _value, std::size_t _wire_size)
	{
		for (int misalign = 0; misalign < 8; ++misalign)
		{
			alignas(16) char memory[1024];
			CGDK::buffer buf{ memory };
			for (int i = 0; i < misalign; ++i)
				buf.append<uint8_t>(0xee);
			buf.append(_value);
			buf.append<uint32_t>(0x99999999);

			EXPECT_EQ(buf.size(), misalign + _wire_size + 4);

			{
				CGDK::buffer_view view = buf;
				view += CGDK::offset(misalign);
				EXPECT_TRUE(view.extract<T>() == _value) << misalign;
				EXPECT_EQ(view.extract<uint32_t>(), 0x99999999u);
			}
			{
				CGDK::buffer_view view = buf;
				view += CGDK::offset(misalign);
				T dest{};
				view.extract_to<T>(dest);
				EXPECT_TRUE(dest == _value) << misalign;
				EXPECT_EQ(view.extract<uint32_t>(), 0x99999999u);
			}
			{
				CGDK::offset pos(misalign);
				EXPECT_TRUE(buf.front<T>(pos) == _value) << misalign;
				EXPECT_EQ(buf.front<uint32_t>(pos), 0x99999999u);
			}
			{
				CGDK::offset pos(misalign);
				T dest{};
				buf.front_to<T>(dest, pos);
				EXPECT_TRUE(dest == _value) << misalign;
				EXPECT_EQ(buf.front<uint32_t>(pos), 0x99999999u);
			}
		}
		EXPECT_EQ(CGDK::get_size_of(_value), _wire_size);

		// - shared_buffer
		auto sb = alloc_shared_buffer(256);
		sb.append(_value);
		sb.append<uint32_t>(0x99999999);
		EXPECT_TRUE(sb.extract<T>() == _value);
		EXPECT_EQ(sb.extract<uint32_t>(), 0x99999999u);
	}
}

using namespace struct_layout;

// 1) traits
static_assert(CGDK::is_struct_natural_layout_v<S_U8_U32> && CGDK::is_struct_natural_layout_v<S_U32_U8> && CGDK::is_struct_natural_layout_v<S_U8_U16_U64>);
static_assert(CGDK::is_struct_natural_layout_v<S_BOOL_ENUM> && CGDK::is_struct_natural_layout_v<S_NESTED> && CGDK::is_struct_natural_layout_v<S_FLAT>);
static_assert(!CGDK::is_struct_natural_layout_v<S_PACKED>, "#pragma pack(1) : offsetof(b) is 1, the computed one is 4");
static_assert(!CGDK::is_struct_natural_layout_v<S_ALIGNAS>, "alignas(8) member : offsetof(b) is 8, the computed one is 4");
static_assert(!CGDK::is_fixed_wire_v<S_PACKED> && !CGDK::is_fixed_wire_v<S_ALIGNAS>);
static_assert(offsetof(S_PACKED, b) == 1 && offsetof(S_ALIGNAS, b) == 8);

static_assert(!CGDK::is_reference_extractable_v<S_U8_U32>, "5 bytes in the buffer, sizeof 8 : extract<S&>() must not compile");
static_assert(!CGDK::is_reference_extractable_v<S_U8_U16_U64> && !CGDK::is_reference_extractable_v<S_BOOL_ENUM> && !CGDK::is_reference_extractable_v<S_NESTED>);
static_assert(!CGDK::is_reference_extractable_v<S_PACKED> && !CGDK::is_reference_extractable_v<std::array<int, 3>>);
static_assert(CGDK::is_reference_extractable_v<S_FLAT> && CGDK::is_reference_extractable_v<RAW>);
static_assert(CGDK::is_reference_extractable_v<int> && CGDK::is_reference_extractable_v<double> && CGDK::is_reference_extractable_v<bool> && CGDK::is_reference_extractable_v<E16>);

TEST(CGDK_struct_layout, u8_u32_packed_wire)
{
	S_U8_U32 v{ 0x11, 0x44332211u };
	EXPECT_EQ(wire_of(v), (bytes{ 0x11, 0x11, 0x22, 0x33, 0x44 }));
	round_trip(v, 5);
}

TEST(CGDK_struct_layout, permutations)
{
	S_U32_U8 v1{ 0x44332211u, 0x55 };
	EXPECT_EQ(wire_of(v1), (bytes{ 0x11, 0x22, 0x33, 0x44, 0x55 }));
	round_trip(v1, 5);

	S_U8_U16_U64 v2{ 0x01, 0x0302, 0x0b0a090807060504ull };
	EXPECT_EQ(wire_of(v2), (bytes{ 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 }));
	round_trip(v2, 11);

	S_BOOL_ENUM v3{ true, E16::X, 0x44332211u };
	EXPECT_EQ(wire_of(v3), (bytes{ 1, 0x66, 0x55, 0x11, 0x22, 0x33, 0x44 }));
	round_trip(v3, 7);
}

TEST(CGDK_struct_layout, nested_and_containers)
{
	S_NESTED n{ 0x0201, S_U8_U32{ 0x33, 0x77665544u }, 0x99 };
	EXPECT_EQ(wire_of(n), (bytes{ 0x01, 0x02, 0x33, 0x44, 0x55, 0x66, 0x77, 0x99 }));
	round_trip(n, 8);

	std::vector<S_U8_U32> v{ { 1, 0x0a0b0c0d }, { 2, 0x01020304 } };
	EXPECT_EQ(wire_of(v), (bytes{ 2, 0, 0, 0, 1, 0x0d, 0x0c, 0x0b, 0x0a, 2, 0x04, 0x03, 0x02, 0x01 }));
	round_trip(v, 14);

	std::list<S_U8_U32> l{ { 3, 0x11111111 } };
	round_trip(l, 9);

	std::array<S_U8_U32, 2> a{ S_U8_U32{ 1, 2 }, S_U8_U32{ 3, 4 } };
	EXPECT_EQ(wire_of(a).size(), 4u + 10u);
	alignas(16) char memory[64];
	CGDK::buffer buf{ memory };
	buf.append<uint8_t>(0);
	buf.append(a);
	CGDK::buffer_view view = buf;
	view += CGDK::offset(1);
	auto r = view.extract<std::array<S_U8_U32, 2>>();
	EXPECT_TRUE(r[0] == a[0] && r[1] == a[1]);
}

TEST(CGDK_struct_layout, reference_extract_flat)
{
	// - allowed for 'flat' types : a reference to the bytes in the buffer
	alignas(16) char memory[64];
	CGDK::buffer buf{ memory };
	buf.append(S_FLAT{ 7, 8 });
	buf.append(RAW{ 9, 10 });
	buf.append<uint32_t>(0x99999999);

	CGDK::buffer_view view = buf;
	auto& f = view.extract<S_FLAT&>();
	EXPECT_EQ(reinterpret_cast<const char*>(&f), memory);
	EXPECT_EQ(f.a, 7u);
	EXPECT_EQ(f.b, 8u);
	auto& raw = view.extract<RAW&>();
	EXPECT_EQ(raw.b, 10u);
	EXPECT_EQ(view.extract<uint32_t>(), 0x99999999u);

	const S_FLAT& p = buf.front<S_FLAT&>(0);
	EXPECT_EQ(p.b, 8u);
}

//-----------------------------------------------------------------------------
// misaligned write and read : for each prefix k (0..15)
//  1) k filler bytes, then the value twice : the wire bytes of the first value start at buffer + k
//     (stack alignas(16) array, and a heap buffer starting at an odd address)
//  2) read from a view at buffer + k, and from a copy of the wire bytes placed at buffer2 + j (j = 0..15)
//  - wire bytes (byte for byte), values, consumed size and remaining size are checked
//-----------------------------------------------------------------------------
namespace struct_layout
{
	struct S_FLAT_EQ { ENABLE_STRUCT_SERIALIZABLE; uint32_t a; uint32_t b; };
	bool operator==(const S_FLAT_EQ& _l, const S_FLAT_EQ& _r) { return _l.a == _r.a && _l.b == _r.b; }

	template <class T>
	void check_read(const char* _wire, std::size_t _size, const T& _v1, const T& _v2, std::size_t _wire_size_1, const char* _where)
	{
		// - extract
		{
			CGDK::buffer_view view(const_cast<char*>(_wire), _size);
			EXPECT_TRUE(view.extract<T>() == _v1) << _where;
			EXPECT_EQ(view.size(), _size - _wire_size_1) << _where;
			EXPECT_TRUE(view.extract<T>() == _v2) << _where;
			EXPECT_EQ(view.size(), 0u) << _where;
		}
		// - extract_to
		{
			CGDK::buffer_view view(const_cast<char*>(_wire), _size);
			T d1{}, d2{};
			view.extract_to<T>(d1);
			view.extract_to<T>(d2);
			EXPECT_TRUE(d1 == _v1 && d2 == _v2) << _where;
			EXPECT_EQ(view.size(), 0u) << _where;
		}
		// - front / front_to
		{
			CGDK::buffer_view view(const_cast<char*>(_wire), _size);
			CGDK::offset pos(0);
			EXPECT_TRUE(view.front<T>(pos) == _v1) << _where;
			EXPECT_EQ(static_cast<std::size_t>(pos.amount), _wire_size_1) << _where;
			T d2{};
			view.front_to<T>(d2, pos);
			EXPECT_TRUE(d2 == _v2) << _where;
			EXPECT_EQ(static_cast<std::size_t>(pos.amount), _size) << _where;
			EXPECT_EQ(view.size(), _size) << _where;
		}
		// - reference (only the types whose bytes are the object representation)
		if constexpr (CGDK::is_reference_extractable_v<T>)
		{
			CGDK::buffer_view view(const_cast<char*>(_wire), _size);
			const T& r1 = view.extract<T&>();
			EXPECT_EQ(reinterpret_cast<const char*>(&r1), _wire) << _where;
			EXPECT_TRUE(r1 == _v1) << _where;
			const T& r2 = view.front<T&>(0);
			EXPECT_TRUE(r2 == _v2) << _where;
		}
	}

	template <class T>
	void misaligned_matrix(const T& _v1, const T& _v2, const bytes& _expected_wire_1)
	{
		const std::size_t size_1 = _expected_wire_1.size();
		const std::size_t size_2 = CGDK::get_size_of(_v2);
		const std::size_t size_all = size_1 + size_2;

		EXPECT_EQ(CGDK::get_size_of(_v1), size_1);

		std::unique_ptr<char[]> heap(new char[4096 + 64]);
		char* heap_odd = heap.get() + ((reinterpret_cast<std::uintptr_t>(heap.get()) & 1) ? 0 : 1);	// - (an odd address)

		alignas(16) char stack_memory[4096];

		for (int storage = 0; storage < 2; ++storage)
		{
			char* memory = (storage == 0) ? stack_memory : heap_odd;

			for (std::size_t k = 0; k < 16; ++k)
			{
				CGDK::buffer buf(CGDK::buffer_view(memory, 0), CGDK::buffer_bound{ memory, memory + 4096 });
				for (std::size_t i = 0; i < k; ++i)
					buf.append<uint8_t>(0xee);
				buf.append(_v1);
				buf.append(_v2);

				std::string where = std::string(storage == 0 ? "stack" : "heap") + " k=" + std::to_string(k);

				ASSERT_EQ(buf.size(), k + size_all) << where;
				EXPECT_EQ(bytes(reinterpret_cast<unsigned char*>(memory + k), reinterpret_cast<unsigned char*>(memory + k + size_1)), _expected_wire_1) << where;
				for (std::size_t i = 0; i < k; ++i)
					EXPECT_EQ(static_cast<unsigned char>(memory[i]), 0xeeu) << where;

				// - read at buffer + k
				check_read<T>(memory + k, size_all, _v1, _v2, size_1, where.c_str());

				// - read a copy at buffer2 + j
				alignas(16) char memory2[4096 + 16];
				for (std::size_t j = 0; j < 16; ++j)
				{
					memcpy(memory2 + j, memory + k, size_all);
					check_read<T>(memory2 + j, size_all, _v1, _v2, size_1, (where + " copy j=" + std::to_string(j)).c_str());
				}
			}
		}

		// - shared_buffer (k filler bytes)
		for (std::size_t k = 0; k < 16; ++k)
		{
			auto sb = alloc_shared_buffer(4096);
			for (std::size_t i = 0; i < k; ++i)
				sb.append<uint8_t>(0xee);
			sb.append(_v1);
			sb.append(_v2);
			for (std::size_t i = 0; i < k; ++i)
				EXPECT_EQ(sb.extract<uint8_t>(), 0xee);
			EXPECT_TRUE(sb.extract<T>() == _v1) << k;
			EXPECT_TRUE(sb.extract<T>() == _v2) << k;
			EXPECT_EQ(sb.size(), 0u) << k;
		}
	}
}

TEST(CGDK_struct_layout, misaligned_write_and_read)
{
	misaligned_matrix(S_U8_U32{ 0x11, 0x44332211u }, S_U8_U32{ 0x55, 0x88776655u }, bytes{ 0x11, 0x11, 0x22, 0x33, 0x44 });
	misaligned_matrix(S_U32_U8{ 0x44332211u, 0x55 }, S_U32_U8{ 1, 2 }, bytes{ 0x11, 0x22, 0x33, 0x44, 0x55 });
	misaligned_matrix(S_U8_U16_U64{ 0x01, 0x0302, 0x0b0a090807060504ull }, S_U8_U16_U64{ 9, 8, 7 }, bytes{ 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 });
	misaligned_matrix(S_BOOL_ENUM{ true, E16::X, 0x44332211u }, S_BOOL_ENUM{ false, E16::X, 3 }, bytes{ 1, 0x66, 0x55, 0x11, 0x22, 0x33, 0x44 });
	misaligned_matrix(S_NESTED{ 0x0201, S_U8_U32{ 0x33, 0x77665544u }, 0x99 }, S_NESTED{ 5, S_U8_U32{ 6, 7 }, 8 }, bytes{ 0x01, 0x02, 0x33, 0x44, 0x55, 0x66, 0x77, 0x99 });
	misaligned_matrix(std::array<S_U8_U32, 2>{ S_U8_U32{ 1, 0x0a0b0c0d }, S_U8_U32{ 2, 0x01020304 } }, std::array<S_U8_U32, 2>{ S_U8_U32{ 3, 4 }, S_U8_U32{ 5, 6 } }, bytes{ 2, 0, 0, 0, 1, 0x0d, 0x0c, 0x0b, 0x0a, 2, 0x04, 0x03, 0x02, 0x01 });
	misaligned_matrix(std::vector<S_U8_U32>{ { 1, 0x0a0b0c0d }, { 2, 0x01020304 } }, std::vector<S_U8_U32>{}, bytes{ 2, 0, 0, 0, 1, 0x0d, 0x0c, 0x0b, 0x0a, 2, 0x04, 0x03, 0x02, 0x01 });
	misaligned_matrix(std::list<S_U8_U32>{ { 1, 0x0a0b0c0d } }, std::list<S_U8_U32>{ { 7, 8 }, { 9, 10 } }, bytes{ 1, 0, 0, 0, 1, 0x0d, 0x0c, 0x0b, 0x0a });
	misaligned_matrix(S_FLAT_EQ{ 0x04030201u, 0x08070605u }, S_FLAT_EQ{ 9, 10 }, bytes{ 1, 2, 3, 4, 5, 6, 7, 8 });
}
