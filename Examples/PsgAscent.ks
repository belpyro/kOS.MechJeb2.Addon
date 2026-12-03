// Configure a PSG target on the pad. Review the vehicle's stage plan in MechJeb first.
// This does not stage the vehicle. Passing TRUE explicitly engages native ascent.
parameter mjEngageAscent is false.
function mjConfigureAscent {
    parameter mjRequestEngage.
    local mjAddon is addons:mj.
    if not mjAddon:available {
        print "A running MechJeb core is required.".
        return.
    }
    local mjPsg is mjAddon:psg.
    if mjPsg:enabled or mjPsg:planlocked {
        print "Stop ascent and configure PSG on the ground before editing the target.".
        return.
    }
    set mjAddon:ascent:ascenttype to "PSG".
    // Equal altitudes request a circular orbit: metres, metres, degrees.
    mjPsg:settarget(200000, 200000, 28.5).
    // Refresh the existing plan. This does not erase custom stage/coast choices.
    local mjPlanReady is mjPsg:updateplan().
    print "Plan update accepted: " + mjPlanReady.
    if mjRequestEngage and mjPlanReady {
        mjAddon:smartass:off().
        set mjPsg:enabled to true.
        print "PSG engaged. Review MechJeb guidance and stage/launch when ready.".
    } else {
        print "Target configured; ascent was not engaged.".
    }
}
mjConfigureAscent(mjEngageAscent).
