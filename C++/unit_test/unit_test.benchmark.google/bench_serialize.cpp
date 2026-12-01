// ----------------------------------------------------------------------------
// ser/<case>/<arg> : append the value into a pre-allocated buffer
// de/<case>/<arg>  : extract the value from pre-serialized bytes (round-trip checked once before timing)
// ----------------------------------------------------------------------------
#include "bench_common.h"

namespace bench
{
	namespace
	{
		const std::initializer_list<int64_t> string_lengths{ 8, 64, 1024, 16384 };
		const std::initializer_list<int64_t> container_counts{ 8, 1000, 100000 };
		const std::initializer_list<int64_t> nested_counts{ 8, 256 };
		const std::initializer_list<int64_t> large_bytes{ 1024, 65536, 1048576, 16777216 };
		constexpr int64_t nested_inner = 16;

		template <class T>
		std::vector<T> random_vector(int64_t _n)
		{
			std::mt19937_64 rnd(1234);
			std::vector<T> v(static_cast<std::size_t>(_n));
			for (auto& x : v)
			{
				if constexpr (std::is_floating_point_v<T>)
					x = static_cast<T>(std::uniform_real_distribution<double>(0.0, 1.0)(rnd));
				else
					x = static_cast<T>(rnd());
			}
			return v;
		}

		std::vector<std::string> string_vector(int64_t _n)
		{
			std::vector<std::string> v;
			v.reserve(static_cast<std::size_t>(_n));
			for (int64_t i = 0; i < _n; ++i)
				v.emplace_back(sample_strings[i % 8]);
			return v;
		}

		const bool registered = []
		{
			// 1) scalar / struct
			register_ser_de("int32", [](int64_t) { return int32_t{ 123456789 }; });
			register_ser_de("double", [](int64_t) { return 3.141592; });
			register_ser_de("struct x10 (raw copy)", [](int64_t) { return make_prim<RAW10>(0); });
			register_ser_de("struct x10 (member-wise)", [](int64_t) { return make_prim<PRIM10>(0); });
			register_ser_de("nested struct", [](int64_t) { return NESTED{ make_prim<PRIM10>(1), make_prim<PRIM10>(2), 7 }; });
			register_ser_de("struct composite", [](int64_t) { return make_composite(0); });

			// 2) string : length x charset x char type
			register_ser_de("std::string ascii", [](int64_t n) { return make_string<char>(n, false); }, string_lengths, "len");
			register_ser_de("std::string utf8 hangul", [](int64_t n) { return make_string<char>(n, true); }, string_lengths, "len");
			register_ser_de("std::u16string ascii", [](int64_t n) { return make_string<char16_t>(n, false); }, string_lengths, "len");
			register_ser_de("std::u16string hangul", [](int64_t n) { return make_string<char16_t>(n, true); }, string_lengths, "len");
			register_ser_de("std::wstring hangul", [](int64_t n) { return make_string<wchar_t>(n, true); }, string_lengths, "len");
			benchmark::RegisterBenchmark("de/std::string_view (no copy) ascii", [](benchmark::State& _state) { run_de<std::string, std::string_view>(_state, make_string<char>(_state.range(0), false)); })
				->Arg(8)->Arg(64)->Arg(1024)->Arg(16384)->ArgName("len");

			// 3) containers : element count
			register_ser_de("vector<int32>", [](int64_t n) { return random_vector<int32_t>(n); }, container_counts);
			register_ser_de("vector<double>", [](int64_t n) { return random_vector<double>(n); }, container_counts);
			register_ser_de("list<int32>", [](int64_t n) { auto v = random_vector<int32_t>(n); return std::list<int32_t>(v.begin(), v.end()); }, container_counts);
			register_ser_de("set<int32>", [](int64_t n) { auto v = random_vector<int32_t>(n); return std::set<int32_t>(v.begin(), v.end()); }, container_counts);
			register_ser_de("vector<std::string>", [](int64_t n) { return string_vector(n); }, container_counts);
			register_ser_de("map<int32,int32>", [](int64_t n) { std::map<int32_t, int32_t> m; for (int32_t i = 0; i < n; ++i) m.emplace(i, i * 7); return m; }, container_counts);
			register_ser_de("unordered_map<int32,int32>", [](int64_t n) { std::unordered_map<int32_t, int32_t> m; for (int32_t i = 0; i < n; ++i) m.emplace(i, i * 7); return m; }, container_counts);
			register_ser_de("map<string,string>", [](int64_t n) { std::map<std::string, std::string> m; for (int64_t i = 0; i < n; ++i) m.emplace(key(i), sample_strings[i % 8]); return m; }, container_counts);
			register_ser_de("unordered_map<string,string>", [](int64_t n) { std::unordered_map<std::string, std::string> m; for (int64_t i = 0; i < n; ++i) m.emplace(key(i), sample_strings[i % 8]); return m; }, container_counts);
			register_ser_de("vector<struct x10 (raw copy)>", [](int64_t n) { std::vector<RAW10> v; for (int i = 0; i < n; ++i) v.push_back(make_prim<RAW10>(i)); return v; }, container_counts);
			register_ser_de("vector<struct x10 (member-wise)>", [](int64_t n) { std::vector<PRIM10> v; for (int i = 0; i < n; ++i) v.push_back(make_prim<PRIM10>(i)); return v; }, container_counts);

			// 4) nested containers : n outer x 16 inner
			register_ser_de("vector<vector<int32>>", [](int64_t n) { std::vector<std::vector<int32_t>> v(static_cast<std::size_t>(n)); for (int64_t i = 0; i < n; ++i) { v[i].resize(nested_inner); std::iota(v[i].begin(), v[i].end(), static_cast<int32_t>(i)); } return v; }, nested_counts);
			register_ser_de("map<string,vector<int32>>", [](int64_t n) { std::map<std::string, std::vector<int32_t>> m; for (int64_t i = 0; i < n; ++i) { std::vector<int32_t> v(nested_inner); std::iota(v.begin(), v.end(), static_cast<int32_t>(i)); m.emplace(key(i), std::move(v)); } return m; }, nested_counts);
			register_ser_de("map<string,vector<string>>", [](int64_t n) { std::map<std::string, std::vector<std::string>> m; for (int64_t i = 0; i < n; ++i) { std::vector<std::string> v; for (int64_t j = 0; j < nested_inner; ++j) v.emplace_back(sample_strings[(i + j) % 8]); m.emplace(key(i), std::move(v)); } return m; }, nested_counts);
			register_ser_de("map<int32,struct x10>", [](int64_t n) { std::map<int32_t, PRIM10> m; for (int32_t i = 0; i < n; ++i) m.emplace(i, make_prim<PRIM10>(i)); return m; }, nested_counts);
			register_ser_de("vector<struct composite>", [](int64_t n) { std::vector<COMPOSITE> v; for (int i = 0; i < n; ++i) v.push_back(make_composite(i)); return v; }, nested_counts);

			// 5) large payload : bytes
			register_ser_de("vector<uint8> large", [](int64_t n) { return random_vector<uint8_t>(n); }, large_bytes, "bytes");
			register_ser_de("std::string large", [](int64_t n) { return make_string<char>(n, false); }, large_bytes, "bytes");
			register_ser_de("std::u16string large", [](int64_t n) { return make_string<char16_t>(n / 2, true); }, large_bytes, "bytes");

			return true;
		}();
	}
}
