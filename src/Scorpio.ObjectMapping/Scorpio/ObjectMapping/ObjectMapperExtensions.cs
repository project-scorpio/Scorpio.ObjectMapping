using System;
using System.Linq;
using System.Reflection;

namespace Scorpio.ObjectMapping
{
    /// <summary>
    /// 
    /// </summary>
    public static class ObjectMapperExtensions
    {
        private static readonly MethodInfo _mapToNewObjectMethod = GetMapMethod(1);
        private static readonly MethodInfo _mapToExistingObjectMethod = GetMapMethod(2);

        private static MethodInfo GetMapMethod(int parameterCount) =>
            typeof(IObjectMapper).GetMethods().Single(method =>
                method.Name == nameof(IObjectMapper.Map)
                && method.IsGenericMethodDefinition
                && method.GetParameters().Length == parameterCount);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="objectMapper"></param>
        /// <param name="sourceType"></param>
        /// <param name="destinationType"></param>
        /// <param name="source"></param>
        /// <returns></returns>
        public static object Map(this IObjectMapper objectMapper, Type sourceType, Type destinationType, object source)
        {
            return _mapToNewObjectMethod
                .MakeGenericMethod(sourceType, destinationType)
                .Invoke(objectMapper, new[] { source });
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="objectMapper"></param>
        /// <param name="sourceType"></param>
        /// <param name="destinationType"></param>
        /// <param name="source"></param>
        /// <param name="destination"></param>
        /// <returns></returns>
        public static object Map(this IObjectMapper objectMapper, Type sourceType, Type destinationType, object source, object destination)
        {
            return _mapToExistingObjectMethod
                .MakeGenericMethod(sourceType, destinationType)
                .Invoke(objectMapper, new[] { source, destination });
        }
    }
}
