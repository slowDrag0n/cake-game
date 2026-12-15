using UnityEngine;

public class GAEventHelper : MonoBehaviour
{
    LevelSequence seq;

    private void Awake()
    {
        seq = GetComponent<LevelSequence>();
        if(seq == null)
            seq = GetComponentInParent<LevelSequence>();
    }

    // Called from UnityEvents in the level prefabs. The "Level" variants are also
    // wired with sequence step names there, so all four log a sequence step.
    public void LogLevelStartEvent(string levelName) => LogStep(levelName);

    public void LogLevelCompleteEvent(string levelName) => LogStep(levelName);

    public void LogSequenceStartEvent(string sequenceTask) => LogStep(sequenceTask);

    public void LogSequenceCompleteEvent(string sequenceTask) => LogStep(sequenceTask);

    void LogStep(string step)
    {
        if(seq != null)
            seq.TrackStep(step);
    }
}
