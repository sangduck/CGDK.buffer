#include <vector>
#include <map>
#include <string>
#include <fstream>
#include <iostream>
#include <iterator>
#include <cgdk/shared_buffer>

static void check(bool value) { if (!value) throw std::runtime_error("cross-language value mismatch"); }
enum class WireKind : int32_t { value = 7 };
struct WireRecord { int32_t id; std::u16string name; std::vector<int32_t> values; ENABLE_STRUCT_SERIALIZABLE };
static const std::u16string text(u"A\0\uD55C\U0001F600", 5);
static const std::vector<int32_t> numbers{-3, 0, 42};
static const std::vector<std::u16string> strings{u"", u"\uD55C", std::u16string(u"A\0Z",3)};
static const std::map<int32_t, std::u16string> pairs{{1,u"one"},{2,u"\uB458"}};
int main(int argc, char** argv)
{
    try {
        static_assert(sizeof(size_t) == 8, "This wire fixture requires 64-bit buffer lengths");
        if (argc != 3) throw std::runtime_error("usage: buffer_interop emit|read file");
        if (std::string(argv[1]) == "emit") {
            auto b = alloc_shared_buffer(4096);
            b.append<int8_t>(-8); b.append<uint8_t>(250); b.append<int16_t>(-1234); b.append<uint16_t>(60000);
            b.append<int32_t>(-123456); b.append<uint32_t>(4000000000u);
            b.append<int64_t>(-1234567890123ll); b.append<uint64_t>(123456789012345ull);
            b.append<float>(1.25f); b.append<double>(-0.125); b.append<bool>(true); b.append<char16_t>(u'\uD55C');
            b.append(text); b.append(std::u16string{}); b.append(static_cast<const char16_t*>(nullptr)); b.append(numbers); b.append(strings); b.append(pairs);
            auto inner = alloc_shared_buffer(16); inner.append<int32_t>(100); inner.append<int32_t>(200); inner.extract<int32_t>();
            b.append(inner); b.append(WireKind::value); b.append(WireRecord{7,u"record",numbers});
            std::ofstream out(argv[2], std::ios::binary); out.write(b.data(), b.size()); check(bool(out));
            std::cout << "emitted " << b.size() << " bytes\n";
        } else {
            std::ifstream in(argv[2], std::ios::binary); check(bool(in));
            std::vector<char> bytes((std::istreambuf_iterator<char>(in)), {});
            CGDK::buffer_view b(bytes.data(),bytes.size());
            check(b.extract<int8_t>() == -8); check(b.extract<uint8_t>() == 250);
            check(b.extract<int16_t>() == -1234); check(b.extract<uint16_t>() == 60000);
            check(b.extract<int32_t>() == -123456); check(b.extract<uint32_t>() == 4000000000u);
            check(b.extract<int64_t>() == -1234567890123ll); check(b.extract<uint64_t>() == 123456789012345ull);
            check(b.extract<float>() == 1.25f); check(b.extract<double>() == -0.125);
            check(b.extract<bool>()); check(b.extract<char16_t>() == u'\uD55C');
            check(b.extract<std::u16string>() == text); check(b.extract<std::u16string>().empty()); check(b.extract<std::u16string_view>().data() == nullptr);
            check(b.extract<std::vector<int32_t>>() == numbers); check(b.extract<std::vector<std::u16string>>() == strings);
            check((b.extract<std::map<int32_t,std::u16string>>() == pairs));
            auto inner = b.extract<CGDK::shared_buffer>(); check(inner.extract<int32_t>() == 200); check(inner.empty()); check(b.extract<WireKind>() == WireKind::value);
            auto record=b.extract<WireRecord>(); check(record.id==7 && record.name==u"record" && record.values==numbers); check(b.empty());
            std::cout << "C++ decoded all fields\n";
        }
        return 0;
    } catch(const std::exception& ex) { std::cerr << ex.what() << '\n'; return 1; }
}
