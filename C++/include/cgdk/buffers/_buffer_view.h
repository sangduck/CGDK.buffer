//*****************************************************************************
//*                                                                           *
//*                               CGDK::buffer                                *
//*                       ver 3.03 / release 2023.10.17                       *
//*                                                                           *
//*                                                                           *
//*                                                                           *
//*                                                                           *
//*  programmed by Cho SangHyun. sangduck@cgcii.com                           *
//*                                                                           *
//*                          http://www.CGCII.co.kr                           *
//*                                                                           *
//*****************************************************************************

#pragma once

namespace CGDK
{
template <class ELEM_T>
class _buffer_view : protected buffer_base<ELEM_T>
{
// traits) 
public:
			using base_t	  = buffer_base<ELEM_T>;
			using self_t	  = _buffer_view<ELEM_T>;
			using element_t	  = std::remove_pointer_t<decltype(base_t::data_)>;
			using size_type	  = decltype(base_t::size_);
			using traits	  = _buffer_traits_t<element_t>;

			template<class T> using peek_tr = PEEK_tr<self_t, T>;
			template<class T> using extr_tr = EXTR_tr<self_t, T>;

// constructor/destructor) 
public:
	// 1) constructor
	constexpr _buffer_view() noexcept {}
	constexpr _buffer_view(_element_void_t<element_t>* _ptr, size_type _size = 0) noexcept : base_t{ _size, reinterpret_cast<element_t*>(_ptr) } {}
	constexpr _buffer_view(const self_t& _buffer) noexcept : base_t{ _buffer.size(), _buffer.data() } {}
	constexpr _buffer_view(self_t&& _buffer) noexcept : base_t{ _buffer.size(), _buffer.data() } { _buffer = self_t(); }
	template <class T>
	constexpr _buffer_view(const _buffer_view<T>& _buffer) noexcept : base_t{ _buffer.size(), const_cast<std::remove_const_t<T>*>(_buffer.data()) } {}
	template <class T>
	constexpr _buffer_view(_buffer_view<T>&& _buffer) noexcept : base_t{ _buffer.size(), _buffer.data() } { _buffer=_buffer_view<T>(); }
	constexpr _buffer_view(const base_t& _buffer) noexcept : base_t{ _buffer.size_, _buffer.data_ } {}
	template <class T>
	constexpr _buffer_view(const buffer_base<T>& _buffer) noexcept : base_t{ _buffer.size(), _buffer.data() } {}
	constexpr _buffer_view(base_t&& _buffer) noexcept : base_t{ _buffer.size_, _buffer.data_ } { _buffer = base_t(); }
	template <class T>
	constexpr _buffer_view(buffer_base<T>&& _buffer) noexcept : base_t{ _buffer.size(), _buffer.data() } { _buffer = buffer_base<T>(); }

	template <class T, size_t N>
	constexpr _buffer_view(T(&_array)[N]) noexcept : base_t{ N * sizeof(T), reinterpret_cast<element_t*>(_array) } {}
	template <class T, size_t N>
	constexpr _buffer_view(std::array<T, N>& _array) noexcept : base_t{ N * sizeof(T), reinterpret_cast<element_t*>(_array.data()) } {}
	template <class T>
	constexpr _buffer_view(std::basic_string_view<T> _string) noexcept : base_t{ _string.size() * sizeof(T), reinterpret_cast<element_t*>(_string.data()) } {}

// public) 
public:
	// 1) 
	constexpr bool				exist() const noexcept					{ return this->size_ != 0;}
	constexpr bool				empty() const noexcept					{ return this->size_ == 0;}
	constexpr size_type			size() const noexcept					{ return this->size_;}
#ifdef _WIN32
	#pragma warning(disable:4267)
#endif
	template <class CAST_SIZE_T>
	constexpr CAST_SIZE_T		size() const noexcept					{ CGDK_ASSERT(this->size_ == static_cast<size_type>(static_cast<CAST_SIZE_T>(this->size_))); return static_cast<CAST_SIZE_T>(this->size_);}
#ifdef _WIN32
	#pragma warning(default:4267)
#endif
	constexpr size_type			size_bytes() const noexcept				{ return this->size_ * sizeof(element_t);}
	template <class CAST_SIZE_T>
	constexpr CAST_SIZE_T		size_bytes() const noexcept				{ auto bytes = size_bytes(); CGDK_ASSERT(bytes == static_cast<size_type>(static_cast<CAST_SIZE_T>(bytes))); return static_cast<CAST_SIZE_T>(bytes);}
	constexpr void				set_size(size_type _new_size)			{ this->size_ = _new_size; } // unsafe
	constexpr void				add_size(size_type _size)				{ this->size_ += _size; } // unsafe
	constexpr void				sub_size(size_type _size)				{ this->size_ -= _size; } // unsafe
	constexpr void				inc_size()								{ ++this->size_; } // unsafe
	constexpr void				dec_size()								{ --this->size_; } // unsafe
	constexpr void				clear() noexcept						{ this->size_ = 0; this->data_ = nullptr;}

	constexpr auto&				operator[](size_type _index)			{ return this->data_[_index];}
	constexpr const auto&		operator[](size_type _index) const		{ return this->data_[_index];}

	template <class T>
	constexpr auto				to_string() const noexcept				{ return std::basic_string_view<T>(reinterpret_cast<const T*>(this->data_), this->size_ / sizeof(T)); }

	// 2) data/
	constexpr element_t*		data() const noexcept					{ return this->data_;}
	constexpr element_t*		data(int64_t _offset) const				{ return this->data_ + _offset;} // unsafe
	template <class T = element_t>
	constexpr auto				data() const noexcept					{ return reinterpret_cast<_buffer_return_t<traits, T>*>(this->data_);}
	template <class T = element_t>
	constexpr auto				data(int64_t _offset) const				{ return reinterpret_cast<_buffer_return_t<traits, T>*>(this->data_ + _offset);} // unsafe
	constexpr void				set_data(element_t* _data)				{ this->data_ = _data; } // unsafe
	constexpr void				add_data(size_type _size)				{ this->data_ += _size; } // unsafe
	constexpr void				sub_data(size_type _size)				{ this->data_ -= _size; } // unsafe

	// 3) exist/empty
	constexpr void				swap(base_t& _rhs) noexcept				{ auto a = this->data_; this->data_ = _rhs.data_; _rhs.data_ = a; auto b = this->size_; this->size_ = _rhs.size_; _rhs.size_ = b; }
	constexpr void				swap(self_t& _rhs) noexcept				{ auto a = this->data_; this->data_ = _rhs.data(); _rhs.set_data(a); auto b = this->size(); this->size_ = _rhs.size(); _rhs.set_size(b); }
	template <class T>
	constexpr void				copy_from(const _buffer_view<T>& _source) { memcpy(this->data_, _source.data(), _source.size()); this->size_ = _source.size(); }
	constexpr self_t			split_head(size_type _amount) noexcept	{ if (this->size_ < _amount) _amount = this->size_; self_t p{ this->data_, this->size_ - _amount }; this->data_ += (this->size_ - _amount); this->size_ = _amount; return p; }
	constexpr self_t			split_tail(size_type _amount) noexcept	{ if (this->size_ < _amount) _amount = this->size_; self_t p{ this->data_ + _amount, this->size_ - _amount }; this->size_ = _amount; return p; }

	// 4) extract/subtract
			template <std::size_t ISIZE>
	constexpr auto				extract()								{ return _extract_bytes(ISIZE);}
	constexpr auto				extract(CGDK::size _length)				{ return _extract_bytes(_length.amount);}
	constexpr auto				extract(size_type _size, void* _buffer)	{ return _extract_bytes(_size, _buffer);}
			template <class T>
	constexpr extr_tr<T>				extract() requires(!std::is_reference_v<T>)								{ return serializer_extract<self_t, std::remove_const_t<T>>::_do_extract(*this);}
			template <class T>
	constexpr void				extract_to(T& _dest) requires(!std::is_reference_v<T>)					{ serializer_extract<self_t, std::remove_const_t<T>>::_do_extract(_dest, *this);}
			template <class T>
	constexpr T					extract() requires(std::is_reference_v<T>)								{ _CGDK_STATIC_ASSERT_REFERENCE_EXTRACT(T); return _extract_general<std::remove_reference_t<std::remove_const_t<T>>>();}
			template <class T>
	constexpr void				extract(T& _dest) requires(std::is_reference_v<T>)						{ _CGDK_STATIC_ASSERT_REFERENCE_EXTRACT(T); _extract_general<std::remove_reference_t<std::remove_const_t<T>>>(_dest);}
			template <class T>
	constexpr auto				extract_string(T* _string, size_type _length_in_words=(size_type(-1))) { return _extract_string_copy(_string, _length_in_words);}
			template<class... T>
	constexpr self_t			extract(const std::tuple<T...>& _tuple)	{ auto buf_old = this->data_; _extract_tuple(_tuple); return self_t(buf_old, this->data_ - buf_old);}
			template <class... T>
	constexpr self_t			extract(std::tuple<T...>& _tuple)		{ auto buf_old = this->data_; _extract_tuple(_tuple); return self_t(buf_old, this->data_ - buf_old);}
			template<class... T>
	constexpr self_t			extract(std::tuple<T...>&& _tuple)		{ auto buf_old = this->data_; _extract_tuple(_tuple); return self_t(buf_old, this->data_ - buf_old); }
	constexpr std::string_view	extract_web_modify()					{ return this->_extract_web_modify();}
			template <class T = char>
	constexpr std::basic_string_view<T>	extract_text(T _terminal = 0) requires(is_string_type<T>::value)			{ return this->_extract_text(_terminal);}
			template <class T = char>
	constexpr std::basic_string_view<T>	extract_text(T _terminal, T _modify) requires(is_string_type<T>::value)	{ return this->_extract_text(_terminal, _modify);}
			template <class T = char>
	constexpr std::basic_string_view<T>	extract_text(CGDK::size _length) requires(is_string_type<T>::value)		{ return _extract_text<T>(_length.amount);}

			template <class T>
	constexpr auto&				subtract()								{ _CGDK_STATIC_ASSERT_REFERENCE_EXTRACT(T); return this->_subtract_general<T>();}
	constexpr auto				subtract(size_type _length)				{ return this->_subtract_bytes(_length);}

	// 5) front
	constexpr auto				front(int64_t _offset = 0) const		{ return this->_front(_offset);}
			template <class T>
	constexpr peek_tr<T>		front(int64_t _offset = 0) const requires(!std::is_reference_v<T>)		{ return this->_front<T>(_offset);}
			template <class T>
	constexpr T				front(int64_t _offset = 0) const requires(std::is_reference_v<T>)		{ _CGDK_STATIC_ASSERT_REFERENCE_EXTRACT(T); return this->_front_general<std::remove_reference_t<std::remove_const_t<T>>>(_offset);}
			template <class T>
	constexpr void			front_to(T& _dest, int64_t _offset = 0) const requires(!std::is_reference_v<T>) { this->_front<T>(_dest, _offset);}
			template <class T>
	constexpr void			front_to(T& _dest, int64_t _offset = 0) const requires(std::is_reference_v<T>) { _CGDK_STATIC_ASSERT_REFERENCE_EXTRACT(T); this->_front_general<std::remove_reference_t<std::remove_const_t<T>>>(_dest, _offset);}
			template <class T>
	constexpr peek_tr<T>		front(offset& _pos) const requires(!std::is_reference_v<T>)				{ return this->_front<T>(_pos.amount);}
			template <class T>
	constexpr T				front(offset& _pos) const requires(std::is_reference_v<T>)				{ _CGDK_STATIC_ASSERT_REFERENCE_EXTRACT(T); return this->_front_general<std::remove_reference_t<std::remove_const_t<T>>>(_pos.amount);}
			template <class T>
	constexpr void			front_to(T& _dest, offset& _pos) const requires(!std::is_reference_v<T>)	{ this->_front<T>(_dest, _pos.amount);}
			template <class T>
	constexpr void			front_to(T& _dest, offset& _pos) const requires(std::is_reference_v<T>)	{ _CGDK_STATIC_ASSERT_REFERENCE_EXTRACT(T); this->_front_general<std::remove_reference_t<std::remove_const_t<T>>>(_dest, _pos.amount);}
			template <class T = char>
	constexpr std::basic_string_view<T>	front_text(T _terminal = 0, int64_t _offset = 0) const requires(is_string_type<T>::value) { return this->template _front_text<T>(_terminal, _offset);}
			template <class T = char>
	constexpr std::basic_string_view<T>	front_text(CGDK::size _length, int64_t _offset = 0) const requires(is_string_type<T>::value) { return this->template _front_text_by_length<T>(_length.amount, _offset);}

	// 6) back
	constexpr auto				back(int64_t _offset = 0) const			{ return this->_back(_offset);}
			template <class T>
	constexpr peek_tr<T>		back(int64_t _offset = 0) const			{ return this->_back<T>(_offset);}
			template <class T>
	constexpr peek_tr<T>		back(offset& _pos) const				{ return this->_back<T>(_pos.amount);}

	// 7) begin/end														  
	constexpr auto				begin() const							{ return this->_begin();}
	constexpr auto				end() const								{ return this->_end();}
	constexpr auto				end(int _offset) const					{ return this->_end(_offset);}
	constexpr auto				get_front_ptr() const noexcept			{ return this->data_;}
			template <class T>
	constexpr auto				get_front_ptr() const noexcept			{ return reinterpret_cast<T*>(this->data_); }
			template <class T = char>
	constexpr void				set_front_ptr(T* _pos)					{ _CGD_BUFFER_BOUND_CHECK(_pos <= this->get_back_ptr<T>()); auto temp_offset = reinterpret_cast<element_t*>(_pos) - this->data_; this->data_ = reinterpret_cast<element_t*>(_pos); this->size_ -= temp_offset;  }
	constexpr auto				get_back_ptr() const noexcept			{ return this->data_ + this->size_;}
			template <class T>
	constexpr auto				get_back_ptr() const noexcept			{ return reinterpret_cast<T*>(this->data_ + this->size_);}
			template <class T = char>
	constexpr void				set_back_ptr(T* _pos)					{ _CGD_BUFFER_BOUND_CHECK(_pos >= this->get_front_ptr<T>()); this->size_ = reinterpret_cast<element_t*>(_pos) - this->data_; }

	// 8) Operator Overloading
			// [operator] +/-
	constexpr self_t			operator+ (CGDK::offset _rhs) const
			{
				if (_rhs.amount > static_cast<int64_t>(this->size_))
					throw std::length_error("out of range. operator '+' (_rhs > size_)'");

				return self_t{ this->data_ + _rhs.amount, this->size_ - static_cast<decltype(this->size_)>(_rhs.amount)};
			}
	constexpr self_t			operator- (CGDK::size _rhs) const
			{
				if (_rhs.amount > static_cast<int64_t>(this->size_))
					throw std::length_error("out of range. operator '-' (_rhs > size_)");

				return self_t{ this->data_, this->size_ - _rhs.amount };
			}
			// [operator] =
	constexpr self_t&			operator= (const self_t& _rhs) noexcept { this->data_ =_rhs.data(); this->size_ =_rhs.size(); return *this;}
			template<class T>
	constexpr self_t&			operator= (const _buffer_view<T>& _rhs) noexcept { this->data_ =_rhs.data(); this->size_ =_rhs.size(); return *this;}
	constexpr self_t&			operator= (self_t&& _rhs) noexcept { this->data_ =_rhs.data(); this->size_ =_rhs.size(); _rhs.clear(); return *this; }
			template<class T>
	constexpr self_t&			operator= (_buffer_view<T>&& _rhs) noexcept { this->data_ =_rhs.data(); this->size_ =_rhs.size(); _rhs.clear(); return *this; }
			// [operator] =				   
	constexpr self_t&			operator= (const base_t& _rhs) noexcept { this->data_ =_rhs.data(); this->size_ =_rhs.size(); return *this;}
			template<class T>
	constexpr self_t&			operator= (const buffer_base<T>& _rhs) noexcept { this->data_ = _rhs.data(); this->size_ = _rhs.size(); return *this; }
	constexpr self_t&			operator= (base_t&& _rhs) noexcept { this->data_ =_rhs.data_; this->size_ =_rhs.size_; _rhs = base_t(); return *this;}
			template<class T>
	constexpr self_t&			operator= (buffer_base<T>&& _rhs) noexcept { this->data_ = _rhs.data(); this->size_ = _rhs.size(); _rhs = buffer_base<T>();return *this; }

			// [operator] +=/-=
	constexpr self_t&			operator+= (CGDK::offset _rhs)
			{
				if (_rhs.amount > static_cast<int64_t>(this->size_))
					throw std::length_error("out of range. operator '+=' (_rhs > size_)");
		
				this->data_ += _rhs.amount;
				this->size_ -= _rhs.amount;

				return *this;
			}
	constexpr self_t&			operator-= (CGDK::size _rhs)
			{
				if (_rhs.amount > static_cast<int64_t>(this->size_))
					throw std::length_error("out of range. operator '-=' (_rhs > size_)");
		
				this->size_ -= _rhs.amount;

				return *this;
			}
			// [operator] ^=
			template<class T>
	constexpr self_t&			operator^=(const _buffer_view<T>& _rhs)	{ this->data_ = _rhs.data(); this->size_ = _rhs.size(); return *this; }
			template<class T>
			constexpr self_t& operator^=(_buffer_view<T>&& _rhs) { this->data_ = _rhs.data(); this->size_ = _rhs.size(); _rhs = _buffer_view<T>(); return *this; }
			template<class T>
	constexpr self_t&			operator^=(const buffer_base<T>& _rhs) { this->data_ = _rhs.data(); this->size_ = _rhs.size(); return *this; }
			template<class T>
	constexpr self_t&			operator^=(buffer_base<T>&& _rhs) { this->data_ = _rhs.data(); this->size_ = _rhs.size(); _rhs = buffer_base<T>();return *this; }
	constexpr self_t&			operator^=(size_type _rhs) { this->size_ = _rhs; return *this;}
			// [operator] >> - extract
			template <class T>
	constexpr self_t&			operator>>(T& _rhs) { _rhs = _extract<T>(); return *this;}
			// [operator] Conversion
			template <class T>
	constexpr					operator std::basic_string_view<T>() const noexcept { return std::basic_string_view<T>(reinterpret_cast<T*>(const_cast<char*>(this->data_)), (this->size_ * sizeof(element_t))/sizeof(T));}

public:
	// extract) 
			template <class T>
	constexpr extr_tr<T>		_extract() { return EXTR_t<self_t,T>::_do_extract(*this);}
			template <class T>
	constexpr void				_extract(T& _dest) { EXTR_t<self_t,T>::_do_extract(_dest, *this);}
	constexpr self_t			_extract_bytes(size_type _length)
			{
				CGDK_ASSERT(_length >= 0, throw std::invalid_argument("_length is invalid [0]"));

				_CGD_BUFFER_BOUND_CHECK(this->size_ >= _length);

				auto buf_old = this->data_;

				this->data_ += _length;
				this->size_ -= _length;

				return self_t(buf_old, _length);
			}

			template <class T>
	constexpr std::basic_string<T> _extract_string() { return std::basic_string<T>(_extract_string_view<T>()); }
			template <class T>
	constexpr void				_extract_string(std::basic_string<T>& _dest) { _dest = _extract_string_view<T>(); }
			template <class T>
			COUNT_T				_extract_string_copy(T* _string, size_type _length_in_words=(size_type(0)-1))
			{
				CGDK_ASSERT(_string != nullptr, throw std::invalid_argument("_string is nullptr [1]"));

				CGDK_ASSERT(_length_in_words >= 0, throw std::invalid_argument("_length_in_words is invalid [0]"));

				auto length_string = this->_get_front_string_length<T>();

				if (length_string == COUNT_T(-1))
				{
					this->data_ += sizeof(COUNT_T);
					this->size_ -= sizeof(COUNT_T);
					return COUNT_T(-1);
				}

				auto size_string = length_string * sizeof(T);

				// - _length_in_words is in words (T), length_string includes the terminating NUL
				if (static_cast<size_type>(length_string) > _length_in_words)
					throw std::length_error("_buffer_view size is too small!! [5]");

				auto p = reinterpret_cast<const T*>(this->data_ + sizeof(COUNT_T));

				if (_string != p)
					memcpy(_string, p, size_string);

				size_string += sizeof(COUNT_T);

				this->data_ += size_string;
				this->size_ -= size_string;

				return length_string;
			}

			template<class T>
			constexpr static bool _is_own_ptr_serializable() noexcept
			{
				if constexpr (is_own_ptr_v<T>)
					return std::is_base_of_v<Ibuffer_serializable, typename std::remove_cvref_t<T>::value_type>;
				else
					return false;
			}

			template<class T>
	constexpr void				_extract_tuple_element(T& _dest)
			{
				using TX = std::remove_cv_t<T>;

				if constexpr (_is_own_ptr_serializable<TX>() || (std::is_base_of_v<Ibuffer_serializable, TX> && is_object_ptr_v<TX>))
					_dest->serialize_in(*this);
				else if constexpr (std::is_base_of_v<Ibuffer_serializable, TX>)
					_dest.serialize_in(*this);
				else
					_dest = this->_extract<TX>();
			}
			// - elements are extracted in order (a fold over ',' is evaluated left to right)
			template<class... T>
	constexpr void				_extract_tuple(std::tuple<T...>& _dest)
			{
				std::apply([this](auto&... _element) { (this->_extract_tuple_element(_element), ...); }, _dest);
			}
			// - const tuple of references (ex: std::tie(a, b))
			template<class... T>
	constexpr void				_extract_tuple(const std::tuple<T...>& _dest) requires(std::is_lvalue_reference_v<T> && ...)
			{
				std::apply([this](auto&... _element) { (this->_extract_tuple_element(_element), ...); }, _dest);
			}

			template<class T>
	constexpr std::enable_if_t<!_is_own_ptr_serializable<T>() && !std::is_base_of_v<Ibuffer_serializable, T>, void>
								_extract_multi(T& _dest)
			{
				_dest = this->_extract<T>();
			}

			template<class T>
	constexpr std::enable_if_t<!_is_own_ptr_serializable<T>() && std::is_base_of_v<Ibuffer_serializable, T> && !is_object_ptr_v<T>, void>
								_extract_multi(T& _dest)
			{
				_dest.serialize_in(*this);
			}

			template<class T>
	constexpr std::enable_if_t<_is_own_ptr_serializable<T>() || (std::is_base_of_v<Ibuffer_serializable, T> && is_object_ptr_v<T>), void>
								_extract_multi(T& _dest)
			{
				_dest->serialize_in(*this);
			}

			template<class TFIRST, class TSECOND, class... TREST>
	constexpr std::enable_if_t<!_is_own_ptr_serializable<TFIRST>() && !std::is_base_of_v<Ibuffer_serializable, TFIRST>, void>
								_extract_multi(TFIRST& _first, TSECOND& _second, TREST&... _rest)
			{
				_first = this->_extract<std::remove_reference_t<std::remove_cv_t<TFIRST>>>();
				this->_extract_multi(_second, _rest...);
			}

			template<class TFIRST, class TSECOND, class... TREST>
	constexpr std::enable_if_t<!_is_own_ptr_serializable<TFIRST>() && std::is_base_of_v<Ibuffer_serializable, TFIRST> && !is_object_ptr_v<TFIRST>, void>
								_extract_multi(TFIRST& _first, TSECOND& _second, TREST&... _rest)
			{
				_first.serialize_in(*this);
				this->_extract_multi(_second, _rest...);
			}

			template<class TFIRST, class TSECOND, class... TREST>
	constexpr std::enable_if_t<_is_own_ptr_serializable<TFIRST>() || (std::is_base_of_v<Ibuffer_serializable, TFIRST> && is_object_ptr_v<TFIRST>), void>
								_extract_multi(TFIRST& _first, TSECOND& _second, TREST&... _rest)
			{
				_first->serialize_in(*this);
				this->_extract_multi(_second, _rest...);
			}

	constexpr std::string_view	_extract_web_modify()
			{
				auto ptr_begin = reinterpret_cast<char*>(this->data_);
				auto ptr_now = const_cast<char*>(_find_crlf(ptr_begin, ptr_begin + this->size_));

				if (ptr_now == nullptr)
					return std::string_view();

				this->size_ -= static_cast<size_type>(ptr_now + 2 - ptr_begin);
				this->data_ = (ptr_now + 2);

				*ptr_now = 0;

				return std::string_view(ptr_begin, ptr_now - ptr_begin);
			}
	constexpr std::string_view _extract_web()
			{
				std::string_view result;
				_extract_web(result);
				return result;
			}

	constexpr void _extract_web(std::string_view& _dest)
			{
				auto ptr_begin = reinterpret_cast<char*>(this->data_);
				auto ptr_now = _find_crlf(ptr_begin, ptr_begin + this->size_);

				if (ptr_now == nullptr)
				{
					_dest = std::string_view();
					return;
				}

				this->size_ -= static_cast<size_type>(ptr_now + 2 - ptr_begin);
				this->data_ = const_cast<char*>(ptr_now + 2);

				_dest = std::string_view(ptr_begin, ptr_now - ptr_begin);
			}

	constexpr std::string_view	_extract_web(char* _buffer, size_type _buffer_size = (size_type(0) - 1))
	{
		std::string_view result;
		_extract_web(result, _buffer, _buffer_size);
		return result;
	}
	constexpr void _extract_web(std::string_view& _dest, char* _buffer, size_type _buffer_size = (size_type(0)-1))
			{
				CGDK_ASSERT(_buffer_size >= 0, throw std::invalid_argument("_buffer_size is invalid [0]"));

				CGDK_ASSERT(_buffer != nullptr, throw std::invalid_argument("_buffer is nullptr [1]"));

				auto ptr_begin = reinterpret_cast<char*>(this->data_);
				auto ptr_now = _find_crlf(ptr_begin, ptr_begin + this->size_);

				if (ptr_now == nullptr)
				{
					_dest = std::string_view();
					return;
				}

				size_type str_length = ptr_now - ptr_begin;

				if (str_length > (_buffer_size - 1)) str_length = (_buffer_size - 1);

				memcpy(_buffer, this->data_, str_length);

				*(_buffer + str_length) = 0;

				this->size_ -= static_cast<size_type>(ptr_now + 2 - ptr_begin);
				this->data_ = const_cast<char*>(ptr_now + 2);

				_dest = std::string_view(_buffer, str_length);
			}

			self_t				_extract_bytes(size_type _size, void* _buffer)
			{
				self_t _dest;
				this->_extract_bytes(_dest, _size, _buffer);
				return _dest;
			}
			void				_extract_bytes(self_t& _dest, size_type _size, void* _buffer)
			{
				CGDK_ASSERT(_buffer != nullptr, throw std::invalid_argument("_buffer is nullptr [0]"));

				CGDK_ASSERT(_size >= 0, throw std::invalid_argument("_size is invalid [1]"));

				_CGD_BUFFER_BOUND_CHECK(_size <= this->size_);

				_dest = self_t(this->data_, 0);

				if (_size == 0)
					return;

				memcpy(_buffer, this->data_, _size);

				_dest = self_t(this->data_, _size);

				this->data_ += _size;
				this->size_ -= _size;
			}

			template <class T>
			void _extract_general(T& _dest)
			{
				_CGD_BUFFER_BOUND_CHECK(sizeof(T) <= this->size_);

				// - memcpy : the source can be misaligned for T
				if constexpr (std::is_trivially_copyable_v<T>)
					memcpy(static_cast<void*>(&_dest), this->data_, sizeof(T));
				else
					_dest = *reinterpret_cast<_buffer_return_t<traits,T>*>(this->data_);

				this->data_ += sizeof(T);
				this->size_ -= sizeof(T);
			}
			template <class T>
			T&					_extract_general()
			{
				_CGD_BUFFER_BOUND_CHECK(sizeof(T) <= this->size_);

				T* p = reinterpret_cast<_buffer_return_t<traits,T>*>(this->data_);

				this->data_ += sizeof(T);
				this->size_ -= sizeof(T);

				return *p;
			}

			template <class T>
	constexpr std::enable_if_t<is_string_type<T>::value, std::basic_string_view<T>>
								_extract_string_view()
			{
				std::basic_string_view<T> dest;
				_extract_string_view(dest);
				return dest;
			}
			template <class T>
	constexpr std::enable_if_t<is_string_type<T>::value, void>
								_extract_string_view(std::basic_string_view<T>& _dest)
			{
				COUNT_T	str_length = this->_get_front_string_length<T>();

				if (str_length == COUNT_T(-1))
				{
					this->data_ += sizeof(COUNT_T);
					this->size_ -= sizeof(COUNT_T);
					_dest = std::basic_string_view<T>();
					return;
				}

				auto str_string = this->data<T>(sizeof(COUNT_T));

				auto size_data = static_cast<COUNT_T>(str_length * sizeof(T) + sizeof(COUNT_T));

				this->data_ += size_data;

				this->size_ -= size_data;

				_dest = std::basic_string_view<T>(str_string, static_cast<size_type>(str_length) - 1);
			}

			template <class T>
	constexpr std::enable_if_t<is_string_type<T>::value, std::basic_string_view<T>>
								_extract_text(T _wchar_terminal)
			{
				std::basic_string_view<T> dest;
				this->_extract_text<T>(dest, _wchar_terminal);
				return dest;
			}
			template <class T>
	constexpr std::enable_if_t<is_string_type<T>::value, void>
								_extract_text(std::basic_string_view<T>& _dest, T _wchar_terminal)
			{
				auto ptr_begin = reinterpret_cast<T*>(this->data_);
				auto ptr_end = reinterpret_cast<T*>(this->data_ + this->size_);

				// - char_traits<T>::find : memchr/wmemchr (vectorized by the C runtime)
				auto ptr_now = const_cast<T*>(std::char_traits<T>::find(ptr_begin, static_cast<std::size_t>(ptr_end - ptr_begin), _wchar_terminal));

				if (ptr_now == nullptr)
				{
					_dest = std::basic_string_view<T>();
					return;
				}

				this->data_ = reinterpret_cast<element_t*>(ptr_now + 1);
				this->size_ = (size_type)ptr_end - (size_type)(ptr_now + 1);

				_dest = std::basic_string_view<T>(ptr_begin, ptr_now - ptr_begin);
			}
			template <class T>
	constexpr std::enable_if_t<is_string_type<T>::value, std::basic_string_view<T>>
								_extract_text(T _wchar_terminal,  T _wchar_change)
			{
				std::basic_string_view<T> dest;
				this->_extract_text<T>(dest, _wchar_terminal, _wchar_change);
				return dest;
			}
			template <class T>
	constexpr std::enable_if_t<is_string_type<T>::value, void>
								_extract_text(std::basic_string_view<T>& _dest, T _wchar_terminal,  T _wchar_change)
			{
				auto ptr_begin = reinterpret_cast<T*>(this->data_);
				auto ptr_end = reinterpret_cast<T*>(this->data_ + this->size_);

				auto ptr_now = const_cast<T*>(std::char_traits<T>::find(ptr_begin, static_cast<std::size_t>(ptr_end - ptr_begin), _wchar_terminal));

				if (ptr_now == nullptr)
				{
					_dest = std::basic_string_view<T>();
					return;
				}

				this->data_ = reinterpret_cast<element_t*>(ptr_now + 1);
				this->size_ = reinterpret_cast<size_type>(ptr_end) - reinterpret_cast<size_type>(ptr_now + 1);

				*ptr_now = _wchar_change;

				_dest = std::basic_string_view<T>(ptr_begin, ptr_now - ptr_begin);
			}

			template <class T>
	constexpr std::enable_if_t<is_string_type<T>::value, std::basic_string_view<T>>
								_extract_text(size_type _length)
			{
				return this->_extract_bytes(_length * sizeof(T));
			}

			template <class T>
	constexpr std::enable_if_t<is_string_type<T>::value, void>
								_extract_text(std::basic_string_view<T>& _dest, size_type _length)
			{
				this->_extract_bytes(_dest, _length * sizeof(T));
			}

	// subtract) 
			template <class T>
	constexpr T&				_subtract_general()
			{
				static_assert(!std::is_pointer<T>::value, "must not be Pointer Type!!");

				if (this->size_ < sizeof(T))
					throw std::length_error("_buffer_view overflow [0]");

				this->size_ -= sizeof(T);

				return *reinterpret_cast<T*>(this->data_ + this->size_);
			}
	constexpr self_t			_subtract_bytes(size_type _length)
			{
				CGDK_ASSERT(_length >= 0, throw std::invalid_argument("_length is invalid [0]"));

				if (this->size_ < _length)
					throw std::length_error("_buffer_view Overflow!!");

				this->size_ -= _length;

				return self_t(this->data_ + this->size_, _length);
			}
	// front) 
	constexpr element_t*		_front(int64_t _offset) const
			{
				_CGD_BUFFER_BOUND_CHECK(_offset <= static_cast<int64_t>(this->size_));

				return this->data_ + _offset;
			}
			template <class T>
			peek_tr<T>			_front(int64_t& _offset) const { return PEEK_t<self_t, T>::_do_peek(*this, _offset);}
			template <class T>
			void				_front(T& _dest, int64_t& _offset) const { PEEK_t<self_t, T>::_do_peek(_dest, *this, _offset); }

			template <class T>
	constexpr T&				_front_general(int64_t& _offset) const
			{
				CGDK_ASSERT(_offset + sizeof(T) <= this->size_);

				_CGD_BUFFER_BOUND_CHECK(_offset + sizeof(T) <= this->size_);

				auto p = this->data<T>(_offset);

				_offset += static_cast<int64_t>(sizeof(T));

				return *p;
			}
			template <class T>
	constexpr void				_front_general(T& _dest, int64_t& _offset) const
			{
				CGDK_ASSERT(_offset + sizeof(T) <= this->size_);

				_CGD_BUFFER_BOUND_CHECK(_offset + sizeof(T) <= this->size_);

				if constexpr (std::is_trivially_copyable_v<T>)
					memcpy(static_cast<void*>(&_dest), this->data_ + _offset, sizeof(T));
				else
					_dest = *this->data<_buffer_return_t<traits, T>>(_offset);

				_offset += static_cast<int64_t>(sizeof(T));
			}

			template <class T = char>
	constexpr std::enable_if_t<is_string_type<T>::value, std::basic_string_view<T>>
								_front_text(T _terminal = 0, int64_t _offset = 0) const
			{
				return _buffer_view<ELEM_T>(*this + offset(_offset)). template _extract_text<T>(_terminal);
			}
			template <class T = char>
	constexpr std::enable_if_t<is_string_type<T>::value, void>
								_front_text(std::basic_string_view<T>& _dest, T _terminal = 0, int64_t _offset = 0) const
			{
				_buffer_view<ELEM_T>(*this + offset(_offset)).template _extract_text<T>(_dest, _terminal);
			}

			template <class T>
	constexpr std::enable_if_t<is_string_type<T>::value, std::basic_string_view<T>>
								_front_text_by_length(size_t _length, int64_t _offset) const
			{
				std::basic_string_view<T> dest;
				this->template _front_text_by_length<T>(dest, _length, _offset);
				return dest;
			}
			template <class T>
	constexpr std::enable_if_t<is_string_type<T>::value, void>
								_front_text_by_length(std::basic_string_view<T>& _dest, size_t _length, int64_t _offset) const
			{
				static_assert(!std::is_pointer<T>::value, "must no pointer type!");

				const size_t length = _length * sizeof(T);

				CGDK_ASSERT(_offset + length <= this->size_);

				_CGD_BUFFER_BOUND_CHECK(_offset + length <= this->size_);

				_dest = std::basic_string_view<T>(this->data<T>(_offset), _length);

				_offset += static_cast<int64_t>(length);
			}

			template <class T>
	constexpr T*				_front_string_pointer(int64_t& _offset) const
			{
				_CGD_BUFFER_BOUND_CHECK((_offset + sizeof(COUNT_T) + sizeof(T)) <= this->size_);

				if ((_offset + sizeof(COUNT_T)) > this->size_)
					throw std::out_of_range("string is too short!! [0]");

				const auto count_string = _read_unaligned<COUNT_T>(this->data_ + _offset);

				// - 0 and negative lengths are invalid (a negative COUNT_T converted to size_t makes the end position wrap around)
				if (count_string < 1)
					throw std::length_error("string is too short!! [1]");

				const auto length_string = static_cast<size_type>(count_string);

				auto pos_begin = _offset + sizeof(COUNT_T);

				_CGD_BUFFER_BOUND_CHECK(length_string <= (this->size_ - pos_begin) / sizeof(T));

				if (length_string > (this->size_ - pos_begin) / sizeof(T))
					throw std::out_of_range("string is to long!! [2]");

				auto pos_end = pos_begin + length_string * sizeof(T);

				_CGD_BUFFER_BOUND_CHECK(pos_end <= this->size_);

				if (pos_end > this->size_)
					throw std::out_of_range("string is to long!! [2]");

				if (_read_unaligned<T>(this->data_ + pos_end - sizeof(T)) != 0)
					throw std::out_of_range("Invalid string! [3]");

				_offset = static_cast<int64_t>(pos_end);

				return this->data<T>(pos_begin);
			}
			template <class T>
	constexpr std::enable_if_t<is_string_type<T>::value, std::basic_string<T>>
								_front_string(int64_t& _offset) const
			{
				std::basic_string<T> dest;
				this->template _front_string<T>(dest, _offset);
				return dest;
			}
			template <class T>
	constexpr std::enable_if_t<is_string_type<T>::value, void>
								_front_string(std::basic_string<T>& _dest, int64_t& _offset) const
			{
				_CGD_BUFFER_BOUND_CHECK((_offset + sizeof(COUNT_T) + sizeof(T)) <= this->size_);

				if ((_offset + sizeof(COUNT_T) + sizeof(T)) > this->size_)
					throw std::length_error("string is too short!! [0]");

				const auto count_string = _read_unaligned<COUNT_T>(this->data_ + _offset);

				// - 0 and negative lengths are invalid (a negative COUNT_T converted to size_t makes the end position wrap around)
				if (count_string < 1)
					throw std::length_error("string is too short!! [1]");

				const auto length_string = static_cast<size_type>(count_string);

				auto pos_begin = _offset + sizeof(COUNT_T);

				_CGD_BUFFER_BOUND_CHECK(length_string <= (this->size_ - pos_begin) / sizeof(T));

				if (length_string > (this->size_ - pos_begin) / sizeof(T))
					throw std::out_of_range("string is to long!! [2]");

				auto pos_end = pos_begin + length_string * sizeof(T);

				_CGD_BUFFER_BOUND_CHECK(pos_end <= this->size_);

				if (pos_end > this->size_)
					throw std::out_of_range("string is to long!! [2]");

				if (_read_unaligned<T>(this->data_ + pos_end - sizeof(T)) != 0)
					throw std::out_of_range("string is too short!! [3]");

				_offset = static_cast<int64_t>(pos_end);

				_dest = std::basic_string<T>(reinterpret_cast<T*>(this->data_ + pos_begin), length_string - 1);
			}
	constexpr std::string_view	_front_web(int64_t& _offset) const
			{
				std::string_view dest;
				this->_front_web(dest, _offset);
				return dest;
			}

	constexpr void _front_web(std::string_view& _dest, int64_t& _offset) const
			{
				const uint16_t terminal_compare = ('\n' << 8) | '\r';

				if (_offset > static_cast<int64_t>(this->size_ - 1)) throw std::out_of_range("_offset is Out of Range!! [0]");

				auto ptr_begin = (char*)(this->data_ + _offset);
				auto ptr_now = ptr_begin;
				auto ptr_end = (char*)(this->data_) + this->size_ - 1;	// - end of this view (not 'ptr_begin + size_')

				for (; ptr_now < ptr_end; ++ptr_now)
				{
					if (*(uint16_t*)ptr_now == terminal_compare)
					{
						_offset = static_cast<int64_t>(ptr_now + 2 - this->data_);

						_dest = std::string_view(ptr_begin, ptr_now - ptr_begin);

						return;
					}
				}

				_dest = std::string_view();
			}
			template <class T>
	constexpr std::enable_if_t<is_string_type<T>::value, std::basic_string_view<T>>
								_front_string_view(int64_t& _offset) const
			{
				std::basic_string_view<T> dest;
				this->_front_string_view<T>(dest, _offset);
				return dest;
			}

			template <class T>
	constexpr std::enable_if_t<is_string_type<T>::value, void>
								_front_string_view(std::basic_string_view<T>& _dest, int64_t& _offset) const
			{
				if (static_cast<uint64_t>(_offset + sizeof(COUNT_T) + sizeof(T)) > this->size_)
					throw std::length_error("string is too short!! [0]");

				const auto count_string = _read_unaligned<COUNT_T>(this->data_ + _offset);

				// - 0 and negative lengths are invalid (a negative COUNT_T converted to size_t makes the end position wrap around)
				if (count_string < 1)
					throw std::length_error("string is too short!! [1]");

				const auto length_string = static_cast<size_type>(count_string);

				auto pos_begin = _offset + sizeof(COUNT_T);

				_CGD_BUFFER_BOUND_CHECK(length_string <= (this->size_ - pos_begin) / sizeof(T));

				if (length_string > (this->size_ - pos_begin) / sizeof(T))
					throw std::out_of_range("string is to long!! [2]");

				auto pos_end = pos_begin + length_string * sizeof(T);

				_CGD_BUFFER_BOUND_CHECK(pos_end <= this->size_);

				if (pos_end > this->size_)
					throw std::out_of_range("string is to long!! [2]");

				if (_read_unaligned<T>(this->data_ + pos_end - sizeof(T)) != 0)
					throw std::out_of_range("string is too short!! [3]");

				_offset = static_cast<int64_t>(pos_end);

				_dest = std::basic_string_view<T>(reinterpret_cast<T*>(this->data_ + pos_begin), length_string - 1);
			}
			template<class T>
	constexpr T					_front_own_ptr_container_associative(int64_t& _offset) const
			{
				T dest;
				this->_front_own_ptr_container_associative<T>(dest, _offset);
				return dest;
			}
			template<class T>
	constexpr void				_front_own_ptr_container_associative(T& _dest, int64_t& _offset) const
			{
				auto offset = _offset;

				_dest.clear();

				auto size_data = this->_front_container_count(offset);

				if (size_data == COUNT_T(-1))
				{
					_offset = offset;
					return;
				}

				for (; size_data > 0; size_data--)
				{
					auto iter = _dest.emplace(serializer_peek<self_t, typename T::key_type>::_do_peek(*this, offset));

					serializer_peek<self_t, typename T::mapped_type>::_do_peek(_emplaced_mapped(iter), *this, offset);
				}

				_offset = offset;
			}

			template<class T>
	constexpr T					_front_object_ptr_container_associative(int64_t& _offset) const
			{
				T dest;
				this->_front_object_ptr_container_associative<T>(dest, _offset);
				return dest;
			}
			template<class T>
	constexpr void				_front_object_ptr_container_associative(T& _dest, int64_t& _offset) const
			{
				auto offset = _offset;

				_dest.clear();

				auto size_data = this->_front_container_count(offset);

				if (size_data == COUNT_T(-1))
				{
					_offset = offset;
					return;
				}

				for (; size_data > 0; size_data--)
				{
					auto iter = _dest.emplace(serializer_peek<self_t, typename T::key_type>::_do_peek(*this, offset));

					serializer_peek<self_t, typename T::mapped_type>::_do_peek(_emplaced_mapped(iter), *this, offset);
				}

				_offset = offset;
			}
			template<class T>
	constexpr T					_front_container_associative(int64_t& _offset) const
			{
				T dest;
				this->_front_container_associative<T>(dest, _offset);
				return dest;
			}
			template<class T>
	constexpr void				_front_container_associative(T& _dest, int64_t& _offset) const
			{
				if constexpr (is_flat_map_v<T>)
				{
					self_t temp = *this + CGDK::offset(_offset);
					temp._extract_flat_map(_dest);
					_offset = temp.data() - this->data_;
					return;
				}

				auto offset = _offset;

				_dest.clear();

				auto size_data = this->_front_container_count(offset);

				if (size_data == COUNT_T(-1))
				{
					_offset = offset;
					return;
				}

				for (; size_data > 0; size_data--)
				{
					auto iter = _dest.emplace_hint(_dest.end(), serializer_peek<self_t, typename T::key_type>::_do_peek(*this, offset), typename T::mapped_type());
					
					serializer_peek<self_t, typename T::mapped_type>::_do_peek(_emplaced_mapped(iter), *this, offset);
				}

				_offset = offset;
			}

			template<class T>
	constexpr T					_extract_own_ptr_container_associative()
			{
				T dest;
				this->_extract_own_ptr_container_associative<T>(dest);
				return dest;
			}
			template<class T>
	constexpr void				_extract_own_ptr_container_associative(T& _dest)
			{
				_dest.clear();

				_buffer_view<ELEM_T> buf_temp = *this;

				auto size_data = buf_temp._extract_count();

				if (size_data == COUNT_T(-1))
					return;

				for (; size_data > 0; size_data--)
				{
					auto iter = _dest.emplace_hint(_dest.end(), serializer_extract<self_t, typename T::key_type>::_do_extract(buf_temp), typename T::mapped_type());
					
					serializer_extract<self_t, typename T::mapped_type>::_do_extract(_emplaced_mapped(iter), buf_temp);
				}

				*this = buf_temp;
			}
			template<class T>
	constexpr T					_extract_object_ptr_container_associative()
			{
				T dest;
				this->_extract_object_ptr_container_associative<T>(dest);
				return dest;
			}
			template<class T>
	constexpr void				_extract_object_ptr_container_associative(T& _dest)
			{
				_dest.clear();

				auto size_data = this->_extract_count();

				if (size_data == COUNT_T(-1))
					return;

				for (; size_data > 0; size_data--)
				{
					auto iter = _dest.emplace_hint(_dest.end(), serializer_extract<self_t, typename T::key_type>::_do_extract(*this), typename T::mapped_type());

					serializer_extract<self_t, typename T::mapped_type>::_do_extract(_emplaced_mapped(iter), *this);
				}
			}

			template<class T>
	constexpr T					_extract_container_associative()
			{
				T dest;
				this->_extract_container_associative<T>(dest);
				return dest;
			}
			template<class T>
	constexpr void				_extract_container_associative(T& _dest)
			{
				if constexpr (is_flat_map_v<T>)
				{
					this->_extract_flat_map(_dest);
					return;
				}

				_dest.clear();

				auto size_data = this->_extract_count();

				if (size_data == COUNT_T(-1))
					return;

				for (; size_data > 0; size_data--)
				{
					auto iter = _dest.emplace_hint(_dest.end(), serializer_extract<self_t, typename T::key_type>::_do_extract(*this), typename T::mapped_type());

					serializer_extract<self_t, typename T::mapped_type>::_do_extract(_emplaced_mapped(iter), *this);
				}
			}

			template<class T, size_type X>
	constexpr std::array<T, X>	_extract_array()
			{
				std::array<T, X> dest;
				this->_extract_array<T, X>(dest);
				return dest;
			}
			template<class T, size_type X>
	constexpr void				_extract_array(std::array<T, X>& _dest)
			{
				_dest = std::array<T, X>();

				auto size_data = this->_extract_count();

				if (static_cast<size_type>(size_data) > X)
					throw std::length_error("overflow array size");

				for (COUNT_T i = 0; i < size_data; ++i)
					_extract<T>(_dest[i]);
			}

			template <class T>
	constexpr T					_extract_own_ptr_set()
			{
				T dest;
				this->_extract_own_ptr_set<T>(dest);
				return dest;
			}
			template <class T>
	constexpr void					_extract_own_ptr_set(T& _dest)
			{
				_dest.clear();

				auto size_data = this->_extract_count();

				if (size_data == COUNT_T(-1))
					return;

				for (; size_data > 0; size_data--)
					_dest.emplace(serializer_extract<self_t, typename T::value_type>::_do_extract(*this));
			}
			template <class T>
	constexpr T					_extract_object_ptr_set()
			{
				T dest;
				this->_extract_object_ptr_set<T>(dest);
				return dest;
			}
			template <class T>
	constexpr void				_extract_object_ptr_set(T& _dest)
			{
				_dest.clear();

				auto size_data = this->_extract_count();

				if (size_data == COUNT_T(-1))
					return;

				for (; size_data > 0; size_data--)
					_dest.emplace(serializer_extract<self_t, typename T::value_type>::_do_extract(*this));
			}
			template <class T>
	constexpr T					_extract_set()
			{
				T dest;
				_extract_set<T>(dest);
				return dest;
			}
			template <class T>
	constexpr void				_extract_set(T& _dest)
			{
				if constexpr (is_flat_set_v<T>)
				{
					this->_extract_flat_set(_dest);
					return;
				}

				_dest.clear();

				auto size_data = this->_extract_count();

				if (size_data == COUNT_T(-1))
					return;

				if constexpr (is_fixed_wire_v<typename T::value_type>)
				{
					if (size_data > 0 && this->_read_fixed_elements(_dest, size_data, reinterpret_cast<const char*>(this->data_), this->size_))
					{
						const auto size_bytes = static_cast<size_type>(size_data) * fixed_wire_size_v<typename T::value_type>;
						this->data_ += size_bytes;
						this->size_ -= size_bytes;
						return;
					}
				}

				for (; size_data > 0; size_data--)
					_dest.emplace(serializer_extract<self_t, typename T::value_type>::_do_extract(*this));
			}
			template <class T>
	constexpr T					_extract_container_own_ptr_list()
			{
				T dest;
				this->_extract_container_own_ptr_list<T>(dest);
				return dest;
			}
			template <class T>
	constexpr void				_extract_container_own_ptr_list(T& _dest)
			{
				_dest.clear();

				auto size_data = this->_extract_count();

				if (size_data == COUNT_T(-1))
					return;

				for (; size_data > 0; size_data--)
					_dest.emplace_back(serializer_extract<self_t, typename T::value_type>::_do_extract(*this));
			}
			template <class T>
	constexpr T					_extract_container_object_ptr_list()
			{
				T dest;
				this->_extract_container_object_ptr_list<T>(dest);
				return dest;
			}
			template <class T>
	constexpr void				_extract_container_object_ptr_list(T& _dest)
			{
				_dest.clear();

				auto size_data = this->_extract_count();

				if (size_data == COUNT_T(-1))
					return;

				for (; size_data > 0; size_data--)
					_dest.emplace_back(serializer_extract<self_t, typename T::value_type>::_do_extract(*this));
			}
			template <class T>
	constexpr T					_extract_container_list()
			{
				T dest;
				this->_extract_container_list<T>(dest);
				return dest;
			}
			template <class T>
	constexpr void				_extract_container_list(T& _dest)
			{
				_dest.clear();

				auto size_data = this->_extract_count();

				if (size_data == COUNT_T(-1))
					return;

				if constexpr (is_fixed_wire_v<typename T::value_type>)
				{
					if (size_data > 0 && this->_read_fixed_elements(_dest, size_data, reinterpret_cast<const char*>(this->data_), this->size_))
					{
						const auto size_bytes = static_cast<size_type>(size_data) * fixed_wire_size_v<typename T::value_type>;
						this->data_ += size_bytes;
						this->size_ -= size_bytes;
						return;
					}
				}

				for (; size_data > 0; size_data--)
					_dest.emplace_back(serializer_extract<self_t, typename T::value_type>::_do_extract(*this));
			}
			template <class T>
	constexpr T					_extract_container_own_ptr_array()
			{
				T dest;
				this->_extract_container_own_ptr_array<T>(dest);
				return dest;
			}
			template <class T>
	constexpr void				_extract_container_own_ptr_array(T& _dest)
			{
				_dest.clear();

				auto size_data = this->_extract_count();

				if (size_data == 0 || size_data == COUNT_T(-1))
					return;

				this->_check_container_count<typename T::value_type>(size_data, this->size_);

				_dest.reserve(size_data);

				for (; size_data > 0; size_data--)
					_dest.emplace_back(serializer_extract<self_t, typename T::value_type>::_do_extract(*this));
			}
			template <class T>
	constexpr T					_extract_container_object_ptr_array()
			{
				T dest;
				this->_extract_container_object_ptr_array<T>(dest);
				return dest;
			}
			template <class T>
	constexpr void				_extract_container_object_ptr_array(T& _dest)
			{
				_dest.clear();

				auto size_data = this->_extract_count();

				if (size_data == 0 || size_data == COUNT_T(-1))
					return;

				this->_check_container_count<typename T::value_type>(size_data, this->size_);

				_dest.reserve(size_data);

				for (; size_data > 0; size_data--)
					_dest.emplace_back(serializer_extract<self_t, typename T::value_type>::_do_extract(*this));
			}

			template <class T>
	constexpr std::enable_if_t<!is_memcopyable<typename T::value_type>::value, T>
								_extract_container_array()
			{
				T dest;
				this->_extract_container_array<T>(dest);
				return dest;
			}
			template <class T>
	constexpr std::enable_if_t<!is_memcopyable<typename T::value_type>::value, void>
								_extract_container_array(T& _dest)
			{
				_dest.clear();

				auto size_data = this->_extract_count();

				if (size_data == 0 || size_data == COUNT_T(-1))
					return;

				this->_check_container_count<typename T::value_type>(size_data, this->size_);

				if constexpr (is_fixed_wire_v<typename T::value_type>)
				{
					if (size_data > 0 && this->_read_fixed_elements(_dest, size_data, reinterpret_cast<const char*>(this->data_), this->size_))
					{
						const auto size_bytes = static_cast<size_type>(size_data) * fixed_wire_size_v<typename T::value_type>;
						this->data_ += size_bytes;
						this->size_ -= size_bytes;
						return;
					}
				}

				_dest.reserve(size_data);

				for (; size_data > 0; size_data--)
				{
					auto& iter = _dest.emplace_back();
					serializer_extract<self_t, typename T::value_type>::_do_extract(iter, *this);
				}
			}

			template <class T>
	constexpr std::enable_if_t<is_memcopyable<typename T::value_type>::value, T>
								_extract_container_array()
			{
				T dest;
				_extract_container_array<T>(dest);
				return dest;
			}
			template <class T>
	constexpr std::enable_if_t<is_memcopyable<typename T::value_type>::value, void>
								_extract_container_array(T& _dest)
			{
				_dest.clear();

				auto size_data = this->_extract_count();

				if (size_data == 0 || size_data == COUNT_T(-1))
					return;

				this->_check_container_count<typename T::value_type>(size_data, this->size_);

				// - checked above: size_data * sizeof(value_type) <= size_
				const auto size_bytes = static_cast<size_type>(size_data) * sizeof(typename T::value_type);

				_assign_memcopyable(_dest, this->data_, static_cast<std::size_t>(size_data));

				this->data_ += size_bytes;
				this->size_ -= size_bytes;
			}

			template <class T>
	constexpr std::enable_if_t<is_memcopyable<typename T::value_type>::value, T>
								_extract_container_span()
			{
				T dest;
				_extract_container_span<T>(dest);
				return dest;
			}
			template <class T>
	constexpr std::enable_if_t<is_memcopyable<typename T::value_type>::value, void>
								_extract_container_span(T& _dest)
			{
				_CGD_BUFFER_BOUND_CHECK(this->size_ >= sizeof(COUNT_T));

				auto count_data = _read_unaligned<COUNT_T>(this->data_);

				this->_check_container_count<typename T::value_type>(count_data, this->size_ - sizeof(COUNT_T));

				typename T::size_type size_data = static_cast<typename T::size_type>(count_data);

				auto size_bytes = sizeof(COUNT_T) + sizeof(typename T::value_type) * size_data;

				_CGD_BUFFER_BOUND_CHECK(this->size_ >= size_bytes);

				auto p = reinterpret_cast<typename T::value_type*>(this->data_ + sizeof(COUNT_T));

				_dest = T{p, size_data};

				this->data_ += size_bytes;
				this->size_ -= size_bytes;
			}

	constexpr self_t			_extract_buffer_view();
	constexpr void				_extract_buffer_view(_buffer_view<ELEM_T>& _dest);
			template<class BUFFER_T>
	constexpr _basic_buffer<BUFFER_T> _extract_basic_buffer();
			template<class BUFFER_T>
	constexpr _shared_buffer<BUFFER_T> _extract_shared_buffer();

			template <class T>
	constexpr T					_front_own_ptr_set(int64_t& _offset) const
			{
				T dest;
				this->_front_own_ptr_set<T>(dest, _offset);
				return dest;
			}
			template <class T>
	constexpr void				_front_own_ptr_set(T& _dest, int64_t& _offset) const
			{
				auto offset = _offset;

				_dest.clear();

				auto size_data = this->_front_container_count(offset);

				if (size_data == COUNT_T(-1))
				{
					_offset = offset;
					return;
				}

				for (; size_data > 0; size_data--)
					_dest.emplace(serializer_peek<self_t, typename T::value_type>::_do_peek(*this, offset));

				_offset = offset;
			}

			template <class T>
	constexpr T					_front_object_ptr_set(int64_t& _offset) const
			{
				T dest;
				_front_object_ptr_set<T>(dest, _offset);
				return dest;
			}
			template <class T>
	constexpr void				_front_object_ptr_set(T& _dest, int64_t& _offset) const
			{
				auto offset = _offset;

				_dest.clear();

				auto size_data = this->_front_container_count(offset);

				if (size_data == COUNT_T(-1))
				{
					_offset = offset;
					return;
				}

				for (; size_data > 0; size_data--)
					_dest.emplace(serializer_peek<self_t, typename T::value_type>::_do_peek(*this, offset));

				_offset = offset;
			}
			template <class T>
	constexpr T					_front_set(int64_t& _offset) const
			{
				T dest;
				_front_set<T>(dest, _offset);
				return dest;
			}
			template <class T>
	constexpr void					_front_set(T& _dest, int64_t& _offset) const
			{
				if constexpr (is_flat_set_v<T>)
				{
					self_t temp = *this + CGDK::offset(_offset);
					temp._extract_flat_set(_dest);
					_offset = temp.data() - this->data_;
					return;
				}

				auto offset = _offset;

				_dest.clear();

				auto size_data = this->_front_container_count(offset);

				if (size_data == COUNT_T(-1))
				{
					_offset = offset;
					return;
				}

				if constexpr (is_fixed_wire_v<typename T::value_type>)
				{
					if (size_data > 0 && this->_read_fixed_elements(_dest, size_data, reinterpret_cast<const char*>(this->data_) + offset, this->_get_size_remained(offset)))
					{
						_offset = offset + static_cast<int64_t>(static_cast<size_type>(size_data) * fixed_wire_size_v<typename T::value_type>);
						return;
					}
				}

				for (; size_data > 0; size_data--)
					_dest.emplace(serializer_peek<self_t, typename T::value_type>::_do_peek(*this, offset));

				_offset = offset;
			}
			template <class T>
	constexpr T					_front_container_own_ptr_list(int64_t& _offset) const
			{
				T dest;
				this->_front_container_own_ptr_list<T>(dest, _offset);
				return dest;
			}
			template <class T>
	constexpr void				_front_container_own_ptr_list(T& _dest, int64_t& _offset) const
			{
				auto offset = _offset;

				_dest.clear();

				auto size_data = this->_front_container_count(offset);

				if (size_data == COUNT_T(-1))
				{
					_offset = offset;
					return;
				}

				for (; size_data > 0; size_data--)
					_dest.emplace_back(serializer_peek<self_t, typename T::value_type>::_do_peek(*this, offset));

				_offset = offset;
			}
			template <class T>
	constexpr T					_front_container_object_ptr_list(int64_t& _offset) const
			{
				T dest;
				this->_front_container_object_ptr_list<T>(dest, _offset);
				return dest;
			}
			template <class T>
	constexpr void				_front_container_object_ptr_list(T& _dest, int64_t& _offset) const
			{
				auto offset = _offset;

				_dest.clear();

				auto size_data = this->_front_container_count(offset);

				if (size_data == COUNT_T(-1))
				{
					_offset = offset;
					return;
				}

				for (; size_data > 0; size_data--)
					_dest.emplace_back(serializer_peek<self_t, typename T::value_type>::_do_peek(*this, offset));

				_offset = offset;
			}
			template <class T>
	constexpr T					_front_container_list(int64_t& _offset) const
			{
				T dest;
				this->_front_container_list<T>(dest, _offset);
				return dest;
			}
			template <class T>
	constexpr void				_front_container_list(T& _dest, int64_t& _offset) const
			{
				auto offset = _offset;

				_dest.clear();

				auto size_data = this->_front_container_count(offset);

				if (size_data == COUNT_T(-1))
				{
					_offset = offset;
					return;
				}

				if constexpr (is_fixed_wire_v<typename T::value_type>)
				{
					if (size_data > 0 && this->_read_fixed_elements(_dest, size_data, reinterpret_cast<const char*>(this->data_) + offset, this->_get_size_remained(offset)))
					{
						_offset = offset + static_cast<int64_t>(static_cast<size_type>(size_data) * fixed_wire_size_v<typename T::value_type>);
						return;
					}
				}

				for (; size_data > 0; size_data--)
					_dest.emplace_back(serializer_peek<self_t, typename T::value_type>::_do_peek(*this, offset));

				_offset = offset;
			}
			template <class T>
	constexpr T					_front_own_ptr_vector(int64_t& _offset) const
			{
				T dest;
				this->_front_own_ptr_vector<T>(dest, _offset);
				return dest;
			}
			template <class T>
	constexpr void				_front_own_ptr_vector(T& _dest, int64_t& _offset) const
			{
				auto offset = _offset;

				_dest.clear();

				auto size_data = this->_front_container_count(offset);

				if (size_data == COUNT_T(-1))
				{
					_offset = offset;
					return;
				}

				this->_check_container_count<typename T::value_type>(size_data, this->_get_size_remained(offset));

				_dest.reserve(size_data);

				for (; size_data > 0; size_data--)
					_dest.emplace_back(serializer_peek<self_t, typename T::value_type>::_do_peek(*this, offset));

				_offset = offset;
			}
			template <class T>
	constexpr T					_front_object_ptr_vector(int64_t& _offset) const
			{
				T dest;
				this->_front_object_ptr_vector<T>(dest, _offset);
				return dest;
			}
			template <class T>
	constexpr void				_front_object_ptr_vector(T& _dest, int64_t& _offset) const
			{
				auto offset = _offset;

				_dest.clear();

				auto size_data = this->_front_container_count(offset);

				if (size_data == COUNT_T(-1))
				{
					_offset = offset;
					return;
				}

				this->_check_container_count<typename T::value_type>(size_data, this->_get_size_remained(offset));

				_dest.reserve(size_data);

				for (; size_data > 0; size_data--)
					_dest.emplace_back(serializer_peek<self_t, typename T::value_type>::_do_peek(*this, offset));

				_offset = offset;
			}

			template <class T>
	constexpr std::enable_if_t<!is_memcopyable<typename T::value_type>::value, T>
								_front_container_array(int64_t& _offset) const
			{
				T dest;
				this->_front_container_array<T>(dest, _offset);
				return dest;
			}
			template <class T>
	constexpr std::enable_if_t<!is_memcopyable<typename T::value_type>::value, void>
								_front_container_array(T& _dest, int64_t& _offset) const
			{
				auto offset = _offset;

				_dest.clear();

				auto size_data = this->_front_container_count(offset);

				if (size_data == COUNT_T(-1))
				{
					_offset = offset;
					return;
				}

				this->_check_container_count<typename T::value_type>(size_data, this->_get_size_remained(offset));

				if constexpr (is_fixed_wire_v<typename T::value_type>)
				{
					if (size_data > 0 && this->_read_fixed_elements(_dest, size_data, reinterpret_cast<const char*>(this->data_) + offset, this->_get_size_remained(offset)))
					{
						_offset = offset + static_cast<int64_t>(static_cast<size_type>(size_data) * fixed_wire_size_v<typename T::value_type>);
						return;
					}
				}

				_dest.reserve(size_data);

				for (; size_data > 0; size_data--)
				{
					auto& iter = _dest.emplace_back();

					serializer_peek<self_t, typename T::value_type>::_do_peek(iter, *this, offset);
				}

				_offset = offset;
			}


			template <class T>
	constexpr std::enable_if_t<is_memcopyable<typename T::value_type>::value, T>
								_front_container_array(int64_t& _offset) const
			{
				T dest;
				this->_front_container_array<T>(dest, _offset);
				return dest;
			}
			template <class T>
	constexpr std::enable_if_t<is_memcopyable<typename T::value_type>::value, void>
								_front_container_array(T& _dest, int64_t& _offset) const
			{
				auto offset = _offset;

				_dest.clear();

				auto size_data = this->_front_container_count(offset);

				if (size_data == COUNT_T(-1))
				{
					_offset = offset;
					return;
				}

				this->_check_container_count<typename T::value_type>(size_data, this->_get_size_remained(offset));

				_assign_memcopyable(_dest, this->data_ + offset, static_cast<std::size_t>(size_data));

				_offset = offset + size_data * sizeof(typename T::value_type);
			}

	// back)
	constexpr element_t*		_back(int64_t _offset) const
			{
				_CGD_BUFFER_BOUND_CHECK(_offset <= static_cast<int64_t>(this->size_));

				return this->data_ + this->size_ + _offset;
			}
			template <class T>
			peek_tr<T>			_back(int64_t& _offset) const { int64_t _temp = this->size_ + _offset; return PEEK_t<self_t,T>::_do_peek(*this, _temp);}
			template <class T>
	constexpr T&				_back_general(int64_t& _offset) const
			{
				static_assert(!std::is_pointer<T>::value, "must not be Pointer Type!!");

				_CGD_BUFFER_BOUND_CHECK(_offset + sizeof(T) <= this->size_);

				auto p = reinterpret_cast<T*>(this->data_ + this->size_ + _offset);

				_offset += static_cast<int64_t>(sizeof(T));

				return *p;
			}

	// begin)
	constexpr self_t			_begin(int64_t _offset = 0) const
			{
				_CGD_BUFFER_BOUND_CHECK(_offset <= static_cast<int64_t>(this->size_));

				return self_t(this->data_ + _offset, static_cast<size_type>((_offset < static_cast<int64_t>(this->size_)) ? this->size_ - _offset : 0));
			}
	constexpr self_t			_end(int64_t _offset = 0) const
			{
				_CGD_BUFFER_BOUND_CHECK(_offset <= static_cast<int64_t>(this->size_));

				return self_t(this->data_ + this->size_ + _offset, static_cast<size_type>((_offset <= 0ll) ? (-_offset) : 0ll));
			}

	// etc)
			template <class T>
	constexpr COUNT_T			_get_front_string_length()
			{
				if (sizeof(COUNT_T) > this->size_)
					throw std::length_error("_buffer_view is too short [0]");

				auto length_string = _read_unaligned<COUNT_T>(this->data_);

				if (length_string == COUNT_T(-1)) return COUNT_T(-1);

				// - 0 and negative lengths (other than the null marker -1) are invalid.
				//   (a negative COUNT_T converted to size_t makes 'length * sizeof(T)' wrap around)
				if (length_string < 1)
					throw std::length_error("string is too short!! [1]");

				_CGD_BUFFER_BOUND_CHECK(static_cast<size_type>(length_string) <= (this->size_ - sizeof(COUNT_T)) / sizeof(T));

				if (static_cast<size_type>(length_string) > (this->size_ - sizeof(COUNT_T)) / sizeof(T))
					throw std::length_error("string is too short!! [2]");

				auto size_string = static_cast<size_type>(length_string) * sizeof(T);

				auto size_data = sizeof(COUNT_T) + size_string;

				_CGD_BUFFER_BOUND_CHECK(size_data <= this->size_);

				if (size_data > this->size_)
					throw std::length_error("string is too short!! [2]");

				if (_read_unaligned<T>(this->data_ + size_data - sizeof(T)) != 0)
					throw std::length_error("it's invalid string! [3]");

				return length_string;
			}
			// - each element needs at least sizeof(T) bytes (memcopyable) or 1 byte (others),
			//   so a count larger than that can't be valid. checked before reserve()/resize()
			//   to keep a forged count from allocating huge memory.
			template <class T>
	constexpr void				_check_container_count(COUNT_T _count, size_type _size_remained) const
			{
				constexpr size_type size_element_min = is_memcopyable<T>::value ? sizeof(T) : 1;

				if (_count < 0 || static_cast<size_type>(_count) > _size_remained / size_element_min)
					throw std::length_error("container count is too large!! [0]");
			}
	constexpr size_type			_get_size_remained(int64_t _offset) const
			{
				if (_offset < 0 || static_cast<uint64_t>(_offset) > this->size_)
					throw std::length_error("_offset is out of range!! [0]");

				return this->size_ - static_cast<size_type>(_offset);
			}
			// - reads the count of a container at _offset and moves _offset after it.
			//   bound checked same as the count read by '_extract_count()'
	constexpr COUNT_T			_front_container_count(int64_t& _offset) const
			{
				_CGD_BUFFER_BOUND_CHECK(_offset >= 0 && static_cast<uint64_t>(_offset) <= this->size_ && sizeof(COUNT_T) <= this->size_ - static_cast<size_type>(_offset));

				auto count = _read_unaligned<COUNT_T>(this->data_ + _offset);

				_offset += static_cast<int64_t>(sizeof(COUNT_T));

				return count;
			}
			// - C++23 flat containers (flat_map, flat_multimap, flat_set, flat_multiset)
			//   1) the elements are read into the underlying containers (reserved after the count check)
			//   2) adopted as they are with std::sorted_unique/std::sorted_equivalent if they are in order
			//      (the order std::map/std::set write them)
			//   3) otherwise inserted one by one with the same result as std::map/std::set
			//      (map : the last value of a duplicated key wins, set : the first one is kept, multi : the order is kept)
			template <class E>
	static constexpr std::size_t	_get_wire_size_min() noexcept { if constexpr (is_fixed_wire_v<E>) return (fixed_wire_size_v<E> != 0) ? fixed_wire_size_v<E> : 1; else return 1; }

			template <class C>
	static constexpr void		_reserve_if_possible(C& _container, std::size_t _count)
			{
				if constexpr (requires { _container.reserve(_count); })
					_container.reserve(_count);
			}
			template <class T, class C>
	static constexpr bool		_is_flat_sorted(const C& _keys, const typename T::key_compare& _comp, bool _multi)
			{
				const std::size_t count = _keys.size();

				for (std::size_t i = 1; i < count; ++i)
				{
					if (_multi ? _comp(_keys[i], _keys[i - 1]) : !_comp(_keys[i - 1], _keys[i]))
						return false;
				}

				return true;
			}

			template <class T>
	constexpr void				_extract_flat_map(T& _dest)
			{
				using K = typename T::key_type;
				using V = typename T::mapped_type;

				_dest.clear();

				auto size_data = this->_extract_count();

				if (size_data <= 0)	// - (-1 : null, other negative counts : empty as std::map)
					return;

				constexpr std::size_t size_element_min = _get_wire_size_min<K>() + _get_wire_size_min<V>();

				if (static_cast<size_type>(size_data) > this->size_ / size_element_min)
					throw std::length_error("container count is too large!! [0]");

				typename T::key_container_type keys;
				typename T::mapped_container_type values;
				_reserve_if_possible(keys, static_cast<std::size_t>(size_data));
				_reserve_if_possible(values, static_cast<std::size_t>(size_data));

				bool read = false;

				// - fixed size key and value : one bound check
				if constexpr (is_fixed_wire_v<K> && is_fixed_wire_v<V>)
				{
					constexpr std::size_t size_element = fixed_wire_size_v<K> + fixed_wire_size_v<V>;

					_CGD_BUFFER_BOUND_CHECK(static_cast<size_type>(size_data) <= this->size_ / size_element);

					const char* pos = reinterpret_cast<const char*>(this->data_);

					read = true;

					for (COUNT_T i = 0; i < size_data; ++i)
					{
						K key{};
						V value{};

						if (!_read_fixed_wire<K>(key, pos) || !_read_fixed_wire<V>(value, pos))
						{
							read = false;
							keys.clear();
							values.clear();
							break;
						}

						keys.push_back(std::move(key));
						values.push_back(std::move(value));
					}

					if (read)
					{
						const auto size_bytes = static_cast<size_type>(size_data) * size_element;
						this->data_ += size_bytes;
						this->size_ -= size_bytes;
					}
				}

				if (!read)
				{
					for (COUNT_T i = 0; i < size_data; ++i)
					{
						keys.push_back(serializer_extract<self_t, K>::_do_extract(*this));

						V value{};
						serializer_extract<self_t, V>::_do_extract(value, *this);
						values.push_back(std::move(value));
					}
				}

				const auto comp = _dest.key_comp();

			#if defined(__cpp_lib_flat_map)
				if (_is_flat_sorted<T>(keys, comp, is_flat_map_tag<T>::multi))
				{
					if constexpr (is_flat_map_tag<T>::multi)
						_dest = T(std::sorted_equivalent, std::move(keys), std::move(values), comp);
					else
						_dest = T(std::sorted_unique, std::move(keys), std::move(values), comp);

					return;
				}
			#endif

				const std::size_t count = keys.size();

				for (std::size_t i = 0; i < count; ++i)
				{
					if constexpr (is_flat_map_tag<T>::multi)
						_dest.emplace(std::move(keys[i]), std::move(values[i]));
					else
						_dest.insert_or_assign(std::move(keys[i]), std::move(values[i]));
				}
			}

			template <class T>
	constexpr void				_extract_flat_set(T& _dest)
			{
				using K = typename T::key_type;

				_dest.clear();

				auto size_data = this->_extract_count();

				if (size_data <= 0)
					return;

				if (static_cast<size_type>(size_data) > this->size_ / _get_wire_size_min<K>())
					throw std::length_error("container count is too large!! [0]");

				typename T::container_type keys;
				_reserve_if_possible(keys, static_cast<std::size_t>(size_data));

				bool read = false;

				if constexpr (is_fixed_wire_v<K>)
				{
					constexpr std::size_t size_element = fixed_wire_size_v<K>;

					if constexpr (size_element != 0)
					{
						_CGD_BUFFER_BOUND_CHECK(static_cast<size_type>(size_data) <= this->size_ / size_element);
					}

					const char* pos = reinterpret_cast<const char*>(this->data_);

					read = true;

					for (COUNT_T i = 0; i < size_data; ++i)
					{
						K key{};

						if (!_read_fixed_wire<K>(key, pos))
						{
							read = false;
							keys.clear();
							break;
						}

						keys.push_back(std::move(key));
					}

					if (read)
					{
						const auto size_bytes = static_cast<size_type>(size_data) * size_element;
						this->data_ += size_bytes;
						this->size_ -= size_bytes;
					}
				}

				if (!read)
				{
					for (COUNT_T i = 0; i < size_data; ++i)
						keys.push_back(serializer_extract<self_t, K>::_do_extract(*this));
				}

				const auto comp = _dest.key_comp();

			#if defined(__cpp_lib_flat_set)
				if (_is_flat_sorted<T>(keys, comp, is_flat_set_tag<T>::multi))
				{
					if constexpr (is_flat_set_tag<T>::multi)
						_dest = T(std::sorted_equivalent, std::move(keys), comp);
					else
						_dest = T(std::sorted_unique, std::move(keys), comp);

					return;
				}
			#endif

				const std::size_t count = keys.size();

				for (std::size_t i = 0; i < count; ++i)
					_dest.emplace(std::move(keys[i]));
			}
			// - reads the count of a container and moves the front (same as '_extract<COUNT_T>()' by value)
	constexpr COUNT_T			_extract_count()
			{
				_CGD_BUFFER_BOUND_CHECK(sizeof(COUNT_T) <= this->size_);

				auto count = _read_unaligned<COUNT_T>(this->data_);

				this->data_ += sizeof(COUNT_T);
				this->size_ -= sizeof(COUNT_T);

				return count;
			}
			// - reads _count elements of fixed size (fixed_wire_info<V>) from _source into _dest
			//   one bound check for all the elements ('_count * size' <= _size_remained)
			//   returns false if the fast path can't read them (_dest is cleared, the caller reads them one by one)
			template <class T>
	constexpr bool				_read_fixed_elements(T& _dest, COUNT_T _count, const char* _source, size_type _size_remained) const
			{
				using V = typename T::value_type;

				constexpr std::size_t size_element = fixed_wire_size_v<V>;

				if constexpr (size_element != 0)
				{
					_CGD_BUFFER_BOUND_CHECK(_count >= 0 && static_cast<size_type>(_count) <= _size_remained / size_element);
				}

				if constexpr (requires { _dest.resize(std::size_t()); _dest.data(); } && !std::is_same_v<V, bool>)
				{
					_dest.resize(static_cast<std::size_t>(_count));

					auto* ptr = _dest.data();

					for (COUNT_T i = 0; i < _count; ++i)
					{
						if (!_read_fixed_wire<V>(ptr[i], _source))
						{
							_dest.clear();
							return false;
						}
					}
				}
				else
				{
					for (COUNT_T i = 0; i < _count; ++i)
					{
						// - (list, deque : read into the new element. faster than a temporary on GCC -O3)
						if constexpr (requires { _dest.emplace_back(); _dest.back(); })
						{
							_dest.emplace_back();

							if (!_read_fixed_wire<V>(_dest.back(), _source))
							{
								_dest.clear();
								return false;
							}
						}
						else
						{
							V value{};

							if (!_read_fixed_wire<V>(value, _source))
							{
								_dest.clear();
								return false;
							}

							_dest.emplace(std::move(value));
						}
					}
				}

				return true;
			}
			template <class T>
			void				_copy_buffer(int64_t _offset, buffer_base<T> _dest) const
			{
				CGDK_ASSERT(_dest.data_ != nullptr, throw std::invalid_argument("_dest.data_ is nullptr [0]"));

				CGDK_ASSERT(_dest.size_ >= 0, throw std::invalid_argument("_dest.size_ is invalid [1]"));

				_CGD_BUFFER_BOUND_CHECK((_offset + _dest.size_) <= this->size_);

				memcpy(_dest.data_, this->data_ + _offset, _dest.size_);
			}
};

template <class T>
constexpr _buffer_view<T> operator ^ (const _buffer_view<T>& _lhs, std::size_t _size) noexcept
{
	return _buffer_view<T> { _lhs.data(), _size };
}

template <class T>
constexpr _buffer_view<T> to_buffer_view(std::basic_string_view<T> _string)
{
	return _buffer_view<T>(const_cast<T*>(_string.data()), _string.size() );
}

template <class T, std::size_t N>
constexpr _buffer_view<T> to_buffer_view(T(&_memory)[N])
{
	return _buffer_view<T>{ typename _buffer_view<T>::base_t{ N, _memory }};	// - buffer_base is { size_, data_ }
}

template <class T, std::size_t N>
constexpr _buffer_view<T> to_buffer_view(T(&_memory)[N], std::size_t _size)
{
	return _buffer_view<T>{ typename _buffer_view<T>::base_t{ _size, _memory }};
}


}

#include "cgdk/buffers/_buffer_view.inl"
