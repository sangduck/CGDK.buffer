#include "pch.h"
#include <functional>
#include <map>
#include <set>
#include <string>
#include <vector>

//-----------------------------------------------------------------------------
// C++23 flat containers (std::flat_map, std::flat_multimap, std::flat_set, std::flat_multiset)
//  - the wire format is the same as std::map/std::multimap/std::set/std::multiset
//  - compiled only when the standard library has them (__cpp_lib_flat_map, __cpp_lib_flat_set)
//-----------------------------------------------------------------------------
#if defined(__cpp_lib_flat_map) && defined(__cpp_lib_flat_set)

namespace flat_test
{
	struct VALUE
	{
		ENABLE_STRUCT_SERIALIZABLE

		int32_t		id;
		char		kind;
		double		value;
	};
	bool operator==(const VALUE& _l, const VALUE& _r) { return _l.id == _r.id && _l.kind == _r.kind && _l.value == _r.value; }

	struct KEY
	{
		ENABLE_STRUCT_SERIALIZABLE

		int32_t		a;
		int16_t		b;
	};
	bool operator==(const KEY& _l, const KEY& _r) { return _l.a == _r.a && _l.b == _r.b; }
	bool operator<(const KEY& _l, const KEY& _r) { return (_l.a != _r.a) ? (_l.a < _r.a) : (_l.b < _r.b); }

	using bytes = std::vector<char>;

	template <class T>
	bytes wire_of_container(const T& _value)
	{
		static char memory[262144];
		CGDK::buffer buf{ memory };
		buf.append(_value);
		return bytes(buf.data(), buf.data() + buf.size());
	}

	// - bytes of the values appended one by one
	template <class... V>
	bytes wire_of(const V&... _values)
	{
		static char memory[8192];
		CGDK::buffer buf{ memory };
		(buf.append<V>(_values), ...);
		return bytes(buf.data(), buf.data() + buf.size());
	}

	template <class T>
	T extract_from(const bytes& _wire)
	{
		CGDK::buffer_view view(const_cast<char*>(_wire.data()), _wire.size());
		T result = view.extract<T>();
		EXPECT_EQ(view.size(), 0u);
		return result;
	}

	// - append at misalignment 0..7, then extract / extract_to / front / front_to
	template <class T>
	void round_trip(const T& _value)
	{
		for (std::size_t misalign = 0; misalign < 8; ++misalign)
		{
			static char memory[262144];
			CGDK::buffer buf{ memory };

			for (std::size_t i = 0; i < misalign; ++i)
				buf.append<uint8_t>(0xcc);

			buf.append(_value);
			buf.append<uint32_t>(0xdeadbeef);

			{
				CGDK::buffer_view view = buf;
				view += CGDK::offset(static_cast<int64_t>(misalign));
				T dest = view.extract<T>();
				EXPECT_TRUE(dest == _value) << misalign;
				EXPECT_EQ(view.extract<uint32_t>(), 0xdeadbeefu);
				EXPECT_EQ(view.size(), 0u);
			}
			{
				CGDK::buffer_view view = buf;
				view += CGDK::offset(static_cast<int64_t>(misalign));
				T dest;
				dest = T{};
				view.extract_to<T>(dest);
				EXPECT_TRUE(dest == _value) << misalign;
				EXPECT_EQ(view.extract<uint32_t>(), 0xdeadbeefu);
			}
			{
				CGDK::buffer_view view = buf;
				CGDK::offset pos(static_cast<int64_t>(misalign));
				T dest = view.front<T>(pos);
				EXPECT_TRUE(dest == _value) << misalign;
				EXPECT_EQ(view.front<uint32_t>(pos), 0xdeadbeefu);
				EXPECT_EQ(static_cast<std::size_t>(pos.amount), buf.size());
			}
			{
				CGDK::buffer_view view = buf;
				CGDK::offset pos(static_cast<int64_t>(misalign));
				T dest;
				view.front_to<T>(dest, pos);
				EXPECT_TRUE(dest == _value) << misalign;
			}
		}

		EXPECT_EQ(CGDK::get_size_of(_value), wire_of_container(_value).size());
	}

	// - flat container and std container : the same bytes, readable as each other
	template <class F, class S>
	void interop(const F& _flat, const S& _std)
	{
		EXPECT_EQ(wire_of_container(_flat), wire_of_container(_std));
		EXPECT_TRUE(extract_from<S>(wire_of_container(_flat)) == _std);
		EXPECT_TRUE(extract_from<F>(wire_of_container(_std)) == _flat);
		EXPECT_EQ((CGDK::get_type_hash_of<F>()), (CGDK::get_type_hash_of<S>()));
		EXPECT_EQ((CGDK::get_type_hash_of<F, uint64_t>()), (CGDK::get_type_hash_of<S, uint64_t>()));
	}

	VALUE make_value(int _i) { return VALUE{ _i * 3, static_cast<char>('a' + (_i % 26)), _i * 0.5 }; }
}

using namespace flat_test;

static_assert(CGDK::is_flat_map_v<std::flat_map<int, int>> && CGDK::is_flat_map_v<std::flat_multimap<int, int>>);
static_assert(CGDK::is_flat_set_v<std::flat_set<int>> && CGDK::is_flat_set_v<std::flat_multiset<int>>);
static_assert(CGDK::is_set_container<std::flat_set<int>>::value && CGDK::is_associative_container<std::flat_map<int, int>>::value);
static_assert(!CGDK::is_flat_map_v<std::map<int, int>> && !CGDK::is_flat_set_v<std::set<int>>);

TEST(CGDK_flat_containers, flat_map_round_trip)
{
	for (int n : { 0, 1, 2, 17, 1000 })
	{
		std::flat_map<int, int> m_int;
		std::flat_map<std::string, int> m_string;
		std::flat_map<int, std::string> m_string_value;
		std::flat_map<int, VALUE> m_struct;
		std::flat_map<KEY, VALUE> m_struct_key;
		std::flat_map<std::string, std::vector<int>> m_vector;

		for (int i = 0; i < n; ++i)
		{
			m_int.emplace(i * 7 - 300, -i);
			m_string.emplace("key_" + std::to_string(i), i);
			m_string_value.emplace(i, std::string(static_cast<std::size_t>(i % 13), 'x'));
			m_struct.emplace(i, make_value(i));
			m_struct_key.emplace(KEY{ i / 3, static_cast<int16_t>(i % 3) }, make_value(i));
			m_vector.emplace(std::to_string(i), std::vector<int>(static_cast<std::size_t>(i % 5), i));
		}

		round_trip(m_int);
		round_trip(m_string);
		round_trip(m_string_value);
		round_trip(m_struct);
		round_trip(m_struct_key);
		round_trip(m_vector);
	}
}

TEST(CGDK_flat_containers, flat_set_round_trip)
{
	for (int n : { 0, 1, 2, 17, 1000 })
	{
		std::flat_set<int> s_int;
		std::flat_set<std::string> s_string;
		std::flat_set<KEY> s_struct;

		for (int i = 0; i < n; ++i)
		{
			s_int.insert(i * 13 - 500);
			s_string.insert("s" + std::to_string(i));
			s_struct.insert(KEY{ i, static_cast<int16_t>(-i) });
		}

		round_trip(s_int);
		round_trip(s_string);
		round_trip(s_struct);
	}
}

TEST(CGDK_flat_containers, multi_round_trip)
{
	std::flat_multimap<int, std::string> mm;
	std::flat_multiset<int> ms;
	std::flat_multimap<std::string, VALUE> mm_struct;

	for (int i = 0; i < 300; ++i)
	{
		mm.emplace(i % 10, std::to_string(i));	// - (equivalent keys keep their order)
		ms.insert(i % 7);
		mm_struct.emplace(std::to_string(i % 4), make_value(i));
	}

	round_trip(mm);
	round_trip(ms);
	round_trip(mm_struct);
	round_trip(std::flat_multimap<int, int>{});
	round_trip(std::flat_multiset<int>{ 5 });
}

TEST(CGDK_flat_containers, custom_compare)
{
	std::flat_map<int, int, std::greater<int>> f{ { 1, 10 }, { 5, 50 }, { 3, 30 } };
	std::map<int, int, std::greater<int>> m{ { 1, 10 }, { 5, 50 }, { 3, 30 } };
	round_trip(f);
	interop(f, m);

	std::flat_set<std::string, std::greater<std::string>> fs{ "a", "c", "b" };
	std::set<std::string, std::greater<std::string>> ss{ "a", "c", "b" };
	round_trip(fs);
	interop(fs, ss);
}

TEST(CGDK_flat_containers, interop_with_std)
{
	std::flat_map<std::string, int> fm;
	std::map<std::string, int> m;
	std::flat_set<int> fs;
	std::set<int> s;
	std::flat_multimap<int, int> fmm;
	std::multimap<int, int> mm;
	std::flat_multiset<std::string> fms;
	std::multiset<std::string> ms;

	for (int i = 0; i < 100; ++i)
	{
		fm.emplace(std::to_string(i), i);
		m.emplace(std::to_string(i), i);
		fs.insert(i * i);
		s.insert(i * i);
		fmm.emplace(i % 9, i);
		mm.emplace(i % 9, i);
		fms.insert(std::to_string(i % 6));
		ms.insert(std::to_string(i % 6));
	}

	interop(fm, m);
	interop(fs, s);
	interop(fmm, mm);
	interop(fms, ms);
	interop(std::flat_map<int, VALUE>{}, std::map<int, VALUE>{});
}

TEST(CGDK_flat_containers, unsorted_and_duplicated_input_same_as_std)
{
	// - unsorted keys, duplicated keys : the same result as std::map/std::set/std::multimap/std::multiset
	{
		auto wire = wire_of(COUNT_T(5), int(3), int(30), int(1), int(10), int(3), int(31), int(2), int(20), int(1), int(11));
		auto f = extract_from<std::flat_map<int, int>>(wire);
		auto m = extract_from<std::map<int, int>>(wire);
		EXPECT_TRUE((std::map<int, int>(f.begin(), f.end()) == m));
		EXPECT_EQ(f.size(), 3u);
		EXPECT_EQ(f.at(3), 31);	// - (last value wins)

		auto fmm = extract_from<std::flat_multimap<int, int>>(wire);
		auto mm = extract_from<std::multimap<int, int>>(wire);
		EXPECT_TRUE((std::multimap<int, int>(fmm.begin(), fmm.end()) == mm));
		EXPECT_EQ(fmm.size(), 5u);
	}
	{
		auto wire = wire_of(COUNT_T(4), std::string("b"), int(2), std::string("a"), int(1), std::string("b"), int(3), std::string("c"), int(4));
		auto f = extract_from<std::flat_map<std::string, int>>(wire);
		auto m = extract_from<std::map<std::string, int>>(wire);
		EXPECT_TRUE((std::map<std::string, int>(f.begin(), f.end()) == m));
		EXPECT_EQ(f.at("b"), 3);
	}
	{
		auto wire = wire_of(COUNT_T(6), int(5), int(1), int(5), int(3), int(1), int(9));
		auto fs = extract_from<std::flat_set<int>>(wire);
		auto s = extract_from<std::set<int>>(wire);
		EXPECT_TRUE((std::set<int>(fs.begin(), fs.end()) == s));
		EXPECT_EQ(fs.size(), 4u);

		auto fms = extract_from<std::flat_multiset<int>>(wire);
		auto ms = extract_from<std::multiset<int>>(wire);
		EXPECT_TRUE((std::multiset<int>(fms.begin(), fms.end()) == ms));
	}
	{
		// - sorted but duplicated : not 'sorted_unique' -> inserted one by one
		auto wire = wire_of(COUNT_T(3), int(1), int(10), int(1), int(11), int(2), int(20));
		auto f = extract_from<std::flat_map<int, int>>(wire);
		EXPECT_EQ(f.size(), 2u);
		EXPECT_EQ(f.at(1), 11);
		auto fs = extract_from<std::flat_set<int>>(wire_of(COUNT_T(3), int(1), int(1), int(2)));
		EXPECT_EQ(fs.size(), 2u);
	}
}

TEST(CGDK_flat_containers, extract_to_replaces_old_content)
{
	std::flat_map<int, int> dest{ { 100, 1 }, { 200, 2 } };
	auto wire = wire_of_container(std::flat_map<int, int>{ { 1, 10 } });
	CGDK::buffer_view view(wire.data(), wire.size());
	view.extract_to(dest);
	EXPECT_EQ(dest.size(), 1u);
	EXPECT_EQ(dest.at(1), 10);

	std::flat_set<int> dest_set{ 7, 8 };
	auto wire_set = wire_of_container(std::flat_set<int>{ 1, 2 });
	CGDK::buffer_view view_set(wire_set.data(), wire_set.size());
	view_set.extract_to(dest_set);
	EXPECT_TRUE(dest_set == (std::flat_set<int>{ 1, 2 }));
}

TEST(CGDK_flat_containers, bound_check_exact)
{
	std::flat_map<int, VALUE> fixed;
	std::flat_map<std::string, int> variable;
	std::flat_set<int64_t> fixed_set;
	for (int i = 0; i < 10; ++i)
	{
		fixed.emplace(i, make_value(i));
		variable.emplace(std::to_string(i), i);
		fixed_set.insert(i);
	}

	auto check = [](auto _value)
	{
		using T = decltype(_value);
		auto wire = wire_of_container(_value);

		CGDK::buffer_view short_view(wire.data(), wire.size() - 1);
		EXPECT_ANY_THROW(short_view.extract<T>());
		CGDK::buffer_view short_peek(wire.data(), wire.size() - 1);	// - (extract may have consumed a part)
		EXPECT_ANY_THROW(short_peek.front<T>());

		CGDK::buffer_view view(wire.data(), wire.size());
		EXPECT_TRUE(view.extract<T>() == _value);
		EXPECT_EQ(view.size(), 0u);
	};

	check(fixed);
	check(variable);
	check(fixed_set);
}

TEST(CGDK_flat_containers, forged_count)
{
	// - huge count : throws before allocating
	{
		auto wire = wire_of(COUNT_T(0x7ffffff0), int(1), int(2));
		EXPECT_ANY_THROW((extract_from<std::flat_map<int, int>>(wire)));
		EXPECT_ANY_THROW((extract_from<std::flat_map<std::string, int>>(wire)));
		EXPECT_ANY_THROW(extract_from<std::flat_set<int>>(wire));
		EXPECT_ANY_THROW(extract_from<std::flat_multiset<std::string>>(wire));
	}
	// - count larger than the elements by one
	{
		auto wire = wire_of(COUNT_T(3), int(1), int(10), int(2), int(20));
		EXPECT_ANY_THROW((extract_from<std::flat_map<int, int>>(wire)));
		auto wire_set = wire_of(COUNT_T(3), int(1), int(2));
		EXPECT_ANY_THROW(extract_from<std::flat_set<int>>(wire_set));
	}
	// - -1 (null) and other negative counts : empty (as std::map/std::set)
	for (COUNT_T count : { COUNT_T(-1), COUNT_T(-7) })
	{
		auto wire = wire_of(count);
		CGDK::buffer_view v1(wire.data(), wire.size());
		EXPECT_TRUE((v1.extract<std::flat_map<int, int>>().empty()));
		EXPECT_EQ(v1.size(), 0u);
		CGDK::buffer_view v2(wire.data(), wire.size());
		EXPECT_TRUE(v2.extract<std::flat_set<int>>().empty());
		EXPECT_EQ(v2.size(), 0u);
		CGDK::buffer_view v3(wire.data(), wire.size());
		EXPECT_TRUE((v3.extract<std::map<int, int>>().empty()));
		EXPECT_EQ(v3.size(), 0u);
	}
}

TEST(CGDK_flat_containers, nested)
{
	std::flat_map<std::string, std::flat_set<int>> nested;
	std::map<std::string, std::set<int>> nested_std;
	for (int i = 0; i < 20; ++i)
	{
		for (int j = 0; j < i; ++j)
		{
			nested[std::to_string(i)].insert(j * i);
			nested_std[std::to_string(i)].insert(j * i);
		}
	}
	round_trip(nested);
	EXPECT_EQ(wire_of_container(nested), wire_of_container(nested_std));

	std::vector<std::flat_map<int, int>> vector_of_flat{ { { 1, 2 } }, {}, { { 3, 4 }, { 5, 6 } } };
	round_trip(vector_of_flat);
}

#endif
