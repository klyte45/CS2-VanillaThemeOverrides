using System;

namespace VanillaThemeOverride.Psl
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class ModFormulaCategoryAttribute : Attribute
    {
        public string Category { get; }
        public ModFormulaCategoryAttribute(string category) => Category = category;
    }

    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    public sealed class ModFormulaAttribute : Attribute
    {
        public Type ReturnType { get; }
        public string Description { get; }
        public uint[] RequiredUpdateGroups { get; set; }

        public ModFormulaAttribute(Type returnType, string description = null)
        {
            ReturnType = returnType;
            Description = description;
        }
    }
}
