using kOS.Safe.Encapsulation;
using kOS.Safe.Encapsulation.Suffixes;

namespace kOS.MechJeb2.Addon.Wrapeers
{
    /// <summary>
    /// Orbital geometry operations for MechJebManeuverPlannerWrapper
    /// Contains operations that modify orbital shape parameters:
    /// ECCENTRICITY, LONGITUDE, LAN
    /// </summary>
    public partial class MechJebManeuverPlannerWrapper
    {
        /// <summary>
        /// Initialize orbital geometry operation suffixes
        /// Called from main InitializeSuffixes() method
        /// </summary>
        partial void InitializeOrbitalSuffixes()
        {
            AddSuffix("ECCENTRICITY",
                new TwoArgsSuffix<BooleanValue, ScalarValue, StringValue>(
                    Eccentricity,
                    "Change orbital eccentricity (0=circular, <1=elliptical) at time reference"));

            AddSuffix("LONGITUDE",
                new TwoArgsSuffix<BooleanValue, ScalarValue, StringValue>(
                    Longitude,
                    "Change longitude of periapsis. Params: targetLongitude (degrees), timeRef (APOAPSIS, PERIAPSIS)"));

            AddSuffix("LAN",
                new TwoArgsSuffix<BooleanValue, ScalarValue, StringValue>(
                    Lan,
                    "Change longitude of ascending node. Params: targetLan (degrees), timeRef (APOAPSIS, PERIAPSIS, X_FROM_NOW)"));

            // *TIMED variant - for X_FROM_NOW with explicit seconds
            AddSuffix("ECCENTRICITYTIMED",
                new ThreeArgsSuffix<BooleanValue, ScalarValue, StringValue, ScalarValue>(
                    EccentricityWithTime,
                    "Change eccentricity with X_FROM_NOW seconds"));
        }

        private BooleanValue Eccentricity(ScalarValue newEcc, StringValue timeRef)
        {
            return ExecuteOperation("OperationEccentricity", timeRef, op =>
            {
                // Eccentricity is unitless; native operations validate orbital feasibility.
                SetEditableOnOperation(op, "NewEcc", (double)newEcc);
            });
        }

        private BooleanValue Longitude(ScalarValue targetLongDegrees, StringValue timeRef)
        {
            // Use the native longitude override without changing the selected target.
            return ExecuteOperationWithTargetLongitude("OperationLongitude", (double)targetLongDegrees, timeRef);
        }

        private BooleanValue Lan(ScalarValue targetLanDegrees, StringValue timeRef)
        {
            // Use the native longitude override without changing the selected target.
            return ExecuteOperationWithTargetLongitude("OperationLan", (double)targetLanDegrees, timeRef);
        }

        // ============================================================================
        // *TIMED variants - explicit X_FROM_NOW delay
        // ============================================================================

        private BooleanValue EccentricityWithTime(ScalarValue newEcc, StringValue timeRef, ScalarValue xFromNowSeconds)
        {
            return ExecuteOperation("OperationEccentricity", timeRef, op =>
            {
                SetEditableOnOperation(op, "NewEcc", (double)newEcc);
            }, (double)xFromNowSeconds);
        }
    }
}
