// ----------------------------------------------------------------------------
// repeated append / extract on one buffer (packet build / parse pattern) and buffer allocation
// ----------------------------------------------------------------------------
#include "bench_common.h"

namespace bench
{
	namespace
	{
		std::vector<int32_t> make_ints(int64_t _n)
		{
			std::vector<int32_t> v(static_cast<std::size_t>(_n));
			for (std::size_t i = 0; i < v.size(); ++i)
				v[i] = static_cast<int32_t>(i * 31);
			return v;
		}

		MESSAGE make_message()
		{
			MESSAGE m;
			m.type = 7;
			m.sequence = 1234;
			m.timestamp = 638000000000000000LL;
			m.sender = u"player_0001";
			m.body = u"안녕하세요 hello message body";
			m.items.resize(16);
			std::iota(m.items.begin(), m.items.end(), 0);
			return m;
		}

		template <class FILL>
		wire record(std::size_t _capacity, FILL _fill)
		{
			storage s(_capacity);
			auto b = s.writer();
			_fill(b);
			s.memory.resize(b.size());
			return wire{ std::move(s.memory) };
		}

		// 1) n x append<int32> / extract<int32>
		void append_ints(benchmark::State& _state)
		{
			const auto ints = make_ints(_state.range(0));
			storage s(ints.size() * sizeof(int32_t) + 64);
			for (auto _ : _state)
			{
				auto b = s.writer();
				for (auto v : ints)
					b.append<int32_t>(v);
				benchmark::DoNotOptimize(b.size());
				benchmark::ClobberMemory();
			}
			_state.SetItemsProcessed(_state.iterations() * _state.range(0));
		}

		void extract_ints(benchmark::State& _state)
		{
			const auto ints = make_ints(_state.range(0));
			const auto w = record(ints.size() * sizeof(int32_t), [&](CGDK::buffer& b) { for (auto v : ints) b.append<int32_t>(v); });
			for (auto _ : _state)
			{
				auto r = w.reader();
				int64_t sum = 0;
				for (int64_t i = 0; i < _state.range(0); ++i)
					sum += r.extract<int32_t>();
				benchmark::DoNotOptimize(sum);
			}
			_state.SetItemsProcessed(_state.iterations() * _state.range(0));
		}

		// 2) non-consuming read : front<int32>(offset&)
		void front_ints(benchmark::State& _state)
		{
			const auto ints = make_ints(_state.range(0));
			const auto w = record(ints.size() * sizeof(int32_t), [&](CGDK::buffer& b) { for (auto v : ints) b.append<int32_t>(v); });
			for (auto _ : _state)
			{
				const auto r = w.reader();
				CGDK::offset pos{};
				int64_t sum = 0;
				for (int64_t i = 0; i < _state.range(0); ++i)
					sum += r.front<int32_t>(pos);
				benchmark::DoNotOptimize(sum);
			}
			_state.SetItemsProcessed(_state.iterations() * _state.range(0));
		}

		// 3) n x append<std::string_view> / extract<std::string_view>
		void append_strings(benchmark::State& _state)
		{
			storage s(static_cast<std::size_t>(_state.range(0)) * 128 + 64);
			for (auto _ : _state)
			{
				auto b = s.writer();
				for (int64_t i = 0; i < _state.range(0); ++i)
					b.append<std::string_view>(sample_strings[i % 8]);
				benchmark::DoNotOptimize(b.size());
				benchmark::ClobberMemory();
			}
			_state.SetItemsProcessed(_state.iterations() * _state.range(0));
		}

		void extract_strings(benchmark::State& _state)
		{
			const auto n = _state.range(0);
			const auto w = record(static_cast<std::size_t>(n) * 128 + 64, [&](CGDK::buffer& b) { for (int64_t i = 0; i < n; ++i) b.append<std::string_view>(sample_strings[i % 8]); });
			for (auto _ : _state)
			{
				auto r = w.reader();
				std::size_t total = 0;
				for (int64_t i = 0; i < n; ++i)
					total += r.extract<std::string_view>().size();
				benchmark::DoNotOptimize(total);
			}
			_state.SetItemsProcessed(_state.iterations() * n);
		}

		// 4) n x (uint8, int32, int64, double)
		void fill_mixed(CGDK::buffer& _b, int64_t _n)
		{
			for (int64_t i = 0; i < _n; ++i)
			{
				_b.append<uint8_t>(static_cast<uint8_t>(i));
				_b.append<int32_t>(static_cast<int32_t>(i * 31));
				_b.append<int64_t>(i << 8);
				_b.append<double>(static_cast<double>(i));
			}
		}

		void append_mixed(benchmark::State& _state)
		{
			storage s(static_cast<std::size_t>(_state.range(0)) * 21 + 64);
			for (auto _ : _state)
			{
				auto b = s.writer();
				fill_mixed(b, _state.range(0));
				benchmark::DoNotOptimize(b.size());
				benchmark::ClobberMemory();
			}
			_state.SetItemsProcessed(_state.iterations() * _state.range(0) * 4);
		}

		void extract_mixed(benchmark::State& _state)
		{
			const auto n = _state.range(0);
			const auto w = record(static_cast<std::size_t>(n) * 21, [&](CGDK::buffer& b) { fill_mixed(b, n); });
			for (auto _ : _state)
			{
				auto r = w.reader();
				double total = 0;
				for (int64_t i = 0; i < n; ++i)
				{
					total += r.extract<uint8_t>();
					total += r.extract<int32_t>();
					total += static_cast<double>(r.extract<int64_t>());
					total += r.extract<double>();
				}
				benchmark::DoNotOptimize(total);
			}
			_state.SetItemsProcessed(_state.iterations() * n * 4);
		}

		// 5) one message : field by field vs struct (ENABLE_STRUCT_SERIALIZABLE) - same wire
		void fill_message_fields(CGDK::buffer& _b, const MESSAGE& _m)
		{
			_b.append(_m.type);
			_b.append(_m.sequence);
			_b.append(_m.timestamp);
			_b.append(_m.sender);
			_b.append(_m.body);
			_b.append(_m.items);
		}

		void ser_message_fields(benchmark::State& _state)
		{
			const auto m = make_message();
			storage s(CGDK::get_size_of(m) + 64);
			for (auto _ : _state)
			{
				auto b = s.writer();
				fill_message_fields(b, m);
				benchmark::DoNotOptimize(b.size());
				benchmark::ClobberMemory();
			}
		}

		void ser_message_struct(benchmark::State& _state)
		{
			run_ser(_state, make_message());
		}

		void de_message_fields(benchmark::State& _state)
		{
			const auto m = make_message();
			const auto w = record(CGDK::get_size_of(m), [&](CGDK::buffer& b) { fill_message_fields(b, m); });
			check(w.bytes == make_wire(m).bytes, "message : field by field == struct wire");
			for (auto _ : _state)
			{
				auto r = w.reader();
				MESSAGE x;
				x.type = r.extract<uint16_t>();
				x.sequence = r.extract<int32_t>();
				x.timestamp = r.extract<int64_t>();
				x.sender = r.extract<std::u16string>();
				x.body = r.extract<std::u16string>();
				x.items = r.extract<std::vector<int32_t>>();
				benchmark::DoNotOptimize(x);
			}
		}

		void de_message_struct(benchmark::State& _state)
		{
			run_de(_state, make_message());
		}

		// 6) buffer allocation
		void alloc_shared(benchmark::State& _state)
		{
			const auto size = static_cast<std::size_t>(_state.range(0)) * 16;
			for (auto _ : _state)
			{
				auto b = alloc_shared_buffer(size);
				benchmark::DoNotOptimize(b.data());
			}
		}

		void make_shared_vector(benchmark::State& _state)
		{
			const auto ints = make_ints(_state.range(0));
			for (auto _ : _state)
			{
				auto b = make_shared_buffer(ints);
				benchmark::DoNotOptimize(b.data());
			}
		}

		const bool registered = []
		{
			for (auto* b : {
				benchmark::RegisterBenchmark("append n x int32", append_ints),
				benchmark::RegisterBenchmark("extract n x int32", extract_ints),
				benchmark::RegisterBenchmark("front(offset) n x int32", front_ints),
				benchmark::RegisterBenchmark("append n x string_view", append_strings),
				benchmark::RegisterBenchmark("extract n x string_view", extract_strings),
				benchmark::RegisterBenchmark("append n x mixed(u8,i32,i64,f64)", append_mixed),
				benchmark::RegisterBenchmark("extract n x mixed(u8,i32,i64,f64)", extract_mixed),
				benchmark::RegisterBenchmark("alloc_shared_buffer(n*16)", alloc_shared),
				benchmark::RegisterBenchmark("make_shared_buffer(vector<int32>(n))", make_shared_vector) })
			{
				b->Arg(16)->Arg(256)->Arg(4096)->ArgName("n");
			}

			benchmark::RegisterBenchmark("ser/message field by field", ser_message_fields);
			benchmark::RegisterBenchmark("ser/message struct", ser_message_struct);
			benchmark::RegisterBenchmark("de/message field by field", de_message_fields);
			benchmark::RegisterBenchmark("de/message struct", de_message_struct);
			return true;
		}();
	}
}
