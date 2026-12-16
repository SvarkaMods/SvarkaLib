#nullable enable

using System;
using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using SvarkaLib.Core;

namespace SvarkaLib.Patching;

public static class FastCache
{
    private const BindingFlags AllFlags =
        BindingFlags.Public | BindingFlags.NonPublic |
        BindingFlags.Static | BindingFlags.Instance;

    private static readonly ConcurrentDictionary<string, Type> _types = new();
    private static readonly ConcurrentDictionary<MethodKey, MethodInfo> _methods = new();
    private static readonly ConcurrentDictionary<(Type Type, string Name), FieldInfo> _fields = new();
    private static readonly ConcurrentDictionary<(Type Target, Type Field, string Name), Delegate> _getters = new();
    private static readonly ConcurrentDictionary<(Type Target, Type Field, string Name), Delegate> _setters = new();

    public static Type? GetTypeFast(string fullTypeName)
    {
        if (string.IsNullOrEmpty(fullTypeName))
            return null;

        if (_types.TryGetValue(fullTypeName, out var cached))
            return cached;

        try
        {
            Type? type = Type.GetType(fullTypeName, throwOnError: false);

            if (type == null)
            {
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < assemblies.Length; i++)
                {
                    try
                    {
                        var candidate = assemblies[i].GetType(fullTypeName, throwOnError: false);
                        if (candidate != null)
                        {
                            type = candidate;
                            break;
                        }
                    }
                    catch
                    {
                    }
                }
            }

            if (type != null)
                _types.TryAdd(fullTypeName, type);

            return type;
        }
        catch (Exception ex)
        {
            SafeLogger.ErrorOnce($"FastCache.GetTypeFast failed for '{fullTypeName}'.", ex);
            return null;
        }
    }

    public static MethodInfo? GetMethodFast(Type type, string methodName, Type[]? parameterTypes = null)
    {
        if (type == null || string.IsNullOrEmpty(methodName))
            return null;

        var key = new MethodKey(type, methodName, parameterTypes);
        if (_methods.TryGetValue(key, out var cached))
            return cached;

        try
        {
            MethodInfo? method = parameterTypes != null
                ? type.GetMethod(methodName, AllFlags, binder: null, types: parameterTypes, modifiers: null)
                : type.GetMethod(methodName, AllFlags);

            if (method != null)
                _methods.TryAdd(key, method);

            return method;
        }
        catch (Exception ex)
        {
            SafeLogger.ErrorOnce($"FastCache.GetMethodFast failed for '{type.FullName}.{methodName}'.", ex);
            return null;
        }
    }

    public static Func<TTarget, TField>? CreateFieldGetter<TTarget, TField>(string fieldName)
    {
        if (string.IsNullOrEmpty(fieldName))
            return null;

        var cacheKey = (typeof(TTarget), typeof(TField), fieldName);
        if (_getters.TryGetValue(cacheKey, out var cached))
            return cached as Func<TTarget, TField>;

        try
        {
            var field = GetFieldInfo(typeof(TTarget), fieldName);
            if (field == null)
                return null;

            var instanceParam = Expression.Parameter(typeof(TTarget), "instance");
            Expression? instanceExpr = field.IsStatic ? null : instanceParam;
            Expression fieldAccess = Expression.Field(instanceExpr, field);

            if (fieldAccess.Type != typeof(TField))
                fieldAccess = Expression.Convert(fieldAccess, typeof(TField));

            var lambda = Expression.Lambda<Func<TTarget, TField>>(fieldAccess, instanceParam);
            var compiled = lambda.Compile();

            _getters.TryAdd(cacheKey, compiled);
            return compiled;
        }
        catch (Exception ex)
        {
            SafeLogger.ErrorOnce(
                $"FastCache.CreateFieldGetter<{typeof(TTarget).Name}, {typeof(TField).Name}> failed for '{fieldName}'.",
                ex);
            return null;
        }
    }

    public static Action<TTarget, TField>? CreateFieldSetter<TTarget, TField>(string fieldName)
    {
        if (string.IsNullOrEmpty(fieldName))
            return null;

        var cacheKey = (typeof(TTarget), typeof(TField), fieldName);
        if (_setters.TryGetValue(cacheKey, out var cached))
            return cached as Action<TTarget, TField>;

        try
        {
            var field = GetFieldInfo(typeof(TTarget), fieldName);
            if (field == null)
                return null;

            var instanceParam = Expression.Parameter(typeof(TTarget), "instance");
            var valueParam = Expression.Parameter(typeof(TField), "value");

            Expression? instanceExpr = field.IsStatic ? null : instanceParam;
            Expression fieldAccess = Expression.Field(instanceExpr, field);

            Expression valueExpr = valueParam;
            if (valueExpr.Type != field.FieldType)
                valueExpr = Expression.Convert(valueExpr, field.FieldType);

            var assign = Expression.Assign(fieldAccess, valueExpr);
            var lambda = Expression.Lambda<Action<TTarget, TField>>(assign, instanceParam, valueParam);
            var compiled = lambda.Compile();

            _setters.TryAdd(cacheKey, compiled);
            return compiled;
        }
        catch (Exception ex)
        {
            SafeLogger.ErrorOnce(
                $"FastCache.CreateFieldSetter<{typeof(TTarget).Name}, {typeof(TField).Name}> failed for '{fieldName}'.",
                ex);
            return null;
        }
    }

    private static FieldInfo? GetFieldInfo(Type type, string fieldName)
    {
        var key = (type, fieldName);
        if (_fields.TryGetValue(key, out var cached))
            return cached;

        try
        {
            var field = type.GetField(fieldName, AllFlags);
            if (field != null)
                _fields.TryAdd(key, field);
            return field;
        }
        catch (Exception ex)
        {
            SafeLogger.ErrorOnce($"FastCache.GetFieldInfo failed for '{type.FullName}.{fieldName}'.", ex);
            return null;
        }
    }

    private readonly struct MethodKey : IEquatable<MethodKey>
    {
        private readonly Type _type;
        private readonly string _name;
        private readonly Type[]? _parameters;
        private readonly int _hash;

        public MethodKey(Type type, string name, Type[]? parameters)
        {
            _type = type;
            _name = name;
            _parameters = parameters;

            var h = new HashCode();
            h.Add(type);
            h.Add(name);
            if (parameters != null)
            {
                h.Add(parameters.Length);
                for (int i = 0; i < parameters.Length; i++)
                    h.Add(parameters[i]);
            }
            _hash = h.ToHashCode();
        }

        public bool Equals(MethodKey other)
        {
            if (_type != other._type)
                return false;

            if (!string.Equals(_name, other._name, StringComparison.Ordinal))
                return false;

            if (ReferenceEquals(_parameters, other._parameters))
                return true;

            if (_parameters == null || other._parameters == null)
                return false;

            if (_parameters.Length != other._parameters.Length)
                return false;

            for (int i = 0; i < _parameters.Length; i++)
            {
                if (_parameters[i] != other._parameters[i])
                    return false;
            }
            return true;
        }

        public override bool Equals(object? obj) => obj is MethodKey other && Equals(other);
        public override int GetHashCode() => _hash;
    }
}
