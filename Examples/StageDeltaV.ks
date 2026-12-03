// Read stage delta-v after a fresh simulation. Default does not activate a stage.
// Timeout is measured in game universal time, not wall-clock seconds.
parameter mjActivateStage is false.
parameter mjStatsTimeoutSeconds is 10.
function mjReadStageDeltaV {
    parameter mjPerformStage, mjTimeoutSeconds.
    local mjAddon is addons:mj.
    if not mjAddon:available {
        print "A running MechJeb core is required.".
        return.
    }
    if mjTimeoutSeconds <= 0 {
        print "The statistics timeout must be positive.".
        return.
    }
    local mjStageInfo is mjAddon:info.
    if mjPerformStage {
        if not stage:ready {
            print "KSP is not ready to activate a stage.".
            return.
        }
        stage.
    }
    mjStageInfo:refreshstagedv().
    local mjStatsDeadline is time:seconds + mjTimeoutSeconds.
    local mjStatsReady is mjStageInfo:stagedvready.
    until mjStatsReady or time:seconds >= mjStatsDeadline {
        wait 0.
        set mjStatsReady to mjStageInfo:stagedvready.
    }
    if not mjStatsReady {
        print "Stage statistics are still pending; no further staging is performed.".
        return.
    }
    print "Stage delta-v, vacuum (m/s): " + mjStageInfo:stagedeltavvac.
    print "Stage delta-v, atmosphere (m/s): " + mjStageInfo:stagedeltavatm.
    // A native delta-v estimate alone does not establish engine flameout or actual fuel exhaustion.
}
mjReadStageDeltaV(mjActivateStage, mjStatsTimeoutSeconds).
