#include "pch.h"

namespace CGDK
{
	TEST(CGDK_buffer_benchmakr_basic, cb_benchmark_01_primitive)
	{
		char buf_array[4096];

		CGDK::buffer buf_create{ buf_array };

		for (int i = 0; i < _TEST_COUNT; ++i)
		{
			CGDK::buffer buf_temp = buf_create;

			// 직렬화
			buf_temp.append<int32_t>(opaque<int32_t>(1));
			buf_temp.append<uint32_t>(opaque<uint32_t>(101));
			buf_temp.append<int64_t>(opaque<int64_t>(-12345));
			buf_temp.append<uint64_t>(opaque<uint64_t>(123456));
			buf_temp.append<float>(opaque<float>(1.0f));
			buf_temp.append<double>(opaque<double>(10.0));

			do_not_optimize(buf_array);

			// 역직렬화
			int32_t value_1 = buf_temp.extract<int32_t>();
			uint32_t value_2 = buf_temp.extract<uint32_t>();
			int64_t value_3 = buf_temp.extract<int64_t>();
			uint64_t value_4 = buf_temp.extract<uint64_t>();
			float value_5 = buf_temp.extract<float>();
			double value_6 = buf_temp.extract<double>();

			do_not_optimize(value_1);
			do_not_optimize(value_2);
			do_not_optimize(value_3);
			do_not_optimize(value_4);
			do_not_optimize(value_5);
			do_not_optimize(value_6);
		}
	}

	TEST(CGDK_buffer_benchmakr_basic, cb_benchmark_02_list_int)
	{
		char buf_array[4096];

		CGDK::buffer buf_create{ buf_array };

		for (int i = 0; i < _TEST_COUNT; ++i)
		{
			CGDK::buffer buf_temp = buf_create;

			// 직렬화
			buf_temp.append(array_int);

			do_not_optimize(buf_array);

			// 역직렬화
			auto temp = buf_temp.extract<std::vector<int>>();

			do_not_optimize(temp);
			do_not_optimize(temp.data());
		}
	}

	TEST(CGDK_buffer_benchmakr_basic, cb_benchmark_03_string)
	{
		char buf_array[4096];

		CGDK::buffer buf_create{ buf_array };

		for (int i = 0; i < _TEST_COUNT; ++i)
		{
			CGDK::buffer buf_temp = buf_create;

			// 직렬화
			buf_temp.append<std::string_view>(array_string_char[0]);
			buf_temp.append<std::string_view>(array_string_char[1]);
			buf_temp.append<std::string_view>(array_string_char[2]);
			buf_temp.append<std::string_view>(array_string_char[3]);
			buf_temp.append<std::string_view>(array_string_char[4]);
			buf_temp.append<std::string_view>(array_string_char[5]);
			buf_temp.append<std::string_view>(array_string_char[6]);
			buf_temp.append<std::string_view>(array_string_char[7]);

			// 역직렬화
			[[maybe_unused]] auto value_1 = buf_temp.extract<std::string_view>();
			[[maybe_unused]] auto value_2 = buf_temp.extract<std::string_view>();
			[[maybe_unused]] auto value_3 = buf_temp.extract<std::string_view>();
			[[maybe_unused]] auto value_4 = buf_temp.extract<std::string_view>();
			[[maybe_unused]] auto value_5 = buf_temp.extract<std::string_view>();
			[[maybe_unused]] auto value_6 = buf_temp.extract<std::string_view>();
			[[maybe_unused]] auto value_7 = buf_temp.extract<std::string_view>();
			[[maybe_unused]] auto value_8 = buf_temp.extract<std::string_view>();
		}
	}

	TEST(CGDK_buffer_benchmakr_basic, cb_benchmark_04_list_string)
	{
		char buf_array[4096];

		CGDK::buffer buf_create{ buf_array };

		for (int i = 0; i < _TEST_COUNT; ++i)
		{
			CGDK::buffer buf_temp = buf_create;

			// 직렬화
			buf_temp.append(array_std_string);

			// 역직렬화
			[[maybe_unused]] auto temp = buf_temp.extract<std::vector<std::string_view>>();
		}
	}

	TEST(CGDK_buffer_benchmakr_basic, cb_benchmark_05_key_value_string_int)
	{
		char buf_array[4096];

		CGDK::buffer buf_create{ buf_array };

		for (int i = 0; i < _TEST_COUNT; ++i)
		{
			CGDK::buffer buf_temp = buf_create;

			// 직렬화
			buf_temp.append(std_map_std_string_int);

			// 역직렬화
			[[maybe_unused]] auto temp = buf_temp.extract<std::map<std::string, int>>();
		}
	}

	TEST(CGDK_buffer_benchmakr_basic, cb_benchmark_06_struct_primitive)
	{
		char buf_array[4096];

		CGDK::buffer buf_create{ buf_array };

		TEST_PRIMITIVE test_struct;
		test_struct.value_1 = 1;
		test_struct.value_2 = 101;
		test_struct.value_3 = -12345;
		test_struct.value_4 = 123456;
		test_struct.value_5 = 1.0f;
		test_struct.value_6 = 10.0;

		for (int i = 0; i < _TEST_COUNT; ++i)
		{
			CGDK::buffer buf_temp = buf_create;

			do_not_optimize(test_struct);

			// 직렬화
			buf_temp.append(test_struct);

			do_not_optimize(buf_array);

			// 역직렬화
			auto dest = buf_temp.extract<TEST_PRIMITIVE>();

			do_not_optimize(dest);
		}
	}

	TEST(CGDK_buffer_benchmakr_basic, cb_benchmark_07_struct_complex)
	{
		char buf_array[4096];

		CGDK::buffer buf_create{ buf_array };
		
		FOO foo;
		foo.v1 = 100;
		foo.v2 = std::string("test_string");
		foo.v3 = std::list<int>{1,2,3,4,5};
		foo.v4 = 10000;
		foo.v5 = std::map<std::string, int>{ {"a", 1}, {"b", 2}, {"c", 3} };

		for (int i = 0; i < _TEST_COUNT; ++i)
		{
			CGDK::buffer buf_temp = buf_create;

			// 직렬화
			buf_temp.append(foo);

			// 역직렬화
			[[maybe_unused]] auto dest = buf_temp.extract<FOO>();
		}
	}

	TEST(CGDK_buffer_benchmakr_basic, cb_benchmark_08_struct_serializable_primitive)
	{
		char buf_array[4096];

		CGDK::buffer buf_create{ buf_array };

		TEST_PRIMITIVE_SERIALIZABLE test_struct;
		test_struct.value_1 = 1;
		test_struct.value_2 = 101;
		test_struct.value_3 = -12345;
		test_struct.value_4 = 123456;
		test_struct.value_5 = 1.0f;
		test_struct.value_6 = 10.0;

		for (int i = 0; i < _TEST_COUNT; ++i)
		{
			CGDK::buffer buf_temp = buf_create;

			do_not_optimize(test_struct);

			// 직렬화
			buf_temp.append(test_struct);

			do_not_optimize(buf_array);

			// 역직렬화
			auto dest = buf_temp.extract<TEST_PRIMITIVE_SERIALIZABLE>();

			do_not_optimize(dest);
		}
	}

	TEST(CGDK_buffer_benchmakr_basic, cb_benchmark_09_list_struct_fixed)
	{
		char buf_array[4096];

		CGDK::buffer buf_create{ buf_array };

		std::vector<TEST_FIXED_PADDED> vector_struct;
		std::list<TEST_FIXED_PADDED> list_struct;
		for (int i = 0; i < 32; ++i)
		{
			vector_struct.push_back(TEST_FIXED_PADDED{ i, static_cast<char>('a' + i), i * 1000ll, (i & 1) != 0, i * 0.5 });
			list_struct.push_back(TEST_FIXED_PADDED{ i, static_cast<char>('a' + i), i * 1000ll, (i & 1) != 0, i * 0.5 });
		}

		for (int i = 0; i < _TEST_COUNT; ++i)
		{
			CGDK::buffer buf_temp = buf_create;

			do_not_optimize(vector_struct);
			do_not_optimize(list_struct);

			// 직렬화
			buf_temp.append(vector_struct);
			buf_temp.append(list_struct);

			do_not_optimize(buf_array);

			// 역직렬화
			auto dest_vector = buf_temp.extract<std::vector<TEST_FIXED_PADDED>>();
			auto dest_list = buf_temp.extract<std::list<TEST_FIXED_PADDED>>();

			do_not_optimize(dest_vector.data());
			do_not_optimize(dest_list);
		}
	}

	TEST(CGDK_buffer_benchmakr_basic, cb_benchmark_10_text_number)
	{
		char buf_array[4096];

		CGDK::buffer buf_create{ buf_array };

		for (int i = 0; i < _TEST_COUNT; ++i)
		{
			CGDK::buffer buf_temp = buf_create;

			buf_temp.append_text(opaque<int32_t>(-12345));
			buf_temp.append_text(opaque<uint64_t>(18446744073709551615ull));
			buf_temp.append_text(opaque<int64_t>(i));
			buf_temp.append_text(opaque<double>(3.14159265358979));
			buf_temp.append_text(opaque<double>(-1234567.125));
			buf_temp.append_text(opaque<float>(0.5f));

			do_not_optimize(buf_array);
			do_not_optimize(buf_temp);
		}
	}

#if defined(__cpp_lib_flat_map)
	// - extract of 1000 entries : std::map vs std::flat_map (the same bytes)
	template <class T, class S>
	static void benchmark_extract_map(const S& _source)
	{
		static char buf_array[65536];

		CGDK::buffer buf_create{ buf_array };
		buf_create.append(_source);

		for (int i = 0; i < _TEST_COUNT / 1000; ++i)
		{
			CGDK::buffer_view buf_temp = buf_create;

			do_not_optimize(buf_array);

			auto dest = buf_temp.extract<T>();

			do_not_optimize(dest);
		}
	}
	static std::map<std::string, int> make_map_string_1000()
	{
		std::map<std::string, int> m;
		for (int i = 0; i < 1000; ++i)
			m.emplace("key_" + std::to_string(i * 7919 % 100000), i);
		return m;
	}
	static std::map<int, int> make_map_int_1000()
	{
		std::map<int, int> m;
		for (int i = 0; i < 1000; ++i)
			m.emplace(i * 7919, i);
		return m;
	}

	TEST(CGDK_buffer_benchmakr_basic, cb_benchmark_11_extract_map_string_1000) { benchmark_extract_map<std::map<std::string, int>>(make_map_string_1000()); }
	TEST(CGDK_buffer_benchmakr_basic, cb_benchmark_11_extract_flat_map_string_1000) { benchmark_extract_map<std::flat_map<std::string, int>>(make_map_string_1000()); }
	TEST(CGDK_buffer_benchmakr_basic, cb_benchmark_11_extract_map_int_1000) { benchmark_extract_map<std::map<int, int>>(make_map_int_1000()); }
	TEST(CGDK_buffer_benchmakr_basic, cb_benchmark_11_extract_flat_map_int_1000) { benchmark_extract_map<std::flat_map<int, int>>(make_map_int_1000()); }
#endif
}