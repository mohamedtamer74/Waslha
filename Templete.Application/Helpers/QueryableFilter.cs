using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using Templete.Domain.Attrbutes;

namespace Templete.Application.Helpers
{
    public static class QueryableFilter
    {
        public static IQueryable<T> DynamicSort<T>(this IQueryable<T> query, string? sortColumn, string? sortDirection)
        {
            if (string.IsNullOrWhiteSpace(sortColumn))
                return query;

            sortDirection = string.IsNullOrEmpty(sortDirection) ? "asc" : sortDirection.ToLower();

            var entityType = typeof(T);
            var property = entityType.GetProperty(sortColumn, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);
            if (property == null)
                return query; // لو العمود مش موجود، تجاهل الفرز

            var parameter = Expression.Parameter(entityType, "x");
            var selector = Expression.PropertyOrField(parameter, property.Name);
            var lambda = Expression.Lambda(selector, parameter);

            string method = sortDirection == "desc" ? "OrderByDescending" : "OrderBy";

            var resultExpression = Expression.Call(
                typeof(Queryable),
                method,
                new Type[] { entityType, property.PropertyType },
                query.Expression,
                Expression.Quote(lambda));

            return query.Provider.CreateQuery<T>(resultExpression);
        }
        public static IQueryable<T> DynamicSearch<T, TDto>(this IQueryable<T> query, BaseSpecPrams<TDto> filterDto) where TDto : class, IEntityDto
        {
            var parameterExpr = Expression.Parameter(typeof(T), "x");
            Expression combinedExpr = null;

            var stringContainsMethod = typeof(string).GetMethod("Contains", new[] { typeof(string) });

            if (filterDto != null && filterDto.ReadDto == null)
            {
                filterDto.ReadDto = Activator.CreateInstance<TDto>();
                Type readDtoType = typeof(TDto);
                foreach (PropertyInfo property in readDtoType.GetProperties())
                {
                    property.SetValue(filterDto.ReadDto, null);
                }
            }

            foreach (PropertyInfo propertyInfo in typeof(TDto).GetProperties().Where(i => !i.CustomAttributes.Any(t => t.AttributeType == typeof(IgonreFilter))))
            {
                var propertyExpr = Expression.Property(parameterExpr, propertyInfo.Name);
                var propertyType = propertyInfo.PropertyType;
                var value = propertyInfo.GetValue(filterDto.ReadDto)?.ToString();
                if (!string.IsNullOrEmpty(value?.ToString()))
                {
                    combinedExpr = queryFilter(combinedExpr!, propertyType, value, propertyExpr, stringContainsMethod!);

                }
            }

            if (combinedExpr != null)
            {
                var lambda = Expression.Lambda<Func<T, bool>>(combinedExpr, parameterExpr);
                query = query.Where(lambda);
            }

            return query;
        }
        private static Expression queryFilter(Expression combinedExpr, Type propertyType, string value, Expression propertyExpr, MethodInfo stringContainsMethod)
        {
            if (propertyType == typeof(string))
            {
                if (!string.IsNullOrEmpty(value))
                {
                    var stringValueExpr = Expression.Call(propertyExpr, stringContainsMethod, Expression.Constant(value));
                    combinedExpr = combinedExpr == null ? stringValueExpr : Expression.OrElse(combinedExpr, stringValueExpr);
                }
            }
            else if (propertyType == typeof(bool))
            {
                if (bool.TryParse(value, out bool boolValue))
                {
                    var boolConstantExpr = Expression.Constant(boolValue);
                    var equalityExpr = Expression.Equal(propertyExpr, boolConstantExpr);
                    combinedExpr = combinedExpr == null ? equalityExpr : Expression.OrElse(combinedExpr, equalityExpr);
                }
            }
            else if (propertyType.IsGenericType && propertyType.GetGenericTypeDefinition() == typeof(Nullable<>))
            {
                var underlyingType = Nullable.GetUnderlyingType(propertyType);

                if (underlyingType == typeof(decimal) && decimal.TryParse(value, out decimal decimalValue))
                {
                    var nullablePropertyExpr = Expression.Property(propertyExpr, "Value");
                    var convertedConstant = Expression.Constant(decimalValue);
                    var equalityExpr = Expression.Equal(nullablePropertyExpr, convertedConstant);
                    combinedExpr = combinedExpr == null ? equalityExpr : Expression.OrElse(combinedExpr, equalityExpr);
                }
                else if (underlyingType == typeof(int) && int.TryParse(value, out int intValue))
                {
                    var nullablePropertyExpr = Expression.Property(propertyExpr, "Value");
                    var convertedConstant = Expression.Constant(intValue);
                    var equalityExpr = Expression.Equal(nullablePropertyExpr, convertedConstant);
                    combinedExpr = combinedExpr == null ? equalityExpr : Expression.OrElse(combinedExpr, equalityExpr);
                }
                else if (underlyingType.IsEnum && Enum.TryParse(underlyingType, value, out object enumValue))
                {
                    var nullablePropertyExpr = Expression.Property(propertyExpr, "Value");
                    var convertedConstant = Expression.Constant(enumValue, underlyingType);
                    var equalityExpr = Expression.Equal(nullablePropertyExpr, convertedConstant);
                    combinedExpr = combinedExpr == null ? equalityExpr : Expression.OrElse(combinedExpr, equalityExpr);
                }
                else if (underlyingType == typeof(DateTime) && DateTime.TryParse(value, out DateTime dateTime))
                {
                    var nullablePropertyExpr = Expression.Property(propertyExpr, "Value");
                    var datePropertyExpr = Expression.Property(nullablePropertyExpr, "Date");
                    var convertedConstant = Expression.Constant(dateTime.Date);
                    var equalityExpr = Expression.Equal(datePropertyExpr, convertedConstant);
                    combinedExpr = combinedExpr == null ? equalityExpr : Expression.OrElse(combinedExpr, equalityExpr);
                }
                else if (underlyingType != null)
                {
                    try
                    {
                        var convertedValue = Convert.ChangeType(value, underlyingType, CultureInfo.InvariantCulture);
                        if (convertedValue != null)
                        {
                            var nullablePropertyExpr = Expression.Property(propertyExpr, "Value");
                            var convertedConstant = Expression.Constant(convertedValue, underlyingType);
                            var equalityExpr = Expression.Equal(nullablePropertyExpr, convertedConstant);
                            combinedExpr = combinedExpr == null ? equalityExpr : Expression.OrElse(combinedExpr, equalityExpr);
                        }
                    }
                    catch
                    {
                        // Log or handle the conversion error appropriately.
                    }
                }
            }
            return combinedExpr;
        }
    }
}
