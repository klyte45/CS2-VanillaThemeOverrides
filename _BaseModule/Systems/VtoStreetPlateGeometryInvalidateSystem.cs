using Game;
using Game.Common;
using Game.Net;
using Game.Tools;
using Unity.Entities;
using VanillaThemeOverride.Psl;

namespace VanillaThemeOverride.Systems
{
    /// <summary>
    /// City-wide <see cref="VtoUpdateGroups.StreetPlateGeometry"/> refresh when edges change
    /// (geometry half of former EdgeExtraDataUpdater2B; address-range invalidation lives in Addresses).
    /// </summary>
    public partial class VtoStreetPlateGeometryInvalidateSystem : GameSystemBase
    {
        private EntityQuery m_ModifiedQuery;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_ModifiedQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = [ComponentType.ReadOnly<Edge>()],
                Any =
                [
                    ComponentType.ReadOnly<Created>(),
                    ComponentType.ReadOnly<Updated>(),
                    ComponentType.ReadOnly<Deleted>(),
                ],
                None = [ComponentType.ReadOnly<Temp>()],
            });
            RequireForUpdate(m_ModifiedQuery);
        }

        protected override void OnUpdate()
        {
            if (!m_ModifiedQuery.IsEmptyIgnoreFilter)
                PslRegistration.Refresh(VtoUpdateGroups.StreetPlateGeometry);
        }
    }
}
