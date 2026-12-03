// Default is read-only. Passing TRUE explicitly enables steering for five seconds.
// Release kOS steering locks and coordinate SAS/other steering mods first.
parameter mjEnableSteering is false.
function mjDemonstrateAttitude {
    parameter mjRequestSteering.
    local mjAddon is addons:mj.
    if not mjAddon:available {
        print "A running MechJeb core is required.".
        return.
    }
    local mjAttitude is mjAddon:smartass.
    print "SmartASS: " + mjAttitude:state.
    if not mjRequestSteering { return. }
    if mjAttitude:otherusers or mjAttitude:techlocked or mjAttitude:controlsuspended {
        print "SmartASS cannot take steering now.".
        return.
    }
    // All angles are degrees; this command enables all three surface axes.
    mjAttitude:setsurface(90, 10, 0).
    wait 5.
    mjAttitude:off().
    print "SmartASS stopped; other MechJeb attitude users are preserved.".
}
mjDemonstrateAttitude(mjEnableSteering).
