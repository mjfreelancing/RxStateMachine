namespace BlockedTriggers;

// What the remote control and the door's sensor send, each a trigger.
internal enum DoorSignal
{
    OpenPressed,
    ClosePressed,
    Locked,
    Unlocked,
    DoorwayBlocked,
    DoorwayCleared
}
