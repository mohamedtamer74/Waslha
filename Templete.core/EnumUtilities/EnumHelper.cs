

using System.Reflection;




namespace Template.Core.Enums
{
    public static class EnumHelper
    {

        public static List<EnumDisplay> GetEnumDisplayNames<TEnum>() where TEnum : Enum
        {
            var enumType = typeof(TEnum);
            var enumValues = Enum.GetValues(enumType);

            return enumValues.Cast<TEnum>().Select(enumValue =>
            {
                var memberInfo = enumType.GetMember(enumValue.ToString()).First();
                var displayNameAttribute = memberInfo.GetCustomAttribute<DisplayNameAttribute>();

                return new EnumDisplay
                {
                    value = Convert.ToInt32(enumValue),
                    NameEn = displayNameAttribute?.English,
                    NameAr = displayNameAttribute?.Arabic
                };
            }).ToList();
        }

        public static EnumDisplay GetEnumDisplayByValue<TEnum>(int value) where TEnum : Enum
        {
            var enumType = typeof(TEnum);

            // Ensure the type is an Enum
            if (!enumType.IsEnum)
            {
                throw new ArgumentException($"{enumType.Name} is not an Enum type.");
            }

            var enumValue = Enum.ToObject(enumType, value);

            if (!Enum.IsDefined(enumType, enumValue))
            {
                throw new ArgumentOutOfRangeException($"The value '{value}' is not defined in the enum '{enumType.Name}'.");
            }

            var memberInfo = enumType.GetMember(enumValue.ToString()).FirstOrDefault();

            if (memberInfo == null)
            {
                throw new InvalidOperationException($"Could not retrieve member info for value '{value}' in enum '{enumType.Name}'.");
            }

            var displayNameAttribute = memberInfo.GetCustomAttribute<DisplayNameAttribute>();

            if (displayNameAttribute == null)
            {
                throw new InvalidOperationException($"The enum value '{enumValue}' in '{enumType.Name}' does not have a DisplayNameAttribute.");
            }

            return new EnumDisplay
            {
                value = value,
                NameEn = displayNameAttribute.English,
                NameAr = displayNameAttribute.Arabic
            };
        }
    }
}
