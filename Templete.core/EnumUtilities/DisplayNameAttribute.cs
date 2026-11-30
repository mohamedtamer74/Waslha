
namespace Template.Core.Enums
{
    [AttributeUsage(AttributeTargets.Field, Inherited = false, AllowMultiple = false)]
    public sealed class DisplayNameAttribute : Attribute
    {
        public string English { get; }
        public string Arabic { get; }

        public DisplayNameAttribute(string english, string arabic)
        {
            English = english;
            Arabic = arabic;
        }
    }
}
