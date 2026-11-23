namespace VanillaThemeOverride.Psl
{
    public static class VtoUpdateGroups
    {
        public const ushort Namespace = 0xF461;

        public const uint StreetPlateGeometry = 0xF4610101u;
        public const uint AbbreviationRules = 0xF4610201u;

        // WE overridable / systemwide (not registered by VTO).
        public const uint RoadNodeExtraData = 0x00001401u;
        public const uint RoadAggregation = 0x00001402u;
        public const uint BuildingAddress = 0x00001201u;
        public const uint EntityDisplayName = 0x00001501u;
        public const uint GameLocale = 0x00000201u;
        public const uint NeverUpdating = 0x00000000u;

        public static string HexKey(uint id) => "0x" + id.ToString("X8");
    }
}
