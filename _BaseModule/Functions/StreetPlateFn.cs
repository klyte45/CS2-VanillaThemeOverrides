using Belzont.Utils;
using BridgeWE;
using Colossal.Entities;
using Colossal.Mathematics;
using Game;
using Game.Common;
using Game.Net;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using VanillaThemeOverride.Psl;

namespace VanillaThemeOverride.Functions
{
    [ModFormulaCategory("K45::we_vto.formulaCategory[streetPlate]")]
    public static class StreetPlateFn
    {
        public struct StreetPlateCacheData : IComponentData
        {
            public float thisRoadAngle;
            public float otherRoadAngle;
            public Entity thisEdge;
            public Entity otherEdge;
            public Colossal.Hash128 thisVersion;
            public Colossal.Hash128 otherVersion;
            public float3 offsetPosition;
            internal bool _isOddOnMainProp;
            internal float _targetAngle;
            internal float _otherRoadAngle;
            internal float _thisRoadAngle;
            internal float3 _originalPos;
            internal Bezier4x3 _nodeCenterCurve;

            public readonly bool IsUpToDate(Entity edge, Colossal.Hash128 version)
                => (edge == thisEdge && version == thisVersion) || (edge == otherEdge && version == otherVersion);
        }

        [ModFormula(typeof(float3), RequiredUpdateGroups = new uint[] { VtoUpdateGroups.StreetPlateGeometry, VtoUpdateGroups.RoadNodeExtraData })]
        public static float3 GetSignDirectionAngle(Entity reference, Dictionary<string, string> vars)
            => RunWithCache(
                reference,
                vars,
                default,
                (_, data, cachedData) => new float3(0, data.RefEdge == cachedData.thisEdge ? cachedData.thisRoadAngle : cachedData.otherRoadAngle, 0)
                );

        [ModFormula(typeof(float3), RequiredUpdateGroups = new uint[] { VtoUpdateGroups.StreetPlateGeometry, VtoUpdateGroups.RoadNodeExtraData })]
        public static float3 GetSignOffsetPosition(Entity reference, Dictionary<string, string> vars)
            => RunWithCache(reference, vars, default, (_, data, cachedData) => cachedData.offsetPosition);

        private delegate T StreetPlateCacheResultGetter<T>(
          Dictionary<string, string> vars,
          (Entity RefEdge, ushort AzimuthDirection16bits, float3 CenterPoint, float3 RefPoint, Colossal.Hash128 VersionIdentifier) data,
          StreetPlateCacheData cachedData
            );

        private static T RunWithCache<T>(Entity reference, Dictionary<string, string> vars, T defaultValue, StreetPlateCacheResultGetter<T> resultGetterFn)
        {
            var data = WERoadFnBridge.GetFromPropByTargetVar(reference, vars);
            if (data.RefEdge == Entity.Null)
            {
                return defaultValue;
            }
            var em = World.DefaultGameObjectInjectionWorld.EntityManager;
            if (em.TryGetComponent<StreetPlateCacheData>(reference, out var cachedData))
            {
                if (cachedData.IsUpToDate(data.RefEdge, data.VersionIdentifier))
                {
                    return resultGetterFn(vars, data, cachedData);
                }
                else
                {
                    PslRegistration.Refresh(VtoUpdateGroups.StreetPlateGeometry);
                    // Drop stale cache next frame via ECB from a deferred action on the world.
                    var ecb = World.DefaultGameObjectInjectionWorld.GetOrCreateSystemManaged<EndFrameBarrier>().CreateCommandBuffer();
                    ecb.RemoveComponent<StreetPlateCacheData>(reference);
                }
            }

            cachedData = UpdateCache(reference, em);
            if (cachedData.thisEdge == Entity.Null)
            {
                return defaultValue;
            }

            return resultGetterFn(vars, data, cachedData);
        }

        private static StreetPlateCacheData UpdateCache(Entity reference, EntityManager em)
        {
            var dataThis = WERoadFnBridge.GetRoadOwnSegmentForProp(reference);
            var dataOther = WERoadFnBridge.GetRoadSideSegmentForProp(reference);
            if (dataThis.RefEdge == Entity.Null || dataOther.RefEdge == Entity.Null)
            {
                return default;
            }

            var thisRoadAngle = dataThis.AzimuthDirection16bits / 65536f * 360;
            var otherRoadAngle = dataOther.AzimuthDirection16bits / 65536f * 360;
            em.TryGetComponent<Game.Objects.Transform>(reference, out var transform);

            em.TryGetComponent<Owner>(reference, out var owner);
            em.TryGetComponent<Node>(owner.m_Owner, out var nodeData);
            em.TryGetBuffer<Game.Net.SubLane>(owner.m_Owner, true, out var lanes);

            var propPosition = transform.m_Position;
            var nearestDistanceAngle = float.MaxValue;

            em.TryGetComponent<Curve>(dataThis.RefEdge, out var curveThis);
            var midCurve = MathUtils.Position(curveThis.m_Bezier, .5f);
            var nodeCenterCurve = new Bezier4x3(nodeData.m_Position, dataThis.CenterPoint, midCurve, midCurve);
            var isOnOddSideMainProp = IsOddSide(transform.m_Position, nodeCenterCurve, .5f);
            float targetAngle = (thisRoadAngle + otherRoadAngle + ((thisRoadAngle > otherRoadAngle) == isOnOddSideMainProp ? 360 : 0)) / 2 % 360;

            for (int i = 0; i < lanes.Length; i++)
            {
                if ((lanes[i].m_PathMethods & Game.Pathfind.PathMethod.Pedestrian) != 0
                     && em.TryGetComponent<PedestrianLane>(lanes[i].m_SubLane, out var laneData)
                     && (laneData.m_Flags & PedestrianLaneFlags.Crosswalk) == 0
                    && em.TryGetComponent<Curve>(lanes[i].m_SubLane, out var laneCurve))
                {
                    MathUtils.Distance(laneCurve.m_Bezier.xz, dataThis.CenterPoint.xz, out float pos);
                    var angle = dataThis.CenterPoint.xz.GetAngleToPoint(MathUtils.Position(laneCurve.m_Bezier, pos).xz);
                    var diffAngle = math.abs(targetAngle - angle);
                    if (diffAngle > 180) diffAngle = 360 - diffAngle;

                    if (diffAngle < nearestDistanceAngle)
                    {
                        nearestDistanceAngle = diffAngle;
                        propPosition = MathUtils.Position(laneCurve.m_Bezier, pos);
                    }
                }
            }

            StreetPlateCacheData cacheData = new()
            {
                thisEdge = dataThis.RefEdge,
                otherEdge = dataOther.RefEdge,
                thisVersion = dataThis.VersionIdentifier,
                otherVersion = dataOther.VersionIdentifier,
                thisRoadAngle = thisRoadAngle - ((Quaternion)transform.m_Rotation).eulerAngles.y,
                otherRoadAngle = otherRoadAngle - ((Quaternion)transform.m_Rotation).eulerAngles.y,
                offsetPosition = new float3(((float3)(Matrix4x4.Rotate(transform.m_Rotation).inverse.MultiplyPoint(propPosition - transform.m_Position))).xz, 0).xzy,
                _targetAngle = targetAngle,
                _originalPos = transform.m_Position,
                _thisRoadAngle = thisRoadAngle,
                _otherRoadAngle = otherRoadAngle,
                _isOddOnMainProp = isOnOddSideMainProp,
                _nodeCenterCurve = nodeCenterCurve
            };

            var ecb = World.DefaultGameObjectInjectionWorld.GetOrCreateSystemManaged<EndFrameBarrier>().CreateCommandBuffer();
            ecb.AddComponent(reference, cacheData);
            return cacheData;
        }

        private static bool IsOddSide(float3 refPos, Bezier4x3 curve, float curvePos, bool inverted = false)
        {
            float2 x2 = refPos.xz - MathUtils.Position(curve, curvePos).xz;
            float2 y2 = MathUtils.Right(MathUtils.Tangent(curve, curvePos).xz);
            return (math.dot(x2, y2) > 0f) != inverted;
        }
    }
}
