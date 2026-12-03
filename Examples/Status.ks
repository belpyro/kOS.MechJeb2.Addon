// Read-only status; this script does not engage guidance or change targets.
function mjPrintStatus {
    local mjAddon is addons:mj.
    if not mjAddon:available {
        print "A running MechJeb core is required.".
        return.
    }
    local mjPsg is mjAddon:psg.
    local mjAttitude is mjAddon:smartass.
    print "Ascent mode: " + mjPsg:ascenttype.
    print "PSG enabled/owned: " + mjPsg:enabled + "/" + mjPsg:owned.
    print "Optimizer: " + mjPsg:optimizerstate.
    print "Guidance: " + mjPsg:status.
    print "Plan locked: " + mjPsg:planlocked.
    print "Last optimizer error: " + mjPsg:lasterror.
    if mjPsg:hassolution {
        print "Time to go (s): " + mjPsg:tgo.
        print "Velocity to go (m/s): " + mjPsg:vgo.
    }
    print "SmartASS target/state: " + mjAttitude:target + "/" + mjAttitude:state.
    print "SmartASS active: " + mjAttitude:active.
    print "Other MechJeb steering users: " + mjAttitude:otherusers.
    print "Control suspended: " + mjAttitude:controlsuspended.
}
mjPrintStatus().
