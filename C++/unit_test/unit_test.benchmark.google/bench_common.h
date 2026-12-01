#pragma once

#include <benchmark/benchmark.h>

#include <algorithm>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <list>
#include <map>
#include <numeric>
#include <random>
#include <set>
#include <string>
#include <string_view>
#include <typeinfo>
#include <unordered_map>
#include <vector>

#include <cgdk/shared_buffer>

namespace bench
{
	// ----------------------------------------------------------------------------
	// data types
	// ----------------------------------------------------------------------------
	// - trivially copyable struct (no ENABLE_STRUCT_SERIALIZABLE : copied as raw bytes)
	struct RAW10
	{
		int8_t   v0; uint8_t  v1; int16_t v2; uint16_t v3; int32_t v4;
		uint32_t v5; int64_t  v6; uint64_t v7; float   v8; double   v9;
		bool operator==(const RAW10&) const = default;
	};

	// - member-wise serialized struct (same members as the C# CPrimitive10)
	struct PRIM10
	{
		ENABLE_STRUCT_SERIALIZABLE

		int8_t   v0; uint8_t  v1; int16_t v2; uint16_t v3; int32_t v4;
		uint32_t v5; int64_t  v6; uint64_t v7; float   v8; double   v9;
		bool operator==(const PRIM10&) const = default;
	};

	struct NESTED
	{
		ENABLE_STRUCT_SERIALIZABLE

		PRIM10  a;
		PRIM10  b;
		int32_t tag;
		bool operator==(const NESTED&) const = default;
	};

	struct COMPOSITE
	{
		ENABLE_STRUCT_SERIALIZABLE

		int32_t                    id;
		std::string                name;
		uint64_t                   flags;
		std::vector<int32_t>       values;
		std::map<std::string, int> attributes;
		bool operator==(const COMPOSITE&) const = default;
	};

	struct MESSAGE
	{
		ENABLE_STRUCT_SERIALIZABLE

		uint16_t             type;
		int32_t              sequence;
		int64_t              timestamp;
		std::u16string       sender;
		std::u16string       body;
		std::vector<int32_t> items;
		bool operator==(const MESSAGE&) const = default;
	};

	// ----------------------------------------------------------------------------
	// data makers
	// ----------------------------------------------------------------------------
	inline const char* sample_strings[8] =
	{
		"Please Let test this",
		"이것 좀 테스트하게 해주세요.",
		"这件事 试验",
		"これを試ためさせてください",
		"1234567!@#$%%^&}",
		"Please 这件事 試ためさせてください 합시다.",
		"Test What ever",
		"1234"
	};

	template <class T>
	T make_prim(int _seed)
	{
		T v{};
		v.v0 = static_cast<int8_t>(3 + _seed); v.v1 = static_cast<uint8_t>(4 + _seed); v.v2 = static_cast<int16_t>(4100 + _seed); v.v3 = static_cast<uint16_t>(32210 + _seed);
		v.v4 = 123310 + _seed; v.v5 = static_cast<uint32_t>(121234 + _seed); v.v6 = -1000443LL - _seed; v.v7 = 12233094310ULL + static_cast<uint64_t>(_seed);
		v.v8 = 1.0f + static_cast<float>(_seed); v.v9 = 2.0 + _seed;
		return v;
	}

	inline COMPOSITE make_composite(int _seed)
	{
		COMPOSITE v;
		v.id = 100 + _seed;
		v.name = "composite_" + std::to_string(_seed);
		v.flags = 10000ULL + static_cast<uint64_t>(_seed);
		v.values.resize(8);
		std::iota(v.values.begin(), v.values.end(), _seed);
		v.attributes = { {"a", 1 + _seed}, {"b", 2 + _seed}, {"c", 3 + _seed} };
		return v;
	}

	inline std::string key(int64_t _i)
	{
		char temp[32];
		std::snprintf(temp, sizeof(temp), "key_%06lld", static_cast<long long>(_i));
		return temp;
	}

	// - _length : number of code units (char for std::string, char16_t/wchar_t for the others)
	template <class CHAR_T>
	std::basic_string<CHAR_T> make_string(int64_t _length, bool _hangul)
	{
		std::basic_string<CHAR_T> source;
		if constexpr (std::is_same_v<CHAR_T, char>)
			source = _hangul ? std::string(reinterpret_cast<const char*>(u8"다람쥐 헌 쳇바퀴에 타고파 가나다라마바사 ")) : std::string("The quick brown fox jumps over the lazy dog 0123456789. ");
		else if constexpr (std::is_same_v<CHAR_T, char16_t>)
			source = _hangul ? std::u16string(u"다람쥐 헌 쳇바퀴에 타고파 가나다라마바사 ") : std::u16string(u"The quick brown fox jumps over the lazy dog 0123456789. ");
		else
			source = _hangul ? std::wstring(L"다람쥐 헌 쳇바퀴에 타고파 가나다라마바사 ") : std::wstring(L"The quick brown fox jumps over the lazy dog 0123456789. ");

		std::basic_string<CHAR_T> result;
		result.reserve(static_cast<std::size_t>(_length));
		while (static_cast<int64_t>(result.size()) < _length)
			result.append(source, 0, std::min<std::size_t>(source.size(), static_cast<std::size_t>(_length) - result.size()));
		return result;
	}

	// ----------------------------------------------------------------------------
	// buffers
	// ----------------------------------------------------------------------------
	// - heap memory + a CGDK::buffer at offset 0 (copying the buffer object resets nothing : each iteration starts from a fresh copy)
	struct storage
	{
		std::vector<char> memory;

		explicit storage(std::size_t _size) : memory(_size) {}

		CGDK::buffer writer() noexcept
		{
			return CGDK::buffer{ CGDK::buffer_view{ memory.data(), 0 }, CGDK::buffer_bound{ memory.data(), memory.data() + memory.size() } };
		}
	};

	// - serialized bytes and a reader over them
	struct wire
	{
		std::vector<char> bytes;

		CGDK::buffer reader() const noexcept
		{
			auto p = const_cast<char*>(bytes.data());
			return CGDK::buffer{ CGDK::buffer_view{ p, bytes.size() }, CGDK::buffer_bound{ p, p + bytes.size() } };
		}
	};

	[[noreturn]] inline void fail(const char* _what)
	{
		std::fprintf(stderr, "benchmark data round-trip check failed: %s\n", _what);
		std::abort();
	}

	inline void check(bool _condition, const char* _what)
	{
		if (!_condition)
			fail(_what);
	}

	template <class T>
	wire make_wire(const T& _value)
	{
		const auto size = CGDK::get_size_of(_value);
		storage s(size);
		auto b = s.writer();
		b.append(_value);
		check(b.size() == size, "get_size_of() == appended size");
		s.memory.resize(b.size());
		return wire{ std::move(s.memory) };
	}

	// ----------------------------------------------------------------------------
	// ser / de runners
	// ----------------------------------------------------------------------------
	template <class T>
	void run_ser(benchmark::State& _state, const T& _value)
	{
		const auto size = CGDK::get_size_of(_value);
		storage s(size + 64);

		for (auto _ : _state)
		{
			auto b = s.writer();
			b.append(_value);
			benchmark::DoNotOptimize(b.size());
			benchmark::ClobberMemory();
		}

		_state.SetBytesProcessed(static_cast<int64_t>(_state.iterations()) * static_cast<int64_t>(size));
		_state.counters["wire_bytes"] = static_cast<double>(size);
	}

	// - EXTRACT_T : the type extracted (may differ from T, e.g. std::string_view for std::string)
	template <class T, class EXTRACT_T = T>
	void run_de(benchmark::State& _state, const T& _value)
	{
		const auto w = make_wire(_value);

		{
			auto r = w.reader();
			auto result = r.template extract<EXTRACT_T>();
			if constexpr (std::is_same_v<T, EXTRACT_T>)
				check(result == _value, typeid(T).name());
			check(r.size() == 0, "all bytes consumed");
		}

		for (auto _ : _state)
		{
			auto r = w.reader();
			auto result = r.template extract<EXTRACT_T>();
			benchmark::DoNotOptimize(result);
		}

		_state.SetBytesProcessed(static_cast<int64_t>(_state.iterations()) * static_cast<int64_t>(w.bytes.size()));
		_state.counters["wire_bytes"] = static_cast<double>(w.bytes.size());
	}

	// - registers "ser/<name>" and "de/<name>" with the given args (no args : one case)
	template <class MAKE>
	void register_ser_de(const std::string& _name, MAKE _make, std::initializer_list<int64_t> _args = {}, const char* _arg_name = "n")
	{
		using value_t = decltype(_make(int64_t{}));

		const bool has_arg = _args.size() != 0;
		auto* s = benchmark::RegisterBenchmark(("ser/" + _name).c_str(), [_make, has_arg](benchmark::State& _state) { const auto v = _make(has_arg ? _state.range(0) : 0); run_ser(_state, v); });
		auto* d = benchmark::RegisterBenchmark(("de/" + _name).c_str(), [_make, has_arg](benchmark::State& _state) { const auto v = _make(has_arg ? _state.range(0) : 0); run_de<value_t>(_state, v); });

		if (!has_arg)
			return;

		for (auto a : _args)
		{
			s->Arg(a); d->Arg(a);
		}
		s->ArgName(_arg_name); d->ArgName(_arg_name);
	}
}
