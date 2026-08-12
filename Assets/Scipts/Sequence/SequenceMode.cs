namespace Just4Fun.Sequence
{
    public enum SequenceMode
    {
        Edit,
        Runtime
    }

    public enum SequenceObjectMode
    {
        Edit,
        Runtime
    }

    public enum SequenceTrackType
    {
        Actor,
        Camera,
        Vfx,
        Sfx,
        Music,
        Dialogue
    }

    public enum SequenceClipType
    {
        SpawnActor,
        SetActorActive,
        MoveActor,
        CameraCut,
        CameraMove,
        SpawnVfx,
        PlaySfx,
        PlayMusic,
        StartDialogue
    }
}
