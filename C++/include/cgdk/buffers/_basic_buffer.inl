namespace CGDK
{

template<class B, class T>
class serializer_extract<B, _basic_buffer<T>>
{
public:
	using type = _basic_buffer<T>;
	template<class S>
	constexpr static type _do_extract(S& _s)
	{
		return _s.template _extract_basic_buffer<T>();
	}
	template<class D, class S>
	constexpr static void _do_extract(D& _dest, S& _s)
	{
		_dest = _s.template _extract_basic_buffer<T>();
	}
};

template<class B, class T>
class serializer_extract<B, _shared_buffer<T>>
{	using TX = _shared_buffer<T>;
public:
	using type = TX;
	template<class S>
	constexpr static type _do_extract(S& _s)
	{
		return _s.template _extract_shared_buffer<T>();
	}
	template<class D, class S>
	constexpr static void _do_extract(D& _dest, S& _s)
	{
		_dest = _s.template _extract_shared_buffer<T>();
	}
};

template<class B, class T>
class serializer_size_of<B, _basic_buffer<T>>
{
public:
	constexpr static std::size_t  _get_append_size(const _basic_buffer<T>& _object)
	{
		return sizeof(std::size_t) + _object.size();
	}
	template<class S>
	constexpr static std::size_t  _get_extract_size(const S& _buffer, int64_t& _offset)
	{
		CGDK_ASSERT(false);
		return 0;
	}
};

template<class B, class T>
class serializer_size_of<B, _buffer_view<T>>
{
public:
	constexpr static std::size_t  _get_append_size(const _buffer_view<B>& _object)
	{
		return sizeof(std::size_t) + _object.size();
	}
	template<class S>
	constexpr static std::size_t  _get_extract_size(const S& _buffer, int64_t& _offset)
	{
		CGDK_ASSERT(false);
		return 0;
	}
};

template <class T>
bool validate_message(const T* _buffers, std::size_t _count)
{
	std::size_t	iTotalLength = 0;

	for (std::size_t i = 0; i < _count; ++i)
		iTotalLength += _buffers[i].size();

	if (iTotalLength == 0)
		return true;

	std::size_t	idx_buffer = 0;
	const_buffer_view temp_buf = _buffers[idx_buffer];

	while (iTotalLength != 0)
	{
		while (temp_buf.empty())
		{
			++idx_buffer;

			CGDK_ASSERT(idx_buffer < _count);
			if (idx_buffer >= _count) return false;

			temp_buf = _buffers[idx_buffer];
		}

		CGDK_ASSERT(temp_buf.size() >= sizeof(int32_t));
		if (temp_buf.size() < sizeof(int32_t)) return false;

		int32_t	message_size = *temp_buf.data<int32_t>();

		CGDK_ASSERT(message_size > 0);
		if (message_size <= 0) return false;

		CGDK_ASSERT(static_cast<std::size_t>(message_size) <= iTotalLength);
		if (static_cast<std::size_t>(message_size) > iTotalLength) return false;

		iTotalLength -= static_cast<std::size_t>(message_size);

		while (static_cast<std::size_t>(message_size) >= temp_buf.size())
		{
			message_size -= temp_buf.size<int32_t>();

			++idx_buffer;

			if (idx_buffer >= _count)
			{
				CGDK_ASSERT(message_size == 0);
				if (message_size != 0) return false;

				temp_buf = const_buffer_view();
				break;
			}

			temp_buf = _buffers[idx_buffer];

			if (message_size == 0)
				break;
		}

		temp_buf.add_data(message_size);
		temp_buf.sub_size(message_size);
	}

	return true;
}

template <std::size_t OFFSET, std::size_t IALIGN>
struct any_constructor_append
{
	const char* source;
	std::size_t& offset;
	buffer& buf_dest;

	template <class Type>
	constexpr operator Type () const
	{
		offset = align_offset_member<Type>(offset);

		buf_dest.append<std::decay_t<Type>>(*reinterpret_cast<const Type*>(source + offset));

		offset += sizeof(Type);

		return Type();
	}
};

template <class T, std::size_t... I>
constexpr void append_member_impl(const char* _source, buffer& _buf_dest, std::index_sequence<I...>)
{
	std::size_t offset = 0;
	T{ any_constructor_append<I, alignof(T)>{_source, offset, _buf_dest}... };
}

template <class D, class T, std::size_t... I>
constexpr void append_member_impl(D& _dest, const char* _source, buffer& _buf_dest, std::index_sequence<I...>)
{
	std::size_t offset = 0;
	_dest.~D();
	new (&_dest) T{ any_constructor_append<I, alignof(T)>{_source, offset, _buf_dest}... };
}

template<class B, class T>
class serializer_append<B, T, std::enable_if_t<is_struct_serializable<T>::value>>
{
public:
	using type = _buffer_view<typename B::element_t>;
	template<class S>
	constexpr static type _do_append(S& _s, const T& _data)
	{
		static_assert(std::is_default_constructible<T>::value, "T must be default constructable");

		_CGDK_STATIC_ASSERT_STRUCT_LAYOUT(T);

		static_assert(!std::is_base_of_v<Ibuffer_serializable, T>, "'Ibuffer_serializable' attribute is priorier than 'struct_serializable' attribute");

		static_assert(is_struct_serializable_v<T>, "T must have 'struct_serializable'");

		static_assert(std::is_default_constructible_v<T>, "'is_default_constructible<T>' class must have default constructor (remove constructor)");

		// - fixed size members : one bound check, members copied at compile time offsets (same wire format)
		if constexpr (is_fixed_wire_v<T>)
		{
			auto buf_dest = _s._append_skip(fixed_wire_size_v<T>);

			_write_fixed_wire<T>(reinterpret_cast<char*>(buf_dest.data()), _data);

			return _buffer_view<typename B::element_t>(buf_dest.data(), buf_dest.size());
		}
		else
		{
			auto len_old = _s.size();
			append_member_impl<T>(reinterpret_cast<const char*>(&_data), _s, std::make_index_sequence<constexpr_field_count<T>>());

			return _buffer_view<typename B::element_t>(_s.data() + len_old, _s.size() - len_old);
		}
	}
	template<class D, class S>
	constexpr static void _do_append(D& _dest, S& _s, const T& _data)
	{
		static_assert(std::is_default_constructible<T>::value, "T must be default constructable");

		_CGDK_STATIC_ASSERT_STRUCT_LAYOUT(T);

		static_assert(!std::is_base_of_v<Ibuffer_serializable, T>, "'Ibuffer_serializable' attribute is priorier than 'struct_serializable' attribute");

		static_assert(is_struct_serializable_v<T>, "T must have 'struct_serializable'");

		static_assert(std::is_default_constructible_v<T>, "'is_default_constructible<T>' class must have default constructor (remove constructor)");

		append_member_impl<T>(_dest, reinterpret_cast<const char*>(&_data), _s, std::make_index_sequence<constexpr_field_count<T>>());
	}
};

template <class ELEM_T>
constexpr _buffer_view<ELEM_T> _buffer_view<ELEM_T>::_extract_buffer_view()
{
	_buffer_view<ELEM_T> dest;
	_extract_buffer_view(dest);
	return dest;
}

template <class ELEM_T>
constexpr void _buffer_view<ELEM_T>::_extract_buffer_view(_buffer_view<ELEM_T>& _dest)
{
	_CGD_BUFFER_BOUND_CHECK(this->size_ >= sizeof(size_type));

	size_type length;
	memcpy(&length, this->data_, sizeof(size_type));

	const auto bytes_extract = length + sizeof(size_type);

	_CGD_BUFFER_BOUND_CHECK(length <= this->size_ - sizeof(size_type));	// - (not 'size_ >= length + sizeof(size_type)': the sum can wrap around)

	if (length == 0)
	{
		_dest = _basic_buffer<ELEM_T>();

		this->data_ += sizeof(size_type);
		this->size_ -= sizeof(size_type);

		return;
	}

	_dest = _buffer_view<ELEM_T>(this->data_ + sizeof(size_type), length);

	this->data_ += bytes_extract;
	this->size_ -= bytes_extract;
}

template <class ELEM_T>
template <class BUFFER_T>
constexpr _basic_buffer<BUFFER_T> _buffer_view<ELEM_T>::_extract_basic_buffer()
{
	_basic_buffer<BUFFER_T> buf_temp;

	_CGD_BUFFER_BOUND_CHECK(this->size_ >= sizeof(size_type));

	size_type length;
	memcpy(&length, this->data_, sizeof(size_type));

	if (length == 0)
	{
		this->data_ += sizeof(size_type);
		this->size_ -= sizeof(size_type);

		return buf_temp;
	}

	const auto bytes_extract = length + sizeof(size_type);

	_CGD_BUFFER_BOUND_CHECK(length <= this->size_ - sizeof(size_type));	// - (not 'size_ >= length + sizeof(size_type)': the sum can wrap around)

	const auto ptr_data = this->data_ + sizeof(size_type);

	buf_temp = _basic_buffer<BUFFER_T>(_buffer_view<BUFFER_T>(ptr_data, length), buffer_bound{ ptr_data, this->data_ + bytes_extract });

	this->data_ += bytes_extract;
	this->size_ -= bytes_extract;

	return buf_temp;
}

}
