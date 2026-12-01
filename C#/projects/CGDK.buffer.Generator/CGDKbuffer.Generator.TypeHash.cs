//*****************************************************************************
//*                                                                           *
//*                                CGDK.buffer                                *
//*                                                                           *
//*  This Program is programmed by Cho SangHyun. sangducks@cgcii.co.kr        *
//*                                                                           *
//*                    (C) 2008 CGLabs All right reserved.                    *
//*                          http://www.CGCII.co.kr                           *
//*                                                                           *
//*****************************************************************************
using Microsoft.CodeAnalysis;
using System.Collections.Generic;
using System.Linq;

namespace CGDK.BufferGenerator.Generator;

//------------------------------------------------------------------
//
//  TypeHashCalculator
//
//  - 컴파일 시간에 직렬화 형식의 hash(C++ CGDK::get_type_hash_of<T, uint64_t>())를 계산한다.
//  - 실행 시간의 CGDK.BufferSerializer.TypeHash와 같은 규칙, 같은 순서여야 한다.
//  - 컴파일 시간에 알 수 없는 형(다른 assembly의 사용자 struct/class, 지원하지 않는 형 등)이 포함되면
//    false를 리턴하며 이때는 실행 시간의 TypeHash가 계산한다.
//
//------------------------------------------------------------------
public partial class CGDKbufferGenerator
{
	private sealed class TypeHashCalculator
	{
		public TypeHashCalculator(Compilation _compilation, IEnumerable<OBJECT_INFO> _generated)
		{
			compilation = _compilation;
			foreach (var iter in _generated)
			{
				if (iter.symbol != null)
					dictionary_generated[iter.symbol] = iter;
			}
		}

		public bool TryGetHash64(ITypeSymbol _type, out ulong _hash)
		{
			if (TryHash(_type, new List<ITypeSymbol>(), out var hash) == false)
			{
				_hash = 0;
				return false;
			}

			_hash = Finalize(hash);
			return true;
		}

		private bool TryHash(ITypeSymbol _type, List<ITypeSymbol> _stack, out ulong _hash)
		{
			// 1) recursion (only struct/class, containers are hashed again with their elements)
			//    - class  : C++ T*, object_ptr<T>, std::shared_ptr<T> -> mix(NULLABLE, mix(RECURSION, index))
			//    - struct : C++ T in a container (std::vector<T>)  -> mix(RECURSION, index)
			var index = _stack.FindIndex(x => SymbolEqualityComparer.Default.Equals(x, _type));
			if (index >= 0 && IsRecursionTarget(_type))
			{
				var hash_recursion = Mix(FNV_OFFSET, KIND_RECURSION, (ulong)index);
				_hash = _type.IsValueType ? hash_recursion : Mix(FNV_OFFSET, KIND_NULLABLE, hash_recursion);
				return true;
			}

			// 2) push
			_stack.Add(_type);

			try
			{
				return TryHashRule(_type, _stack, out _hash);
			}
			finally
			{
				// 3) pop
				_stack.RemoveAt(_stack.Count - 1);
			}
		}

		private bool TryHashRule(ITypeSymbol _type, List<ITypeSymbol> _stack, out ulong _hash)
		{
			_hash = 0;

			// 1) generated serializer
			if (dictionary_generated.TryGetValue(_type, out var info_generated))
				return TryHashMembers(info_generated.is_class ? KIND_OBJECT : KIND_STRUCT, info_generated.list_member_node_info.Select(x => x.type_symbol), _stack, out _hash);

			// 2) enum
			if (_type.TypeKind == TypeKind.Enum)
			{
				var type_underlying = (_type as INamedTypeSymbol)?.EnumUnderlyingType;
				if (type_underlying == null || TryHash(type_underlying, _stack, out var hash_underlying) == false)
					return false;

				_hash = Mix(FNV_OFFSET, KIND_ENUM, hash_underlying);
				return true;
			}

			// 3) primitive, string
			switch (_type.SpecialType)
			{
			case SpecialType.System_Boolean:	_hash = Mix(FNV_OFFSET, KIND_BOOL); return true;
			case SpecialType.System_Char:		_hash = Mix(FNV_OFFSET, KIND_CHAR, 2); return true;
			case SpecialType.System_SByte:		_hash = Mix(FNV_OFFSET, KIND_INT, 1); return true;
			case SpecialType.System_Byte:		_hash = Mix(FNV_OFFSET, KIND_UINT, 1); return true;
			case SpecialType.System_Int16:		_hash = Mix(FNV_OFFSET, KIND_INT, 2); return true;
			case SpecialType.System_UInt16:		_hash = Mix(FNV_OFFSET, KIND_UINT, 2); return true;
			case SpecialType.System_Int32:		_hash = Mix(FNV_OFFSET, KIND_INT, 4); return true;
			case SpecialType.System_UInt32:		_hash = Mix(FNV_OFFSET, KIND_UINT, 4); return true;
			case SpecialType.System_Int64:		_hash = Mix(FNV_OFFSET, KIND_INT, 8); return true;
			case SpecialType.System_UInt64:		_hash = Mix(FNV_OFFSET, KIND_UINT, 8); return true;
			case SpecialType.System_Single:		_hash = Mix(FNV_OFFSET, KIND_FLOAT, 4); return true;
			case SpecialType.System_Double:		_hash = Mix(FNV_OFFSET, KIND_FLOAT, 8); return true;
			case SpecialType.System_String:		_hash = Mix(FNV_OFFSET, KIND_STRING, 2); return true;
			case SpecialType.System_DateTime:	_hash = Mix(FNV_OFFSET, KIND_RAW, 8); return true;
			case SpecialType.System_Object:		return false;
			default:							break;
			}

			// 4) buffer
			if (_type.TypeKind == TypeKind.Struct && _type.Name == "buffer" && GetNamespace(_type) == "CGDK")
			{
				_hash = Mix(FNV_OFFSET, KIND_BUFFER);
				return true;
			}

			// 5) raw (System.Numerics)
			var size_raw = GetRawSize(_type);
			if (size_raw != 0)
			{
				_hash = Mix(FNV_OFFSET, KIND_RAW, size_raw);
				return true;
			}

			// 6) array (COUNT + elements)
			if (_type is IArrayTypeSymbol type_array)
			{
				if (type_array.Rank != 1 || TryHash(type_array.ElementType, _stack, out var hash_element) == false)
					return false;

				_hash = Mix(FNV_OFFSET, KIND_SEQUENCE, hash_element);
				return true;
			}

			// 7) dictionary (COUNT + key/value)
			if (Implements(_type, "System.Collections.IDictionary") || IsGenericInterfaceOf(_type, interfaces_map))
			{
				var args = GetGenericInterfaceArguments(_type, interfaces_map);
				if (args == null || TryHash(args[0], _stack, out var hash_key) == false || TryHash(args[1], _stack, out var hash_value) == false)
					return false;

				_hash = Mix(FNV_OFFSET, KIND_MAP, hash_key, hash_value);
				return true;
			}

			// 8) list, set (COUNT + elements)
			if (Implements(_type, "System.Collections.IList") || IsGenericInterfaceOf(_type, interfaces_sequence) || GetGenericInterfaceArguments(_type, interfaces_set) != null)
			{
				var args = GetGenericInterfaceArguments(_type, interfaces_sequence);
				if (args == null || TryHash(args[0], _stack, out var hash_element) == false)
					return false;

				_hash = Mix(FNV_OFFSET, KIND_SEQUENCE, hash_element);
				return true;
			}

			// check) only the types of this compilation (the serializers of the other assemblies are unknown)
			if (SymbolEqualityComparer.Default.Equals(_type.ContainingAssembly, compilation.Assembly) == false)
				return false;

			// 9) struct - same as the reflection struct serializer (public instance fields without [Field(false)])
			if (_type.TypeKind == TypeKind.Struct)
			{
				var members = _type.GetMembers().OfType<IFieldSymbol>()
					.Where(x => x.IsStatic == false && x.IsImplicitlyDeclared == false && x.DeclaredAccessibility == Accessibility.Public && GetFieldAttribute(x) != false)
					.Select(x => x.Type);

				return TryHashMembers(KIND_STRUCT, members, _stack, out _hash);
			}

			// 10) class - same as the reflection class serializer (base class first, [Field(true)] fields)
			if (_type.TypeKind == TypeKind.Class && IsSerializable(_type))
			{
				var members = new List<ITypeSymbol>();
				if (GetClassMembers(_type, members) == false)
					return false;

				return TryHashMembers(KIND_OBJECT, members, _stack, out _hash);
			}

			// 11) not supported
			return false;
		}

		private bool IsRecursionTarget(ITypeSymbol _type)
		{
			if (dictionary_generated.ContainsKey(_type))
				return true;
			if (_type is IArrayTypeSymbol
			 || Implements(_type, "System.Collections.IDictionary") || IsGenericInterfaceOf(_type, interfaces_map)
			 || Implements(_type, "System.Collections.IList") || IsGenericInterfaceOf(_type, interfaces_sequence) || GetGenericInterfaceArguments(_type, interfaces_set) != null)
				return false;
			return true;
		}

		private bool TryHashMembers(ulong _kind, IEnumerable<ITypeSymbol> _members, List<ITypeSymbol> _stack, out ulong _hash)
		{
			_hash = Mix(FNV_OFFSET, _kind);
			ulong count = 0;
			foreach (var iter in _members)
			{
				if (iter == null || TryHash(iter, _stack, out var hash_member) == false)
					return false;

				_hash = Mix(_hash, hash_member);
				++count;
			}
			_hash = Mix(_hash, count);
			return true;
		}

		private bool GetClassMembers(ITypeSymbol _type, List<ITypeSymbol> _members)
		{
			// check) all classes must be of this compilation and [CGDK.Attribute.Serializable]
			if (SymbolEqualityComparer.Default.Equals(_type.ContainingAssembly, compilation.Assembly) == false || IsSerializable(_type) == false)
				return false;

			// 1) base class first
			if (_type.BaseType != null && _type.BaseType.SpecialType != SpecialType.System_Object)
			{
				if (GetClassMembers(_type.BaseType, _members) == false)
					return false;
			}

			// 2) [CGDK.Attribute.Field] fields (the reflection serializer throws for non-public or static ones)
			foreach (var iter in _type.GetMembers().OfType<IFieldSymbol>().Where(x => x.IsImplicitlyDeclared == false && GetFieldAttribute(x) == true))
			{
				if (iter.IsStatic || iter.DeclaredAccessibility != Accessibility.Public)
					return false;

				_members.Add(iter.Type);
			}

			return true;
		}

		private static bool IsSerializable(ITypeSymbol _type)
		{
			// - [CGDK.Attribute.Serializable] (Inherited = true)
			for (var iter = _type; iter != null; iter = iter.BaseType)
			{
				if (iter.GetAttributes().Any(x => x.AttributeClass?.ToDisplayString() == "CGDK.Attribute.Serializable"))
					return true;
			}
			return false;
		}

		// - [CGDK.Attribute.Field(value)] -> value, no attribute -> null
		private static bool? GetFieldAttribute(ISymbol _member)
		{
			foreach (var iter in _member.GetAttributes())
			{
				if (iter.AttributeClass?.ToDisplayString() != "CGDK.Attribute.Field")
					continue;

				if (iter.ConstructorArguments.Length > 0 && iter.ConstructorArguments[0].Value is bool value)
					return value;

				return true;
			}
			return null;
		}

		private static string GetNamespace(ITypeSymbol _type)
		{
			return _type.ContainingNamespace?.ToDisplayString() ?? "";
		}

		private static ulong GetRawSize(ITypeSymbol _type)
		{
			if (_type.TypeKind != TypeKind.Struct || GetNamespace(_type) != "System.Numerics")
				return 0;

			switch (_type.MetadataName)
			{
			case "Vector2":		return 8;
			case "Vector3":		return 12;
			case "Vector4":		return 16;
			case "Plane":		return 16;
			case "Quaternion":	return 16;
			case "Matrix3x2":	return 24;
			case "Matrix4x4":	return 64;
			default:			return 0;
			}
		}

		private static bool IsInterface(INamedTypeSymbol _type, string _metadata_name)
		{
			var definition = _type.OriginalDefinition;
			return definition.MetadataName == _metadata_name && GetNamespace(definition) == "System.Collections.Generic";
		}

		private static bool Implements(ITypeSymbol _type, string _full_name)
		{
			return _type.AllInterfaces.Any(x => x.ToDisplayString() == _full_name);
		}

		private static bool IsGenericInterfaceOf(ITypeSymbol _type, string[] _interfaces)
		{
			return _type.TypeKind == TypeKind.Interface && _type is INamedTypeSymbol type_named && type_named.IsGenericType && _interfaces.Any(x => IsInterface(type_named, x));
		}

		private static ITypeSymbol[]? GetGenericInterfaceArguments(ITypeSymbol _type, string[] _interfaces)
		{
			foreach (var iter_interface in _interfaces)
			{
				if (_type is INamedTypeSymbol type_named && type_named.IsGenericType && IsInterface(type_named, iter_interface))
					return type_named.TypeArguments.ToArray();

				foreach (var iter in _type.AllInterfaces)
				{
					if (iter.IsGenericType && IsInterface(iter, iter_interface))
						return iter.TypeArguments.ToArray();
				}
			}
			return null;
		}

		// - FNV-1a (8 bytes, little endian)
		private static ulong Mix(ulong _hash, ulong _value)
		{
			for (int i = 0; i < 8; ++i)
			{
				_hash ^= (_value >> (i * 8)) & 0xff;
				_hash *= FNV_PRIME;
			}
			return _hash;
		}
		private static ulong Mix(ulong _hash, ulong _v1, ulong _v2) { return Mix(Mix(_hash, _v1), _v2); }
		private static ulong Mix(ulong _hash, ulong _v1, ulong _v2, ulong _v3) { return Mix(Mix(Mix(_hash, _v1), _v2), _v3); }

		// - murmur3 fmix64
		private static ulong Finalize(ulong _hash)
		{
			_hash ^= _hash >> 33;
			_hash *= 0xff51afd7ed558ccdUL;
			_hash ^= _hash >> 33;
			_hash *= 0xc4ceb9fe1a85ec53UL;
			_hash ^= _hash >> 33;
			return _hash;
		}

		private const ulong FNV_OFFSET		= 0xcbf29ce484222325UL;
		private const ulong FNV_PRIME		= 0x00000100000001b3UL;
		private const ulong KIND_BOOL		= 1;
		private const ulong KIND_CHAR		= 2;
		private const ulong KIND_INT		= 3;
		private const ulong KIND_UINT		= 4;
		private const ulong KIND_FLOAT		= 5;
		private const ulong KIND_ENUM		= 6;
		private const ulong KIND_RAW		= 7;
		private const ulong KIND_STRING		= 8;
		private const ulong KIND_BUFFER		= 10;
		private const ulong KIND_SEQUENCE	= 13;
		private const ulong KIND_MAP		= 14;
		private const ulong KIND_STRUCT		= 15;
		private const ulong KIND_OBJECT		= 16;
		private const ulong KIND_NULLABLE	= 17;
		private const ulong KIND_RECURSION	= 19;

		// - same order as CGDK.BufferSerializer.TypeHash
		private static readonly string[] interfaces_map = { "IDictionary`2", "IReadOnlyDictionary`2" };
		private static readonly string[] interfaces_sequence = { "IList`1", "ICollection`1", "IReadOnlyList`1", "IReadOnlyCollection`1", "ISet`1" };
		private static readonly string[] interfaces_set = { "ISet`1" };

		private readonly Compilation compilation;
		private readonly Dictionary<ITypeSymbol, OBJECT_INFO> dictionary_generated = new Dictionary<ITypeSymbol, OBJECT_INFO>(SymbolEqualityComparer.Default);
	}

	// - fully qualified name for 'typeof(...)' (without the nullable reference annotation)
	private static readonly SymbolDisplayFormat format_typeof = SymbolDisplayFormat.FullyQualifiedFormat
		.WithMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers | SymbolDisplayMiscellaneousOptions.UseSpecialTypes);

	private static string GetTypeofName(ITypeSymbol _type)
	{
		return _type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(format_typeof);
	}
}
