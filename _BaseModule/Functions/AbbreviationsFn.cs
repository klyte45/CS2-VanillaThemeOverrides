using VanillaThemeOverride.Psl;
using VanillaThemeOverride.Systems;

namespace VanillaThemeOverride.Functions
{
    [ModFormulaCategory("K45::we_vto.formulaCategory[abbreviations]")]
    public static class AbbreviationsFn
    {
        [ModFormula(typeof(string), RequiredUpdateGroups = new uint[] { VtoUpdateGroups.AbbreviationRules })]
        public static string ApplyAbbreviations(string text) => AbbreviationManagementSystem.Instance.ApplyAbbreviations(text);
    }
}
