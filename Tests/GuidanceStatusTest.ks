// Read-only PSG/SmartASS smoke checks. No target, plan or control writes.
set mjGuidanceChecks to 0.
set mjGuidanceFailures to 0.
function mjGuidanceAssert {
    parameter mjCondition, mjDescription.
    set mjGuidanceChecks to mjGuidanceChecks + 1.
    if not mjCondition {
        set mjGuidanceFailures to mjGuidanceFailures + 1.
        print "FAILED: " + mjDescription.
    }
}
function mjCheckGuidanceStatus {
    local mjAddon is addons:mj.
    if not mjAddon:available {
        print "SKIPPED: a running MechJeb core is required.".
        return.
    }
    local mjPsg is mjAddon:psg.
    local mjAttitude is mjAddon:smartass.
    mjGuidanceAssert(mjPsg:hassuffix("SETTARGET"), "PSG target command exists").
    mjGuidanceAssert(mjAddon:pvg:hassuffix("UPDATEPLAN"), "PVG alias exposes plan update").
    mjGuidanceAssert(mjAddon:psgascent:hassuffix("HASSOLUTION"), "PSGASCENT alias exposes solution state").
    mjGuidanceAssert(mjPsg:ascenttype = "CLASSIC" or mjPsg:ascenttype = "PSG", "native ascent mode supported").
    mjGuidanceAssert(mjAttitude:targets:contains("PROGRADE"), "native prograde target exists").
    mjGuidanceAssert(not mjAttitude:targets:contains("AUTO"), "AUTO is not a manual target").
    mjGuidanceAssert(mjAddon:smartacs:hassuffix("SETADVANCED"), "SMARTACS alias exposes advanced pointing").
    mjGuidanceAssert(not mjAttitude:active or mjAttitude:enabled, "active steering implies enabled request").
    print "PSG guidance: " + mjPsg:status.
    print "PSG optimizer: " + mjPsg:optimizerstate.
    print "PSG error: " + mjPsg:lasterror.
    if mjPsg:hassolution { print "PSG TGO (s): " + mjPsg:tgo. }
    print "SmartASS: " + mjAttitude:state.
    print "Checks: " + mjGuidanceChecks + "; failures: " + mjGuidanceFailures.
}
mjCheckGuidanceStatus().
